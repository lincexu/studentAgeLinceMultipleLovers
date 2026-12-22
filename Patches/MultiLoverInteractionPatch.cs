using System.Reflection;
using Condition;
using Config;
using HarmonyLib;
using Sdk;
using TheEntity;
using View.Main;
using View.TheAction;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// 补充多恋人交互补丁：
    /// 1. MapSceneView 地图问候：匹配 CheckGreeting 找到的对应恋人，避免非当前 loverId 问候被吞掉。
    /// 2. DetailSocialView 人物详情：对所有恋人隐藏"取消关注"按钮，避免误点取关破坏关系。
    /// 3. KZonePageProfileView 空间资料：对所有恋人正确显示"恋爱中"感情状态。
    /// 4. ActionData.CanAction：当前 loverId 暂时离场(isLeave)时，若还有其他在场恋人则自动切换，避免全体约会锁死。
    /// 5. ConditionerEnding(subType=16)：使用 HasLover() 判断是否满足恋人融洽度结局条件。
    /// </summary>
    public static class MultiLoverInteractionPatch
    {
        private static readonly FieldInfo? DetailSocialRoleField =
            typeof(DetailSocialView).GetField("role", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo? ConditionerEndingId1Field =
            typeof(ConditionerEnding).GetField("id1", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo? MapSceneGreetingEvtIdField =
            typeof(MapSceneView).GetField("greetingEvtId", BindingFlags.NonPublic | BindingFlags.Instance);

        // =====================================================================
        //  1. MapSceneView 地图问候适配
        // =====================================================================

        public static void MapScene_OnNoEvtHappened_Prefix(out int __state)
        {
            __state = -1;
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData != null && LoverIdInterceptor.LoverIdLocked)
                __state = loveData.loverId;
        }

        public static void MapScene_OnNoEvtHappened_Postfix(MapSceneView __instance, int __state)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            // 若锁定状态下命中了非当前 loverId 的问候，先确保 OnNoEvtHappened 期间生效后再还原
            if (__state >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null && loveData.loverId != __state)
                    loveData.loverId = __state;
            }
        }

        public static void MapScene_OnRenderRole_Prefix(MapSceneView __instance, out int __state)
        {
            __state = -1;
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            int greetingLoverId = LoverInteractionContext.GreetingLoverId;
            if (greetingLoverId <= 0)
                return;

            int greetingEvtId = MapSceneGreetingEvtIdField?.GetValue(__instance) is int id ? id : 0;
            if (greetingEvtId <= 0)
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData != null && loveData.loverId != greetingLoverId)
            {
                __state = loveData.loverId;
                loveData.loverId = greetingLoverId;
            }
        }

        public static void MapScene_OnRenderRole_Postfix(int __state)
        {
            if (__state >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null)
                    loveData.loverId = __state;
            }
        }

        public static void MapScene_ShowGreetingEvt_Prefix()
        {
            if (LoverInteractionContext.GreetingLoverId > 0)
            {
                LoverInteractionContext.EventNpcId = LoverInteractionContext.GreetingLoverId;
            }
        }

        public static void MapScene_ShowGreetingEvt_Postfix()
        {
            LoverInteractionContext.GreetingLoverId = 0;
        }

        // =====================================================================
        //  2. DetailSocialView 对所有恋人隐藏"取消关注"按钮
        // =====================================================================

        public static void DetailSocial_RefreshFocus_Postfix(DetailSocialView __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var role = DetailSocialRoleField?.GetValue(__instance) as Role;
            if (role != null && LoverIdInterceptor.IsLover(role.id) && __instance.btn_unfocus != null)
            {
                __instance.btn_unfocus.gameObject.SetActive(false);
            }
        }

        // =====================================================================
        //  3. KZonePageProfileView 对所有恋人正确显示感情状态
        // =====================================================================

        public static void KZoneProfile_SetData_Prefix(int _roleId, out int __state)
        {
            __state = -1;
            if (!ModConfig.EnableMultipleLovers.Value || _roleId <= 0)
                return;

            if (!LoverIdInterceptor.IsLover(_roleId))
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData != null && loveData.loverId != _roleId)
            {
                __state = loveData.loverId;
                loveData.loverId = _roleId;
            }
        }

        public static void KZoneProfile_SetData_Postfix(int __state)
        {
            if (__state >= 0)
            {
                var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
                if (loveData != null)
                    loveData.loverId = __state;
            }
        }

        // =====================================================================
        //  4. ActionData.CanAction 当前恋人离场时自动切换至其他在场恋人
        // =====================================================================

        public static void ActionData_CanAction_Prefix(int _actionId)
        {
            if (!ModConfig.EnableMultipleLovers.Value || LoverIdInterceptor.LoverIdLocked)
                return;

            if (Cfg.ActionCfgMap == null || !Cfg.ActionCfgMap.TryGetValue(_actionId, out var cfg) || cfg.type != 3)
                return;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null || loveData.loverId <= 0)
                return;

            var currentRole = Singleton<RoleMgr>.Ins?.GetRole(loveData.loverId);
            if (currentRole == null || !currentRole.isLeave)
                return;

            foreach (int id in LoverIdInterceptor.GetAllLoverIds())
            {
                if (id == loveData.loverId)
                    continue;
                var candidate = Singleton<RoleMgr>.Ins?.GetRole(id);
                if (candidate != null && !candidate.isLeave)
                {
                    if (ModConfig.DebugMode.Value)
                    {
                        LinceMultipleLoversPlugin.Log.LogInfo(
                            $"[ActionData.CanAction] 当前恋人 {currentRole.Name}({loveData.loverId}) 已离场，自动切换活跃恋人为 {candidate.Name}({id})");
                    }
                    loveData.loverId = id;
                    break;
                }
            }
        }

        // =====================================================================
        //  5. ConditionerEnding (subType=16 恋人融洽度) 多恋人适配
        // =====================================================================

        public static bool ConditionerEnding_OnIsMatch_Prefix(ConditionerEnding __instance, ref bool __result)
        {
            if (!ModConfig.EnableMultipleLovers.Value || __instance.subType != 16)
                return true;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null || !LoverIdInterceptor.HasLover())
            {
                __result = false;
                return false;
            }

            int targetFix = ConditionerEndingId1Field?.GetValue(__instance) is int v ? v : 0;
            __result = loveData.fix == targetFix;
            return false;
        }
    }
}
