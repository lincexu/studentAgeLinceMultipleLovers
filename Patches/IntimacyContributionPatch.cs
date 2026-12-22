using Config;
using Sdk;
using TheEntity;
using UnityEngine;
using View.Common;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// 各恋人亲密度贡献追踪与悬浮框展示补丁：
    /// 1. 监听 Role.SetAttr(520, ...) 捕获一切亲密度增减（话题/生日送礼/约会/事件/衰减）。
    /// 2. 监听 BagMgr.GiveItem、ActionData.HelpLoveAction、CommonEvtMgr.ShowEvent 绑定具体归属恋人。
    /// 3. 监听 SaveMgr 存/读档与 RoleMgr 生命周期，使用旁挂 JSON 持久化统计数据。
    /// 4. 挂钩 CurrencyDescHelper.Currency(_type == ±1, _id == 520)，
    ///    在顶部亲密度悬浮框总值下方（解锁说明顶部）靠右展示各恋人贡献，不占用底部黄色属性栏。
    /// </summary>
    public static class IntimacyContributionPatch
    {
        // =====================================================================
        //  1. Role.SetAttr(520) 捕获亲密度变化
        // =====================================================================

        public static void Role_SetAttr_Prefix(Role __instance, int key, out float __state)
        {
            __state = float.NaN;
            if (key != 520 || !__instance.IsMainRole)
                return;

            __state = __instance.GetAttr(520, true);
        }

        public static void Role_SetAttr_Postfix(Role __instance, int key, float __result, float __state)
        {
            if (key != 520 || !__instance.IsMainRole || float.IsNaN(__state))
                return;

            float delta = __result - __state;
            IntimacyContributionTracker.RecordDelta(delta);
        }

        // =====================================================================
        //  2. 绑定具体交互来源（生日送礼 / 恋爱约会 / 角色事件）
        // =====================================================================

        public static void BagMgr_GiveItem_Prefix(int _roleId, bool _isBirthday, out bool __state)
        {
            __state = false;
            if (!ModConfig.EnableMultipleLovers.Value || !_isBirthday || _roleId <= 0)
                return;

            LoverInteractionContext.PushNpc(_roleId);
            LoverInteractionContext.EventNpcId = _roleId;
            __state = true;
        }

        public static void BagMgr_GiveItem_Postfix(bool __state)
        {
            if (__state)
                LoverInteractionContext.PopNpc();
        }

        public static void HelpLoveAction_Prefix()
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            int loverId = Singleton<RoleMgr>.Ins?.GetLoveData()?.loverId ?? 0;
            if (loverId > 0)
                LoverInteractionContext.EventNpcId = loverId;
        }

        public static void CommonEvtMgr_ShowEvent_Prefix(int _id)
        {
            if (!ModConfig.EnableMultipleLovers.Value || _id <= 0)
                return;

            if (Cfg.EvtCfgMap != null && Cfg.EvtCfgMap.TryGetValue(_id, out var evtCfg) &&
                evtCfg.npc > 0 && LoverIdInterceptor.IsLover(evtCfg.npc))
            {
                LoverInteractionContext.EventNpcId = evtCfg.npc;
            }
        }

        // =====================================================================
        //  3. 存/读档旁挂持久化
        // =====================================================================

        public static void SaveMgr_Save_Prefix(string _directory, string _filename)
        {
            IntimacyContributionTracker.SaveSidecar(_directory, _filename);
        }

        public static void SaveMgr_Load_Prefix(string _directory, string _filename)
        {
            IntimacyContributionTracker.SetPendingLoad(_directory, _filename);
        }

        public static void RoleMgr_Init_Postfix()
        {
            IntimacyContributionTracker.Reset();
        }

        public static void RoleMgr_LoadEnd_Postfix()
        {
            IntimacyContributionTracker.OnSaveLoaded();
        }

        // =====================================================================
        //  4. 亲密度悬浮框展示（总值下一行靠右，不占用底部 txtex_type 属性栏）
        // =====================================================================

        public static void CurrencyDesc_Postfix(int _type, int _id, ref DescData? __result)
        {
            if (Mathf.Abs(_type) != 1 || _id != 520 || !ModConfig.EnableMultipleLovers.Value)
                return;

            string? line = IntimacyContributionTracker.FormatTooltipLine();
            if (string.IsNullOrEmpty(line))
                return;

            string header = $"<align=\"right\"><size=80%><color=#9E6D3B>{line}</color></size></align>";

            if (__result.HasValue)
            {
                DescData data = __result.Value;
                data.txt = string.IsNullOrEmpty(data.txt)
                    ? header
                    : $"{header}\n<size=40%>\n</size><align=\"left\">{data.txt}</align>";
                __result = data;
            }
            else
            {
                __result = new DescData
                {
                    code = 1000,
                    txt = header
                };
            }
        }
    }
}
