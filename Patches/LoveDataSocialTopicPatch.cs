using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using Config;
using Sdk;
using TheEntity;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// LoveData 社交话题补丁 - 为每个恋人单独维护每回合话题次数与话题列表。
    /// </summary>
    public static class LoveDataSocialTopicPatch
    {
        private static readonly Dictionary<int, int> npcSocialTopicCount = new Dictionary<int, int>();
        private static readonly Dictionary<int, List<int>> npcTopicsThisRound = new Dictionary<int, List<int>>();

        public static int GetNpcTopicCount(int npcId)
        {
            if (npcId <= 0) return 0;
            return npcSocialTopicCount.TryGetValue(npcId, out int count) ? count : 0;
        }

        public static void IncrementNpcTopicCount(int npcId)
        {
            if (npcId <= 0) return;

            if (!npcSocialTopicCount.ContainsKey(npcId))
                npcSocialTopicCount[npcId] = 0;

            npcSocialTopicCount[npcId]++;

            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo($"[SocialTopic] NPC {npcId} 话题计数: {npcSocialTopicCount[npcId]}");
        }

        public static List<int>? GetNpcTopics(int npcId)
        {
            if (npcId <= 0) return null;

            if (!npcTopicsThisRound.TryGetValue(npcId, out var topics) || topics == null || topics.Count == 0)
            {
                topics = Singleton<CommonEvtMgr>.Ins.GetEnableEvtIds(22, npcId, 0, 3);
                npcTopicsThisRound[npcId] = topics;

                if (ModConfig.DebugMode.Value)
                {
                    LinceMultipleLoversPlugin.Log.LogInfo(
                        $"[SocialTopic] 为NPC {npcId} 生成话题: {(topics != null ? string.Join(", ", topics) : "null")}");
                }
            }

            return topics;
        }

        public static void ResetForNewRound()
        {
            npcSocialTopicCount.Clear();
            npcTopicsThisRound.Clear();

            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo("[SocialTopic] 重置所有角色话题计数与缓存");
        }

        public static void ResetAllCooldowns()
        {
            ResetForNewRound();
            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo("[SocialTopic] 手动重置所有恋人话题冷却");
        }

        public static void OnGameStateReset()
        {
            npcSocialTopicCount.Clear();
            npcTopicsThisRound.Clear();
            LoverInteractionContext.ClearTransientState();
        }

        public static bool HasAnyTopicState()
        {
            return npcSocialTopicCount.Count > 0 || npcTopicsThisRound.Count > 0;
        }

        public static Dictionary<int, int> ExportTopicCounts()
        {
            var copy = new Dictionary<int, int>();
            foreach (var kv in npcSocialTopicCount)
            {
                if (kv.Key > 0 && kv.Value > 0)
                    copy[kv.Key] = kv.Value;
            }
            return copy;
        }

        public static Dictionary<int, List<int>> ExportTopicsThisRound()
        {
            var copy = new Dictionary<int, List<int>>();
            foreach (var kv in npcTopicsThisRound)
            {
                if (kv.Key > 0 && kv.Value != null && kv.Value.Count > 0)
                    copy[kv.Key] = new List<int>(kv.Value);
            }
            return copy;
        }

        public static void RestoreTopicState(Dictionary<int, int>? counts, Dictionary<int, List<int>>? topics)
        {
            npcSocialTopicCount.Clear();
            npcTopicsThisRound.Clear();

            if (counts != null)
            {
                foreach (var kv in counts)
                {
                    if (kv.Key > 0 && kv.Value > 0)
                        npcSocialTopicCount[kv.Key] = kv.Value;
                }
            }

            if (topics != null)
            {
                foreach (var kv in topics)
                {
                    if (kv.Key > 0 && kv.Value != null && kv.Value.Count > 0)
                        npcTopicsThisRound[kv.Key] = new List<int>(kv.Value);
                }
            }

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[SocialTopic] 已从存档恢复话题状态: 已用计数 {npcSocialTopicCount.Count} 人, 话题缓存 {npcTopicsThisRound.Count} 人");
            }
        }

        /// <summary>
        /// 兼容尚无旁挂话题记录的旧档/原版存档：若原版 LoveData 上记录了本回合已聊话题状态，则同步回主恋人缓存。
        /// </summary>
        public static void RestoreFromVanillaLoveDataIfNeeded()
        {
            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null || loveData.loverId <= 0)
                return;

            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var cntField = typeof(LoveData).GetField("socialTopicCntThisRound", flags);
            if (cntField?.GetValue(loveData) is int cnt && cnt > 0)
            {
                npcSocialTopicCount[loveData.loverId] = cnt;
            }

            var topicsField = typeof(LoveData).GetField("topicsThisRound", flags);
            if (topicsField?.GetValue(loveData) is List<int> list && list.Count > 0)
            {
                npcTopicsThisRound[loveData.loverId] = new List<int>(list);
            }
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.CanSocialTopic))]
        [HarmonyPrefix]
        public static bool CanSocialTopic_Prefix(ref bool __result, LoveData __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true;

            int npcId = LoverInteractionContext.ResolveTargetNpcId();
            int count = GetNpcTopicCount(npcId);
            __result = count == 0;

            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo($"[CanSocialTopic] NPC {npcId}: {__result} (已话题 {count} 次)");

            return false;
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.SocialTopic))]
        [HarmonyPrefix]
        public static bool SocialTopic_Prefix(ref bool __result, LoveData __instance, int _evtId, int _bgId)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true;

            int npcId = LoverInteractionContext.ResolveTargetNpcId(_evtId);
            if (npcId <= 0 || !LoverIdInterceptor.IsLover(npcId))
                npcId = LoverIdInterceptor.GetPrimaryLoverId();

            if (GetNpcTopicCount(npcId) > 0)
            {
                __result = false;
                if (ModConfig.DebugMode.Value)
                    LinceMultipleLoversPlugin.Log.LogInfo($"[SocialTopic] NPC {npcId} 本回合已话题过，无法再次话题");
                return false;
            }

            Role role = Singleton<RoleMgr>.Ins.GetRole();
            if (role.GetAttr(11, false) < 1f)
            {
                __result = false;
                return false;
            }

            LoverInteractionContext.EventNpcId = npcId;

            role.UpdateAttr(11, -1f, 1f, DescCtrl.GetTxt(10002), 2);
            IncrementNpcTopicCount(npcId);

            Singleton<CommonEvtMgr>.Ins.ShowEvent(_evtId, 1f, null, _bgId, true, null);
            __result = true;

            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo($"[SocialTopic] NPC {npcId} 话题成功，事件ID: {_evtId}");

            return false;
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.GetTopics))]
        [HarmonyPrefix]
        public static bool GetTopics_Prefix(ref List<int>? __result, LoveData __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true;

            if (!LoverIdInterceptor.HasLover())
            {
                __result = null;
                return false;
            }

            int npcId = LoverInteractionContext.ResolveTargetNpcId();
            if (npcId <= 0 || !LoverIdInterceptor.IsLover(npcId))
                npcId = LoverIdInterceptor.GetPrimaryLoverId();

            if (npcId <= 0)
            {
                __result = null;
                return false;
            }

            __result = GetNpcTopics(npcId);

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[GetTopics] 为NPC {npcId} 获取话题: {(__result != null ? string.Join(", ", __result) : "null")}");
            }

            return false;
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.ForceAddTopic))]
        [HarmonyPrefix]
        public static bool ForceAddTopic_Prefix(LoveData __instance, int _id)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true;

            if (Cfg.EvtCfgMap == null || !Cfg.EvtCfgMap.TryGetValue(_id, out var evtCfg) || evtCfg.npc <= 0)
                return true;

            if (!LoverIdInterceptor.IsLover(evtCfg.npc))
                return false;

            int npcId = evtCfg.npc;
            if (!npcTopicsThisRound.TryGetValue(npcId, out var topics) || topics == null || topics.Count == 0)
            {
                topics = new List<int> { _id };
                var enabled = Singleton<CommonEvtMgr>.Ins.GetEnableEvtIds(22, npcId, 0, 3);
                if (enabled != null)
                {
                    foreach (int id in enabled)
                    {
                        if (!topics.Contains(id))
                            topics.Add(id);
                    }
                }
                npcTopicsThisRound[npcId] = topics;
            }
            else if (!topics.Contains(_id))
            {
                topics.Add(_id);
            }

            if (ModConfig.DebugMode.Value)
                LinceMultipleLoversPlugin.Log.LogInfo($"[ForceAddTopic] 为恋人 {npcId} 追加话题 {_id}");

            return false;
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.NewRound))]
        [HarmonyPostfix]
        public static void NewRound_Postfix(LoveData __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            ResetForNewRound();
        }
    }
}
