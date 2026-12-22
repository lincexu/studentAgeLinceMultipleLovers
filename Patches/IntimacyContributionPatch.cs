using Config;
using HarmonyLib;
using Sdk;
using TheEntity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using View.Common;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// 各恋人亲密度贡献追踪与悬浮框展示补丁：
    /// 1. 监听 Role.SetAttr(520, ...) 捕获一切亲密度增减（话题/生日送礼/约会/事件/衰减）。
    /// 2. 监听 BagMgr.GiveItem、ActionData.HelpLoveAction、CommonEvtMgr.ShowEvent 绑定具体归属恋人。
    /// 3. 监听 SaveMgr 存/读档与 RoleMgr 生命周期，使用旁挂 JSON 持久化统计数据。
    /// 4. 挂钩 CurrencyDescHelper.Currency 与 DescriptionView.RefreshContent，
    ///    在顶部亲密度悬浮框总值下一行靠右展示各恋人贡献（如：肖清雅 +29.5、薛诗蕾 +38.2）。
    /// </summary>
    public static class IntimacyContributionPatch
    {
        private static bool _isShowingIntimacyBreakdown;
        private static bool _savedDefaultTypeStyle;
        private static TextAlignmentOptions _origTypeAlignment;
        private static bool _origTypeWordWrap;
        private static float _origTypeFontSize;
        private static float _origTypeHeight;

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
        //  4. 亲密度悬浮框展示（总值下一行靠右）
        // =====================================================================

        public static void CurrencyDesc_Postfix(int _type, int _id, ref DescData? __result)
        {
            if (Mathf.Abs(_type) != 0)
                return;

            if (_id == 520 && ModConfig.EnableMultipleLovers.Value && __result.HasValue)
            {
                string? line = IntimacyContributionTracker.FormatTooltipLine();
                if (!string.IsNullOrEmpty(line))
                {
                    DescData data = __result.Value;
                    data.txt = line;
                    __result = data;
                    _isShowingIntimacyBreakdown = true;
                    return;
                }
            }

            _isShowingIntimacyBreakdown = false;
        }

        public static void DescriptionView_RefreshContent_Postfix(DescriptionView __instance)
        {
            var typeText = __instance?.txtex_type;
            if (typeText == null)
                return;

            if (!_savedDefaultTypeStyle)
            {
                _origTypeAlignment = typeText.alignment;
                _origTypeWordWrap = typeText.enableWordWrapping;
                _origTypeFontSize = typeText.fontSize;
                _origTypeHeight = typeText.rectTransform.sizeDelta.y;
                _savedDefaultTypeStyle = true;
            }

            if (_isShowingIntimacyBreakdown && !string.IsNullOrEmpty(typeText.text))
            {
                typeText.gameObject.SetActive(true);
                typeText.alignment = TextAlignmentOptions.Right;
                typeText.enableWordWrapping = true;
                typeText.fontSize = Mathf.Max(18f, _origTypeFontSize * 0.85f);
                typeText.ForceMeshUpdate();

                float targetHeight = Mathf.Max(_origTypeHeight, typeText.preferredHeight + 6f);
                if (targetHeight > 0f)
                    typeText.rectTransform.SetSizeY(targetHeight);

                if (__instance!.showingXform != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(__instance.showingXform);

                _isShowingIntimacyBreakdown = false;
            }
            else
            {
                typeText.alignment = _origTypeAlignment;
                typeText.enableWordWrapping = _origTypeWordWrap;
                typeText.fontSize = _origTypeFontSize;
                if (_origTypeHeight > 0f)
                    typeText.rectTransform.SetSizeY(_origTypeHeight);
            }
        }
    }
}
