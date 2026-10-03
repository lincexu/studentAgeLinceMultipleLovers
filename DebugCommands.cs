using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using Sdk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Input = UnityEngine.Input;

namespace LinceMultipleLovers
{
    public static class DebugCommands
    {
        private static GameObject _gameObject;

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
            EnsureHost();

            var panel = _gameObject.GetComponent<ReferenceConfigPanelController>();
            if (panel == null)
            {
                panel = _gameObject.AddComponent<ReferenceConfigPanelController>();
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
            var field = typeof(View.Main.MapRoleView).GetField("npc", BindingFlags.NonPublic | BindingFlags.Instance);
            var npc = field?.GetValue(view) as TheEntity.Role;
            if (npc == null) { LinceMultipleLoversPlugin.Log.LogWarning("无法获取当前交互NPC"); return; }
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
            ModConfig.ActiveLoverId.Value = npcId;
            ModConfig.Save();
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

        private static int ResetField(Type type, object instance, string name, object value, BindingFlags flags)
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

        private static object GetCurrentView()
        {
            var method = typeof(UIMgr).GetMethod("GetTopView", new[] { typeof(UILayerType), typeof(ViewType[]) });
            return method?.Invoke(null, new object[] { UILayerType.Normal, new ViewType[0] });
        }
    }

    public sealed class DebugCommandComponent : MonoBehaviour
    {
        private ReferenceConfigPanelController _panel;
        private InputAction _hotkey;
        private string _boundKey;
        private int _lastHotkeyFrame = -1;

        private void Awake() { _panel = GetComponent<ReferenceConfigPanelController>(); BindHotkey(); }

        private void Start()
        {
            _panel = GetComponent<ReferenceConfigPanelController>();
            BindHotkey();
        }

        private void Update()
        {
            if (_panel == null) _panel = GetComponent<ReferenceConfigPanelController>();
            BindHotkey();
            if (Input.GetKeyDown(KeyCode.F1)) DebugCommands.ShowHelp();
            else if (Input.GetKeyDown(KeyCode.F2)) DebugCommands.ShowStatus();
            else if (Input.GetKeyDown(KeyCode.F3)) DebugCommands.ForceCurrentNpcAsLover();
            else if (Input.GetKeyDown(KeyCode.F4)) DebugCommands.CheckConfiguredLovers();
            else if (IsNativeConfiguredKeyDown()) TriggerHotkey();
            if (Input.GetKeyDown(KeyCode.Escape)) _panel?.Hide();
        }

        private bool IsNativeConfiguredKeyDown()
        {
            if (ModConfig.ConfigUiHotkey == null ||
                !Enum.TryParse(ModConfig.ConfigUiHotkey.Value.MainKey.ToString(), true, out Key key))
                return false;
            try { return Control.GetKeyDown(key); }
            catch { return false; }
        }

        private void BindHotkey()
        {
            if (ModConfig.ConfigUiHotkey == null) return;
            string key = ModConfig.ConfigUiHotkey.Value.MainKey.ToString().ToLowerInvariant();
            if (_hotkey != null && _boundKey == key) return;
            if (_hotkey != null) { _hotkey.performed -= OnHotkey; _hotkey.Dispose(); }
            _hotkey = new InputAction("LinceMultipleLovers.Config", InputActionType.Button, "<Keyboard>/" + key);
            _hotkey.performed += OnHotkey;
            _hotkey.Enable();
            _boundKey = key;
            LinceMultipleLoversPlugin.Log.LogInfo($"配置快捷键已绑定: {key}");
        }

        private void OnHotkey(InputAction.CallbackContext context)
        {
            TriggerHotkey();
        }

        private void TriggerHotkey()
        {
            if (_lastHotkeyFrame == Time.frameCount)
                return;
            _lastHotkeyFrame = Time.frameCount;
            LinceMultipleLoversPlugin.Log.LogInfo("检测到配置界面快捷键");
            _panel = GetComponent<ReferenceConfigPanelController>();
            _panel?.Toggle();
        }

        private void OnDestroy()
        {
            if (_hotkey == null) return;
            _hotkey.performed -= OnHotkey;
            _hotkey.Dispose();
        }
    }

    public sealed class ConfigPanelController : MonoBehaviour
    {
        private GameObject _root;
        private GameObject _canvasObject;
        private Font _font;
        private float _nextTry;
        private bool _pendingOpen;

        private void Update()
        {
            if (!_pendingOpen || _root != null || Time.unscaledTime < _nextTry) return;
            _nextTry = Time.unscaledTime + .5f;
            if (TryCreate()) { _pendingOpen = false; _root.SetActive(true); }
        }

        public void Toggle()
        {
            if (_root == null && !TryCreate())
            {
                _pendingOpen = true;
                LinceMultipleLoversPlugin.Log.LogWarning("配置UI等待游戏Canvas初始化");
                return;
            }
            if (_root != null) _root.SetActive(!_root.activeSelf);
        }

        public void Hide() { _pendingOpen = false; if (_root != null) _root.SetActive(false); }

        private bool TryCreate()
        {
            var layer = CreateRuntimeCanvas();

            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _root = new GameObject("LinceMultipleLovers_ConfigUI", typeof(RectTransform));
            _root.transform.SetParent(layer, false);
            Stretch(_root.GetComponent<RectTransform>());
            var blocker = MakeImage("Blocker", _root.transform, new Color(0f, 0f, 0f, .55f));
            Stretch(blocker.rectTransform);
            var panel = MakeImage("Panel", _root.transform, new Color(.07f, .12f, .18f, .98f));
            SetRect(panel.rectTransform, Vector2.zero, new Vector2(820f, 700f));
            MakeText(panel.transform, "多恋人 Mod 配置", 28, new Vector2(0f, 300f), new Vector2(760f, 50f));
            MakeText(panel.transform, "修改后立即生效并保存，快捷键可在本页修改。", 15, new Vector2(0f, 260f), new Vector2(760f, 30f));
            AddBool(panel.transform, "启用多恋人功能", ModConfig.EnableMultipleLovers, 205f);
            AddBool(panel.transform, "绕过单身检查", ModConfig.BypassSingleCheck, 150f);
            AddBool(panel.transform, "主角始终判定为单身", ModConfig.AlwaysSingleCheck, 95f);
            AddBool(panel.transform, "允许恋爱活动", ModConfig.AllowLoveActivity, 40f);
            AddBool(panel.transform, "强制无恋爱经历", ModConfig.ForceNoLoveHistory, -15f);
            AddBool(panel.transform, "锁定当前恋人", ModConfig.LockLoverId, -70f);
            AddBool(panel.transform, "启用调试日志", ModConfig.DebugMode, -125f);
            var hotkey = MakeButton(panel.transform, ModConfig.ConfigUiHotkey.Value.MainKey.ToString(), new Vector2(290f, -205f));
            hotkey.onClick.AddListener(() => StartCoroutine(CaptureHotkey(hotkey)));
            MakeText(panel.transform, "配置界面快捷键（点击右侧后按键）", 16, new Vector2(-170f, -205f), new Vector2(360f, 40f));
            var close = MakeButton(panel.transform, "关闭", Vector2.down * 285f);
            close.onClick.AddListener(Hide);
            Canvas.ForceUpdateCanvases();
            LinceMultipleLoversPlugin.Log.LogInfo("配置界面已挂载到独立 Canvas，sortingOrder=30500");
            return true;
        }

        private Transform CreateRuntimeCanvas()
        {
            _canvasObject = new GameObject("LinceMultipleLovers_ConfigCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(_canvasObject);
            _canvasObject.hideFlags = HideFlags.HideAndDontSave;
            var canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30500;
            var scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return _canvasObject.transform;
        }

        private System.Collections.IEnumerator CaptureHotkey(Button button)
        {
            yield return null;
            while (true)
            {
                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                {
                    if (key == KeyCode.None || !Input.GetKeyDown(key)) continue;
                    ModConfig.ConfigUiHotkey.Value = new KeyboardShortcut(key);
                    ModConfig.Save();
                    var label = button.GetComponentInChildren<Text>();
                    if (label != null) label.text = key.ToString();
                    yield break;
                }
                yield return null;
            }
        }

        private void AddBool(Transform parent, string label, ConfigEntry<bool> setting, float y)
        {
            var button = MakeButton(parent, setting.Value ? "已开启" : "已关闭", new Vector2(290f, y));
            button.onClick.AddListener(() => { setting.Value = !setting.Value; ModConfig.Save(); button.GetComponentInChildren<Text>().text = setting.Value ? "已开启" : "已关闭"; });
            MakeText(parent, label, 17, new Vector2(-170f, y), new Vector2(350f, 40f));
        }

        private Image MakeImage(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.color = color; return image;
        }

        private Text MakeText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false); text.font = _font; text.text = value; text.fontSize = size; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; SetRect(text.rectTransform, position, dimensions); return text;
        }

        private Button MakeButton(Transform parent, string value, Vector2 position)
        {
            var image = MakeImage("Button", parent, new Color(.14f, .35f, .5f, 1f));
            SetRect(image.rectTransform, position, new Vector2(150f, 42f));
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; MakeText(button.transform, value, 16, Vector2.zero, new Vector2(150f, 42f)); return button;
        }

        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size) { rect.anchorMin = new Vector2(.5f, .5f); rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        private void OnDestroy()
        {
            if (_root != null) Destroy(_root);
            if (_canvasObject != null) Destroy(_canvasObject);
        }
    }
}
