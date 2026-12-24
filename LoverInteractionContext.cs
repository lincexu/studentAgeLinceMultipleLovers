using System.Collections.Generic;
using Config;

namespace LinceMultipleLovers
{
    /// <summary>
    /// 多恋人交互上下文管理器。
    /// 通过栈式作用域记录当前正在渲染或交互的目标 NPC，避免修改全局 loverId 导致的多恋人串台。
    /// </summary>
    public static class LoverInteractionContext
    {
        private static readonly Stack<int> _npcStack = new Stack<int>();

        /// <summary>
        /// 当前栈顶正在渲染或交互的 NPC ID（0 表示无作用域）。
        /// </summary>
        public static int CurrentNpcId => _npcStack.Count > 0 ? _npcStack.Peek() : 0;

        /// <summary>
        /// 当前打开的 NpcTopicView（快捷社交话题弹窗）对应的 NPC ID。
        /// </summary>
        public static int ActiveTopicViewNpcId { get; set; }

        /// <summary>
        /// 当前正在执行的事件 / 约会 / 话题 / 送礼归属的 NPC ID（用于亲密度贡献归属等）。
        /// </summary>
        public static int EventNpcId { get; set; }

        /// <summary>
        /// 当前地图触发问候事件的恋人 ID。
        /// </summary>
        public static int GreetingLoverId { get; set; }

        /// <summary>
        /// 是否正在执行 LoveData.NewRound 的回合自然衰减。
        /// </summary>
        public static bool IsNewRoundDecay { get; set; }

        public static void PushNpc(int npcId)
        {
            _npcStack.Push(npcId);
        }

        public static void PopNpc()
        {
            if (_npcStack.Count > 0)
                _npcStack.Pop();
        }

        /// <summary>
        /// 按优先级解析当前操作对应的目标恋人 NPC ID：
        /// 1. 当前作用域栈顶 NPC
        /// 2. 传入事件配置中的 evtCfg.npc
        /// 3. 当前打开的话题弹窗 NpcTopicView 对应的 NPC
        /// 4. MapRoleView 当前交互的 NPC
        /// 5. 主恋人（原版 loverId / 列表首个恋人）
        /// </summary>
        public static int ResolveTargetNpcId(int fallbackEventId = 0)
        {
            if (CurrentNpcId > 0)
                return CurrentNpcId;

            if (fallbackEventId > 0 && Cfg.EvtCfgMap != null &&
                Cfg.EvtCfgMap.TryGetValue(fallbackEventId, out var evtCfg) && evtCfg.npc > 0)
            {
                return evtCfg.npc;
            }

            if (ActiveTopicViewNpcId > 0)
                return ActiveTopicViewNpcId;

            if (Patches.MapRoleViewTopicPatch.CurrentNpcId > 0)
                return Patches.MapRoleViewTopicPatch.CurrentNpcId;

            return LoverIdInterceptor.GetPrimaryLoverId();
        }

        /// <summary>
        /// 新开局或读档时清空所有瞬态上下文，防止跨存档状态残留。
        /// </summary>
        public static void ClearTransientState()
        {
            _npcStack.Clear();
            ActiveTopicViewNpcId = 0;
            EventNpcId = 0;
            GreetingLoverId = 0;
            IsNewRoundDecay = false;
            Patches.MapRoleViewTopicPatch.CurrentNpcId = 0;
        }
    }
}
