using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Sdk;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace LinceMultipleLovers
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class LinceMultipleLoversPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log { get; private set; } = null!;
        internal static Harmony Harmony { get; private set; } = null!;
        internal static MultipleLoversManager LoversManager { get; private set; } = null!;
        internal static LinceMultipleLoversRuntimeHost RuntimeHost { get; private set; } = null!;
        private static bool _isShutdown;

        private void Awake()
        {
            if (RuntimeHost != null)
                return;

            _isShutdown = false;
            try
            {
                Log = Logger;
                Log.LogInfo($"多恋人Mod v{PluginInfo.PLUGIN_VERSION} 正在加载...");

                // 初始化配置
                ModConfig.Init(Config);

                // 初始化多恋人管理器
                LoversManager = new MultipleLoversManager();

                // 应用Harmony补丁
                Harmony = new Harmony(PluginInfo.PLUGIN_GUID);
                
                // 手动应用所有补丁
                ApplyPatches();

                // BepInEx入口对象可能被管理器销毁，运行时状态由独立宿主持有
                var runtimeObject = new UnityEngine.GameObject("LinceMultipleLovers_RuntimeHost");
                runtimeObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(runtimeObject);
                RuntimeHost = runtimeObject.AddComponent<LinceMultipleLoversRuntimeHost>();

                Log.LogInfo("多恋人Mod加载完成!");
                Log.LogInfo("调试快捷键: F1=帮助, F2=状态, F3=强制设置当前NPC为恋人, F4=检查配置");
            }
            catch (Exception ex)
            {
                Log.LogError($"多恋人Mod加载失败: {ex}");
                Shutdown();
            }
        }

        private void ApplyPatches()
        {
            try
            {
                // 获取LoveData类型
                var loveDataType = typeof(Singleton<RoleMgr>).Assembly.GetType("LoveData");
                if (loveDataType == null)
                {
                    Log.LogError("无法找到LoveData类型");
                    return;
                }
                Log.LogInfo($"找到LoveData类型: {loveDataType.FullName}");

                // 应用LoveDataPatch
                Log.LogInfo("正在应用LoveData补丁...");
                
                // CanShowVindicateBtn
                var canShowMethod = loveDataType.GetMethod("CanShowVindicateBtn");
                if (canShowMethod != null)
                {
                    Harmony.Patch(canShowMethod, 
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.CanShowVindicateBtn_Prefix)));
                    Log.LogInfo("成功应用CanShowVindicateBtn补丁");
                }

                // CanVinidcate
                var canVinidcateMethod = loveDataType.GetMethod("CanVinidcate");
                if (canVinidcateMethod != null)
                {
                    Harmony.Patch(canVinidcateMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.CanVinidcate_Prefix)));
                    Log.LogInfo("成功应用CanVinidcate补丁");
                }

                // SetLover
                var setLoverMethod = loveDataType.GetMethod("SetLover");
                if (setLoverMethod != null)
                {
                    Harmony.Patch(setLoverMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.SetLover_Prefix)),
                        postfix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.SetLover_Postfix)));
                    Log.LogInfo("成功应用SetLover补丁");
                }

                // CheckGreeting
                var checkGreetingMethod = loveDataType.GetMethod("CheckGreeting");
                if (checkGreetingMethod != null)
                {
                    Harmony.Patch(checkGreetingMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.CheckGreeting_Prefix)));
                    Log.LogInfo("成功应用CheckGreeting补丁");
                }

                // CanGiveBirthdayGift
                var canGiveBirthdayMethod = loveDataType.GetMethod("CanGiveBirthdayGift");
                if (canGiveBirthdayMethod != null)
                {
                    Harmony.Patch(canGiveBirthdayMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.CanGiveBirthdayGift_Prefix)));
                    Log.LogInfo("成功应用CanGiveBirthdayGift补丁");
                }

                // OnAttrLoveChange
                var onAttrLoveChangeMethod = loveDataType.GetMethod("OnAttrLoveChange");
                if (onAttrLoveChangeMethod != null)
                {
                    Harmony.Patch(onAttrLoveChangeMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.OnAttrLoveChange_Prefix)));
                    Log.LogInfo("成功应用OnAttrLoveChange补丁");
                }

                // GetLoveYear
                var getLoveYearMethod = loveDataType.GetMethod("GetLoveYear");
                if (getLoveYearMethod != null)
                {
                    Harmony.Patch(getLoveYearMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.GetLoveYear_Prefix)));
                    Log.LogInfo("成功应用GetLoveYear补丁");
                }

                // NewRound - 处理衰减标记、全员恋人生日提醒与社交话题重置
                var newRoundMethod = loveDataType.GetMethod("NewRound");
                if (newRoundMethod != null)
                {
                    Harmony.Patch(newRoundMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.NewRound_Prefix)),
                        postfix: new HarmonyMethod(typeof(Patches.LoveDataPatch), nameof(Patches.LoveDataPatch.NewRound_Postfix)));
                    Harmony.Patch(newRoundMethod,
                        postfix: new HarmonyMethod(typeof(Patches.LoveDataSocialTopicPatch), nameof(Patches.LoveDataSocialTopicPatch.NewRound_Postfix)));
                    Log.LogInfo("成功应用NewRound补丁(恋人生日提醒与社交话题)");
                }

                // CanSocialTopic
                var canSocialTopicMethod = loveDataType.GetMethod("CanSocialTopic");
                if (canSocialTopicMethod != null)
                {
                    Harmony.Patch(canSocialTopicMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataSocialTopicPatch), nameof(Patches.LoveDataSocialTopicPatch.CanSocialTopic_Prefix)));
                    Log.LogInfo("成功应用CanSocialTopic补丁");
                }

                // SocialTopic
                var socialTopicMethod = loveDataType.GetMethod("SocialTopic");
                if (socialTopicMethod != null)
                {
                    Harmony.Patch(socialTopicMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataSocialTopicPatch), nameof(Patches.LoveDataSocialTopicPatch.SocialTopic_Prefix)));
                    Log.LogInfo("成功应用SocialTopic补丁");
                }

                // GetTopics - 由LoveDataSocialTopicPatch处理
                var getTopicsMethod = loveDataType.GetMethod("GetTopics");
                if (getTopicsMethod != null)
                {
                    Harmony.Patch(getTopicsMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataSocialTopicPatch), nameof(Patches.LoveDataSocialTopicPatch.GetTopics_Prefix)));
                    Log.LogInfo("成功应用GetTopics补丁(社交话题)");
                }

                // ForceAddTopic - 多恋人独立追加话题
                var forceAddTopicMethod = loveDataType.GetMethod("ForceAddTopic");
                if (forceAddTopicMethod != null)
                {
                    Harmony.Patch(forceAddTopicMethod,
                        prefix: new HarmonyMethod(typeof(Patches.LoveDataSocialTopicPatch), nameof(Patches.LoveDataSocialTopicPatch.ForceAddTopic_Prefix)));
                    Log.LogInfo("成功应用ForceAddTopic补丁");
                }

                // 应用MapRoleViewPatch
                Log.LogInfo("正在应用MapRoleView补丁...");
                var mapRoleViewType = typeof(View.Main.MapRoleView);
                var refreshDataMethod = mapRoleViewType.GetMethod("RefreshData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (refreshDataMethod != null)
                {
                    Harmony.Patch(refreshDataMethod,
                        prefix: new HarmonyMethod(typeof(Patches.MapRoleViewPatch), nameof(Patches.MapRoleViewPatch.RefreshData_Prefix)),
                        postfix: new HarmonyMethod(typeof(Patches.MapRoleViewPatch), nameof(Patches.MapRoleViewPatch.RefreshData_Postfix)));
                    Log.LogInfo("成功应用RefreshData补丁");
                }

                var mapRoleOnExitMethod = mapRoleViewType.GetMethod("OnExit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (mapRoleOnExitMethod != null)
                {
                    Harmony.Patch(mapRoleOnExitMethod,
                        postfix: new HarmonyMethod(typeof(Patches.MapRoleViewPatch), nameof(Patches.MapRoleViewPatch.OnExit_Postfix)));
                    Log.LogInfo("成功应用MapRoleView.OnExit补丁");
                }

                // 应用RolePatch
                Log.LogInfo("正在应用Role补丁...");
                var roleType = typeof(TheEntity.Role);
                var getRelationForUIMethod = roleType.GetMethod("GetRelationForUI");
                if (getRelationForUIMethod != null)
                {
                    Harmony.Patch(getRelationForUIMethod,
                        prefix: new HarmonyMethod(typeof(Patches.RolePatch), nameof(Patches.RolePatch.GetRelationForUI_Prefix)));
                    Log.LogInfo("成功应用GetRelationForUI补丁");
                }

                // 应用话题相关补丁
                Log.LogInfo("正在应用话题补丁...");
                Log.LogInfo($"mapRoleViewType = {mapRoleViewType?.FullName ?? "null"}");
                
                // MapRoleView.OnCellRender
                Log.LogInfo("查找OnCellRender方法...");
                var onCellRenderMethod = mapRoleViewType?.GetMethod("OnCellRender", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                Log.LogInfo($"onCellRenderMethod = {onCellRenderMethod?.Name ?? "null"}");
                if (onCellRenderMethod != null)
                {
                    try
                    {
                        Harmony.Patch(onCellRenderMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MapRoleViewTopicPatch), nameof(Patches.MapRoleViewTopicPatch.OnCellRender_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.MapRoleViewTopicPatch), nameof(Patches.MapRoleViewTopicPatch.OnCellRender_Postfix)));
                        Log.LogInfo("成功应用OnCellRender补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用OnCellRender补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到OnCellRender方法");
                }

                // 应用NpcTopicViewPatch（快捷社交话题弹窗）
                Log.LogInfo("正在应用NpcTopicView补丁...");
                var npcTopicViewType = typeof(View.Love.NpcTopicView);
                var npcTopicOnOpenMethod = npcTopicViewType.GetMethod("OnOpen", BindingFlags.Public | BindingFlags.Instance);
                if (npcTopicOnOpenMethod != null)
                {
                    Harmony.Patch(npcTopicOnOpenMethod,
                        prefix: new HarmonyMethod(typeof(Patches.NpcTopicViewPatch), nameof(Patches.NpcTopicViewPatch.OnOpen_Prefix)),
                        postfix: new HarmonyMethod(typeof(Patches.NpcTopicViewPatch), nameof(Patches.NpcTopicViewPatch.OnOpen_Postfix)));
                    Log.LogInfo("成功应用NpcTopicView.OnOpen补丁");
                }
                var baseViewOnCloseMethod = typeof(BaseView).GetMethod("OnClose", BindingFlags.Public | BindingFlags.Instance);
                if (baseViewOnCloseMethod != null)
                {
                    Harmony.Patch(baseViewOnCloseMethod,
                        postfix: new HarmonyMethod(typeof(Patches.NpcTopicViewPatch), nameof(Patches.NpcTopicViewPatch.BaseView_OnClose_Postfix)));
                    Log.LogInfo("成功应用BaseView.OnClose补丁(NpcTopicView上下文清理)");
                }
                
                // MapRoleView.OnCellCreate
                Log.LogInfo("查找OnCellCreate方法...");
                var onCellCreateMethod = mapRoleViewType?.GetMethod("OnCellCreate", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                Log.LogInfo($"onCellCreateMethod = {onCellCreateMethod?.Name ?? "null"}");
                if (onCellCreateMethod != null)
                {
                    try
                    {
                        Harmony.Patch(onCellCreateMethod,
                            postfix: new HarmonyMethod(typeof(Patches.MapRoleViewTopicPatch), nameof(Patches.MapRoleViewTopicPatch.OnCellCreate_Postfix)));
                        Log.LogInfo("成功应用OnCellCreate补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用OnCellCreate补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到OnCellCreate方法");
                }

                // 应用ActionDataPatch
                Log.LogInfo("正在应用ActionData补丁...");
                var actionDataType = typeof(ActionData);
                var helpLoveActionMethod = actionDataType.GetMethod("HelpLoveAction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (helpLoveActionMethod != null)
                {
                    try
                    {
                        Harmony.Patch(helpLoveActionMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ActionDataPatch), nameof(Patches.ActionDataPatch.HelpLoveAction_Prefix)));
                        Log.LogInfo("成功应用HelpLoveAction补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用HelpLoveAction补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到HelpLoveAction方法");
                }

                // 应用MiniGamePatch
                Log.LogInfo("正在应用MiniGame补丁...");
                var badmintonMiniGameViewType = typeof(MiniGame.Badminton.BadmintonMiniGameView);
                var badmintonOnOpenMethod = badmintonMiniGameViewType.GetMethod("OnOpen", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (badmintonOnOpenMethod != null)
                {
                    try
                    {
                        Harmony.Patch(badmintonOnOpenMethod,
                            postfix: new HarmonyMethod(typeof(Patches.MiniGamePatch), nameof(Patches.MiniGamePatch.BadmintonOnOpen_Postfix)));
                        Log.LogInfo("成功应用BadmintonMiniGameView.OnOpen补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用BadmintonMiniGameView.OnOpen补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到BadmintonMiniGameView.OnOpen方法");
                }

                // 应用ConditionerLovePatch
                Log.LogInfo("正在应用ConditionerLove补丁...");
                var conditionerLoveType = typeof(Condition.ConditionerLove);
                var onIsMatchMethod = conditionerLoveType.GetMethod("OnIsMatch");
                if (onIsMatchMethod != null)
                {
                    try
                    {
                        Harmony.Patch(onIsMatchMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ConditionerLovePatch), nameof(Patches.ConditionerLovePatch.OnIsMatch_Prefix)));
                        Log.LogInfo("成功应用ConditionerLove.OnIsMatch补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用ConditionerLove.OnIsMatch补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到ConditionerLove.OnIsMatch方法");
                }

                // 应用ConditionerLove2Patch
                Log.LogInfo("正在应用ConditionerLove2补丁...");
                var conditionerLove2Type = typeof(Condition.ConditionerLove2);
                var onIsMatchMethod2 = conditionerLove2Type.GetMethod("OnIsMatch");
                if (onIsMatchMethod2 != null)
                {
                    try
                    {
                        Harmony.Patch(onIsMatchMethod2,
                            prefix: new HarmonyMethod(typeof(Patches.ConditionerLove2Patch), nameof(Patches.ConditionerLove2Patch.OnIsMatch_Prefix)));
                        Log.LogInfo("成功应用ConditionerLove2.OnIsMatch补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用ConditionerLove2.OnIsMatch补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到ConditionerLove2.OnIsMatch方法");
                }

                var onGetProgressMethod = conditionerLove2Type.GetMethod("OnGetProgress");
                if (onGetProgressMethod != null)
                {
                    try
                    {
                        Harmony.Patch(onGetProgressMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ConditionerLove2Patch), nameof(Patches.ConditionerLove2Patch.OnGetProgress_Prefix)));
                        Log.LogInfo("成功应用ConditionerLove2.OnGetProgress补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用ConditionerLove2.OnGetProgress补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到ConditionerLove2.OnGetProgress方法");
                }

                // 应用RelationDataPatch
                Log.LogInfo("正在应用RelationData补丁...");
                var relationDataType = typeof(RelationData);
                var refreshSocialCapacityMethod = relationDataType.GetMethod("RefreshSocialCapacity");
                if (refreshSocialCapacityMethod != null)
                {
                    try
                    {
                        Harmony.Patch(refreshSocialCapacityMethod,
                            prefix: new HarmonyMethod(typeof(Patches.RelationDataPatch), nameof(Patches.RelationDataPatch.RefreshSocialCapacity_Prefix)));
                        Log.LogInfo("成功应用RelationData.RefreshSocialCapacity补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用RelationData.RefreshSocialCapacity补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到RelationData.RefreshSocialCapacity方法");
                }

                var getSocialCapacityMethod = relationDataType.GetMethod("GetSocialCapacity");
                if (getSocialCapacityMethod != null)
                {
                    try
                    {
                        Harmony.Patch(getSocialCapacityMethod,
                            postfix: new HarmonyMethod(typeof(Patches.RelationDataPatch), nameof(Patches.RelationDataPatch.GetSocialCapacity_Postfix)));
                        Log.LogInfo("成功应用RelationData.GetSocialCapacity补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用RelationData.GetSocialCapacity补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到RelationData.GetSocialCapacity方法");
                }

                var getRelationshipMethod = relationDataType.GetMethod("GetRelationship");
                if (getRelationshipMethod != null)
                {
                    try
                    {
                        Harmony.Patch(getRelationshipMethod,
                            postfix: new HarmonyMethod(typeof(Patches.RelationDataPatch), nameof(Patches.RelationDataPatch.GetRelationship_Postfix)));
                        Log.LogInfo("成功应用RelationData.GetRelationship补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用RelationData.GetRelationship补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到RelationData.GetRelationship方法");
                }

                var isMatchRelationTypeMethod = relationDataType.GetMethod("IsMatchRelationType",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { typeof(TheEntity.Role), typeof(int) },
                    null);
                if (isMatchRelationTypeMethod != null)
                {
                    try
                    {
                        Harmony.Patch(isMatchRelationTypeMethod,
                            prefix: new HarmonyMethod(typeof(Patches.RelationDataPatch), nameof(Patches.RelationDataPatch.IsMatchRelationType_Prefix)));
                        Log.LogInfo("成功应用RelationData.IsMatchRelationType补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用RelationData.IsMatchRelationType补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到RelationData.IsMatchRelationType(Role, int)方法");
                }

                // 应用QuickSocialViewPatch
                Log.LogInfo("正在应用QuickSocialView补丁...");
                var quickSocialViewType = typeof(View.TheAction.QuickSocialView);
                var onRenderSocialMethod = quickSocialViewType.GetMethod("OnRenderSocial", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (onRenderSocialMethod != null)
                {
                    try
                    {
                        Harmony.Patch(onRenderSocialMethod,
                            prefix: new HarmonyMethod(typeof(Patches.QuickSocialViewPatch), nameof(Patches.QuickSocialViewPatch.OnRenderSocial_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.QuickSocialViewPatch), nameof(Patches.QuickSocialViewPatch.OnRenderSocial_Postfix)));
                        Log.LogInfo("成功应用QuickSocialView.OnRenderSocial补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用QuickSocialView.OnRenderSocial补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到QuickSocialView.OnRenderSocial方法");
                }

                // 应用ShareViewPatch
                Log.LogInfo("正在应用ShareView补丁...");
                var shareViewType = typeof(View.Main.ShareView);
                var refreshFriendMethod = shareViewType.GetMethod("RefreshFriend", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (refreshFriendMethod != null)
                {
                    try
                    {
                        Harmony.Patch(refreshFriendMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ShareViewPatch), nameof(Patches.ShareViewPatch.RefreshFriend_Prefix)));
                        Log.LogInfo("成功应用ShareView.RefreshFriend补丁");
                    }
                    catch (Exception ex)
                    {
                        Log.LogError($"应用ShareView.RefreshFriend补丁失败: {ex}");
                    }
                }
                else
                {
                    Log.LogError("找不到ShareView.RefreshFriend方法");
                }

                var shareCloseViewMethod = shareViewType.GetMethod("CloseView", BindingFlags.Public | BindingFlags.Instance);
                if (shareCloseViewMethod != null)
                {
                    Harmony.Patch(shareCloseViewMethod,
                        postfix: new HarmonyMethod(typeof(Patches.ShareViewPatch), nameof(Patches.ShareViewPatch.OnClose_Postfix)));
                    Log.LogInfo("成功应用ShareView.CloseView补丁");
                }

                // 应用ActionUnlockPatch - 使用Harmony自动补丁
                Log.LogInfo("正在应用ActionUnlock补丁...");
                try
                {
                    // 使用PatchAll自动应用带有HarmonyPatch特性的补丁类
                    Harmony.CreateClassProcessor(typeof(Patches.CommonEvtMgrIsMatchConditionPatch)).Patch();
                    Log.LogInfo("成功应用CommonEvtMgrIsMatchConditionPatch补丁");
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用ActionUnlockPatch补丁失败: {ex}");
                }

                // 应用ConsoleCommandPatch - 拦截控制台输入，支持LINCE前缀命令
                Log.LogInfo("正在应用ConsoleCommand补丁...");
                try
                {
                    var debugMgrType = typeof(DebugMgr);
                    var inputConsoleMethod = debugMgrType.GetMethod("InputConsole");
                    if (inputConsoleMethod != null)
                    {
                        Harmony.Patch(inputConsoleMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ConsoleCommandPatch), nameof(Patches.ConsoleCommandPatch.Prefix)));
                        Log.LogInfo($"成功应用ConsoleCommandPatch补丁 (目标: {inputConsoleMethod.DeclaringType.Name}.{inputConsoleMethod.Name})");
                    }
                    else
                    {
                        Log.LogError("找不到DebugMgr.InputConsole方法");
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用ConsoleCommandPatch补丁失败: {ex}");
                }

                // 应用ConsoleHistoryPatch - 控制台命令历史浏览（上/下方向键）
                Log.LogInfo("正在应用ConsoleHistory补丁...");
                try
                {
                    var debugViewType = typeof(DebugView);
                    var updateMethod = debugViewType.GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (updateMethod != null)
                    {
                        Harmony.Patch(updateMethod,
                            postfix: new HarmonyMethod(typeof(Patches.ConsoleHistoryPatch), nameof(Patches.ConsoleHistoryPatch.Update_Postfix)));
                        Log.LogInfo("成功应用ConsoleHistoryPatch.Update补丁");
                    }
                    else
                    {
                        Log.LogError("找不到DebugView.Update方法");
                    }

                    var acceptInputMethod = debugViewType.GetMethod("AcceptInput");
                    if (acceptInputMethod != null)
                    {
                        Harmony.Patch(acceptInputMethod,
                            prefix: new HarmonyMethod(typeof(Patches.ConsoleHistoryPatch), nameof(Patches.ConsoleHistoryPatch.AcceptInput_Prefix)));
                        Log.LogInfo("成功应用ConsoleHistoryPatch.AcceptInput补丁");
                    }
                    else
                    {
                        Log.LogError("找不到DebugView.AcceptInput方法");
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用ConsoleHistoryPatch补丁失败: {ex}");
                }

                // 应用IncreaserOtherPatch - 多恋人适配：恋人特性效果遍历所有恋人
                Log.LogInfo("正在应用IncreaserOther补丁...");
                try
                {
                    var increaserOtherType = typeof(Increase.IncreaserOther);
                    
                    // OnGetSelfValue是protected方法，需要通过反射获取
                    var onGetSelfValueMethod = increaserOtherType.GetMethod("OnGetSelfValue", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (onGetSelfValueMethod != null)
                    {
                        Harmony.Patch(onGetSelfValueMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IncreaserOtherPatch), nameof(Patches.IncreaserOtherPatch.OnGetSelfValue_Prefix)));
                        Log.LogInfo("成功应用IncreaserOther.OnGetSelfValue补丁");
                    }
                    else
                    {
                        Log.LogError("找不到IncreaserOther.OnGetSelfValue方法");
                    }

                    // OnRun也是protected方法
                    var onRunMethod = increaserOtherType.GetMethod("OnRun", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (onRunMethod != null)
                    {
                        Harmony.Patch(onRunMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IncreaserOtherPatch), nameof(Patches.IncreaserOtherPatch.OnRun_Prefix)));
                        Log.LogInfo("成功应用IncreaserOther.OnRun补丁");
                    }
                    else
                    {
                        Log.LogError("找不到IncreaserOther.OnRun方法");
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用IncreaserOtherPatch补丁失败: {ex}");
                }

                // 应用RoleMgrPatch - 多恋人适配：好友特性倍率(10001)的亲密度加成对所有恋人生效
                Log.LogInfo("正在应用RoleMgr.GetRateType补丁...");
                try
                {
                    var roleMgrType = typeof(RoleMgr);
                    var getRateTypeMethod = roleMgrType.GetMethod("GetRateType", BindingFlags.Public | BindingFlags.Instance);
                    if (getRateTypeMethod != null)
                    {
                        Harmony.Patch(getRateTypeMethod,
                            prefix: new HarmonyMethod(typeof(Patches.RoleMgrPatch), nameof(Patches.RoleMgrPatch.GetRateType_Prefix)));
                        Log.LogInfo("成功应用RoleMgr.GetRateType补丁");
                    }
                    else
                    {
                        Log.LogError("找不到RoleMgr.GetRateType方法");
                    }

                    var getRoleNameMethod = roleMgrType.GetMethod("GetRoleName", BindingFlags.Public | BindingFlags.Static);
                    if (getRoleNameMethod != null)
                    {
                        Harmony.Patch(getRoleNameMethod,
                            postfix: new HarmonyMethod(typeof(Patches.RoleMgrPatch), nameof(Patches.RoleMgrPatch.GetRoleName_Postfix)));
                        Log.LogInfo("成功应用RoleMgr.GetRoleName补丁(恋人专属昵称)");
                    }
                    else
                    {
                        Log.LogError("找不到RoleMgr.GetRoleName方法");
                    }

                    // 新开局/读档的话题与亲密度状态重置及恢复由 IntimacyContributionPatch 统一按顺序执行，
                    // 避免 LoadEnd 多处 Postfix 顺序不确定导致刚恢复的话题状态被二次清空。
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用RoleMgrPatch补丁失败: {ex}");
                }

                // 应用CustomConditionPatch - 自定义条件5207(恋人数量检查)
                Log.LogInfo("正在应用CustomCondition补丁...");
                try
                {
                    var commonEvtMgrType = typeof(CommonEvtMgr);
                    var genConditionerMethod = commonEvtMgrType.GetMethod("GenConditioner",
                        BindingFlags.Public | BindingFlags.Static,
                        null,
                        new[] { typeof(List<double>), typeof(Condition.Conditioner) },
                        null);
                    if (genConditionerMethod != null)
                    {
                        Harmony.Patch(genConditionerMethod,
                            prefix: new HarmonyMethod(typeof(Patches.CustomConditionPatch),
                                nameof(Patches.CustomConditionPatch.GenConditioner_Prefix)));
                        Log.LogInfo("成功应用GenConditioner补丁 (自定义条件5207)");
                    }
                    else
                    {
                        Log.LogError("找不到CommonEvtMgr.GenConditioner(List<double>, Conditioner)方法");
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用CustomConditionPatch补丁失败: {ex}");
                }

                // 应用CustomEffectPatch - 自定义效果5217/5001
                Log.LogInfo("正在应用CustomEffect补丁...");
                try
                {
                    var commonEvtMgrType2 = typeof(CommonEvtMgr);
                    var genEffectorMethod = commonEvtMgrType2.GetMethod("GenEffector",
                        BindingFlags.Public | BindingFlags.Static,
                        null,
                        new[] { typeof(List<float>), typeof(Effect.Effector), typeof(int), typeof(int) },
                        null);
                    if (genEffectorMethod != null)
                    {
                        Harmony.Patch(genEffectorMethod,
                            prefix: new HarmonyMethod(typeof(Patches.CustomEffectPatch),
                                nameof(Patches.CustomEffectPatch.GenEffector_Prefix)));
                        Log.LogInfo("成功应用GenEffector补丁 (自定义效果5217/5001)");
                    }
                    else
                    {
                        Log.LogError("找不到CommonEvtMgr.GenEffector方法");
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用CustomEffectPatch补丁失败: {ex}");
                }

                // 应用MultiLoverInteractionPatch - 地图问候/详情取关/空间资料/离场约会/结局融洽度
                Log.LogInfo("正在应用MultiLoverInteraction补丁...");
                try
                {
                    var mapSceneViewType = typeof(View.Main.MapSceneView);
                    var onNoEvtMethod = mapSceneViewType.GetMethod("OnNoEvtHappened", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (onNoEvtMethod != null)
                    {
                        Harmony.Patch(onNoEvtMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_OnNoEvtHappened_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_OnNoEvtHappened_Postfix)));
                    }
                    var onRenderRoleMethod = mapSceneViewType.GetMethod("OnRenderRole", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (onRenderRoleMethod != null)
                    {
                        Harmony.Patch(onRenderRoleMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_OnRenderRole_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_OnRenderRole_Postfix)));
                    }
                    var showGreetingMethod = mapSceneViewType.GetMethod("ShowGreetingEvt", BindingFlags.Public | BindingFlags.Instance);
                    if (showGreetingMethod != null)
                    {
                        Harmony.Patch(showGreetingMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_ShowGreetingEvt_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.MapScene_ShowGreetingEvt_Postfix)));
                    }

                    var detailSocialViewType = typeof(View.Main.DetailSocialView);
                    var refreshFocusMethod = detailSocialViewType.GetMethod("RefreshFocus", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (refreshFocusMethod != null)
                    {
                        Harmony.Patch(refreshFocusMethod,
                            postfix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.DetailSocial_RefreshFocus_Postfix)));
                    }

                    var kzoneProfileType = typeof(View.TheAction.KZonePageProfileView);
                    var kzoneSetDataMethod = kzoneProfileType.GetMethod("SetData", BindingFlags.Public | BindingFlags.Instance);
                    if (kzoneSetDataMethod != null)
                    {
                        Harmony.Patch(kzoneSetDataMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.KZoneProfile_SetData_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.KZoneProfile_SetData_Postfix)));
                    }

                    var canActionMethod = typeof(ActionData).GetMethod("CanAction", BindingFlags.Public | BindingFlags.Instance);
                    if (canActionMethod != null)
                    {
                        Harmony.Patch(canActionMethod,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.ActionData_CanAction_Prefix)));
                    }

                    var condEndingOnIsMatch = typeof(Condition.ConditionerEnding).GetMethod("OnIsMatch", BindingFlags.Public | BindingFlags.Instance);
                    if (condEndingOnIsMatch != null)
                    {
                        Harmony.Patch(condEndingOnIsMatch,
                            prefix: new HarmonyMethod(typeof(Patches.MultiLoverInteractionPatch), nameof(Patches.MultiLoverInteractionPatch.ConditionerEnding_OnIsMatch_Prefix)));
                    }

                    Log.LogInfo("成功应用MultiLoverInteraction补丁");
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用MultiLoverInteraction补丁失败: {ex}");
                }

                // 应用IntimacyContributionPatch - 各恋人亲密度贡献追踪、旁挂存档与悬浮框展示
                Log.LogInfo("正在应用IntimacyContribution补丁...");
                try
                {
                    var roleSetAttrMethod = typeof(TheEntity.Role).GetMethod("SetAttr",
                        BindingFlags.Public | BindingFlags.Instance,
                        null,
                        new[] { typeof(int), typeof(float), typeof(float) },
                        null);
                    if (roleSetAttrMethod != null)
                    {
                        Harmony.Patch(roleSetAttrMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.Role_SetAttr_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.Role_SetAttr_Postfix)));
                    }

                    var bagGiveItemMethod = typeof(BagMgr).GetMethod("GiveItem", BindingFlags.Public | BindingFlags.Instance);
                    if (bagGiveItemMethod != null)
                    {
                        Harmony.Patch(bagGiveItemMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.BagMgr_GiveItem_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.BagMgr_GiveItem_Postfix)));
                    }

                    if (helpLoveActionMethod != null)
                    {
                        Harmony.Patch(helpLoveActionMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.HelpLoveAction_Prefix)));
                    }

                    var showEventMethod = typeof(CommonEvtMgr).GetMethod("ShowEvent", BindingFlags.Public | BindingFlags.Instance);
                    if (showEventMethod != null)
                    {
                        Harmony.Patch(showEventMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.CommonEvtMgr_ShowEvent_Prefix)));
                    }

                    var saveMgrType = typeof(Sdk.SaveMgr);
                    var saveMethod = saveMgrType.GetMethod("Save", BindingFlags.Public | BindingFlags.Instance);
                    if (saveMethod != null)
                    {
                        Harmony.Patch(saveMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.SaveMgr_Save_Prefix)));
                    }
                    var saveAsyncMethod = saveMgrType.GetMethod("SaveAsync", BindingFlags.Public | BindingFlags.Instance);
                    if (saveAsyncMethod != null)
                    {
                        Harmony.Patch(saveAsyncMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.SaveMgr_Save_Prefix)));
                    }
                    var loadMethod = saveMgrType.GetMethod("Load", BindingFlags.Public | BindingFlags.Instance);
                    if (loadMethod != null)
                    {
                        Harmony.Patch(loadMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.SaveMgr_Load_Prefix)));
                    }
                    var loadAsyncMethod = saveMgrType.GetMethod("LoadAsync", BindingFlags.Public | BindingFlags.Instance);
                    if (loadAsyncMethod != null)
                    {
                        Harmony.Patch(loadAsyncMethod,
                            prefix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.SaveMgr_Load_Prefix)));
                    }

                    var rmInit = typeof(RoleMgr).GetMethod("Init", BindingFlags.Public | BindingFlags.Instance);
                    if (rmInit != null)
                    {
                        Harmony.Patch(rmInit,
                            postfix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.RoleMgr_Init_Postfix)));
                    }
                    var rmLoadEnd = typeof(RoleMgr).GetMethod("LoadEnd", BindingFlags.Public | BindingFlags.Instance);
                    if (rmLoadEnd != null)
                    {
                        Harmony.Patch(rmLoadEnd,
                            postfix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.RoleMgr_LoadEnd_Postfix)));
                    }

                    var currencyDescMethod = typeof(CurrencyDescHelper).GetMethod("Currency", BindingFlags.Public | BindingFlags.Static);
                    if (currencyDescMethod != null)
                    {
                        Harmony.Patch(currencyDescMethod,
                            postfix: new HarmonyMethod(typeof(Patches.IntimacyContributionPatch), nameof(Patches.IntimacyContributionPatch.CurrencyDesc_Postfix)));
                    }

                    Log.LogInfo("成功应用IntimacyContribution补丁");
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用IntimacyContribution补丁失败: {ex}");
                }

                // 应用ModalInputBlockerPatch - 配置/关于面板打开时屏蔽游戏本体快捷键穿透
                Log.LogInfo("正在应用ModalInputBlocker补丁...");
                try
                {
                    var controlType = typeof(Control);
                    var isPhasePrefix = new HarmonyMethod(typeof(Patches.ModalInputBlockerPatch), nameof(Patches.ModalInputBlockerPatch.Control_IsPhase_Prefix));
                    var getKeyPrefix = new HarmonyMethod(typeof(Patches.ModalInputBlockerPatch), nameof(Patches.ModalInputBlockerPatch.Control_GetKey_Prefix));
                    var updatePrefix = new HarmonyMethod(typeof(Patches.ModalInputBlockerPatch), nameof(Patches.ModalInputBlockerPatch.Control_Update_Prefix));

                    foreach (string name in new[] { "IsClick", "IsPressing", "IsStartPress" })
                    {
                        var method = controlType.GetMethod(name, BindingFlags.Public | BindingFlags.Instance);
                        if (method != null)
                            Harmony.Patch(method, prefix: isPhasePrefix);
                    }

                    foreach (string name in new[] { "GetKeyDown", "GetKey", "GetKeyUp" })
                    {
                        var method = controlType.GetMethod(name, BindingFlags.Public | BindingFlags.Static);
                        if (method != null)
                            Harmony.Patch(method, prefix: getKeyPrefix);
                    }

                    var anyKeyGetter = controlType.GetProperty("anyKeyDown", BindingFlags.Public | BindingFlags.Static)?.GetGetMethod();
                    if (anyKeyGetter != null)
                        Harmony.Patch(anyKeyGetter, prefix: getKeyPrefix);

                    var controlUpdate = controlType.GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (controlUpdate != null)
                        Harmony.Patch(controlUpdate, prefix: updatePrefix);

                    Log.LogInfo("成功应用ModalInputBlocker补丁");
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用ModalInputBlocker补丁失败: {ex}");
                }

                // 应用StorySingleCheckPatch - 按当前剧情角色自动隔离单身判定
                Log.LogInfo("正在应用StorySingleCheck补丁...");
                try
                {
                    var evtMgrType = typeof(CommonEvtMgr);
                    var getEnableEvtIdMethod = evtMgrType.GetMethod("GetEnableEvtId", BindingFlags.Public | BindingFlags.Instance);
                    if (getEnableEvtIdMethod != null)
                    {
                        Harmony.Patch(getEnableEvtIdMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.GetEnableEvtId_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.GetEnableEvtId_Postfix)));
                    }

                    var getEnableEvtIdsMethod = evtMgrType.GetMethod("GetEnableEvtIds", BindingFlags.Public | BindingFlags.Instance);
                    if (getEnableEvtIdsMethod != null)
                    {
                        Harmony.Patch(getEnableEvtIdsMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.GetEnableEvtId_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.GetEnableEvtId_Postfix)));
                    }

                    var isMatchCondMethod = evtMgrType.GetMethod("IsMatchCondition",
                        BindingFlags.Public | BindingFlags.Static,
                        null,
                        new[] { typeof(List<List<double>>), typeof(bool) },
                        null);
                    if (isMatchCondMethod != null)
                    {
                        Harmony.Patch(isMatchCondMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.IsMatchCondition_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.IsMatchCondition_Postfix)));
                    }

                    var showEvtMethod = evtMgrType.GetMethod("ShowEvent", BindingFlags.Public | BindingFlags.Instance);
                    if (showEvtMethod != null)
                    {
                        Harmony.Patch(showEvtMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.ShowEvent_Prefix)));
                    }

                    var talkOnCloseMethod = typeof(View.Evt.NewTalkView).GetMethod("OnClose", BindingFlags.Public | BindingFlags.Instance);
                    if (talkOnCloseMethod != null)
                    {
                        Harmony.Patch(talkOnCloseMethod,
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.NewTalkView_OnClose_Postfix)));
                    }

                    var getOptionsMethod = evtMgrType.GetMethod("GetOptions", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (getOptionsMethod != null)
                    {
                        Harmony.Patch(getOptionsMethod,
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.GetOptions_Postfix)));
                    }

                    var selectOptionMethod = evtMgrType.GetMethod("SelectOption", BindingFlags.Public | BindingFlags.Instance);
                    if (selectOptionMethod != null)
                    {
                        Harmony.Patch(selectOptionMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.SelectOption_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.SelectOption_Postfix)));
                    }

                    var isMatchToastMethod = evtMgrType.GetMethod("IsMatchConditionThenToast", BindingFlags.Public | BindingFlags.Static);
                    if (isMatchToastMethod != null)
                    {
                        Harmony.Patch(isMatchToastMethod,
                            prefix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.IsMatchConditionThenToast_Prefix)),
                            postfix: new HarmonyMethod(typeof(Patches.StorySingleCheckPatch), nameof(Patches.StorySingleCheckPatch.IsMatchConditionThenToast_Postfix)));
                    }

                    Log.LogInfo("成功应用StorySingleCheck补丁");
                }
                catch (Exception ex)
                {
                    Log.LogError($"应用StorySingleCheck补丁失败: {ex}");
                }

                Log.LogInfo("所有补丁应用完成!");
            }
            catch (Exception ex)
            {
                Log.LogError($"应用补丁时出错: {ex}");
            }
        }

        internal static void Shutdown()
        {
            if (_isShutdown)
                return;

            _isShutdown = true;
            Cleanup("Harmony补丁", () => Harmony?.UnpatchSelf());
            Cleanup("调试命令", DebugCommands.Shutdown);
            Cleanup("配置事件", ModConfig.Shutdown);
            RuntimeHost = null!;
            Log?.LogInfo("多恋人Mod已卸载");
        }

        private static void Cleanup(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Log?.LogError($"清理{name}时出错: {ex}");
            }
        }

        private void OnDestroy()
        {
            // BepInEx入口对象不是运行时宿主，不能在这里撤销仍在使用的补丁。
            Log?.LogInfo("BepInEx入口对象已销毁，运行时宿主继续工作");
        }
    }

    public sealed class LinceMultipleLoversRuntimeHost : UnityEngine.MonoBehaviour
    {
        private bool _shutdown;

        private void Awake()
        {
            DebugCommands.Init();
        }

        private void OnApplicationQuit()
        {
            Shutdown();
        }

        private void Update()
        {
            if (!_shutdown)
                DebugCommands.EnsureHost();
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        private void Shutdown()
        {
            if (_shutdown)
                return;

            _shutdown = true;
            LinceMultipleLoversPlugin.Shutdown();
        }
    }

    public static class PluginInfo
    {
        public const string PLUGIN_GUID = "lince.multiplelovers";
        public const string PLUGIN_NAME = "LinceMultipleLovers";
        public const string PLUGIN_VERSION = "1.1.1";
    }
}
