using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Condition;
using Config;
using Sdk;
using View.Evt;

namespace LinceMultipleLovers
{
    /// <summary>
    /// 按剧情角色自动隔离单身/脱单判定（ConditionerLove2 [52, 1, ±1]）的上下文管理器。
    ///
    /// 核心原理：
    /// 原版单恋人脚本在角色个人剧情事件（EvtCfg）、对话分支（TalkCfg.check）与定情选项（OptionCfg）中，
    /// 会使用 [52, 1, -1]（单身）或 [52, 1, 1]（已脱单）来区分「未恋爱暧昧/被表白」「与本角色恋爱」「与别人恋爱避嫌」。
    /// 在多恋人模式下，当玩家已开启「绕过单身检查」时，在某位可攻略角色 X 的专属剧情内，
    /// 单身/脱单状态仅按“是否已与角色 X 恋爱”独立判定，从而：
    ///   - 尚未与 X 恋爱 → 对 X 视作单身（自动放行被表白事件、剧情定情选项、暧昧推进分支，不再因其他恋人触发避嫌截断）；
    ///   - 已经与 X 恋爱 → 对 X 视作已脱单（精准走 X 的恋人甜蜜分支，不重复触发告白）；
    ///   - 公共/全局场景（恋爱约会行动、毕业结局文案、脱单短信、空间动态、光棍节、单身主义探索、脱单愿望）
    ///     仍保持真实全员恋人状态，玩家无需再手动来回开关「主角始终判定为单身」。
    /// </summary>
    public static class StorySingleCheckContext
    {
        private sealed class NpcTag
        {
            public readonly int NpcId;
            public NpcTag(int npcId) => NpcId = npcId;
        }

        private sealed class ReferenceEqualityComparer<T> : IEqualityComparer<T> where T : class
        {
            public static readonly ReferenceEqualityComparer<T> Instance = new ReferenceEqualityComparer<T>();
            public bool Equals(T? x, T? y) => ReferenceEquals(x, y);
            public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private static readonly FieldInfo? ConditionerParentField =
            typeof(Conditioner).GetField("parent", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo? NewTalkEvtIdField =
            typeof(NewTalkView).GetField("evtId", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo? NewTalkCfgField =
            typeof(NewTalkView).GetField("cfg", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo? NewTalkRolesField =
            typeof(NewTalkView).GetField("roles", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly Stack<int> ScopedNpcStack = new Stack<int>();
        private static readonly ConditionalWeakTable<ConditionerLove2, NpcTag> OptionConditionTags =
            new ConditionalWeakTable<ConditionerLove2, NpcTag>();

        // 惰性缓存：仅记录带 npc > 0 且包含 [52, 1, ±1] 的 EvtCfg.condition 引用 -> npcId，O(1) 匹配且自动兼容 DLC/Mod
        private static Dictionary<int, EvtCfg>? _cachedEvtCfgMapRef;
        private static int _cachedEvtCfgCount = -1;
        private static Dictionary<List<List<double>>, int>? _evtCondToNpc;

        private static int _activeEventId;
        private static int _activeEventNpcId;

        public static bool HasActiveStackNpc => ScopedNpcStack.Count > 0;

        public static void PushNpc(int npcId)
        {
            ScopedNpcStack.Push(npcId);
        }

        public static void PopNpc()
        {
            if (ScopedNpcStack.Count > 0)
                ScopedNpcStack.Pop();
        }

        public static void OnShowEvent(int evtId)
        {
            if (evtId <= 0 || Cfg.EvtCfgMap == null || !Cfg.EvtCfgMap.TryGetValue(evtId, out var evtCfg))
                return;

            // 仅追踪会进入 NewTalkView 的事件，避免 StateEvtView 或类型 50 覆盖状态
            if (evtCfg.type == 50 || evtCfg.type == 60 || evtCfg.displayType == 1)
                return;

            _activeEventId = evtId;
            _activeEventNpcId = evtCfg.npc;
        }

        public static void OnTalkViewClosed()
        {
            _activeEventId = 0;
            _activeEventNpcId = 0;
        }

        public static void Reset()
        {
            ScopedNpcStack.Clear();
            _activeEventId = 0;
            _activeEventNpcId = 0;
        }

        /// <summary>
        /// 判断指定角色是否为可互动的同学角色（排除主角 0、不可恋爱角色 3 梁超杰及路人/家长等非同学 NPC）。
        /// 自动兼容本体角色、DLC 角色（初阳等）以及第三方剧情 Mod 新增的可攻略角色。
        /// </summary>
        public static bool IsRomanceableNpc(int npcId)
        {
            if (npcId <= 0 || npcId == 3)
                return false;

            if (Cfg.PersonCfgMap == null || !Cfg.PersonCfgMap.TryGetValue(npcId, out var personCfg))
                return false;

            if (personCfg.init == null || personCfg.init.Count == 0 || personCfg.init[0] <= 1)
                return false;

            try
            {
                return Singleton<RoleMgr>.Ins?.GetRole(npcId) != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// O(1) 通过引用查表判断某个条件列表是否属于带可攻略角色归属的 EvtCfg.condition。
        /// 覆盖 NewRound / ShowNewRoundEvent / ShowEndRoundEvent / ShowSiteEvent / ShowRandomEvent 等全部事件触发入口。
        /// </summary>
        public static bool TryGetEventConditionNpc(List<List<double>>? conditions, out int npcId)
        {
            npcId = 0;
            if (conditions == null || conditions.Count == 0)
                return false;

            EnsureEvtConditionCache();
            if (_evtCondToNpc != null && _evtCondToNpc.TryGetValue(conditions, out int candidate) && IsRomanceableNpc(candidate))
            {
                npcId = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 为某个 ConditionerLove2 实例解析当前应当隔离判定的目标剧情角色 ID。
        /// </summary>
        public static bool TryGetTargetNpc(ConditionerLove2 instance, out int npcId)
        {
            if (ScopedNpcStack.Count > 0)
            {
                int top = ScopedNpcStack.Peek();
                if (IsRomanceableNpc(top))
                {
                    npcId = top;
                    return true;
                }
            }

            if (OptionConditionTags.TryGetValue(instance, out var tag) && IsRomanceableNpc(tag.NpcId))
            {
                npcId = tag.NpcId;
                return true;
            }

            npcId = 0;
            return false;
        }

        /// <summary>
        /// 为选项的 precondition 装饰器链中所有 ConditionerLove2(subType=1) 节点绑定目标角色。
        /// 使用 ConditionalWeakTable，无内存泄漏，且覆盖后续 OnCellRender、倒计时默认项与悬停提示（OnToString）。
        /// </summary>
        public static void TagConditionerChain(Conditioner? head, int targetNpcId)
        {
            if (head == null || !IsRomanceableNpc(targetNpcId))
                return;

            var tag = new NpcTag(targetNpcId);
            Conditioner? current = head;
            int guard = 0;
            while (current != null && guard++ < 64)
            {
                if (current is ConditionerLove2 love2 && love2.subType == 1)
                {
                    OptionConditionTags.Remove(love2);
                    OptionConditionTags.Add(love2, tag);
                }

                current = ConditionerParentField?.GetValue(current) as Conditioner;
            }
        }

        /// <summary>
        /// 解析对话/事件选项所属的可攻略角色 ID。
        /// 严格区分“角色个人剧情（EvtCfg.npc > 0）”与“公共群体事件（EvtCfg.npc == 0）”，避免误伤光棍节/联欢会等公共事件。
        /// </summary>
        public static int ResolveOptionTargetNpc(int curEvtOrTalkId, bool isEvent, List<List<double>>? extraCheck = null)
        {
            // 1. 优先确认是否关联到明确的 EvtCfg
            if (isEvent)
            {
                if (TryResolveFromEvtId(curEvtOrTalkId, extraCheck, null, out int evtNpc))
                    return evtNpc;
            }
            else
            {
                var talkView = GetOpeningTalkViewSafe();
                int viewEvtId = GetTalkViewEvtId(talkView);
                if (viewEvtId > 0 && TryResolveFromEvtId(viewEvtId, extraCheck, null, out int viewEvtNpc))
                    return viewEvtNpc;

                int derivedEvtId = curEvtOrTalkId / 1000;
                if (derivedEvtId > 0 && TryResolveFromEvtId(derivedEvtId, extraCheck, null, out int derivedNpc))
                    return derivedNpc;

                // 2. 条件中若显式提及 [52, 2, ±1, npcId]
                int explicitNpc = ExtractLove2Npc(extraCheck);
                if (IsRomanceableNpc(explicitNpc))
                    return explicitNpc;

                // 3. 回退到最近进入 NewTalkView 的事件归属角色
                if (_activeEventId > 0)
                {
                    if (_activeEventNpcId > 0)
                        return IsRomanceableNpc(_activeEventNpcId) ? _activeEventNpcId : 0;
                    return 0; // 当前活动事件明确为公共事件（npc == 0）
                }

                // 4. 若对话直接通过 ShowTalk 打开（无 EvtCfg），尝试从当前对话角色或舞台唯一可攻略角色推断
                if (Cfg.TalkCfgMap != null && Cfg.TalkCfgMap.TryGetValue(curEvtOrTalkId, out var talkCfg))
                {
                    int fromRoleIds = FindUniqueRomanceableNpc(talkCfg.roleIds);
                    if (fromRoleIds > 0)
                        return fromRoleIds;
                }

                return FindUniqueRomanceableNpcOnStage(talkView);
            }

            return 0;
        }

        /// <summary>
        /// 判断 IsMatchConditionThenToast 当前校验的条件列表是否正好是 NewTalkView.cfg.check，
        /// 若是则解析该段对话分支所属的可攻略角色 ID。
        /// </summary>
        public static bool TryResolveActiveTalkCheckNpc(List<List<double>> conditions, out int targetNpcId)
        {
            targetNpcId = 0;
            if (conditions == null || conditions.Count == 0)
                return false;

            var talkView = GetOpeningTalkViewSafe();
            if (talkView == null)
                return false;

            var cfg = NewTalkCfgField?.GetValue(talkView) as TalkCfg;
            if (cfg == null || !ReferenceEquals(cfg.check, conditions))
                return false;

            targetNpcId = ResolveTalkTargetNpc(talkView, cfg);
            return targetNpcId > 0;
        }

        private static int ResolveTalkTargetNpc(NewTalkView talkView, TalkCfg cfg)
        {
            // 1. 优先按 NewTalkView.evtId -> EvtCfg.npc 判定（确保像「薛诗蕾放榜日」即使 next2 检查了其他恋人，也以薛诗蕾 102 为主体）
            int viewEvtId = GetTalkViewEvtId(talkView);
            if (viewEvtId > 0 && TryResolveFromEvtId(viewEvtId, cfg.check, cfg, out int viewEvtNpc))
                return viewEvtNpc;

            // 2. 再按 talkId / 1000 反查 EvtCfg（ShowTalk 直接打开事件对话时 viewEvtId 为 0）
            int derivedEvtId = cfg.id / 1000;
            if (derivedEvtId > 0 && TryResolveFromEvtId(derivedEvtId, cfg.check, cfg, out int derivedNpc))
                return derivedNpc;

            // 3. 无对应 EvtCfg 时（例如部分散装/送礼对话）：先查当前 check 或 nextTalk2.check 中的 [52, 2, ±1, npcId]
            int fromBranch = ExtractTargetNpcFromTalkBranch(cfg.check, cfg);
            if (IsRomanceableNpc(fromBranch))
                return fromBranch;

            // 4. 再查当前由 ShowEvent 触发的活动事件归属
            if (_activeEventId > 0)
            {
                if (_activeEventNpcId > 0)
                    return IsRomanceableNpc(_activeEventNpcId) ? _activeEventNpcId : 0;
                return 0;
            }

            // 5. 最后兜底：当前对话行或舞台上存在唯一一位可攻略角色时归属该角色
            int fromRoleIds = FindUniqueRomanceableNpc(cfg.roleIds);
            if (fromRoleIds > 0)
                return fromRoleIds;

            return FindUniqueRomanceableNpcOnStage(talkView);
        }

        private static bool TryResolveFromEvtId(int evtId, List<List<double>>? checkConds, TalkCfg? talkCfg, out int npcId)
        {
            npcId = 0;
            if (Cfg.EvtCfgMap == null || !Cfg.EvtCfgMap.TryGetValue(evtId, out var evtCfg))
                return false;

            if (evtCfg.npc > 0)
            {
                // 明确归属某一角色：可攻略角色直接返回，非可攻略角色（如 3 梁超杰）明确返回 0（走全局判定）
                npcId = IsRomanceableNpc(evtCfg.npc) ? evtCfg.npc : 0;
                return true;
            }

            // evtCfg.npc == 0 表示公共/群体事件（如光棍节 312133、联欢会 311211、送礼通用事件 340161/340172）：
            // 仅当对话分支本身显式带有 [52, 2, ±1, targetNpc]（例如送礼给某角色的恋人分支）时才隔离该角色，
            // 否则一律返回 0 保持全局真实恋人状态！
            int branchNpc = ExtractTargetNpcFromTalkBranch(checkConds, talkCfg);
            npcId = IsRomanceableNpc(branchNpc) ? branchNpc : 0;
            return true;
        }

        private static int ExtractTargetNpcFromTalkBranch(List<List<double>>? checkConds, TalkCfg? talkCfg)
        {
            int fromCheck = ExtractLove2Npc(checkConds);
            if (fromCheck > 0)
                return fromCheck;

            if (talkCfg != null && Cfg.TalkCfgMap != null)
            {
                int next2Id = talkCfg.GetNextTalk2();
                if (next2Id > 0 && Cfg.TalkCfgMap.TryGetValue(next2Id, out var next2Cfg))
                {
                    int fromNext2 = ExtractLove2Npc(next2Cfg.check);
                    if (fromNext2 > 0)
                        return fromNext2;
                }
            }

            return 0;
        }

        /// <summary>
        /// 从条件列表中提取 [52, 2, ±1, npcId]（特定角色是否为恋人）指向的唯一角色 ID。
        /// </summary>
        private static int ExtractLove2Npc(List<List<double>>? conds)
        {
            if (conds == null || conds.Count == 0)
                return 0;

            int found = 0;
            for (int i = 0; i < conds.Count; i++)
            {
                var c = conds[i];
                if (c == null || c.Count < 4)
                    continue;

                if ((int)c[0] == 52 && (int)c[1] == 2)
                {
                    int candidate = (int)c[3];
                    if (candidate > 0)
                    {
                        if (found == 0)
                            found = candidate;
                        else if (found != candidate)
                            return 0; // 涉及多位不同角色时不擅自选定
                    }
                }
            }

            return found;
        }

        private static int FindUniqueRomanceableNpc(List<int>? roleIds)
        {
            if (roleIds == null || roleIds.Count == 0)
                return 0;

            int found = 0;
            for (int i = 0; i < roleIds.Count; i++)
            {
                int id = roleIds[i];
                if (!IsRomanceableNpc(id))
                    continue;
                if (found == 0)
                    found = id;
                else if (found != id)
                    return 0;
            }
            return found;
        }

        private static int FindUniqueRomanceableNpcOnStage(NewTalkView? talkView)
        {
            if (talkView == null || NewTalkRolesField == null)
                return 0;

            if (!(NewTalkRolesField.GetValue(talkView) is System.Collections.IDictionary rolesDict) || rolesDict.Count == 0)
                return 0;

            int found = 0;
            foreach (object key in rolesDict.Keys)
            {
                if (!(key is int id) || !IsRomanceableNpc(id))
                    continue;
                if (found == 0)
                    found = id;
                else if (found != id)
                    return 0;
            }

            return found;
        }

        private static NewTalkView? GetOpeningTalkViewSafe()
        {
            try
            {
                return UIMgr.GetOpeningView<NewTalkView>();
            }
            catch
            {
                return null;
            }
        }

        private static int GetTalkViewEvtId(NewTalkView? talkView)
        {
            if (talkView == null || NewTalkEvtIdField == null)
                return 0;
            return NewTalkEvtIdField.GetValue(talkView) is int id ? id : 0;
        }

        private static void EnsureEvtConditionCache()
        {
            var map = Cfg.EvtCfgMap;
            if (map == null)
                return;

            if (ReferenceEquals(_cachedEvtCfgMapRef, map) && _cachedEvtCfgCount == map.Count && _evtCondToNpc != null)
                return;

            var dict = new Dictionary<List<List<double>>, int>(ReferenceEqualityComparer<List<List<double>>>.Instance);
            foreach (var kvp in map)
            {
                var evtCfg = kvp.Value;
                if (evtCfg == null || evtCfg.npc <= 0 || evtCfg.condition == null || evtCfg.condition.Count == 0)
                    continue;

                if (HasLove2SubType1(evtCfg.condition))
                    dict[evtCfg.condition] = evtCfg.npc;
            }

            _cachedEvtCfgMapRef = map;
            _cachedEvtCfgCount = map.Count;
            _evtCondToNpc = dict;
        }

        private static bool HasLove2SubType1(List<List<double>> conds)
        {
            for (int i = 0; i < conds.Count; i++)
            {
                var c = conds[i];
                if (c != null && c.Count >= 3 && (int)c[0] == 52 && (int)c[1] == 1)
                    return true;
            }
            return false;
        }
    }
}
