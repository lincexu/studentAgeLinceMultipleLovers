using System;
using System.IO;
using BepInEx;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LinceMultipleLovers
{
    public sealed class AboutPanelController : MonoBehaviour
    {
        private const float Width = 1920f;
        private const float Height = 1080f;
        private const string Github = "https://github.com/lincexu/studentAgeLinceMultipleLovers";
        private const string Bilibili = "https://www.bilibili.com/video/BV157fAByEsr";
        private const string Heybox = "https://xiaoheihe.cn/app/user/profile/47583706";
        private readonly Color _paper = new Color32(246, 239, 220, 255);
        private readonly Color _ink = new Color32(74, 53, 35, 255);
        private readonly Color _orange = new Color32(218, 133, 45, 255);
        private GameObject _canvas;
        private GameObject _panel;
        private Image _mainMenuButton;
        private Font _font;

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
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
            bool show = Game.IsMenuOpened();
            if (_mainMenuButton != null)
                _mainMenuButton.gameObject.SetActive(show && _panel == null);
        }

        public void Open()
        {
            if (_panel != null) Destroy(_panel);
            _panel = BuildPanel();
            if (_mainMenuButton != null) _mainMenuButton.gameObject.SetActive(false);
        }

        public void Close()
        {
            if (_panel != null) Destroy(_panel);
            _panel = null;
            if (_mainMenuButton != null) _mainMenuButton.gameObject.SetActive(Game.IsMenuOpened());
        }

        private void BuildCanvas()
        {
            if (_canvas != null) return;
            _canvas = new GameObject("LinceMultipleLovers.AboutCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_canvas);
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30600;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _mainMenuButton = MakeButton("About.MainMenuButton", _canvas.transform, "关于群芳", new Vector2(730f, 440f), new Vector2(180f, 58f), _orange, Open);
            _mainMenuButton.gameObject.SetActive(false);
        }

        private GameObject BuildPanel()
        {
            var root = new GameObject("About.Panel", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            Stretch(root.GetComponent<RectTransform>());
            var veil = MakeImage("About.Veil", root.transform, new Color(0f, 0f, 0f, .58f));
            Stretch(veil.rectTransform);
            var card = MakeImage("About.Card", root.transform, _paper);
            SetRect(card.rectTransform, Vector2.zero, new Vector2(1180f, 800f));
            MakeText(card.transform, "关于群芳", 34, _ink, TextAnchor.MiddleCenter, new Vector2(0f, 350f), new Vector2(1080f, 58f));
            MakeText(card.transform, "群芳独揽，烟霞遍涉——更多恋人 · v" + PluginInfo.PLUGIN_VERSION, 18, new Color32(126, 101, 75, 255), TextAnchor.MiddleCenter, new Vector2(0f, 302f), new Vector2(1080f, 34f));
            MakeText(card.transform, "Powered By LINCE", 20, _ink, TextAnchor.MiddleCenter, new Vector2(0f, 250f), new Vector2(1080f, 38f));
            MakeText(card.transform, "本次更新内容", 22, _orange, TextAnchor.MiddleLeft, new Vector2(0f, 190f), new Vector2(1000f, 36f));

            var viewport = MakeImage("About.Viewport", card.transform, new Color32(255, 249, 235, 255));
            SetRect(viewport.rectTransform, new Vector2(0f, -30f), new Vector2(1000f, 350f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var contentObject = new GameObject("About.Readme", typeof(RectTransform), typeof(TextMeshProUGUI));
            contentObject.transform.SetParent(viewport.transform, false);
            var content = contentObject.GetComponent<TextMeshProUGUI>();
            content.font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Length > 0 ? Resources.FindObjectsOfTypeAll<TMP_FontAsset>()[0] : null;
            content.fontSize = 18;
            content.color = _ink;
            content.text = ReadChanges();
            content.alignment = TextAlignmentOptions.TopLeft;
            content.enableWordWrapping = true;
            content.richText = false;
            content.rectTransform.anchorMin = new Vector2(0f, 1f);
            content.rectTransform.anchorMax = new Vector2(1f, 1f);
            content.rectTransform.pivot = new Vector2(.5f, 1f);
            content.rectTransform.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            content.rectTransform.sizeDelta = new Vector2(-36f, Mathf.Max(350f, content.preferredHeight + 24f));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content.rectTransform;
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            AddLink(card.transform, "github.png", "GitHub", Github, new Vector2(-300f, -285f));
            AddLink(card.transform, "bilibili.png", "哔哩哔哩", Bilibili, new Vector2(0f, -285f));
            AddLink(card.transform, "heybox.png", "小黑盒", Heybox, new Vector2(300f, -285f));
            var close = MakeButton("About.Close", card.transform, "返回游戏", new Vector2(0f, -355f), new Vector2(220f, 54f), _orange, Close);
            return root;
        }

        private void AddLink(Transform parent, string fileName, string label, string url, Vector2 position)
        {
            var button = new GameObject("About.Link." + label, typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(parent, false);
            SetRect(button.GetComponent<RectTransform>(), position, new Vector2(150f, 100f));
            var image = button.GetComponent<Image>();
            image.sprite = LoadSprite(fileName);
            image.preserveAspect = true;
            var component = button.GetComponent<Button>();
            component.targetGraphic = image;
            component.onClick.AddListener(() => Application.OpenURL(url));
            MakeText(button.transform, label, 14, _ink, TextAnchor.MiddleCenter, new Vector2(0f, -55f), new Vector2(150f, 24f));
        }

        private Sprite LoadSprite(string fileName)
        {
            string path = Path.Combine(Paths.GameRootPath, "old", "linceMultipleLovers", "resources", fileName);
            if (!File.Exists(path)) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            UnityEngine.ImageConversion.LoadImage(texture, File.ReadAllBytes(path));
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f));
        }

        private string ReadChanges()
        {
            string[] candidates =
            {
                Path.Combine(Paths.GameRootPath, "readme.md"),
                Path.Combine(Paths.GameRootPath, "..", "..", "workshop", "content", "1991040", "3664637444", "plugins", "README.md")
            };
            foreach (var path in candidates)
                if (File.Exists(path)) return File.ReadAllText(path);
            return "v1.0.1\n\n- 新增游戏内配置页面和快捷键设置。\n- 新增活跃恋人切换与角色头像选择。\n- 新增 REDATING 命令重置恋爱活动冷却。\n- 优化 UI 布局、配色、返回游戏和关于群芳页面。\n\n未找到工坊 readme.md，当前显示内置更新摘要。";
        }

        private Image MakeImage(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private Text MakeText(Transform parent, string value, int size, Color color, TextAnchor anchor, Vector2 position, Vector2 dimensions)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            SetRect(text.rectTransform, position, dimensions);
            return text;
        }

        private Image MakeButton(string name, Transform parent, string caption, Vector2 position, Vector2 size, Color color, UnityAction action)
        {
            var image = MakeImage(name, parent, color);
            SetRect(image.rectTransform, position, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            MakeText(image.transform, caption, 17, _ink, TextAnchor.MiddleCenter, Vector2.zero, size);
            return image;
        }

        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size) { rect.anchorMin = new Vector2(.5f, .5f); rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        private void OnDestroy() { if (_canvas != null) Destroy(_canvas); }
    }
}
