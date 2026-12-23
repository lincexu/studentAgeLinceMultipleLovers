using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using Config;
using Sdk;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LinceMultipleLovers
{
    /// <summary>
    /// 独立游戏内配置面板（1920x1080 自适应 Overlay Canvas）。
    /// 修复主菜单未读档时 GetHeadIcon 空引用崩溃问题，优化配色、圆角、开关状态区分、头像原色与多恋人网格排版。
    /// </summary>
    public sealed class ReferenceConfigPanelController : MonoBehaviour
    {
        private const float DesignWidth = 1920f;
        private const float DesignHeight = 1080f;
        private const int SortingOrder = 30500;

        private static ReferenceConfigPanelController? _instance;
        private static bool _configOpen;
        private static bool _capturingKeyStatic;
        private static bool _actionMapSuspended;
        private static bool _releasingInputLock;
        private static int _captureFinishedFrame = -1;
        private static int _escConsumedFrame = -1;

        internal static bool IsOpen => _configOpen;
        internal static bool IsCapturingKey => _capturingKeyStatic;
        internal static bool JustFinishedCaptureThisFrame => _captureFinishedFrame == Time.frameCount;
        internal static bool IsAnyModalOpen => _configOpen || AboutPanelController.IsOpen;
        internal static bool IsGameInputBlocked => IsAnyModalOpen || _releasingInputLock || _escConsumedFrame == Time.frameCount;

        private GameObject? _canvasObject;
        private CanvasGroup? _group;
        private TMP_FontAsset? _font;
        private bool _open;
        private bool _capturingKey;
        private Coroutine? _releaseLockCoroutine;
        private RectTransform? _card;
        private Transform? _activeLoverSection;
        private ScrollRect? _loverScrollRect;
        private float _loverScrollNormalized = 1f;
        private string _loverSignature = string.Empty;
        private Action? _refreshAllowLoveActivityRow;

        // 柔和校园暖纸主题配色
        private static readonly Color BackdropColor = new Color32(34, 24, 18, 178);
        private static readonly Color CardBorder = new Color32(214, 194, 160, 255);
        private static readonly Color Paper = new Color32(247, 241, 226, 255);
        private static readonly Color PanelBg = new Color32(255, 251, 242, 255);
        private static readonly Color PanelBorder = new Color32(230, 216, 188, 255);
        private static readonly Color RowBg = new Color32(251, 245, 230, 255);
        private static readonly Color DividerColor = new Color32(234, 221, 196, 255);

        private static readonly Color Ink = new Color32(70, 50, 34, 255);
        private static readonly Color Muted = new Color32(133, 106, 78, 255);
        private static readonly Color CreamWhite = new Color32(255, 253, 248, 255);

        private static readonly Color Accent = new Color32(217, 126, 36, 255);
        private static readonly Color AccentHover = new Color32(234, 148, 58, 255);
        private static readonly Color AccentPress = new Color32(186, 98, 24, 255);
        private static readonly Color AccentSoft = new Color32(248, 228, 190, 255);

        private static readonly Color OffBg = new Color32(226, 214, 190, 255);
        private static readonly Color OffHover = new Color32(214, 199, 170, 255);
        private static readonly Color OffPress = new Color32(198, 181, 149, 255);
        private static readonly Color OffText = new Color32(108, 86, 65, 255);

        private static readonly Color SecondaryBg = new Color32(237, 224, 198, 255);
        private static readonly Color SecondaryHover = new Color32(227, 209, 175, 255);
        private static readonly Color SecondaryPress = new Color32(210, 189, 150, 255);

        private void Awake()
        {
            _instance = this;
            _font = FindFont();
        }

        private void Update()
        {
            if (_open && !_capturingKey && !AboutPanelController.IsOpen && !AboutPanelController.ConsumedEscThisFrame &&
                _escConsumedFrame != Time.frameCount &&
                Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _escConsumedFrame = Time.frameCount;
                Hide(Key.Escape);
                return;
            }

            if (_open && _card != null)
            {
                string signature = GetLoverSignature();
                if (signature != _loverSignature)
                    BuildActiveLoverSection(_card);
            }
        }

        public void Toggle()
        {
            Toggle(Key.None);
        }

        public void Toggle(Key triggerKey)
        {
            if (_canvasObject == null)
                Build();

            if (_canvasObject == null)
                return;

            if (_open)
            {
                Hide(triggerKey);
                return;
            }

            _open = true;
            _configOpen = true;
            OnModalOpened();
            _canvasObject.SetActive(true);
            _refreshAllowLoveActivityRow?.Invoke();
            if (_card != null)
            {
                string signature = GetLoverSignature();
                if (signature != _loverSignature)
                    BuildActiveLoverSection(_card);
            }
            Canvas.ForceUpdateCanvases();
        }

        public void Hide()
        {
            Hide(Key.None);
        }

        public void Hide(Key closingKey)
        {
            bool wasOpen = _open;
            _capturingKey = false;
            _capturingKeyStatic = false;
            _open = false;
            _configOpen = false;
            if (_canvasObject != null)
                _canvasObject.SetActive(false);

            if (wasOpen)
                OnModalClosed(closingKey);
        }

        internal static void OnModalOpened()
        {
            if (_instance != null && _instance._releaseLockCoroutine != null)
            {
                _instance.StopCoroutine(_instance._releaseLockCoroutine);
                _instance._releaseLockCoroutine = null;
            }
            _releasingInputLock = false;

            if (!_actionMapSuspended && !IsGameConsoleOpen())
            {
                try
                {
                    Control.ToggleActionMap(false);
                    _actionMapSuspended = true;
                }
                catch { }
            }
        }

        internal static void OnModalClosed(Key closingKey = Key.None)
        {
            if (IsAnyModalOpen)
                return;

            if (_instance != null && _instance.isActiveAndEnabled)
            {
                if (_instance._releaseLockCoroutine != null)
                    _instance.StopCoroutine(_instance._releaseLockCoroutine);
                _instance._releaseLockCoroutine = _instance.StartCoroutine(_instance.ReleaseInputLockAfterKeyUp(closingKey));
            }
            else
            {
                RestoreGameInputImmediate();
            }
        }

        private IEnumerator ReleaseInputLockAfterKeyUp(Key closingKey)
        {
            _releasingInputLock = true;
            // 等待至少 1 帧并等待关闭按键松开，避免游戏在 Canceled(松键) 阶段误触发 Esc/Tab/1/2 等原版快捷键
            yield return null;
            int guardFrames = 0;
            while (closingKey != Key.None && guardFrames < 45 && Keyboard.current != null)
            {
                bool pressed = false;
                try { pressed = Keyboard.current[closingKey].isPressed; }
                catch { break; }
                if (!pressed)
                    break;
                guardFrames++;
                yield return null;
            }
            if (closingKey != Key.None)
                yield return null;

            _releaseLockCoroutine = null;
            if (!IsAnyModalOpen)
                RestoreGameInputImmediate();
        }

        private static void RestoreGameInputImmediate()
        {
            _releasingInputLock = false;
            if (_actionMapSuspended)
            {
                _actionMapSuspended = false;
                if (!IsGameConsoleOpen())
                {
                    try { Control.ToggleActionMap(true); }
                    catch { }
                }
            }
        }

        private static bool IsGameConsoleOpen()
        {
            try { return DebugMgr.IsShowing(); }
            catch { return false; }
        }

        private void Build()
        {
            if (!IsPreferredFont(_font))
            {
                var found = FindFont();
                if (found != null)
                    _font = found;
            }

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

            // 点击半透明遮罩关闭面板
            var backdrop = Box("Settings.Background", root, 0f, 0f, DesignWidth, DesignHeight, BackdropColor, true, 0f);
            var backdropBtn = backdrop.gameObject.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(Hide);

            // 卡片外边框 + 主面板（拦截点击，避免穿透到遮罩）
            Box("Settings.CardBorder", root, 278f, 118f, 1364f, 844f, CardBorder, false, 26f);
            var card = Box("Settings.Card", root, 280f, 120f, 1360f, 840f, Paper, true, 24f);
            _card = card.rectTransform;

            // 顶部标题区
            Label("Settings.Title", _card, "群芳 · 多恋人配置", 44f, 24f, 1272f, 48f, 34f, Ink, TextAlignmentOptions.Center);
            var badge = Box("Settings.VersionBadge", _card, 1210f, 32f, 106f, 32f, SecondaryBg, false, 16f);
            Label("Settings.VersionText", badge.rectTransform, "v" + PluginInfo.PLUGIN_VERSION, 0f, 0f, 106f, 32f, 15f, Muted, TextAlignmentOptions.Center);
            Label("Settings.Subtitle", _card, "所有开关修改后实时生效并自动保存至 cfg 配置文件", 44f, 76f, 1272f, 26f, 16f, Muted, TextAlignmentOptions.Center);
            Box("Settings.HeaderDivider", _card, 44f, 114f, 1272f, 2f, DividerColor, false, 1f);

            // 左栏：核心功能 + 特殊结局/调试分组
            Box("Settings.GeneralBorder", _card, 43f, 131f, 624f, 604f, PanelBorder, false, 19f);
            Box("Settings.GeneralPanel", _card, 44f, 132f, 622f, 602f, PanelBg, false, 18f);

            // 分组 1：核心功能（日常推荐保持）
            Box("Settings.CoreAccent", _card, 62f, 154f, 5f, 22f, Accent, false, 3f);
            Label("Settings.CoreTitle", _card, "核心功能", 76f, 148f, 240f, 34f, 21f, Accent, TextAlignmentOptions.Left);
            Label("Settings.CoreHint", _card, "日常多恋人游玩主要设置", 320f, 155f, 322f, 22f, 13f, Muted, TextAlignmentOptions.Right);

            AddToggle(_card, "启用多恋人功能", "总开关，允许同时拥有多个恋人", ModConfig.EnableMultipleLovers, 68f, 190f, 574f, 66f);
            AddToggle(_card, "绕过单身检查", "允许继续告白，并按当前剧情角色自动隔离单身判定", ModConfig.BypassSingleCheck, 68f, 266f, 574f, 66f);
            AddToggle(_card, "锁定当前恋人", "固定约会与毕业陪伴对象，不被地图交互切走", ModConfig.LockLoverId, 68f, 342f, 574f, 66f);

            // 分组分隔线
            Box("Settings.LeftDivider", _card, 68f, 424f, 574f, 2f, DividerColor, false, 1f);

            // 分组 2：特殊结局 / 调试（日常建议全部关闭）
            Box("Settings.SpecialAccent", _card, 62f, 442f, 5f, 22f, Muted, false, 3f);
            Label("Settings.SpecialTitle", _card, "特殊结局 / 调试", 76f, 436f, 260f, 34f, 20f, Ink, TextAlignmentOptions.Left);
            Label("Settings.SpecialHint", _card, "仅刷单身/相亲结局用 · 日常建议全关", 320f, 443f, 322f, 22f, 13f, Muted, TextAlignmentOptions.Right);

            AddToggle(_card, "主角始终判定为单身", "全局强制按单身判定（含毕业单身/催婚结局）", ModConfig.AlwaysSingleCheck, 68f, 478f, 574f, 66f,
                onChanged: () => _refreshAllowLoveActivityRow?.Invoke());
            AddDependentToggle(_card, "允许恋爱活动",
                "强制单身期间豁免 5 项恋爱约会行动解锁",
                "仅开启「主角始终判定为单身」时生效",
                ModConfig.AllowLoveActivity,
                () => ModConfig.AlwaysSingleCheck.Value,
                68f, 554f, 574f, 66f,
                out _refreshAllowLoveActivityRow);
            AddToggle(_card, "强制无恋爱经历", "条件 [11,3] 判真，用于毕业刷冯馨月/涂嘉城相亲", ModConfig.ForceNoLoveHistory, 68f, 630f, 574f, 66f);

            // 右栏：调试设置 + 快捷键 + 活跃恋人
            Box("Settings.DebugBorder", _card, 693f, 131f, 624f, 604f, PanelBorder, false, 19f);
            Box("Settings.DebugPanel", _card, 694f, 132f, 622f, 602f, PanelBg, false, 18f);
            Box("Settings.DebugAccent", _card, 712f, 152f, 5f, 24f, Accent, false, 3f);
            Label("Settings.Debug", _card, "调试与快捷键", 726f, 146f, 560f, 34f, 22f, Accent, TextAlignmentOptions.Left);

            AddToggle(_card, "启用调试日志", "在 BepInEx 日志中输出多恋人补丁详情", ModConfig.DebugMode, 718f, 188f, 574f, 62f);

            // 快捷键行（左右对齐，与提示文案一致）
            var hotkeyRow = Box("Settings.HotkeyRow", _card, 718f, 260f, 574f, 62f, RowBg, false, 12f).rectTransform;
            Label("Settings.HotkeyLabel", hotkeyRow, "配置界面快捷键", 18f, 8f, 340f, 24f, 18f, Ink, TextAlignmentOptions.Left);
            Label("Settings.HotkeyHint", hotkeyRow, "点击右侧按钮后按任意键重新绑定", 18f, 34f, 340f, 20f, 13f, Muted, TextAlignmentOptions.Left);
            var hotkeyBtn = StyledButton("Settings.Hotkey", hotkeyRow, ModConfig.ConfigUiHotkey.Value.MainKey.ToString(),
                384f, 11f, 172f, 40f, Accent, AccentHover, AccentPress, CreamWhite, 18f, 12f);
            hotkeyBtn.onClick.AddListener(() =>
            {
                if (!_capturingKey)
                    StartCoroutine(CaptureHotkey(hotkeyBtn));
            });

            Box("Settings.RightDivider", _card, 718f, 330f, 574f, 2f, DividerColor, false, 1f);
            Box("Settings.LoverAccent", _card, 712f, 346f, 5f, 24f, Accent, false, 3f);
            Label("Settings.ActiveSectionTitle", _card, "活跃恋人切换", 726f, 340f, 220f, 34f, 22f, Accent, TextAlignmentOptions.Left);

            // 活跃恋人区（带异常保护，任何情况不会阻断底部按钮构建）
            BuildActiveLoverSection(_card);

            // 底部三段栏：关于群芳 | 返回游戏 | 快捷键提示
            var aboutBtn = StyledButton("Settings.About", _card, "关于群芳",
                44f, 756f, 180f, 50f, SecondaryBg, SecondaryHover, SecondaryPress, Ink, 18f, 14f);
            aboutBtn.onClick.AddListener(DebugCommands.OpenAbout);

            var closeBtn = StyledButton("Settings.Close", _card, "返回游戏",
                560f, 754f, 240f, 54f, Accent, AccentHover, AccentPress, CreamWhite, 20f, 16f);
            closeBtn.onClick.AddListener(Hide);

            Label("Settings.Footer", _card, "按 Esc 或快捷键关闭 · 控制台输入 LINCE HELP 查看命令",
                830f, 768f, 486f, 28f, 14f, Muted, TextAlignmentOptions.Right);

            _group = _canvasObject.AddComponent<CanvasGroup>();
            _group.alpha = 1f;
            _group.interactable = true;
            _group.blocksRaycasts = true;
            _canvasObject.SetActive(false);
            LinceMultipleLoversPlugin.Log.LogInfo("配置面板已创建: 1920x1080, sortingOrder=30500");
        }

        private void BuildActiveLoverSection(RectTransform card)
        {
            if (_loverScrollRect != null)
                _loverScrollNormalized = _loverScrollRect.verticalNormalizedPosition;
            _loverScrollRect = null;

            if (_activeLoverSection != null)
                Destroy(_activeLoverSection.gameObject);

            // 去掉顶部重复的活跃恋人横幅，仅保留一行简洁说明并将下方 574x324 留给大头像网格
            _activeLoverSection = Rect("Settings.ActiveLoverSection", card, 718f, 340f, 574f, 386f);
            _loverSignature = GetLoverSignature();

            try
            {
                bool saveLoaded = IsSaveLoaded();
                if (!saveLoaded)
                {
                    var emptyCard = Box("Settings.NoSaveCard", _activeLoverSection, 0f, 48f, 574f, 128f, RowBg, false, 14f);
                    Label("Settings.NoSaveTitle", emptyCard.rectTransform, "尚未载入游戏存档", 24f, 30f, 526f, 30f, 19f, Ink, TextAlignmentOptions.Center);
                    Label("Settings.NoSaveHint", emptyCard.rectTransform, "进入存档后可在此直接点击恋人头像切换当前活跃恋人", 24f, 68f, 526f, 26f, 14f, Muted, TextAlignmentOptions.Center);
                    return;
                }

                var loverIds = DebugCommands.GetAllLoverIds();
                if (loverIds.Count == 0)
                {
                    var emptyCard = Box("Settings.NoLoverCard", _activeLoverSection, 0f, 48f, 574f, 128f, RowBg, false, 14f);
                    Label("Settings.NoLoverTitle", emptyCard.rectTransform, "当前存档暂无恋人", 24f, 30f, 526f, 30f, 19f, Ink, TextAlignmentOptions.Center);
                    Label("Settings.NoLoverHint", emptyCard.rectTransform, "向心仪角色告白成功后，恋人头像将自动显示在这里", 24f, 68f, 526f, 26f, 14f, Muted, TextAlignmentOptions.Center);
                    return;
                }

                int activeId = DebugCommands.GetActiveLoverId();
                if (!loverIds.Contains(activeId))
                    activeId = loverIds[0];

                // 三列大头像卡片：6 人以内 3x2 同屏展示无需翻页；超过 6 人自动开启滚轮与右侧滚动条
                const int cols = 3;
                const float viewportTop = 62f;
                const float viewportHeight = 324f;
                const float cellH = 157f;
                const float gapY = 10f;

                int totalRows = (loverIds.Count + cols - 1) / cols;
                bool needsScroll = totalRows > 2;

                // 与左侧「活跃恋人切换」同行右对齐的精简摘要 + 标题下方一行说明
                string summary = needsScroll
                    ? $"当前：{GetRoleName(activeId)} · 共 {loverIds.Count} 位（滚轮翻页）"
                    : $"当前：{GetRoleName(activeId)} · 共 {loverIds.Count} 位";
                Label("Settings.ActiveSummary", _activeLoverSection, summary, 200f, 5f, 374f, 26f, 14f, Muted, TextAlignmentOptions.Right);
                Label("Settings.ActiveHint", _activeLoverSection, "约会行动默认邀约对象 · 点击下方头像即时切换", 8f, 35f, 566f, 22f, 13f, Muted, TextAlignmentOptions.Left);

                float viewportWidth = needsScroll ? 556f : 574f;
                float gapX = needsScroll ? 11f : 14f;
                float cellW = Mathf.Floor((viewportWidth - gapX * (cols - 1)) / cols);
                float contentHeight = Mathf.Max(viewportHeight, totalRows * cellH + Mathf.Max(0, totalRows - 1) * gapY);

                var viewport = Rect("Settings.LoverViewport", _activeLoverSection, 0f, viewportTop, viewportWidth, viewportHeight);
                viewport.gameObject.AddComponent<RectMask2D>();
                var viewportHit = viewport.gameObject.AddComponent<Image>();
                viewportHit.color = new Color(0f, 0f, 0f, 0f);
                viewportHit.raycastTarget = true;

                var content = Rect("Settings.LoverGridContent", viewport, 0f, 0f, viewportWidth, contentHeight);

                const float frameSize = 120f;
                for (int index = 0; index < loverIds.Count; index++)
                {
                    int loverId = loverIds[index];
                    bool isSelected = loverId == activeId;
                    int col = index % cols;
                    int row = index / cols;
                    float x = col * (cellW + gapX);
                    float y = row * (cellH + gapY);

                    Color itemBg = isSelected ? AccentSoft : RowBg;
                    Color itemHover = isSelected ? AccentSoft : SecondaryBg;
                    Color frameColor = isSelected ? Accent : PanelBorder;

                    // 按钮挂在外框而不是头像本身，避免 ColorBlock 把头像染黄
                    var cardGraphic = Box("Settings.LoverCard." + loverId, content, x, y, cellW, cellH, Color.white, true, 16f);
                    var btn = cardGraphic.gameObject.AddComponent<Button>();
                    btn.targetGraphic = cardGraphic;
                    var cb = btn.colors;
                    cb.normalColor = itemBg;
                    cb.highlightedColor = itemHover;
                    cb.pressedColor = SecondaryPress;
                    cb.selectedColor = itemBg;
                    cb.fadeDuration = 0.08f;
                    btn.colors = cb;
                    btn.onClick.AddListener(() => SelectActiveLover(loverId));

                    // 居中大头像（120x120 边框，内含约 112x112 清晰原色立绘）
                    float frameX = (cellW - frameSize) * 0.5f;
                    var avatarFrame = Box("Settings.LoverFrame." + loverId, cardGraphic.rectTransform, frameX, 6f, frameSize, frameSize, frameColor, false, 18f);
                    float border = isSelected ? 3.5f : 2f;
                    float innerSize = frameSize - border * 2f;
                    var avatarInner = Box("Settings.LoverBg." + loverId, avatarFrame.rectTransform, border, border, innerSize, innerSize, PanelBg, false, 15f);
                    CreateAvatarImage("Settings.LoverAvatar." + loverId, avatarInner.rectTransform, loverId, 1f, 1f, innerSize - 2f, innerSize - 2f);

                    if (isSelected)
                    {
                        // 右上角轻巧角标，一眼识别当前活跃恋人且不占额外版面
                        var badge = Box("Settings.LoverBadge." + loverId, cardGraphic.rectTransform, cellW - 48f, 6f, 42f, 22f, Accent, false, 10f);
                        Label("Settings.LoverBadgeText." + loverId, badge.rectTransform, "当前", 0f, 0f, 42f, 22f, 12f, CreamWhite, TextAlignmentOptions.Center);
                    }

                    var nameLabel = Label("Settings.LoverName." + loverId, cardGraphic.rectTransform, GetRoleName(loverId),
                        8f, 129f, cellW - 16f, 24f, 17f, isSelected ? AccentPress : Ink, TextAlignmentOptions.Center);
                    nameLabel.enableAutoSizing = true;
                    nameLabel.fontSizeMin = 13f;
                    nameLabel.fontSizeMax = 17f;
                }

                if (needsScroll)
                {
                    var scrollRect = viewport.gameObject.AddComponent<ScrollRect>();
                    scrollRect.viewport = viewport;
                    scrollRect.content = content;
                    scrollRect.horizontal = false;
                    scrollRect.vertical = true;
                    scrollRect.movementType = ScrollRect.MovementType.Clamped;
                    scrollRect.inertia = true;
                    scrollRect.decelerationRate = 0.12f;
                    scrollRect.scrollSensitivity = 40f;

                    var track = Box("Settings.LoverScrollTrack", _activeLoverSection, 564f, viewportTop, 8f, viewportHeight, DividerColor, true, 4f);
                    var scrollbar = track.gameObject.AddComponent<Scrollbar>();
                    scrollbar.direction = Scrollbar.Direction.BottomToTop;

                    var slidingArea = new GameObject("SlidingArea", typeof(RectTransform)).GetComponent<RectTransform>();
                    slidingArea.SetParent(track.transform, false);
                    slidingArea.anchorMin = Vector2.zero;
                    slidingArea.anchorMax = Vector2.one;
                    slidingArea.offsetMin = Vector2.zero;
                    slidingArea.offsetMax = Vector2.zero;

                    var handleObj = new GameObject("Handle", typeof(RectTransform), typeof(ReferenceRoundedGraphic));
                    var handleRect = handleObj.GetComponent<RectTransform>();
                    handleRect.SetParent(slidingArea, false);
                    handleRect.anchorMin = Vector2.zero;
                    handleRect.anchorMax = Vector2.one;
                    handleRect.offsetMin = Vector2.zero;
                    handleRect.offsetMax = Vector2.zero;
                    var handleGraphic = handleObj.GetComponent<ReferenceRoundedGraphic>();
                    handleGraphic.Radius = 4f;
                    handleGraphic.color = Accent;
                    handleGraphic.raycastTarget = true;

                    scrollbar.handleRect = handleRect;
                    scrollbar.targetGraphic = handleGraphic;

                    scrollRect.verticalScrollbar = scrollbar;
                    scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                    scrollRect.verticalNormalizedPosition = Mathf.Clamp01(_loverScrollNormalized);
                    _loverScrollRect = scrollRect;
                }
                else
                {
                    _loverScrollNormalized = 1f;
                }
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log.LogWarning($"[ConfigUI] 构建活跃恋人区域失败，已安全降级: {ex.Message}");
                var fallback = Box("Settings.FallbackCard", _activeLoverSection, 0f, 48f, 574f, 100f, RowBg, false, 14f);
                Label("Settings.FallbackText", fallback.rectTransform, "载入存档后将自动显示恋人列表", 20f, 34f, 534f, 32f, 16f, Muted, TextAlignmentOptions.Center);
            }
        }

        private static bool IsSaveLoaded()
        {
            return Singleton<RoleMgr>.Ins != null &&
                   Singleton<RoleMgr>.Ins.GetRole() != null &&
                   Cfg.PersonCfgMap != null &&
                   Cfg.PersonCfgMap.Count > 0;
        }

        private static string GetLoverSignature()
        {
            if (!IsSaveLoaded())
                return "no-save";
            return DebugCommands.GetActiveLoverId() + ":" + string.Join(",", DebugCommands.GetAllLoverIds());
        }

        private void SelectActiveLover(int loverId)
        {
            if (!DebugCommands.SetActiveLover(loverId))
                return;

            if (_card != null)
                BuildActiveLoverSection(_card);
        }

        private static string GetRoleName(int npcId)
        {
            if (npcId <= 0)
                return "未设置";
            var role = Singleton<RoleMgr>.Ins?.GetRole(npcId);
            if (role != null && !string.IsNullOrEmpty(role.Name))
                return role.Name;
            if (Cfg.PersonCfgMap != null && Cfg.PersonCfgMap.TryGetValue(npcId, out var cfg) && !string.IsNullOrEmpty(cfg.name))
                return cfg.name;
            return "角色 " + npcId;
        }

        private void CreateAvatarImage(string name, Transform parent, int npcId, float x, float y, float width, float height)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = Color.white; // 保持原色，避免染色发黄
            image.preserveAspect = true;
            image.raycastTarget = false;
            SetAvatar(image, npcId);
        }

        private static void SetAvatar(Image image, int npcId)
        {
            if (image == null || npcId <= 0 || !IsSaveLoaded() || !Cfg.PersonCfgMap.ContainsKey(npcId))
                return;

            try
            {
                var url = Cfg.PersonCfgMap[npcId].GetHeadIcon(GenderDefine.Unknown, 0, -1);
                if (!string.IsNullOrEmpty(url))
                    new UISprite(image.gameObject, UISpriteSizeType.None).SetTextureUrl(url, true);
            }
            catch (Exception ex)
            {
                LinceMultipleLoversPlugin.Log.LogWarning($"[ConfigUI] 加载角色 {npcId} 头像失败: {ex.Message}");
            }
        }

        private void AddToggle(Transform parent, string caption, string description, ConfigEntry<bool> setting, float x, float y, float width, float height = 68f, Action? onChanged = null)
        {
            var row = Box("Settings.Row." + caption, parent, x, y, width, height, RowBg, false, 12f).rectTransform;
            float titleY = height <= 66f ? 8f : 10f;
            float descY = height <= 66f ? 35f : 38f;
            float btnY = (height - 40f) * 0.5f;
            Label("Settings.Label." + caption, row, caption, 18f, titleY, width - 178f, 26f, 18f, Ink, TextAlignmentOptions.Left);
            Label("Settings.Description." + caption, row, description, 18f, descY, width - 178f, 22f, 13f, Muted, TextAlignmentOptions.Left);

            var toggleBtn = StyledButton("Settings.Toggle." + caption, row,
                setting.Value ? "已开启" : "已关闭",
                width - 146f, btnY, 128f, 40f,
                setting.Value ? Accent : OffBg,
                setting.Value ? AccentHover : OffHover,
                setting.Value ? AccentPress : OffPress,
                setting.Value ? CreamWhite : OffText,
                16f, 12f);

            var graphic = toggleBtn.targetGraphic;
            var label = toggleBtn.GetComponentInChildren<TMP_Text>();

            toggleBtn.onClick.AddListener(() =>
            {
                setting.Value = !setting.Value;
                ModConfig.Save();
                ApplyToggleVisual(toggleBtn, graphic, label, setting.Value);
                onChanged?.Invoke();
            });
        }

        private void AddDependentToggle(Transform parent, string caption, string activeDesc, string inactiveDesc,
            ConfigEntry<bool> setting, Func<bool> isActivePredicate, float x, float y, float width, float height, out Action refreshAction)
        {
            var row = Box("Settings.Row." + caption, parent, x, y, width, height, RowBg, false, 12f).rectTransform;
            var rowGroup = row.gameObject.AddComponent<CanvasGroup>();
            float titleY = height <= 66f ? 8f : 10f;
            float descY = height <= 66f ? 35f : 38f;
            float btnY = (height - 40f) * 0.5f;
            Label("Settings.Label." + caption, row, caption, 18f, titleY, width - 178f, 26f, 18f, Ink, TextAlignmentOptions.Left);
            var descLabel = Label("Settings.Description." + caption, row, activeDesc, 18f, descY, width - 178f, 22f, 13f, Muted, TextAlignmentOptions.Left);

            var toggleBtn = StyledButton("Settings.Toggle." + caption, row,
                setting.Value ? "已开启" : "已关闭",
                width - 146f, btnY, 128f, 40f,
                setting.Value ? Accent : OffBg,
                setting.Value ? AccentHover : OffHover,
                setting.Value ? AccentPress : OffPress,
                setting.Value ? CreamWhite : OffText,
                16f, 12f);

            var graphic = toggleBtn.targetGraphic;
            var label = toggleBtn.GetComponentInChildren<TMP_Text>();

            Action refresh = () =>
            {
                bool active = isActivePredicate();
                rowGroup.alpha = active ? 1f : 0.54f;
                toggleBtn.interactable = active;
                descLabel.text = active ? activeDesc : inactiveDesc;
                if (active)
                {
                    ApplyToggleVisual(toggleBtn, graphic, label, setting.Value);
                }
                else
                {
                    ApplyToggleVisual(toggleBtn, graphic, label, false);
                    if (label != null)
                        label.text = "未生效";
                }
            };

            toggleBtn.onClick.AddListener(() =>
            {
                if (!isActivePredicate())
                    return;
                setting.Value = !setting.Value;
                ModConfig.Save();
                refresh();
            });

            refresh();
            refreshAction = refresh;
        }

        private static void ApplyToggleVisual(Button button, Graphic? graphic, TMP_Text? label, bool isOn)
        {
            Color normal = isOn ? Accent : OffBg;
            Color hover = isOn ? AccentHover : OffHover;
            Color press = isOn ? AccentPress : OffPress;
            Color textColor = isOn ? CreamWhite : OffText;

            if (graphic != null)
                graphic.color = Color.white;

            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = hover;
            colors.pressedColor = press;
            colors.selectedColor = normal;
            button.colors = colors;

            if (label != null)
            {
                label.text = isOn ? "已开启" : "已关闭";
                label.color = textColor;
            }
        }

        private IEnumerator CaptureHotkey(Button button)
        {
            _capturingKey = true;
            _capturingKeyStatic = true;
            var label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = "请按键 (Esc取消)";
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
                            if (label != null) label.text = ModConfig.ConfigUiHotkey.Value.MainKey.ToString();
                            _capturingKey = false;
                            _capturingKeyStatic = false;
                            _escConsumedFrame = Time.frameCount;
                            _captureFinishedFrame = Time.frameCount;
                            yield break;
                        }

                        ModConfig.ConfigUiHotkey.Value = new KeyboardShortcut(keyCode);
                        ModConfig.Save();
                        LinceMultipleLoversPlugin.Log.LogInfo($"配置快捷键已修改为: {keyCode}");
                        if (label != null) label.text = keyCode.ToString();
                        _capturingKey = false;
                        _capturingKeyStatic = false;
                        _captureFinishedFrame = Time.frameCount;
                        yield break;
                    }
                }
                yield return null;
            }
            _capturingKeyStatic = false;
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

        private ReferenceRoundedGraphic Box(string name, Transform parent, float x, float y, float width, float height, Color color, bool hit, float radius = 14f)
        {
            var graphic = Rect(name, parent, x, y, width, height).gameObject.AddComponent<ReferenceRoundedGraphic>();
            graphic.Radius = radius;
            graphic.color = color;
            graphic.raycastTarget = hit;
            return graphic;
        }

        private TMP_Text Label(string name, Transform parent, string value, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = Rect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            return text;
        }

        private Button StyledButton(string name, Transform parent, string caption, float x, float y, float width, float height,
            Color normalColor, Color hoverColor, Color pressColor, Color textColor, float fontSize, float radius)
        {
            // Graphic 本身用纯白，完全由 Button.ColorBlock 控制正常/悬停/按下色，避免颜色二次相乘变暗
            var graphic = Box(name, parent, x, y, width, height, Color.white, true, radius);
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = pressColor;
            colors.selectedColor = normalColor;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Label(name + ".Caption", graphic.transform, caption, 8f, 0f, width - 16f, height, fontSize, textColor, TextAlignmentOptions.Center);
            return button;
        }

        private void OnDestroy()
        {
            _capturingKey = false;
            _capturingKeyStatic = false;
            _open = false;
            _configOpen = false;
            if (_instance == this)
                _instance = null;
            if (!IsAnyModalOpen)
                RestoreGameInputImmediate();
            if (_canvasObject != null)
                Destroy(_canvasObject);
        }
    }

    public sealed class ReferenceDesignStage : MonoBehaviour
    {
        private readonly Dictionary<RectTransform, Vector2> _designPositions = new Dictionary<RectTransform, Vector2>();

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
