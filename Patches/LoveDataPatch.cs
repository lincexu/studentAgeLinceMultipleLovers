using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using Sdk;
using TheEntity;
using Config;
using UnityEngine;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// LoveData类补丁 - 修改恋人相关的核心逻辑
    /// 所有涉及loverId的验证都被拦截并替换为LoverIdInterceptor的调用
    /// </summary>
    public static class LoveDataPatch
    {
        // 用于在Prefix和Postfix之间传递亲密值
        private static float _intimacyBeforeSetLover = 0f;
        /// <summary>
        /// 修改CanShowVindicateBtn方法 - 允许在已有恋人的情况下显示表白按钮
        /// 原逻辑: if (this.loverId > 0) return false;
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.CanShowVindicateBtn))]
        [HarmonyPrefix]
        public static bool CanShowVindicateBtn_Prefix(ref bool __result, LoveData __instance, Role _npc)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            // 使用拦截器的单身检查
            if (!LoverIdInterceptor.CanVindicateCheck())
            {
                __result = false;
                return false;
            }

            // 跳过原版对loverId的检查，其他检查保留
            
            // 关键修改：如果该NPC已经是恋人，不显示告白按钮
            if (LoverIdInterceptor.IsLover(_npc.id))
            {
                __result = false;
                
                if (ModConfig.DebugMode.Value)
                {
                    LinceMultipleLoversPlugin.Log.LogInfo($"[CanShowVindicateBtn] NPC {_npc.Name}({_npc.id}) 已经是恋人，隐藏告白按钮");
                }
                
                return false;
            }
            
            if (_npc.id == 3) // 排除特定NPC
            {
                __result = false;
                return false;
            }
            if (_npc.Relation < 2)
            {
                __result = false;
                return false;
            }

            Role role = Singleton<RoleMgr>.Ins.GetRole();
            if (_npc.Sex == role.Sex)
            {
                if (_npc.id == 104)
                {
                    if (!Singleton<RoleMgr>.Ins.GetRole().IsUnlock(9033))
                    {
                        __result = false;
                        return false;
                    }
                }
                else if (_npc.id == 101)
                {
                    if (!Singleton<RoleMgr>.Ins.GetRole().IsUnlock(9036))
                    {
                        __result = false;
                        return false;
                    }
                }
                else
                {
                    if (_npc.id != 102)
                    {
                        __result = false;
                        return false;
                    }
                    if (!Singleton<RoleMgr>.Ins.GetRole().IsUnlock(9035))
                    {
                        __result = false;
                        return false;
                    }
                }
            }

            __result = _npc.GetUnlockValue(9030, false) != -1f;
            
            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo($"[CanShowVindicateBtn] NPC {_npc.Name}({_npc.id}): {__result}");
            }
            
            return false; // 跳过原方法
        }

        /// <summary>
        /// 修改CanVinidcate方法 - 允许在已有恋人的情况下表白
        /// 原逻辑: if (this.loverId > 0) return NeedSingle;
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.CanVinidcate))]
        [HarmonyPrefix]
        public static bool CanVinidcate_Prefix(ref ValueTuple<VindicateResult, int> __result, LoveData __instance, Role _npc)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            // 使用拦截器的单身检查
            if (!LoverIdInterceptor.CanVindicateCheck())
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.NeedSingle, 0);
                return false;
            }

            // 跳过原版对loverId>0的检查，其他检查保留
            if (Singleton<RoleMgr>.Ins.GetRole().Grade <= 6)
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.NeedOlder, 0);
                return false;
            }
            if (_npc.Relation < 4)
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.NeedCloseFriend, 0);
                return false;
            }
            if (__instance.GetVindicateSuccessRate(_npc).Item1 < RoleMgr.GetConstValue(3405))
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.LowSuccessRate, 0);
                return false;
            }
            ValueTuple<float, float> vindicateCost = __instance.GetVindicateCost(_npc);
            if (!Singleton<RoleMgr>.Ins.HasEnoughMood(vindicateCost.Item1) || !Singleton<RoleMgr>.Ins.HasEnoughTrust(vindicateCost.Item2))
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.NeedMoodOrTrust, 0);
                return false;
            }
            int enableEvtId = Singleton<CommonEvtMgr>.Ins.GetEnableEvtId(520, _npc.id, -1, false);
            if (enableEvtId <= 0)
            {
                __result = new ValueTuple<VindicateResult, int>(VindicateResult.NoEvt, 0);
                return false;
            }

            __result = new ValueTuple<VindicateResult, int>(VindicateResult.Success, enableEvtId);
            
            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo($"[CanVinidcate] NPC {_npc.Name}({_npc.id}): Success");
            }
            
            return false; // 跳过原方法
        }

        /// <summary>
        /// 修改SetLover方法 - 添加新恋人时保留现有恋人
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.SetLover))]
        [HarmonyPrefix]
        public static void SetLover_Prefix(LoveData __instance, int _roleId, out int __state)
        {
            __state = __instance.loverId; // 保存原恋人ID
            _intimacyBeforeSetLover = Singleton<RoleMgr>.Ins.GetRole().GetAttr(520); // 保存当前亲密值到静态字段

            if (ModConfig.EnableMultipleLovers.Value)
            {
                if (_roleId > 0 && __state == 0 && !LoverIdInterceptor.HasLover())
                {
                    // 首位恋人：将原版初始化的 +5 亲密度直接计入该恋人
                    IntimacyContributionTracker.FirstLoverBeingSet = _roleId;
                    IntimacyContributionTracker.SuppressTracking = false;
                }
                else if (_roleId > 0)
                {
                    // 新增第 2+ 位恋人：屏蔽原版临时重置为 5 再恢复原值的过渡波动
                    IntimacyContributionTracker.FirstLoverBeingSet = 0;
                    IntimacyContributionTracker.SuppressTracking = true;
                }
            }
            
            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo($"[SetLover] 准备设置恋人: {_roleId}, 原恋人: {__state}, 当前亲密值: {_intimacyBeforeSetLover}");
            }
        }

        [HarmonyPatch(typeof(LoveData), nameof(LoveData.SetLover))]
        [HarmonyPostfix]
        public static void SetLover_Postfix(LoveData __instance, int _roleId, int __state)
        {
            try
            {
                if (!ModConfig.EnableMultipleLovers.Value)
                    return;

                if (_roleId > 0)
                {
                    // 添加到Mod的多恋人列表
                    LinceMultipleLoversPlugin.LoversManager.AddLover(_roleId);
                    IntimacyContributionTracker.EnsureLoverEntry(_roleId);

                    // 如果之前有恋人，保留原恋人
                    if (__state > 0 && __state != _roleId)
                    {
                        LinceMultipleLoversPlugin.LoversManager.AddLover(__state);
                        
                        // 重要：不恢复loverId，保持为新恋人
                        // 这样珍贵回忆等系统能正确响应
                        // loverId会在下次交互时通过MapRoleView.RefreshData自动调整
                        
                        if (ModConfig.DebugMode.Value)
                        {
                            LinceMultipleLoversPlugin.Log.LogInfo($"[SetLover] 添加新恋人 {_roleId}，保留原恋人 {__state}，loverId保持为{_roleId}");
                        }
                    }
                    else
                    {
                        if (ModConfig.DebugMode.Value)
                        {
                            LinceMultipleLoversPlugin.Log.LogInfo($"[SetLover] 设置第一个恋人 {_roleId}");
                        }
                    }
                    
                    // 恢复亲密值（阻止重置为5）
                    if (_intimacyBeforeSetLover > 5f)
                    {
                        Singleton<RoleMgr>.Ins.GetRole().SetAttr(520, _intimacyBeforeSetLover, 0f);
                        
                        if (ModConfig.DebugMode.Value)
                        {
                            LinceMultipleLoversPlugin.Log.LogInfo($"[SetLover] 恢复亲密值: {_intimacyBeforeSetLover} (阻止重置为5)");
                        }
                    }
                }
                else if (__state > 0)
                {
                    // 分手/清除恋人
                    LinceMultipleLoversPlugin.LoversManager.RemoveLover(__state);
                    IntimacyContributionTracker.RemoveLover(__state);
                    
                    if (ModConfig.DebugMode.Value)
                    {
                        LinceMultipleLoversPlugin.Log.LogInfo($"[SetLover] 分手，移除恋人 {__state}");
                    }
                }
            }
            finally
            {
                IntimacyContributionTracker.SuppressTracking = false;
                IntimacyContributionTracker.FirstLoverBeingSet = 0;
            }
        }

        /// <summary>
        /// 修改CheckGreeting方法 - 检查多个恋人的问候事件
        /// 原逻辑: if (this.loverId == 0) return -1;
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.CheckGreeting))]
        [HarmonyPrefix]
        public static bool CheckGreeting_Prefix(ref int __result, LoveData __instance, int _mapId)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            // 使用拦截器检查是否有恋人
            if (!LoverIdInterceptor.HasLover())
            {
                __result = -1;
                return false;
            }

            if (__instance.hasGreeting)
            {
                __result = -1;
                return false;
            }

            // 检查是否有任何恋人在当前地图（优先检查当前 loverId）
            LoverInteractionContext.GreetingLoverId = 0;
            var lovers = LoverIdInterceptor.GetAllLoverIds();
            if (__instance.loverId > 0 && lovers.Contains(__instance.loverId))
            {
                lovers.Remove(__instance.loverId);
                lovers.Insert(0, __instance.loverId);
            }

            foreach (var loverId in lovers)
            {
                if (Singleton<FuncMgr>.Ins.GetMapData().GetMapByNpc(loverId) == _mapId)
                {
                    int evtId = Singleton<CommonEvtMgr>.Ins.GetEnableEvtId(21, loverId, _mapId, false);
                    if (evtId > 0)
                    {
                        LoverInteractionContext.GreetingLoverId = loverId;
                        if (__instance.loverId != loverId)
                        {
                            __instance.loverId = loverId;
                            if (!LoverIdInterceptor.LoverIdLocked)
                                LastInteractedLover.SetLastLover(loverId);
                        }
                        __result = evtId;
                        if (ModConfig.DebugMode.Value)
                        {
                            LinceMultipleLoversPlugin.Log.LogInfo($"[CheckGreeting] 找到恋人 {loverId} 的问候事件 {evtId}");
                        }
                        return false;
                    }
                }
            }

            __result = -1;
            return false;
        }

        /// <summary>
        /// 修改CanGiveBirthdayGift方法 - 只检查当前交互的目标恋人是否过生日，
        /// 避免A恋人生日时把B恋人也误判为生日状态。
        /// 原逻辑: return this.loverId != 0 && Singleton<RoleMgr>.Ins.GetRole(this.loverId).IsBirthday();
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.CanGiveBirthdayGift))]
        [HarmonyPrefix]
        public static bool CanGiveBirthdayGift_Prefix(ref bool __result, LoveData __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            int targetNpcId = LoverInteractionContext.CurrentNpcId;
            if (targetNpcId <= 0)
                targetNpcId = MapRoleViewTopicPatch.CurrentNpcId;
            if (targetNpcId <= 0)
                targetNpcId = __instance.loverId;

            if (targetNpcId <= 0 || !LoverIdInterceptor.IsLover(targetNpcId))
            {
                __result = false;
                return false;
            }

            Role role = Singleton<RoleMgr>.Ins.GetRole(targetNpcId);
            __result = role != null && role.IsBirthday();

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[CanGiveBirthdayGift] 目标恋人 {targetNpcId}({role?.Name ?? "null"}) 是否生日: {__result}");
            }

            return false;
        }

        /// <summary>
        /// 新回合前缀 - 标记回合亲密度自然衰减阶段，并记录原版已处理的 loverId。
        /// </summary>
        public static void NewRound_Prefix(LoveData __instance, out int __state)
        {
            __state = __instance.loverId;
            LoverInteractionContext.IsNewRoundDecay = true;
        }

        /// <summary>
        /// 新回合后缀 - 清除衰减标记，并为除原版已提醒的 loverId 之外所有当月过生日的恋人弹出提醒。
        /// </summary>
        public static void NewRound_Postfix(LoveData __instance, int __state)
        {
            LoverInteractionContext.IsNewRoundDecay = false;

            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            var lovers = LoverIdInterceptor.GetAllLoverIds();
            foreach (int loverId in lovers)
            {
                if (loverId <= 0 || loverId == __state)
                    continue;

                Role? role = Singleton<RoleMgr>.Ins?.GetRole(loverId);
                if (role != null && role.IsBirthday())
                {
                    Singleton<TipsMgr>.Ins?.AddNotifyTxt(DescCtrl.GetTxt<string>(1098, role.Name));
                    if (ModConfig.DebugMode.Value)
                    {
                        LinceMultipleLoversPlugin.Log.LogInfo($"[NewRound] 补充恋人生日提醒: {role.Name}({loverId})");
                    }
                }
            }
        }

        /// <summary>
        /// 修改OnAttrLoveChange方法 - 处理多个恋人的功能开启
        /// 原逻辑: if (this.loverId > 0 && ...) Singleton<FuncMgr>.Ins.OpenFunc(...)
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.OnAttrLoveChange))]
        [HarmonyPrefix]
        public static bool OnAttrLoveChange_Prefix(LoveData __instance, float _v)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            // 只要有任何恋人就开启功能
            bool hasLover = LoverIdInterceptor.HasLover();
            
            foreach (var keyValuePair in Cfg.LoveActionCfgMap)
            {
                if (hasLover && (float)keyValuePair.Key <= _v)
                {
                    Singleton<FuncMgr>.Ins.OpenFunc(keyValuePair.Value.funcId, true);
                }
                else
                {
                    Singleton<FuncMgr>.Ins.CloseFunc(keyValuePair.Value.funcId);
                }
            }

            return false; // 跳过原方法
        }

        /// <summary>
        /// 修改GetLoveYear方法 - 获取与主恋人的恋爱年数
        /// 原逻辑: if (this.loverId <= 0) return 0;
        /// </summary>
        [HarmonyPatch(typeof(LoveData), nameof(LoveData.GetLoveYear))]
        [HarmonyPrefix]
        public static bool GetLoveYear_Prefix(ref int __result, LoveData __instance)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return true; // 执行原方法

            int primaryLover = LoverIdInterceptor.GetPrimaryLoverId();
            if (primaryLover <= 0)
            {
                __result = 0;
                return false;
            }

            // 使用主恋人计算
            int year = Singleton<RoundMgr>.Ins.GetYear();
            var loveDate = __instance.loveDate;
            if (Singleton<RoundMgr>.Ins.GetMonth()[0] >= loveDate.Item2)
            {
                __result = year - loveDate.Item1;
            }
            else
            {
                __result = year - loveDate.Item1 - 1;
            }

            return false;
        }
    }
}
