using HarmonyLib;
using Sdk;
using View.Love;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// NpcTopicView 补丁 - 修复快捷社交点击"话题"时无法区分各自恋人的问题。
    /// 原版 NpcTopicView.OnOpen 通过 parms[0] 传入了被点击的 NPC ID，
    /// 随后调用 LoveData.GetTopics() 和 SocialTopic() 时原版只读全局 loverId。
    /// 本补丁在弹窗打开期间绑定准确的 npcId 上下文，确保获取与执行对应恋人的专属话题。
    /// </summary>
    public static class NpcTopicViewPatch
    {
        public static void OnOpen_Prefix(NpcTopicView __instance, out int __state)
        {
            __state = -1;
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            int npcId = GetNpcIdFromView(__instance);
            if (npcId <= 0)
                return;

            LoverInteractionContext.PushNpc(npcId);
            LoverInteractionContext.ActiveTopicViewNpcId = npcId;
            LoverInteractionContext.EventNpcId = npcId;

            if (!LoverIdInterceptor.IsLover(npcId))
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData != null && loveData.loverId != npcId)
            {
                if (LoverIdInterceptor.LoverIdLocked)
                {
                    __state = loveData.loverId;
                    loveData.loverId = npcId;
                }
                else
                {
                    loveData.loverId = npcId;
                    LastInteractedLover.SetLastLover(npcId);
                }

                if (ModConfig.DebugMode.Value)
                {
                    var role = Singleton<RoleMgr>.Ins?.GetRole(npcId);
                    LinceMultipleLoversPlugin.Log.LogInfo(
                        $"[NpcTopicView] 打开话题弹窗: NPC={role?.Name ?? "未知"}({npcId}), 锁定={LoverIdInterceptor.LoverIdLocked}");
                }
            }
        }

        public static void OnOpen_Postfix(NpcTopicView __instance, int __state)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            int npcId = GetNpcIdFromView(__instance);
            if (npcId > 0)
                LoverInteractionContext.PopNpc();

            if (__state >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null)
                    loveData.loverId = __state;
            }
        }

        public static void BaseView_OnClose_Postfix(BaseView __instance)
        {
            if (__instance is NpcTopicView)
            {
                LoverInteractionContext.ActiveTopicViewNpcId = 0;
            }
        }

        private static int GetNpcIdFromView(NpcTopicView view)
        {
            if (view?.parms != null && view.parms.Length > 0 && view.parms[0] is int id)
                return id;
            return 0;
        }
    }
}
