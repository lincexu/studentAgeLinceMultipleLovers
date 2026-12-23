using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Config;
using Sdk;
using UnityEngine;

namespace LinceMultipleLovers
{
    /// <summary>
    /// 各恋人亲密度贡献统计与多恋人存档旁挂持久化管理器。
    /// 1. 保持原版亲密度（属性 520）全局共享机制不变，统计并持久化每位恋人的累计亲密度贡献。
    /// 2. 同步持久化本回合各恋人的话题使用次数与话题列表，确保读档还原真实冷却状态且不跨档残留。
    /// 持久化采用存档同名旁挂 JSON（<存档文件>.lincelove.json），完全不影响原版存档兼容与卸载。
    /// </summary>
    public static class IntimacyContributionTracker
    {
        private static readonly Dictionary<int, float> Contributions = new Dictionary<int, float>();
        private static readonly Regex FloatEntryRegex = new Regex("\"(\\d+)\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)", RegexOptions.Compiled);
        private static readonly Regex IntEntryRegex = new Regex("\"(\\d+)\"\\s*:\\s*(-?\\d+)", RegexOptions.Compiled);
        private static readonly Regex TopicRoundRegex = new Regex("\"topicRound\"\\s*:\\s*(-?\\d+)", RegexOptions.Compiled);
        private static readonly Regex TopicListEntryRegex = new Regex("\"(\\d+)\"\\s*:\\s*\\[([^\\]]*)\\]", RegexOptions.Compiled);
        private static readonly Regex NumberRegex = new Regex("-?\\d+", RegexOptions.Compiled);

        private static string? _pendingLoadSidecarPath;

        /// <summary>
        /// 为 true 时跳过 SetAttr(520) 追踪（例如新增第 2+ 位恋人时原版先重置为 5 再恢复原值的过渡过程）。
        /// </summary>
        public static bool SuppressTracking { get; set; }

        /// <summary>
        /// 首位恋人告白成功执行 SetLover 时记录其 ID，将初始亲密度(+5)直接计入该恋人。
        /// </summary>
        public static int FirstLoverBeingSet { get; set; }

        public static void Reset()
        {
            Contributions.Clear();
            _pendingLoadSidecarPath = null;
            SuppressTracking = false;
            FirstLoverBeingSet = 0;
            StorySingleCheckContext.Reset();
            Patches.LoveDataSocialTopicPatch.OnGameStateReset();
        }

        public static void SetPendingLoad(string directory, string filename)
        {
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(filename) || filename == "_global")
                return;

            _pendingLoadSidecarPath = GetSidecarPath(directory, filename);
        }

        public static void OnSaveLoaded()
        {
            Contributions.Clear();
            StorySingleCheckContext.Reset();
            // 先清空上一档残留的内存话题缓存，再按当前存档的旁挂文件精准恢复
            Patches.LoveDataSocialTopicPatch.OnGameStateReset();

            bool hasSavedTopicState = false;

            if (!string.IsNullOrEmpty(_pendingLoadSidecarPath) && File.Exists(_pendingLoadSidecarPath))
            {
                try
                {
                    string json = File.ReadAllText(_pendingLoadSidecarPath, Encoding.UTF8);
                    string? intimacyBlock = ExtractObjectBlock(json, "intimacy");
                    if (intimacyBlock != null)
                    {
                        // Format v2: {"version":2,"intimacy":{...},"topicRound":N,"topicCounts":{...},"topics":{...}}
                        ParseContributions(intimacyBlock);

                        int currentRound = GetCurrentRoundSafe();
                        Match roundMatch = TopicRoundRegex.Match(json);
                        int savedRound = roundMatch.Success && int.TryParse(roundMatch.Groups[1].Value, out int parsedRound)
                            ? parsedRound
                            : -1;

                        if (savedRound >= 0 && (currentRound < 0 || savedRound == currentRound))
                        {
                            var counts = ParseTopicCounts(ExtractObjectBlock(json, "topicCounts"));
                            var topics = ParseTopics(ExtractObjectBlock(json, "topics"));
                            Patches.LoveDataSocialTopicPatch.RestoreTopicState(counts, topics);
                            hasSavedTopicState = true;
                        }
                    }
                    else
                    {
                        // Format v1 兼容: {"101":29.5,"102":38.2}
                        ParseContributions(json);
                    }

                    if (ModConfig.DebugMode.Value)
                    {
                        LinceMultipleLoversPlugin.Log.LogInfo(
                            $"[IntimacyTracker] 已加载旁挂存档记录: {_pendingLoadSidecarPath} (亲密度 {Contributions.Count} 人, 话题状态={(hasSavedTopicState ? "已恢复" : "无")})");
                    }
                }
                catch (Exception ex)
                {
                    LinceMultipleLoversPlugin.Log.LogWarning($"[IntimacyTracker] 读取旁挂存档失败: {ex.Message}");
                }
            }

            if (!hasSavedTopicState)
            {
                Patches.LoveDataSocialTopicPatch.RestoreFromVanillaLoveDataIfNeeded();
            }

            _pendingLoadSidecarPath = null;
            EnsureInitializedForCurrentLovers();
        }

        public static void SaveSidecar(string directory, string filename)
        {
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(filename) || filename == "_global")
                return;

            EnsureInitializedForCurrentLovers();
            var topicCounts = Patches.LoveDataSocialTopicPatch.ExportTopicCounts();
            var topics = Patches.LoveDataSocialTopicPatch.ExportTopicsThisRound();

            if (Contributions.Count == 0 && topicCounts.Count == 0 && topics.Count == 0)
                return;

            int currentRound = GetCurrentRoundSafe();
            string sidecarPath = GetSidecarPath(directory, filename);
            try
            {
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var sb = new StringBuilder();
                sb.Append("{\"version\":2,\"intimacy\":{");
                bool first = true;
                foreach (var kv in Contributions)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    float rounded = Mathf.Round(kv.Value * 100f) / 100f;
                    sb.Append('"').Append(kv.Key).Append("\":")
                      .Append(rounded.ToString("0.##", CultureInfo.InvariantCulture));
                }

                sb.Append("},\"topicRound\":").Append(currentRound).Append(",\"topicCounts\":{");
                first = true;
                foreach (var kv in topicCounts)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('"').Append(kv.Key).Append("\":").Append(kv.Value);
                }

                sb.Append("},\"topics\":{");
                first = true;
                foreach (var kv in topics)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('"').Append(kv.Key).Append("\":[");
                    for (int i = 0; i < kv.Value.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(kv.Value[i]);
                    }
                    sb.Append(']');
                }
                sb.Append("}}");

                string tmpPath = sidecarPath + ".tmp";
                File.WriteAllText(tmpPath, sb.ToString(), Encoding.UTF8);
                if (File.Exists(sidecarPath))
                    File.Delete(sidecarPath);
                File.Move(tmpPath, sidecarPath);

                if (ModConfig.DebugMode.Value)
                {
                    LinceMultipleLoversPlugin.Log.LogInfo(
                        $"[IntimacyTracker] 已保存旁挂存档记录: {sidecarPath} (回合 {currentRound}, 已用话题 {topicCounts.Count} 人)");
                }
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log.LogWarning($"[IntimacyTracker] 保存旁挂存档失败: {ex.Message}");
            }
        }

        private static int GetCurrentRoundSafe()
        {
            try { return Singleton<RoundMgr>.Ins?.GetRound() ?? -1; }
            catch { return -1; }
        }

        private static string? ExtractObjectBlock(string json, string key)
        {
            var match = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\\{{([^}}]*)\\}}");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static void ParseContributions(string block)
        {
            foreach (Match match in FloatEntryRegex.Matches(block))
            {
                if (int.TryParse(match.Groups[1].Value, out int npcId) &&
                    float.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                {
                    Contributions[npcId] = val;
                }
            }
        }

        private static Dictionary<int, int> ParseTopicCounts(string? block)
        {
            var result = new Dictionary<int, int>();
            if (string.IsNullOrEmpty(block))
                return result;

            foreach (Match match in IntEntryRegex.Matches(block))
            {
                if (int.TryParse(match.Groups[1].Value, out int npcId) &&
                    int.TryParse(match.Groups[2].Value, out int count) &&
                    npcId > 0 && count > 0)
                {
                    result[npcId] = count;
                }
            }
            return result;
        }

        private static Dictionary<int, List<int>> ParseTopics(string? block)
        {
            var result = new Dictionary<int, List<int>>();
            if (string.IsNullOrEmpty(block))
                return result;

            foreach (Match match in TopicListEntryRegex.Matches(block))
            {
                if (!int.TryParse(match.Groups[1].Value, out int npcId) || npcId <= 0)
                    continue;

                var list = new List<int>();
                foreach (Match numMatch in NumberRegex.Matches(match.Groups[2].Value))
                {
                    if (int.TryParse(numMatch.Value, out int evtId) && evtId > 0)
                        list.Add(evtId);
                }
                if (list.Count > 0)
                    result[npcId] = list;
            }
            return result;
        }

        public static void EnsureLoverEntry(int npcId)
        {
            if (npcId > 0 && !Contributions.ContainsKey(npcId))
                Contributions[npcId] = 0f;
        }

        public static void RemoveLover(int npcId)
        {
            if (npcId > 0)
                Contributions.Remove(npcId);
        }

        public static void RecordDelta(float delta)
        {
            if (SuppressTracking || Mathf.Abs(delta) < 0.0001f)
                return;

            if (!ModConfig.EnableMultipleLovers.Value)
                return;

            // 1. 首位恋人初始化（原版 SetLover 设为 5）：直接计入该恋人
            if (FirstLoverBeingSet > 0)
            {
                AddContribution(FirstLoverBeingSet, delta);
                return;
            }

            var lovers = LoverIdInterceptor.GetAllLoverIds();
            if (lovers.Count == 0)
                return;

            EnsureInitializedForCurrentLovers();

            // 2. 新回合自然衰减（-GetLoveYear）：按当前贡献比例分摊扣减，保证总和一致
            if (LoverInteractionContext.IsNewRoundDecay && delta < 0f)
            {
                DistributeDecay(lovers, delta);
                return;
            }

            // 3. 正常互动/送礼/约会/话题/事件变动：归属到当前交互或事件对应的恋人
            int targetLoverId = ResolveAttributionLoverId(lovers);
            if (targetLoverId > 0)
            {
                AddContribution(targetLoverId, delta);
            }
        }

        public static float GetContribution(int npcId)
        {
            EnsureInitializedForCurrentLovers();
            return Contributions.TryGetValue(npcId, out float val) ? val : 0f;
        }

        /// <summary>
        /// 格式化为悬浮框总亲密度下一行展示文案，例如：肖清雅 +29.5、薛诗蕾 +38.2
        /// </summary>
        public static string? FormatTooltipLine()
        {
            var lovers = LoverIdInterceptor.GetAllLoverIds();
            if (lovers.Count == 0)
                return null;

            EnsureInitializedForCurrentLovers();

            var parts = new List<string>(lovers.Count);
            foreach (int id in lovers)
            {
                float val = Contributions.TryGetValue(id, out float v) ? v : 0f;
                // 与游戏本体 HtmlTxtUtil.Format 保持一致：向零截断至 1 位小数（避免浮点误差加 0.0001）
                float display = val >= 0f
                    ? Mathf.Floor((val + 0.0001f) * 10f) / 10f
                    : -Mathf.Floor((-val + 0.0001f) * 10f) / 10f;
                if (Mathf.Abs(display) < 0.05f)
                    display = 0f;

                string name = GetRoleName(id);
                string sign = display >= 0f ? "+" : "";
                parts.Add($"{name} {sign}{display:0.#}");
            }

            return string.Join("、", parts);
        }

        /// <summary>
        /// 为当前恋人补全字典项。中途接入且尚无旁挂统计文件的旧存档直接从 0 起算，不再臆测平分历史亲密度；
        /// 之后产生的所有新增亲密度（含新档首位恋人初始 +5）均按真实归属精确累计。
        /// </summary>
        private static void EnsureInitializedForCurrentLovers()
        {
            var lovers = LoverIdInterceptor.GetAllLoverIds();
            if (lovers.Count == 0)
                return;

            foreach (int id in lovers)
            {
                if (!Contributions.ContainsKey(id))
                    Contributions[id] = 0f;
            }
        }

        private static void AddContribution(int npcId, float delta)
        {
            if (!Contributions.ContainsKey(npcId))
                Contributions[npcId] = 0f;

            Contributions[npcId] += delta;

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[IntimacyTracker] {GetRoleName(npcId)}({npcId}) 亲密度贡献 {(delta >= 0 ? "+" : "")}{delta:0.##} -> 累计 {Contributions[npcId]:0.##}");
            }
        }

        private static void DistributeDecay(List<int> lovers, float negativeDelta)
        {
            float positiveSum = 0f;
            foreach (int id in lovers)
            {
                if (Contributions.TryGetValue(id, out float v) && v > 0f)
                    positiveSum += v;
            }

            if (positiveSum > 0.001f)
            {
                // 仅从已记录的正向贡献中按比例扣减并保底为 0，避免中途接入旧存档在 0 基数下扣出负数
                float totalDeduct = Mathf.Min(positiveSum, -negativeDelta);
                foreach (int id in lovers)
                {
                    float v = Contributions.TryGetValue(id, out float cur) ? cur : 0f;
                    if (v > 0f)
                    {
                        Contributions[id] = Mathf.Max(0f, v - totalDeduct * (v / positiveSum));
                    }
                }
            }

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[IntimacyTracker] 新回合亲密度衰减 {negativeDelta:0.##} 已处理 (已追踪正贡献合计 {positiveSum:0.##})");
            }
        }

        private static int ResolveAttributionLoverId(List<int> lovers)
        {
            if (LoverInteractionContext.CurrentNpcId > 0 && lovers.Contains(LoverInteractionContext.CurrentNpcId))
                return LoverInteractionContext.CurrentNpcId;

            if (LoverInteractionContext.EventNpcId > 0 && lovers.Contains(LoverInteractionContext.EventNpcId))
                return LoverInteractionContext.EventNpcId;

            int activeId = Singleton<RoleMgr>.Ins?.GetLoveData()?.loverId ?? 0;
            if (activeId > 0 && lovers.Contains(activeId))
                return activeId;

            return lovers[0];
        }

        private static string GetRoleName(int npcId)
        {
            var role = Singleton<RoleMgr>.Ins?.GetRole(npcId);
            if (role != null && !string.IsNullOrEmpty(role.Name))
                return role.Name;

            if (Cfg.PersonCfgMap != null && Cfg.PersonCfgMap.TryGetValue(npcId, out var cfg) && !string.IsNullOrEmpty(cfg.name))
                return cfg.name;

            return $"角色{npcId}";
        }

        private static string GetSidecarPath(string directory, string filename)
        {
            return Path.Combine(directory, filename + ".lincelove.json");
        }
    }
}
