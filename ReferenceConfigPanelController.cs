using System;
using System.Collections;
using BepInEx.Configuration;
using Config;
using TMPro;
using Sdk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LinceMultipleLovers
{
    // Independent UI host following the DialogueSave AdvWidgets/AdvSettings pattern.
    public sealed class ReferenceConfigPanelController : MonoBehaviour
    {
        private const float DesignWidth = 1920f;
        private const float DesignHeight = 1080f;
        private const int SortingOrder = 30500;
        private GameObject _canvasObject = null!;
        private CanvasGroup _group = null!;
        private TMP_FontAsset _font = null!;
        private bool _open;
        private bool _capturingKey;
        private RectTransform _card = null!;
        private Transform _activeLoverSection = null!;
        private string _loverSignature = string.Empty;

        private static readonly Color Paper = new Color32(246, 239, 220, 255);
        private static readonly Color PaperDeep = new Color32(232, 218, 187, 255);
        private static readonly Color Ink = new Color32(74, 53, 35, 255);
        private static readonly Color Orange = new Color32(218, 133, 45, 255);
        private static readonly Color OrangeHover = new Color32(239, 164, 61, 255);
        private static readonly Color Muted = new Color32(126, 101, 75, 255);
        private void Awake()
        {
            _font = FindFont();
        }

        private void Update()
        {
            if (_open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Hide();

            if (_open && _card != null)
            {
                string signature = GetLoverSignature();
                if (signature != _loverSignature)
                    BuildActiveLoverSection(_card);
            }
        }

        public void Toggle()
        {
            if (_canvasObject == null)
                Build();

            if (_canvasObject == null)
                return;

            _open = !_open;
            _canvasObject.SetActive(_open);
            if (_open)
                Canvas.ForceUpdateCanvases();
        }

        public void Hide()
        {
            _capturingKey = false;
            _open = false;
            if (_canvasObject != null)
                _canvasObject.SetActive(false);
        }

        private void Build()
        {
            _canvasObject = new GameObject("LinceMultipleLovers.ReferenceSettings",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvasObject.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_canvasObject);

            var canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(DesignWidth, DesignHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _canvasObject.AddComponent<ReferenceDesignStage>();

            var root = Rect("Settings.Root", _canvasObject.transform, 0f, 0f, DesignWidth, DesignHeight);
            var background = Box("Settings.Background", root, 0f, 0f, DesignWidth, DesignHeight, new Color32(42, 29, 21, 210), true);
            background.raycastTarget = true;

            var card = Box("Settings.Card", root, 260f, 130f, 1400f, 820f, Paper, false);
            _card = card.rectTransform;
            Label("Settings.Title", card.rectTransform, "多恋人 Mod 配置", 56f, 38f, 1288f, 64f, 36f, Ink, TextAlignmentOptions.Center);
            Label("Settings.Subtitle", card.rectTransform, "修改立即生效并保存到 cfg 文件", 56f, 102f, 1288f, 36f, 18f, Muted, TextAlignmentOptions.Center);
            var about = Button("Settings.About", card.rectTransform, "关于群芳", 56f, 748f, 220f, 56f, Orange);
            about.onClick.AddListener(DebugCommands.OpenAbout);
            Box("Settings.GeneralPanel", card.rectTransform, 50f, 150f, 610f, 570f, new Color32(255, 249, 235, 230), false);
            Box("Settings.DebugPanel", card.rectTransform, 700f, 150f, 650f, 570f, new Color32(255, 249, 235, 230), false);
            Label("Settings.General", card.rectTransform, "通用设置", 70f, 170f, 600f, 44f, 24f, Orange, TextAlignmentOptions.Left);

            AddToggle(card.rectTransform, "启用多恋人功能", "允许同时拥有多个恋人。", ModConfig.EnableMultipleLovers, 70f, 225f);
            AddToggle(card.rectTransform, "绕过单身检查", "已有恋人时仍允许继续告白。", ModConfig.BypassSingleCheck, 70f, 285f);
            AddToggle(card.rectTransform, "主角始终判定为单身", "强制通过单身条件，适合调试。", ModConfig.AlwaysSingleCheck, 70f, 345f);
            AddToggle(card.rectTransform, "允许恋爱活动", "强制单身时仍允许恋爱活动。", ModConfig.AllowLoveActivity, 70f, 405f);
            AddToggle(card.rectTransform, "强制无恋爱经历", "恋爱经历条件始终判定为未发生。", ModConfig.ForceNoLoveHistory, 70f, 465f);
            AddToggle(card.rectTransform, "锁定当前恋人", "阻止原版自动切换当前恋人。", ModConfig.LockLoverId, 70f, 525f);

            Label("Settings.Debug", card.rectTransform, "调试设置", 720f, 170f, 600f, 44f, 24f, Orange, TextAlignmentOptions.Left);
            AddToggle(card.rectTransform, "启用调试日志", "输出多恋人判断和补丁处理日志。", ModConfig.DebugMode, 720f, 225f);
            Label("Settings.HotkeyLabel", card.rectTransform, "配置界面快捷键", 720f, 305f, 500f, 42f, 20f, Ink, TextAlignmentOptions.Left);
            Label("Settings.HotkeyHint", card.rectTransform, "点击右侧按钮后按任意功能键", 720f, 345f, 500f, 30f, 15f, Muted, TextAlignmentOptions.Left);
            var hotkey = Button("Settings.Hotkey", card.rectTransform, ModConfig.ConfigUiHotkey.Value.MainKey.ToString(), 720f, 400f, 360f, 64f, Orange);
            hotkey.onClick.AddListener(() => StartCoroutine(CaptureHotkey(hotkey)));

            BuildActiveLoverSection(card.rectTransform);

            var close = Button("Settings.Close", card.rectTransform, "返回游戏", 570f, 748f, 260f, 56f, Orange);
            close.onClick.AddListener(Hide);
            Label("Settings.Footer", card.rectTransform, "快捷键可在 cfg 或本页面修改", 860f, 760f, 450f, 28f, 15f, Muted, TextAlignmentOptions.Right);

            _group = _canvasObject.AddComponent<CanvasGroup>();
            _group.alpha = 1f;
            _group.interactable = true;
            _group.blocksRaycasts = true;
            _canvasObject.SetActive(false);
            LinceMultipleLoversPlugin.Log.LogInfo("参考项目式配置 Canvas 已创建: 1920x1080, sortingOrder=30500");
        }

        private void BuildActiveLoverSection(RectTransform card)
        {
            if (_activeLoverSection != null)
                Destroy(_activeLoverSection.gameObject);

            _activeLoverSection = Rect("Settings.ActiveLoverSection", card, 0f, 0f, 1400f, 820f);
            _loverSignature = GetLoverSignature();

            try
            {
                if (!IsSaveLoaded())
                {
                    Label("Settings.ActiveTitle", _activeLoverSection, "当前活跃恋人", 720f, 470f, 350f, 34f, 20f, Orange, TextAlignmentOptions.Left);
                    Label("Settings.ActiveHint", _activeLoverSection, "进入游戏存档后可在此切换活跃恋人。", 720f, 505f, 520f, 28f, 14f, Muted, TextAlignmentOptions.Left);
                    return;
                }

                var loverIds = DebugCommands.GetAllLoverIds();
                int activeId = DebugCommands.GetActiveLoverId();
                if (!loverIds.Contains(activeId) && loverIds.Count > 0)
                    activeId = loverIds[0];

                Label("Settings.ActiveTitle", _activeLoverSection, "当前活跃恋人", 720f, 470f, 350f, 34f, 20f, Orange, TextAlignmentOptions.Left);
                Label("Settings.ActiveHint", _activeLoverSection, "设定你想要恋爱活动互动的恋人角色。", 720f, 505f, 520f, 28f, 14f, Muted, TextAlignmentOptions.Left);
                var activeName = Label("Settings.ActiveName", _activeLoverSection, "当前活跃恋人：" + GetRoleName(activeId), 720f, 538f, 430f, 38f, 19f, Ink, TextAlignmentOptions.Left);
                var activeAvatar = Avatar("Settings.ActiveAvatar", _activeLoverSection, activeId, 1210f, 500f, 90f, 90f, null);

                Label("Settings.AllLovers", _activeLoverSection, "选择恋人", 720f, 590f, 350f, 32f, 17f, Muted, TextAlignmentOptions.Left);
                for (int index = 0; index < loverIds.Count; index++)
                {
                    int loverId = loverIds[index];
                    float x = 720f + index * 112f;
                    Avatar("Settings.LoverAvatar." + loverId, _activeLoverSection, loverId, x, 620f, 70f, 70f,
                        () => SelectActiveLover(loverId, activeName, activeAvatar));
                    Label("Settings.LoverName." + loverId, _activeLoverSection, GetRoleName(loverId), x - 10f, 694f, 90f, 22f, 12f, Ink, TextAlignmentOptions.Center);
                }
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log?.LogWarning($"构建活跃恋人区域失败（已降级，不影响面板关闭按钮）: {ex.Message}");
            }
        }

        private static bool IsSaveLoaded()
        {
            try
            {
                return Singleton<RoleMgr>.Ins != null && Singleton<RoleMgr>.Ins.GetRole() != null;
            }
            catch
            {
                return false;
            }
        }

        private static string GetLoverSignature()
        {
            if (!IsSaveLoaded())
                return "nosave";
            return DebugCommands.GetActiveLoverId() + ":" + string.Join(",", DebugCommands.GetAllLoverIds());
        }

        private void SelectActiveLover(int loverId, TMP_Text activeName, Image activeAvatar)
        {
            if (!DebugCommands.SetActiveLover(loverId))
                return;

            activeName.text = "当前活跃恋人：" + GetRoleName(loverId);
            SetAvatar(activeAvatar, loverId);
        }

        private static string GetRoleName(int npcId)
        {
            if (npcId <= 0)
                return "未设置";
            return Singleton<RoleMgr>.Ins?.GetRole(npcId)?.Name ?? ("角色 " + npcId);
        }

        private Image Avatar(string name, Transform parent, int npcId, float x, float y, float width, float height, Action? clicked)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = PaperDeep;
            image.preserveAspect = true;
            SetAvatar(image, npcId);
            if (clicked != null)
            {
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => clicked());
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color32(255, 218, 137, 255);
                colors.pressedColor = Orange;
                button.colors = colors;
            }
            return image;
        }

        private static void SetAvatar(Image image, int npcId)
        {
            if (image == null || npcId <= 0 || Cfg.PersonCfgMap == null || !Cfg.PersonCfgMap.ContainsKey(npcId))
                return;
            try
            {
                int age = IsSaveLoaded() ? -1 : 0;
                var url = Cfg.PersonCfgMap[npcId].GetHeadIcon(GenderDefine.Unknown, 0, age);
                if (!string.IsNullOrEmpty(url))
                    new UISprite(image.gameObject, UISpriteSizeType.None).SetTextureUrl(url, true);
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log?.LogWarning($"加载角色头像失败 (npcId={npcId}): {ex.Message}");
            }
        }

        private void AddToggle(Transform parent, string caption, string description, ConfigEntry<bool> setting, float x, float y)
        {
            var row = Rect("Settings.Row." + caption, parent, x, y, 610f, 56f);
            var toggle = Button("Settings.Toggle." + caption, row, setting.Value ? "已开启" : "已关闭", 0f, 5f, 220f, 46f, PaperDeep);
            AnchorRight(toggle.GetComponent<RectTransform>(), 220f, 46f, -5f);
            toggle.onClick.AddListener(() =>
            {
                setting.Value = !setting.Value;
                ModConfig.Save();
                var text = toggle.GetComponentInChildren<TMP_Text>();
                if (text != null) text.text = setting.Value ? "已开启" : "已关闭";
            });
            Label("Settings.Label." + caption, row, caption, 0f, 0f, 350f, 26f, 19f, Ink, TextAlignmentOptions.Left);
            Label("Settings.Description." + caption, row, description, 0f, 28f, 470f, 22f, 13f, Muted, TextAlignmentOptions.Left);
        }

        private IEnumerator CaptureHotkey(Button button)
        {
            _capturingKey = true;
            var text = button.GetComponentInChildren<TMP_Text>();
            if (text != null) text.text = "请按键";
            yield return null;
            while (_capturingKey)
            {
                if (Keyboard.current != null)
                {
                    foreach (var keyControl in Keyboard.current.allKeys)
                    {
                        if (keyControl == null || !keyControl.wasPressedThisFrame)
                            continue;
                        if (!TryMapKey(keyControl.keyCode, out KeyCode keyCode))
                            continue;
                        if (keyCode == KeyCode.Escape)
                        {
                            if (text != null) text.text = "F7默认键，不可绑定Esc";
                            continue;
                        }
                        ModConfig.ConfigUiHotkey.Value = new KeyboardShortcut(keyCode);
                        ModConfig.Save();
                        LinceMultipleLoversPlugin.Log.LogInfo($"配置快捷键已修改为: {keyCode}");
                        if (text != null) text.text = keyCode.ToString();
                        _capturingKey = false;
                        yield break;
                    }
                }
                else
                {
                    LinceMultipleLoversPlugin.Log.LogWarning("快捷键捕获失败: Keyboard.current为空");
                }
                yield return null;
            }
        }

        private static bool TryMapKey(Key inputKey, out KeyCode keyCode)
        {
            if (Enum.TryParse(inputKey.ToString(), true, out keyCode))
                return true;

            string name = inputKey.ToString();
            if (name.StartsWith("Digit", StringComparison.Ordinal) &&
                Enum.TryParse("Alpha" + name.Substring(5), true, out keyCode))
                return true;

            if (name.StartsWith("Numpad", StringComparison.Ordinal) &&
                Enum.TryParse("Keypad" + name.Substring(6), true, out keyCode))
                return true;

            keyCode = KeyCode.None;
            return false;
        }

        private static void AnchorRight(RectTransform rect, float width, float height, float right)
        {
            rect.anchorMin = new Vector2(1f, .5f);
            rect.anchorMax = new Vector2(1f, .5f);
            rect.pivot = new Vector2(1f, .5f);
            rect.anchoredPosition = new Vector2(right, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private TMP_FontAsset FindFont()
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (var font in fonts)
                if (font != null && (font.name.Contains("SourceHan") || font.name.Contains("Chinese")))
                    return font;
            return fonts.Length > 0 ? fonts[0] : null!;
        }

        private RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var objectRoot = new GameObject(name, typeof(RectTransform));
            var rect = objectRoot.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private MaskableGraphic Box(string name, Transform parent, float x, float y, float width, float height, Color color, bool hit)
        {
            var graphic = Rect(name, parent, x, y, width, height).gameObject.AddComponent<ReferenceRoundedGraphic>();
            graphic.color = color;
            graphic.raycastTarget = hit;
            return graphic;
        }

        private TMP_Text Label(string name, Transform parent, string value, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = Rect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            return text;
        }

        private Button Button(string name, Transform parent, string caption, float x, float y, float width, float height, Color color)
        {
            var image = Box(name, parent, x, y, width, height, color, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = OrangeHover;
            colors.pressedColor = new Color32(191, 103, 30, 255);
            button.colors = colors;
            Label(name + ".Caption", image.transform, caption, 8f, 0f, width - 16f, height, 20f, Ink, TextAlignmentOptions.Center);
            return button;
        }

        private void OnDestroy()
        {
            _capturingKey = false;
            if (_canvasObject != null)
                Destroy(_canvasObject);
        }
    }

    public sealed class ReferenceDesignStage : MonoBehaviour
    {
        private readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> _designPositions = new System.Collections.Generic.Dictionary<RectTransform, Vector2>();

        private void OnEnable() { Canvas.willRenderCanvases += Apply; }
        private void OnDisable() { Canvas.willRenderCanvases -= Apply; }

        private void Apply()
        {
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            if (scale <= 0f) return;
            var designSize = new Vector2(Screen.width / scale, Screen.height / scale);
            var offset = new Vector2((designSize.x - 1920f) / 2f, -(designSize.y - 1080f) / 2f);
            foreach (Transform child in transform)
            {
                var rect = child as RectTransform;
                if (rect == null || rect.anchorMin != new Vector2(0f, 1f) || rect.anchorMax != new Vector2(0f, 1f) || rect.pivot != new Vector2(0f, 1f))
                    continue;
                if (!_designPositions.ContainsKey(rect))
                    _designPositions[rect] = rect.anchoredPosition;
                rect.anchoredPosition = _designPositions[rect] + offset;
            }
        }
    }
}
