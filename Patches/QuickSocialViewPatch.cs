using HarmonyLib;
using Sdk;
using View.TheAction;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// QuickSocialView 补丁 - 修复快捷社交面板多恋人显示与话题按钮独立状态。
    /// 策略：渲染每一行时通过 Prefix/Postfix 作用域临时对齐本行 NPC，
    /// 渲染完成后立即恢复原 loverId，避免列表渲染把全局 loverId 覆盖成最后一位恋人。
    /// </summary>
    public static class QuickSocialViewPatch
    {
        public struct RenderState
        {
            public bool Pushed;
            public int SavedLoverId;
        }

        [HarmonyPatch(typeof(QuickSocialView), "OnRenderSocial")]
        [HarmonyPrefix]
        public static void OnRenderSocial_Prefix(QuickSocialView __instance, UICell _cell, out RenderState __state)
        {
            __state = new RenderState { Pushed = false, SavedLoverId = -1 };
            if (!ModConfig.EnableMultipleLovers.Value || _cell == null || !(_cell.data is int rowNpcId))
                return;

            LoverInteractionContext.PushNpc(rowNpcId);
            __state.Pushed = true;

            if (LoverIdInterceptor.IsLover(rowNpcId))
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null && loveData.loverId != rowNpcId)
                {
                    __state.SavedLoverId = loveData.loverId;
                    loveData.loverId = rowNpcId;
                }
            }
        }

        [HarmonyPatch(typeof(QuickSocialView), "OnRenderSocial")]
        [HarmonyPostfix]
        public static void OnRenderSocial_Postfix(RenderState __state)
        {
            if (__state.SavedLoverId >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null)
                    loveData.loverId = __state.SavedLoverId;
            }

            if (__state.Pushed)
                LoverInteractionContext.PopNpc();
        }
    }
}
