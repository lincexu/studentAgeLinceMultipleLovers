using System.Collections.Generic;
using Config;
using View.Evt;

namespace LinceMultipleLovers.Patches
{
    /// <summary>
    /// 剧情单身检查上下文补丁：
    /// 在事件筛选、事件对话分支与剧情选项判定时自动绑定当前剧情角色，
    /// 供 ConditionerLove2Patch 按“是否已与该角色恋爱”进行隔离判定，彻底免除手动开关「主角始终判定为单身」。
    /// </summary>
    public static class StorySingleCheckPatch
    {
        public static void GetEnableEvtId_Prefix(int _npcId, out bool __state)
        {
            __state = false;
            if (!ModConfig.EnableMultipleLovers.Value || !ModConfig.BypassSingleCheck.Value)
                return;

            if (StorySingleCheckContext.IsRomanceableNpc(_npcId))
            {
                StorySingleCheckContext.PushNpc(_npcId);
                __state = true;
            }
        }

        public static void GetEnableEvtId_Postfix(bool __state)
        {
            if (__state)
                StorySingleCheckContext.PopNpc();
        }

        public static void IsMatchCondition_Prefix(List<List<double>> _conditions, out bool __state)
        {
            __state = false;
            if (!ModConfig.EnableMultipleLovers.Value || !ModConfig.BypassSingleCheck.Value)
                return;

            if (StorySingleCheckContext.HasActiveStackNpc)
                return;

            if (StorySingleCheckContext.TryGetEventConditionNpc(_conditions, out int npcId))
            {
                StorySingleCheckContext.PushNpc(npcId);
                __state = true;
            }
        }

        public static void IsMatchCondition_Postfix(bool __state)
        {
            if (__state)
                StorySingleCheckContext.PopNpc();
        }

        public static void ShowEvent_Prefix(int _id)
        {
            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            StorySingleCheckContext.OnShowEvent(_id);
        }

        public static void NewTalkView_OnClose_Postfix()
        {
            StorySingleCheckContext.OnTalkViewClosed();
        }

        public static void GetOptions_Postfix(int _id, bool _isEvent, List<CommonEvtOptionData>? __result)
        {
            if (!ModConfig.EnableMultipleLovers.Value || __result == null || __result.Count == 0)
                return;

            int targetNpcId = StorySingleCheckContext.ResolveOptionTargetNpc(_id, _isEvent);
            if (!StorySingleCheckContext.IsRomanceableNpc(targetNpcId))
                return;

            for (int i = 0; i < __result.Count; i++)
            {
                var opt = __result[i];
                if (opt?.conditioner != null)
                    StorySingleCheckContext.TagConditionerChain(opt.conditioner, targetNpcId);
            }
        }

        public static void SelectOption_Prefix(CommonEvtOptionData? _option, out bool __state)
        {
            __state = false;
            if (!ModConfig.EnableMultipleLovers.Value || !ModConfig.BypassSingleCheck.Value || _option == null)
                return;

            int targetNpcId = StorySingleCheckContext.ResolveOptionTargetNpc(
                _option.curEvtId, !_option.isTalkOption, _option.cfg?.check);
            if (StorySingleCheckContext.IsRomanceableNpc(targetNpcId))
            {
                StorySingleCheckContext.PushNpc(targetNpcId);
                __state = true;
            }
        }

        public static void SelectOption_Postfix(bool __state)
        {
            if (__state)
                StorySingleCheckContext.PopNpc();
        }

        public static void IsMatchConditionThenToast_Prefix(List<List<double>>? _conditions, out bool __state)
        {
            __state = false;
            if (!ModConfig.EnableMultipleLovers.Value || !ModConfig.BypassSingleCheck.Value)
                return;

            if (_conditions == null || _conditions.Count == 0 || StorySingleCheckContext.HasActiveStackNpc)
                return;

            if (StorySingleCheckContext.TryResolveActiveTalkCheckNpc(_conditions, out int targetNpcId))
            {
                StorySingleCheckContext.PushNpc(targetNpcId);
                __state = true;
            }
        }

        public static void IsMatchConditionThenToast_Postfix(bool __state)
        {
            if (__state)
                StorySingleCheckContext.PopNpc();
        }
    }
}
