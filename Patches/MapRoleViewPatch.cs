using HarmonyLib;
using System.Reflection;
using Sdk;
using TheEntity;
using View.Main;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// MapRoleView 补丁 - 修复地图角色交互页面的多恋人显示与上下文隔离。
    /// 即使开启"锁定当前恋人"，查看其他恋人时也会在 RefreshData 期间临时对齐 loverId 并在结束后还原，
    /// 保证话题(308)、情头(604)等功能按钮正常显示且不会窜台。
    /// </summary>
    public static class MapRoleViewPatch
    {
        private static readonly FieldInfo? NpcField =
            typeof(MapRoleView).GetField("npc", BindingFlags.NonPublic | BindingFlags.Instance);

        public struct RefreshState
        {
            public bool Pushed;
            public int RestoreLoverId;
        }

        [HarmonyPatch(typeof(MapRoleView), "RefreshData")]
        [HarmonyPrefix]
        public static void RefreshData_Prefix(MapRoleView __instance, out RefreshState __state)
        {
            __state = new RefreshState { Pushed = false, RestoreLoverId = -1 };
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var npc = NpcField?.GetValue(__instance) as Role;
            if (npc == null)
                return;

            MapRoleViewTopicPatch.CurrentNpcId = npc.id;
            LoverInteractionContext.PushNpc(npc.id);
            __state.Pushed = true;

            if (!LoverIdInterceptor.IsLover(npc.id))
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null || loveData.loverId == npc.id)
                return;

            int originalLoverId = loveData.loverId;
            if (LoverIdInterceptor.LoverIdLocked)
            {
                __state.RestoreLoverId = originalLoverId;
                loveData.loverId = npc.id;
            }
            else
            {
                loveData.loverId = npc.id;
                LastInteractedLover.SetLastLover(npc.id);
                if (ModConfig.DebugMode.Value)
                    LinceMultipleLoversPlugin.Log.LogInfo($"[MapRoleView] 修改loverId: {originalLoverId} -> {npc.id} (NPC: {npc.Name})");
            }
        }

        [HarmonyPatch(typeof(MapRoleView), "RefreshData")]
        [HarmonyPostfix]
        public static void RefreshData_Postfix(RefreshState __state)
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

        public static void OnExit_Postfix(MapRoleView __instance)
        {
            var npc = NpcField?.GetValue(__instance) as Role;
            if (npc != null && MapRoleViewTopicPatch.CurrentNpcId == npc.id)
                MapRoleViewTopicPatch.CurrentNpcId = 0;
        }
    }
}
