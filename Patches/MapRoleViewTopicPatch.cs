using HarmonyLib;
using System.Reflection;
using Sdk;
using TheEntity;
using View.Main;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// MapRoleView 单元格补丁 - 为地图角色选项渲染与点击绑定准确的 NPC 作用域。
    /// </summary>
    public static class MapRoleViewTopicPatch
    {
        private static readonly FieldInfo? NpcField =
            typeof(MapRoleView).GetField("npc", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>
        /// 当前 MapRoleView 正在交互的 NPC ID（离开界面时清零）。
        /// </summary>
        public static int CurrentNpcId { get; set; }

        public struct CellRenderState
        {
            public bool Pushed;
            public int RestoreLoverId;
        }

        [HarmonyPatch(typeof(MapRoleView), "OnCellRender")]
        [HarmonyPrefix]
        public static void OnCellRender_Prefix(MapRoleView __instance, UICell _cell, out CellRenderState __state)
        {
            __state = new CellRenderState { Pushed = false, RestoreLoverId = -1 };
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var npc = NpcField?.GetValue(__instance) as Role;
            if (npc == null)
                return;

            CurrentNpcId = npc.id;
            LoverInteractionContext.PushNpc(npc.id);
            __state.Pushed = true;

            if (!LoverIdInterceptor.IsLover(npc.id))
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData != null && loveData.loverId != npc.id)
            {
                if (LoverIdInterceptor.LoverIdLocked)
                {
                    __state.RestoreLoverId = loveData.loverId;
                    loveData.loverId = npc.id;
                }
                else
                {
                    loveData.loverId = npc.id;
                    LastInteractedLover.SetLastLover(npc.id);
                }
            }
        }

        [HarmonyPatch(typeof(MapRoleView), "OnCellRender")]
        [HarmonyPostfix]
        public static void OnCellRender_Postfix(CellRenderState __state)
        {
            if (__state.RestoreLoverId >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null)
                    loveData.loverId = __state.RestoreLoverId;
            }

            if (__state.Pushed)
                LoverInteractionContext.PopNpc();
        }

        [HarmonyPatch(typeof(MapRoleView), "OnCellCreate")]
        [HarmonyPostfix]
        public static void OnCellCreate_Postfix(MapRoleView __instance, UICell _cell)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var npc = NpcField?.GetValue(__instance) as Role;
            if (npc != null)
                CurrentNpcId = npc.id;
        }
    }
}
