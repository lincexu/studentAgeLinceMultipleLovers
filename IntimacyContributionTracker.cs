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
    /// 各恋人亲密度贡献统计器。
    /// 保持原版亲密度（属性 520）全局共享机制不变，仅统计并持久化每位恋人的累计亲密度贡献。
    /// 持久化采用存档同名旁挂 JSON（<存档文件>.lincelove.json），完全不影响原版存档兼容与卸载。
    /// </summary>
    public static class IntimacyContributionTracker
    {
        private static readonly Dictionary<int, float> Contributions = new Dictionary<int, float>();
        private static readonly Regex JsonEntryRegex = new Regex("\"(\\d+)\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)", RegexOptions.Compiled);

        private static string? _pendingLoadSidecarPath;
        private static bool _loadedFromSidecar;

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
            _loadedFromSidecar = false;
            SuppressTracking = false;
            FirstLoverBeingSet = 0;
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
            _loadedFromSidecar = false;

            if (!string.IsNullOrEmpty(_pendingLoadSidecarPath) && File.Exists(_pendingLoadSidecarPath))
            {
                try
                {
                    string json = File.ReadAllText(_pendingLoadSidecarPath, Encoding.UTF8);
                    foreach (Match match in JsonEntryRegex.Matches(json))
                    {
                        if (int.TryParse(match.Groups[1].Value, out int npcId) &&
                            float.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                        {
                            Contributions[npcId] = val;
                        }
                    }
                    _loadedFromSidecar = Contributions.Count > 0;
                    if (ModConfig.DebugMode.Value)
                    {
                        LinceMultipleLoversPlugin.Log.LogInfo(
                            $"[IntimacyTracker] 已加载亲密度贡献记录: {_pendingLoadSidecarPath} ({Contributions.Count}人)");
                    }
                }
                catch (Exception ex)
                {
                    LinceMultipleLoversPlugin.Log.LogWarning($"[IntimacyTracker] 读取亲密度统计失败: {ex.Message}");
                }
            }

            _pendingLoadSidecarPath = null;
            EnsureInitializedForCurrentLovers();
        }

        public static void SaveSidecar(string directory, string filename)
        {
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(filename) || filename == "_global")
                return;

            EnsureInitializedForCurrentLovers();
            if (Contributions.Count == 0)
                return;

            string sidecarPath = GetSidecarPath(directory, filename);
            try
            {
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var sb = new StringBuilder();
                sb.Append('{');
                bool first = true;
                foreach (var kv in Contributions)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('"').Append(kv.Key).Append("\":")
                      .Append(Mathf.Round(kv.Value * 100f) / 100f is float rounded
                          ? rounded.ToString("0.##", CultureInfo.InvariantCulture)
                          : "0");
                }
                sb.Append('}');

                string tmpPath = sidecarPath + ".tmp";
                File.WriteAllText(tmpPath, sb.ToString(), Encoding.UTF8);
                if (File.Exists(sidecarPath))
                    File.Delete(sidecarPath);
                File.Move(tmpPath, sidecarPath);

                if (ModConfig.DebugMode.Value)
                    LinceMultipleLoversPlugin.Log.LogInfo($"[IntimacyTracker] 已保存亲密度贡献记录: {sidecarPath}");
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log.LogWarning($"[IntimacyTracker] 保存亲密度统计失败: {ex.Message}");
            }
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
                if (Mathf.Abs(val) < 0.05f)
                    val = 0f;

                string name = GetRoleName(id);
                string sign = val >= 0f ? "+" : "";
                parts.Add($"{name} {sign}{val:0.#}");
            }

            return string.Join("、", parts);
        }

        /// <summary>
        /// 若旧存档此前无统计文件但已有总亲密度，则按当前恋人均匀初始化既有总值（首位补齐 0.1 余数），
        /// 保证各人之和等于当前总亲密度；此后所有新变动均按真实交互归属。
        /// </summary>
        private static void EnsureInitializedForCurrentLovers()
        {
            var lovers = LoverIdInterceptor.GetAllLoverIds();
            if (lovers.Count == 0)
                return;

            if (Contributions.Count == 0 && !_loadedFromSidecar)
            {
                float total = Singleton<RoleMgr>.Ins?.GetRole()?.GetAttr(520) ?? 0f;
                if (Mathf.Abs(total) < 0.0001f)
                {
                    foreach (int id in lovers)
                        Contributions[id] = 0f;
                }
                else
                {
                    float perLover = Mathf.Floor((total / lovers.Count) * 10f) / 10f;
                    float assigned = 0f;
                    for (int i = 0; i < lovers.Count; i++)
                    {
                        Contributions[lovers[i]] = perLover;
                        assigned += perLover;
                    }
                    float remainder = Mathf.Round((total - assigned) * 10f) / 10f;
                    Contributions[lovers[0]] += remainder;
                }
            }
            else
            {
                foreach (int id in lovers)
                {
                    if (!Contributions.ContainsKey(id))
                        Contributions[id] = 0f;
                }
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
                foreach (int id in lovers)
                {
                    float v = Contributions.TryGetValue(id, out float cur) ? cur : 0f;
                    if (v > 0f)
                    {
                        Contributions[id] = v + negativeDelta * (v / positiveSum);
                    }
                }
            }
            else
            {
                float share = negativeDelta / lovers.Count;
                foreach (int id in lovers)
                {
                    if (!Contributions.ContainsKey(id))
                        Contributions[id] = 0f;
                    Contributions[id] += share;
                }
            }

            if (ModConfig.DebugMode.Value)
            {
                LinceMultipleLoversPlugin.Log.LogInfo(
                    $"[IntimacyTracker] 新回合亲密度衰减 {negativeDelta:0.##} 已按比例分摊至 {lovers.Count} 位恋人");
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
