using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using Sdk;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LinceMultipleLovers
{
    public static class DebugCommands
    {
        private static GameObject? _gameObject;

        public static void Init()
        {
            EnsureHost();
            LinceMultipleLoversPlugin.Log.LogInfo($"调试命令已初始化 - 配置快捷键: {ModConfig.ConfigUiHotkey.Value.MainKey}");
        }

        internal static GameObject EnsureHost()
        {
            if (_gameObject != null)
                return _gameObject;

            _gameObject = new GameObject("LinceMultipleLovers_Debug");
            _gameObject.hideFlags = HideFlags.HideAndDontSave;
            _gameObject.AddComponent<ReferenceConfigPanelController>();
            _gameObject.AddComponent<AboutPanelController>();
            _gameObject.AddComponent<DebugCommandComponent>();
            UnityEngine.Object.DontDestroyOnLoad(_gameObject);
            LinceMultipleLoversPlugin.Log.LogInfo("配置UI宿主已创建");
            return _gameObject;
        }

        public static void Shutdown()
        {
            if (_gameObject == null) return;
            UnityEngine.Object.Destroy(_gameObject);
            _gameObject = null;
        }

        public static void ShowHelp()
        {
            LinceMultipleLoversPlugin.Log.LogInfo("=== 多恋人Mod调试命令 ===");
            LinceMultipleLoversPlugin.Log.LogInfo($"{ModConfig.ConfigUiHotkey.Value.MainKey} - 打开/关闭游戏内配置");
            LinceMultipleLoversPlugin.Log.LogInfo("F2 - 显示当前恋人状态");
            LinceMultipleLoversPlugin.Log.LogInfo("F3 - 强制设置当前交互NPC为恋人");
            LinceMultipleLoversPlugin.Log.LogInfo("F4 - 检查配置中的恋人ID");
        }

        public static void ShowStatus() => LinceMultipleLoversPlugin.LoversManager.LogDebugInfo();

        public static void ToggleConfigUi()
        {
            LinceMultipleLoversPlugin.Log.LogInfo($"配置UI宿主状态: gameObject={_gameObject != null}");
            var host = EnsureHost();

            var panel = host.GetComponent<ReferenceConfigPanelController>();
            if (panel == null)
            {
                panel = host.AddComponent<ReferenceConfigPanelController>();
                LinceMultipleLoversPlugin.Log.LogInfo("配置UI控制器已补建");
            }

            LinceMultipleLoversPlugin.Log.LogInfo("开始切换配置UI");
            panel.Toggle();
        }

        public static void OpenAbout()
        {
            EnsureHost().GetComponent<AboutPanelController>()?.Open();
        }

        public static void ForceCurrentNpcAsLover()
        {
            var view = GetCurrentView();
            if (view == null)
            {
                LinceMultipleLoversPlugin.Log.LogWarning("无法获取当前交互界面");
                return;
            }
            var field = typeof(View.Main.MapRoleView).GetField("npc", BindingFlags.NonPublic | BindingFlags.Instance);
            var npc = field?.GetValue(view) as TheEntity.Role;
            if (npc == null)
            {
                LinceMultipleLoversPlugin.Log.LogWarning("无法获取当前交互NPC");
                return;
            }
            LinceMultipleLoversPlugin.LoversManager.ForceSetLover(npc.id);
            LinceMultipleLoversPlugin.LoversManager.CheckNpcLoverStatus(npc.id);
        }

        public static void CheckConfiguredLovers()
        {
            LinceMultipleLoversPlugin.LoversManager.LoadConfiguredLovers();
            foreach (var id in LinceMultipleLoversPlugin.LoversManager.GetAllLoverIds())
                LinceMultipleLoversPlugin.LoversManager.CheckNpcLoverStatus(id);
        }

        public static List<int> GetAllLoverIds() => LoverIdInterceptor.GetAllLoverIds();

        public static int GetActiveLoverId()
        {
            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            return loveData?.loverId > 0 ? loveData.loverId : ModConfig.ActiveLoverId.Value;
        }

        public static bool SetActiveLover(int npcId)
        {
            if (!LoverIdInterceptor.GetAllLoverIds().Contains(npcId))
                return false;

            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null)
                return false;

            loveData.loverId = npcId;
            LastInteractedLover.SetLastLover(npcId);
            ModConfig.ActiveLoverId.Value = npcId;
            ModConfig.Save();
            EventMgr.Send(1601);
            LinceMultipleLoversPlugin.Log.LogInfo($"活跃恋人已切换为: {npcId}");
            return true;
        }

        public static void ResetDatingCooldowns()
        {
            var loveData = Singleton<RoleMgr>.Ins?.GetLoveData();
            if (loveData == null)
            {
                LinceMultipleLoversPlugin.Log.LogWarning("无法重置恋爱活动：当前没有加载存档");
                return;
            }

            var dataType = loveData.GetType();
            int resetCount = 0;
            resetCount += ResetField(dataType, loveData, "socialTopicCntThisRound", 0, BindingFlags.Instance | BindingFlags.NonPublic);
            resetCount += ResetField(dataType, loveData, "topicsThisRound", null, BindingFlags.Instance | BindingFlags.NonPublic);
            resetCount += ResetField(dataType, loveData, "hasGreeting", false, BindingFlags.Instance | BindingFlags.Public);
            resetCount += ResetField(dataType, loveData, "breakfastId", 0, BindingFlags.Instance | BindingFlags.Public);
            Patches.LoveDataSocialTopicPatch.ResetAllCooldowns();
            LinceMultipleLoversPlugin.Log.LogInfo($"已重置所有恋爱活动冷却，命中字段: {resetCount}/4，并清空多恋人话题缓存");
        }

        private static int ResetField(Type type, object instance, string name, object? value, BindingFlags flags)
        {
            var field = type.GetField(name, flags);
            if (field == null)
            {
                LinceMultipleLoversPlugin.Log.LogWarning($"恋爱活动字段不存在: {name}");
                return 0;
            }
            field.SetValue(instance, value);
            return 1;
        }

        private static object? GetCurrentView()
        {
            var method = typeof(UIMgr).GetMethod("GetTopView", new[] { typeof(UILayerType), typeof(ViewType[]) });
            return method?.Invoke(null, new object[] { UILayerType.Normal, new ViewType[0] });
        }
    }

    public sealed class DebugCommandComponent : MonoBehaviour
    {
        private ReferenceConfigPanelController? _panel;
        private InputAction? _hotkey;
        private string? _boundKey;
        private int _lastHotkeyFrame = -1;

        private void Awake()
        {
            _panel = GetComponent<ReferenceConfigPanelController>();
            BindHotkey();
        }

        private void Start()
        {
            _panel = GetComponent<ReferenceConfigPanelController>();
            BindHotkey();
        }

        private void Update()
        {
            if (_panel == null) _panel = GetComponent<ReferenceConfigPanelController>();
            BindHotkey();

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            // 正在捕获快捷键、关于页置顶或游戏控制台打开时，不响应全局快捷键
            if (ReferenceConfigPanelController.IsCapturingKey ||
                ReferenceConfigPanelController.JustFinishedCaptureThisFrame ||
                AboutPanelController.IsOpen ||
                IsGameConsoleOpen())
                return;

            if (TryGetConfiguredInputKey(out Key configuredKey) && IsKeyPressedThisFrame(keyboard, configuredKey))
            {
                TriggerHotkey(configuredKey);
                return;
            }

            // 调试快捷键仅在开启调试日志且未打开配置弹窗时生效，避免与小游戏 F1/F2 及原版 F4 冲突
            if (ModConfig.DebugMode.Value && !ReferenceConfigPanelController.IsAnyModalOpen)
            {
                if (keyboard.f1Key.wasPressedThisFrame) DebugCommands.ShowHelp();
                else if (keyboard.f2Key.wasPressedThisFrame) DebugCommands.ShowStatus();
                else if (keyboard.f3Key.wasPressedThisFrame) DebugCommands.ForceCurrentNpcAsLover();
                else if (keyboard.f4Key.wasPressedThisFrame) DebugCommands.CheckConfiguredLovers();
            }
        }

        private static bool TryGetConfiguredInputKey(out Key key)
        {
            key = Key.None;
            if (ModConfig.ConfigUiHotkey == null)
                return false;

            string name = ModConfig.ConfigUiHotkey.Value.MainKey.ToString();
            if (Enum.TryParse(name, true, out key))
                return true;
            if (name.StartsWith("Alpha", StringComparison.Ordinal) &&
                Enum.TryParse("Digit" + name.Substring(5), true, out key))
                return true;
            if (name.StartsWith("Keypad", StringComparison.Ordinal) &&
                Enum.TryParse("Numpad" + name.Substring(6), true, out key))
                return true;
            return false;
        }

        private static bool IsKeyPressedThisFrame(Keyboard keyboard, Key key)
        {
            if (key == Key.None)
                return false;
            try { return keyboard[key].wasPressedThisFrame; }
            catch { return false; }
        }

        private static bool IsGameConsoleOpen()
        {
            try { return DebugMgr.IsShowing(); }
            catch { return false; }
        }

        private void BindHotkey()
        {
            if (ModConfig.ConfigUiHotkey == null) return;
            string key = MapKeyCodeToInputSystemPath(ModConfig.ConfigUiHotkey.Value.MainKey);
            if (_hotkey != null && _boundKey == key) return;
            if (_hotkey != null)
            {
                _hotkey.performed -= OnHotkey;
                _hotkey.Dispose();
            }
            _hotkey = new InputAction("LinceMultipleLovers.Config", InputActionType.Button, "<Keyboard>/" + key);
            _hotkey.performed += OnHotkey;
            _hotkey.Enable();
            _boundKey = key;
            LinceMultipleLoversPlugin.Log.LogInfo($"配置快捷键已绑定: {key}");
        }

        private static string MapKeyCodeToInputSystemPath(KeyCode keyCode)
        {
            string name = keyCode.ToString();
            if (name.StartsWith("Alpha", StringComparison.Ordinal) && name.Length == 6)
                return name.Substring(5);
            if (name.StartsWith("Keypad", StringComparison.Ordinal) && name.Length > 6)
                return "numpad" + name.Substring(6).ToLowerInvariant();
            return name.ToLowerInvariant();
        }

        private void OnHotkey(InputAction.CallbackContext context)
        {
            if (ReferenceConfigPanelController.IsCapturingKey ||
                ReferenceConfigPanelController.JustFinishedCaptureThisFrame ||
                AboutPanelController.IsOpen ||
                IsGameConsoleOpen())
                return;

            TryGetConfiguredInputKey(out Key configuredKey);
            TriggerHotkey(configuredKey);
        }

        private void TriggerHotkey(Key triggerKey)
        {
            if (_lastHotkeyFrame == Time.frameCount)
                return;
            _lastHotkeyFrame = Time.frameCount;
            LinceMultipleLoversPlugin.Log.LogInfo("检测到配置界面快捷键");
            _panel = GetComponent<ReferenceConfigPanelController>();
            _panel?.Toggle(triggerKey);
        }

        private void OnDestroy()
        {
            if (_hotkey == null) return;
            _hotkey.performed -= OnHotkey;
            _hotkey.Dispose();
        }
    }
}
