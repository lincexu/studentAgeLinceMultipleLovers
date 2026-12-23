using System.IO;
using BepInEx;
using Sdk;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using View.Main;

namespace LinceMultipleLovers
{
    public sealed class AboutPanelController : MonoBehaviour
    {
        private const float Width = 1920f;
        private const float Height = 1080f;
        private const string Github = "https://github.com/lincexu/studentAgeLinceMultipleLovers";
        private const string Bilibili = "https://www.bilibili.com/video/BV157fAByEsr";
        private const string Heybox = "https://xiaoheihe.cn/app/user/profile/47583706";

        private static readonly Color Paper = new Color32(247, 241, 226, 255);
        private static readonly Color CardBorder = new Color32(214, 194, 160, 255);
        private static readonly Color InnerBg = new Color32(255, 251, 242, 255);
        private static readonly Color Ink = new Color32(70, 50, 34, 255);
        private static readonly Color Muted = new Color32(133, 106, 78, 255);
        private static readonly Color CreamWhite = new Color32(255, 253, 248, 255);
        private static readonly Color Accent = new Color32(217, 126, 36, 255);
        private static readonly Color AccentHover = new Color32(234, 148, 58, 255);
        private static readonly Color AccentPress = new Color32(186, 98, 24, 255);
        private static readonly Color SecondaryBg = new Color32(237, 224, 198, 255);
        private static readonly Color SecondaryHover = new Color32(227, 209, 175, 255);

        private static bool _isOpen;
        private static int _escConsumedFrame = -1;

        internal static bool IsOpen => _isOpen;
        internal static bool ConsumedEscThisFrame => _escConsumedFrame == Time.frameCount;

        private GameObject? _canvas;
        private GameObject? _panel;
        private Graphic? _mainMenuButton;
        private TMP_Text? _mainMenuButtonLabel;
        private TMP_FontAsset? _font;
        private readonly Vector3[] _cornerBuffer = new Vector3[4];

        private void Awake()
        {
            _font = FindFont();
        }

        private void Start()
        {
            BuildCanvas();
            if (!ModConfig.AboutShown.Value)
            {
                ModConfig.AboutShown.Value = true;
                ModConfig.Save();
                StartCoroutine(OpenWhenMenuReady());
            }
        }

        private System.Collections.IEnumerator OpenWhenMenuReady()
        {
            for (int i = 0; i < 180; i++)
            {
                if (Game.IsMenuOpened()) { Open(); yield break; }
                yield return null;
            }
        }

        private void Update()
        {
            if (_panel != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _escConsumedFrame = Time.frameCount;
                Close(Key.Escape);
            }

            bool show = ShouldShowMenuButton();
            if (_mainMenuButton != null)
            {
                if (show)
                {
                    EnsureChineseFont();
                    PositionMainMenuButton();
                }
                if (_mainMenuButton.gameObject.activeSelf != show)
                    _mainMenuButton.gameObject.SetActive(show);
            }
        }

        public void Open()
        {
            if (_canvas == null) BuildCanvas();
            EnsureChineseFont();
            if (_panel != null) Destroy(_panel);
            _panel = BuildPanel();
            _isOpen = true;
            ReferenceConfigPanelController.OnModalOpened();
            if (_mainMenuButton != null) _mainMenuButton.gameObject.SetActive(false);
        }

        public void Close()
        {
            Close(Key.None);
        }

        private void Close(Key closingKey)
        {
            bool wasOpen = _panel != null || _isOpen;
            if (_panel != null) Destroy(_panel);
            _panel = null;
            _isOpen = false;
            if (wasOpen)
                ReferenceConfigPanelController.OnModalClosed(closingKey);
            if (_mainMenuButton != null)
            {
                bool show = ShouldShowMenuButton();
                if (show)
                {
                    EnsureChineseFont();
                    PositionMainMenuButton();
                }
                _mainMenuButton.gameObject.SetActive(show);
            }
        }

        private void PositionMainMenuButton()
        {
            if (_mainMenuButton == null || _canvas == null)
                return;

            var btnRect = _mainMenuButton.rectTransform;
            btnRect.anchorMin = new Vector2(1f, 1f);
            btnRect.anchorMax = new Vector2(1f, 1f);
            btnRect.pivot = new Vector2(1f, 1f);

            try
            {
                var entryView = UIMgr.GetOpeningView<EntryView>();
                var canvasRect = _canvas.transform as RectTransform;
                if (entryView != null && entryView.group_top != null && canvasRect != null)
                {
                    var gameCanvas = UIMgr.Canvas;
                    var cam = (gameCanvas != null && gameCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                        ? gameCanvas.worldCamera
                        : null;

                    float minY = float.MaxValue;
                    float maxX = float.MinValue;
                    bool found = false;

                    void Accumulate(RectTransform? rt)
                    {
                        if (rt == null || !rt.gameObject.activeInHierarchy)
                            return;
                        rt.GetWorldCorners(_cornerBuffer);
                        for (int i = 0; i < 4; i++)
                        {
                            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, _cornerBuffer[i]);
                            if (sp.y < minY) minY = sp.y;
                            if (sp.x > maxX) maxX = sp.x;
                            found = true;
                        }
                    }

                    Accumulate(entryView.group_top);
                    var graphics = entryView.group_top.GetComponentsInChildren<Graphic>(false);
                    for (int i = 0; i < graphics.Length; i++)
                    {
                        if (graphics[i] != null)
                            Accumulate(graphics[i].rectTransform);
                    }

                    if (found &&
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(maxX, minY), null, out var localPoint))
                    {
                        Rect r = canvasRect.rect;
                        float xFromRight = Mathf.Min(localPoint.x - r.xMax, -16f);
                        float yFromTop = localPoint.y - r.yMax - 14f;
                        btnRect.anchoredPosition = new Vector2(xFromRight, yFromTop);
                        return;
                    }
                }
            }
            catch
            {
                // 回退到固定安全偏移
            }

            btnRect.anchoredPosition = new Vector2(-28f, -184f);
        }

        private bool ShouldShowMenuButton()
        {
            if (_panel != null || ReferenceConfigPanelController.IsOpen)
                return false;

            try
            {
                if (!Game.IsMenuOpened())
                    return false;
                return UIMgr.GetTopView() is EntryView;
            }
            catch
            {
                return false;
            }
        }

        private void EnsureChineseFont()
        {
            if (!IsPreferredFont(_font))
            {
                var found = FindFont();
                if (found != null)
                    _font = found;
            }

            if (_mainMenuButtonLabel != null && _font != null && _mainMenuButtonLabel.font != _font)
                _mainMenuButtonLabel.font = _font;
        }

        private void BuildCanvas()
        {
            if (_canvas != null) return;
            _canvas = new GameObject("LinceMultipleLovers.AboutCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_canvas);

            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30600;

            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // 贴右上角锚点，运行时动态对齐至 Esc 菜单右上角原生功能图标栏正下方一行，适配各种分辨率与宽高比
            _mainMenuButton = MakeRoundedButton("About.MainMenuButton", _canvas.transform, "关于群芳",
                Vector2.zero, new Vector2(152f, 44f), Accent, AccentHover, CreamWhite, Open, 12f, 16f, out _mainMenuButtonLabel);
            var btnRect = _mainMenuButton.rectTransform;
            btnRect.anchorMin = new Vector2(1f, 1f);
            btnRect.anchorMax = new Vector2(1f, 1f);
            btnRect.pivot = new Vector2(1f, 1f);
            btnRect.anchoredPosition = new Vector2(-28f, -184f);
            _mainMenuButton.gameObject.SetActive(false);
        }

        private GameObject BuildPanel()
        {
            var root = new GameObject("About.Panel", typeof(RectTransform));
            root.transform.SetParent(_canvas!.transform, false);
            Stretch(root.GetComponent<RectTransform>());

            var veil = MakeRoundedBox("About.Veil", root.transform, new Color32(34, 24, 18, 178), Vector2.zero, new Vector2(Width, Height), 0f, true);
            Stretch(veil.rectTransform);
            var veilBtn = veil.gameObject.AddComponent<Button>();
            veilBtn.transition = Selectable.Transition.None;
            veilBtn.onClick.AddListener(Close);

            MakeRoundedBox("About.CardBorder", root.transform, CardBorder, Vector2.zero, new Vector2(1144f, 784f), 26f, false);
            var card = MakeRoundedBox("About.Card", root.transform, Paper, Vector2.zero, new Vector2(1140f, 780f), 24f, true);

            MakeTmp(card.transform, "关于群芳", 34f, Ink, TextAlignmentOptions.Center, new Vector2(0f, 336f), new Vector2(1040f, 52f));
            MakeTmp(card.transform, "群芳独揽，烟霞遍涉 · 更多恋人 v" + PluginInfo.PLUGIN_VERSION, 17f, Muted, TextAlignmentOptions.Center, new Vector2(0f, 290f), new Vector2(1040f, 32f));
            MakeTmp(card.transform, "更新说明", 21f, Accent, TextAlignmentOptions.Left, new Vector2(0f, 240f), new Vector2(980f, 34f));

            var viewport = MakeRoundedBox("About.Viewport", card.transform, InnerBg, new Vector2(0f, 16f), new Vector2(980f, 390f), 16f, true);
            viewport.gameObject.AddComponent<RectMask2D>();

            var contentObject = new GameObject("About.Readme", typeof(RectTransform), typeof(TextMeshProUGUI));
            contentObject.transform.SetParent(viewport.transform, false);
            var content = contentObject.GetComponent<TextMeshProUGUI>();
            if (_font != null) content.font = _font;
            content.fontSize = 17f;
            content.color = Ink;
            content.text = ReadChanges();
            content.alignment = TextAlignmentOptions.TopLeft;
            content.enableWordWrapping = true;
            content.richText = false;
            content.margin = new Vector4(22f, 18f, 22f, 18f);
            content.rectTransform.anchorMin = new Vector2(0f, 1f);
            content.rectTransform.anchorMax = new Vector2(1f, 1f);
            content.rectTransform.pivot = new Vector2(0.5f, 1f);
            content.rectTransform.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            content.rectTransform.sizeDelta = new Vector2(0f, Mathf.Max(390f, content.preferredHeight + 36f));

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content.rectTransform;
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            AddLink(card.transform, "github.png", "GitHub 仓库", Github, new Vector2(-280f, -246f));
            AddLink(card.transform, "bilibili.png", "哔哩哔哩教程", Bilibili, new Vector2(0f, -246f));
            AddLink(card.transform, "heybox.png", "小黑盒主页", Heybox, new Vector2(280f, -246f));

            MakeRoundedButton("About.Close", card.transform, "返回游戏",
                new Vector2(0f, -330f), new Vector2(230f, 52f), Accent, AccentHover, CreamWhite, Close, 16f);
            return root;
        }

        private void AddLink(Transform parent, string fileName, string label, string url, Vector2 position)
        {
            var sprite = LoadSprite(fileName);
            if (sprite != null)
            {
                var button = new GameObject("About.Link." + label, typeof(RectTransform), typeof(Image), typeof(Button));
                button.transform.SetParent(parent, false);
                SetRect(button.GetComponent<RectTransform>(), position, new Vector2(160f, 76f));
                var image = button.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                var component = button.GetComponent<Button>();
                component.targetGraphic = image;
                component.onClick.AddListener(() => Application.OpenURL(url));
                MakeTmp(button.transform, label, 14f, Ink, TextAlignmentOptions.Center, new Vector2(0f, -46f), new Vector2(180f, 24f));
                return;
            }

            // 缺失 PNG 图标时降级为圆角文字按钮，避免显示空白方块
            MakeRoundedButton("About.Link." + label, parent, label,
                position, new Vector2(210f, 48f), SecondaryBg, SecondaryHover, Ink, () => Application.OpenURL(url), 14f);
        }

        private static Sprite? LoadSprite(string fileName)
        {
            string? pluginDir = Path.GetDirectoryName(typeof(LinceMultipleLoversPlugin).Assembly.Location);
            string[] candidates =
            {
                pluginDir != null ? Path.Combine(pluginDir, "resources", fileName) : string.Empty,
                Path.Combine(Paths.GameRootPath, "old", "linceMultipleLovers", "resources", fileName)
            };

            foreach (string path in candidates)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    UnityEngine.ImageConversion.LoadImage(texture, File.ReadAllBytes(path));
                    return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
            }
            return null;
        }

        private static string ReadChanges()
        {
            string? pluginDir = Path.GetDirectoryName(typeof(LinceMultipleLoversPlugin).Assembly.Location);
            string[] candidates =
            {
                pluginDir != null ? Path.Combine(pluginDir, "README.md") : string.Empty,
                Path.Combine(Paths.GameRootPath, "readme.md"),
                Path.Combine(Paths.GameRootPath, "..", "..", "workshop", "content", "1991040", "3664637444", "plugins", "README.md")
            };

            foreach (var path in candidates)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    return File.ReadAllText(path);
            }

            return "v1.1.1\n\n" +
                   "- 修复快捷社交与地图交互中多恋人「话题」串台、跨档残留及读档后已聊话题重置为可用的问题。\n" +
                   "- 修复 Esc 暂停菜单右上角「关于群芳」按钮遮挡原版图标、穿透子界面/F7 面板及中文字体延迟刷新问题。\n" +
                   "- 修复 RelationData.IsMatchRelationType 关系类型 520 仅校验单个活跃恋人的问题。\n" +
                   "- 新增按剧情角色自动隔离单身判定，免除手动反复开关「主角始终判定为单身」。\n" +
                   "- 修复 RoleMgr.GetRoleName 恋人专属昵称仅对活跃恋人生效的问题，并优化配置页开关分组与联动。\n" +
                   "- 修复恋人生日状态相互串台，并补充全员恋人生日提醒。\n" +
                   "- 修复地图问候丢失、空间感情状态、取消关注按钮及恋人离场约会锁死。\n" +
                   "- 新增各恋人亲密度贡献统计，并在顶部亲密度悬浮框总值下方靠右展示。\n" +
                   "- 重构 F7 配置界面 UI，隔离全局快捷键冲突，修复主菜单打开崩溃及旧输入系统每帧异常。";
        }

        private static bool IsPreferredFont(TMP_FontAsset? font)
        {
            return font != null && (font.name.Contains("SourceHan") || font.name.Contains("Chinese"));
        }

        private static TMP_FontAsset? FindFont()
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (var font in fonts)
                if (IsPreferredFont(font))
                    return font;
            return fonts.Length > 0 ? fonts[0] : null;
        }

        private ReferenceRoundedGraphic MakeRoundedBox(string name, Transform parent, Color color, Vector2 position, Vector2 size, float radius, bool hit)
        {
            var graphic = new GameObject(name, typeof(RectTransform), typeof(ReferenceRoundedGraphic)).GetComponent<ReferenceRoundedGraphic>();
            graphic.transform.SetParent(parent, false);
            graphic.Radius = radius;
            graphic.color = color;
            graphic.raycastTarget = hit;
            SetRect(graphic.rectTransform, position, size);
            return graphic;
        }

        private TMP_Text MakeTmp(Transform parent, string value, float size, Color color, TextAlignmentOptions alignment, Vector2 position, Vector2 dimensions)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            if (_font != null) text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            SetRect(text.rectTransform, position, dimensions);
            return text;
        }

        private ReferenceRoundedGraphic MakeRoundedButton(string name, Transform parent, string caption, Vector2 position, Vector2 size,
            Color normalColor, Color hoverColor, Color textColor, UnityAction action, float radius)
        {
            return MakeRoundedButton(name, parent, caption, position, size, normalColor, hoverColor, textColor, action, radius, 17f, out _);
        }

        private ReferenceRoundedGraphic MakeRoundedButton(string name, Transform parent, string caption, Vector2 position, Vector2 size,
            Color normalColor, Color hoverColor, Color textColor, UnityAction action, float radius, float fontSize, out TMP_Text label)
        {
            var graphic = MakeRoundedBox(name, parent, Color.white, position, size, radius, true);
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = AccentPress;
            colors.selectedColor = normalColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(action);
            label = MakeTmp(graphic.transform, caption, fontSize, textColor, TextAlignmentOptions.Center, Vector2.zero, size);
            return graphic;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void OnDestroy()
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            _panel = null;
            if (wasOpen)
                ReferenceConfigPanelController.OnModalClosed();
            if (_canvas != null) Destroy(_canvas);
        }
    }
}
