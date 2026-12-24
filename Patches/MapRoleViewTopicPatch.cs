using HarmonyLib;
using System.Reflection;
using GenUI.Main;
using Sdk;
using TheEntity;
using View.Main;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// MapRoleView 单元格补丁 - 为地图角色选项渲染与点击绑定准确的 NPC 作用域，
    /// 并确保生日礼物按钮按当前 NPC 独立判定，不受其他恋人生日或 loverId 锁定影响。
    /// </summary>
    public static class MapRoleViewTopicPatch
    {
        private static readonly FieldInfo? NpcField =
            typeof(MapRoleView).GetField("npc", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo? BgIdField =
            typeof(MapRoleView).GetField("bgId", BindingFlags.NonPublic | BindingFlags.Instance);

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
            var npc = NpcField?.GetValue(__instance) as Role;
            if (npc != null)
                CurrentNpcId = npc.id;

            // 接管送礼按钮点击：确保按当前交互 NPC 独立判定生日（即使开启了锁定 loverId）
            if (_cell is Cell_RoleOptionGiftItemUI giftItem)
            {
                giftItem.btn_click.AddClick(() =>
                {
                    var currentNpc = NpcField?.GetValue(__instance) as Role;
                    if (currentNpc == null)
                        return;

                    int currentBgId = BgIdField?.GetValue(__instance) is int bg ? bg : 0;
                    var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                    bool isBirthdayGift;

                    if (ModConfig.EnableMultipleLovers.Value)
                    {
                        isBirthdayGift = LoverIdInterceptor.IsLover(currentNpc.id) && currentNpc.IsBirthday();
                    }
                    else
                    {
                        isBirthdayGift = loveData != null && loveData.loverId == currentNpc.id && loveData.CanGiveBirthdayGift();
                    }

                    if (isBirthdayGift)
                    {
                        LoverInteractionContext.EventNpcId = currentNpc.id;
                        int enableEvtId = Singleton<CommonEvtMgr>.Ins.GetEnableEvtId(523, currentNpc.id);
                        if (enableEvtId > 0)
                        {
                            Singleton<BagMgr>.Ins.AddGiftCntThisRound(currentNpc.id);
                            Singleton<CommonEvtMgr>.Ins.ShowEvent(enableEvtId, 1f, null, currentBgId);
                            return;
                        }
                    }

                    UIMgr.OpenView<ItemSelectView>(UILayerType.None, null, new object[] { currentNpc.id, currentBgId, isBirthdayGift });
                });
            }
        }
    }
}
