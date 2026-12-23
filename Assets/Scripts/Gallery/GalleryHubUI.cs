using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShaderGallery.Gallery
{
    /// <summary>
    /// 主展厅 UI：左侧效果列表，右侧大图预览与说明，点击卡片进入对应场景。
    /// 全部 UI 由代码生成，不依赖预制体，方便版本管理与重建。
    /// </summary>
    public class GalleryHubUI : MonoBehaviour
    {
        private const float SidebarWidth = 420f;
        private const float CardHeight = 74f;
        private const float CardSpacing = 6f;
        private const float PreviewHeight = 420f;
        private const float PreviewTop = 150f;
        private const float Left = SidebarWidth + 56f;
        private const float Right = 56f;

        private static readonly Color BgColor = new Color(0.055f, 0.062f, 0.078f, 1f);
        private static readonly Color SidebarColor = new Color(0.075f, 0.083f, 0.102f, 1f);
        private static readonly Color CardIdle = new Color(1f, 1f, 1f, 0.035f);
        private static readonly Color CardHover = new Color(0.35f, 0.72f, 1f, 0.14f);
        private static readonly Color CardActive = new Color(0.35f, 0.72f, 1f, 0.26f);
        private static readonly Color AccentColor = new Color(0.35f, 0.78f, 1f, 1f);
        private static readonly Color TextMain = new Color(0.93f, 0.95f, 0.98f, 1f);
        private static readonly Color TextMuted = new Color(0.58f, 0.63f, 0.72f, 1f);

        private GalleryNavigator _navigator;
        private readonly List<CardView> _cards = new List<CardView>();
        private int _selectedIndex;

        private Text _previewTitle;
        private Text _previewEnglish;
        private Text _previewTags;
        private Text _previewDescription;
        private RawImage _previewImage;
        private ScrollRect _scrollRect;
        private RectTransform _contentRt;

        private void Start()
        {
            _navigator = GalleryNavigator.Instance;
            if (_navigator == null)
            {
                var go = new GameObject("GalleryNavigator");
                _navigator = go.AddComponent<GalleryNavigator>();
            }

            BuildUi();
            Select(0);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                EnterSelected();
            }

            // 数字键 1-9 快速选择前 9 个
            for (int i = 0; i < GalleryCatalog.Entries.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    Select(i);
                }
            }

            // 上下方向键逐个选择并自动滚动到可见位置（覆盖 10 号以后的全部卡片）
            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                Select(_selectedIndex + 1);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                Select(_selectedIndex - 1);
            }
        }

        // ------------------------------------------------------------------
        // UI 构建
        // ------------------------------------------------------------------

        private void BuildUi()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("GalleryCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = (RectTransform)canvasGo.transform;
            CreateFullScreenImage(root, "Background", BgColor);

            var header = CreateText(root, "Header", 42, TextAnchor.MiddleLeft, TextMain, FontStyle.Bold);
            header.text = "ShaderGallery";
            SetRect(header.rectTransform, Left, -52f, 600f, 56f);

            var subtitle = CreateText(root, "Subtitle", 20, TextAnchor.MiddleLeft, TextMuted, FontStyle.Normal);
            subtitle.text = "URP 手写 HLSL 特效集  ·  " + GalleryCatalog.Entries.Length +
                            " 个效果  ·  点击 / 1-9 / ↑↓ 选择，回车进入，ESC 返回";
            SetRect(subtitle.rectTransform, Left, -96f, 1100f, 28f);

            BuildSidebar(root);
            BuildPreviewPane(root);
        }

        private void BuildSidebar(RectTransform root)
        {
            var sidebar = CreateStretchedImage(root, "Sidebar", SidebarColor);
            var sidebarRt = sidebar.rectTransform;
            sidebarRt.anchorMin = new Vector2(0f, 0f);
            sidebarRt.anchorMax = new Vector2(0f, 1f);
            sidebarRt.pivot = new Vector2(0f, 0.5f);
            sidebarRt.offsetMin = Vector2.zero;
            sidebarRt.offsetMax = new Vector2(SidebarWidth, 0f);

            var listTitle = CreateText(sidebarRt, "ListTitle", 18, TextAnchor.MiddleLeft, TextMuted, FontStyle.Bold);
            listTitle.text = "效果列表";
            SetRect(listTitle.rectTransform, 24f, -30f, 200f, 26f, TextAnchorBox.TopLeft);

            // 滚动视口
            var viewport = CreateStretchedImage(sidebarRt, "Viewport", new Color(0f, 0f, 0f, 0f));
            var viewportRt = viewport.rectTransform;
            viewportRt.anchorMin = new Vector2(0f, 0f);
            viewportRt.anchorMax = new Vector2(1f, 1f);
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            viewportRt.offsetMin = new Vector2(16f, 20f);
            viewportRt.offsetMax = new Vector2(-16f, -50f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var scroll = sidebar.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            _scrollRect = scroll;

            var content = new GameObject("Content", typeof(RectTransform),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var contentRt = (RectTransform)content.transform;
            _contentRt = contentRt;
            contentRt.SetParent(viewportRt, false);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = CardSpacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRt;

            for (int i = 0; i < GalleryCatalog.Entries.Length; i++)
            {
                _cards.Add(BuildCard(contentRt, GalleryCatalog.Entries[i], i));
            }
        }

        private CardView BuildCard(RectTransform parent, GalleryCatalog.Entry entry, int index)
        {
            var cardGo = new GameObject("Card_" + entry.EnglishName,
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            var cardRt = (RectTransform)cardGo.transform;
            cardRt.SetParent(parent, false);

            var le = cardGo.GetComponent<LayoutElement>();
            le.preferredHeight = CardHeight;
            le.minHeight = CardHeight;

            var image = cardGo.GetComponent<Image>();
            image.color = CardIdle;

            var accent = CreateStretchedImage(cardRt, "Accent", new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0f));
            var accentRt = accent.rectTransform;
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.offsetMin = Vector2.zero;
            accentRt.offsetMax = new Vector2(4f, 0f);

            var name = CreateText(cardRt, "Name", 22, TextAnchor.MiddleLeft, TextMain, FontStyle.Bold);
            name.text = entry.DisplayName;
            SetRect(name.rectTransform, 22f, -12f, 220f, 30f);

            var eng = CreateText(cardRt, "English", 15, TextAnchor.MiddleRight, TextMuted, FontStyle.Normal);
            eng.text = entry.EnglishName;
            SetRect(eng.rectTransform, 0f, -14f, 160f, 22f, TextAnchorBox.TopRight, -16f);

            var tags = CreateText(cardRt, "Tags", 14, TextAnchor.MiddleLeft, TextMuted, FontStyle.Normal);
            tags.text = entry.Tags;
            SetRect(tags.rectTransform, 22f, 0f, 340f, 22f, TextAnchorBox.BottomLeft, 12f);

            var button = cardGo.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Select(index));

            var hover = cardGo.AddComponent<CardHoverHandler>();
            hover.Init(index, this, image, accent);

            return new CardView { Background = image, Accent = accent };
        }

        private void BuildPreviewPane(RectTransform root)
        {
            // 预览图（固定高度，左上角定位）
            var frame = CreateStretchedImage(root, "PreviewFrame", new Color(0.02f, 0.025f, 0.035f, 1f));
            var frameRt = frame.rectTransform;
            frameRt.anchorMin = new Vector2(0f, 1f);
            frameRt.anchorMax = new Vector2(1f, 1f);
            frameRt.pivot = new Vector2(0.5f, 1f);
            frameRt.offsetMin = new Vector2(Left, -PreviewTop - PreviewHeight);
            frameRt.offsetMax = new Vector2(-Right, -PreviewTop);

            var rawGo = new GameObject("PreviewImage", typeof(RectTransform), typeof(RawImage));
            var rawRt = (RectTransform)rawGo.transform;
            rawRt.SetParent(frameRt, false);
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = Vector2.zero;
            rawRt.offsetMax = Vector2.zero;

            _previewImage = rawGo.GetComponent<RawImage>();
            _previewImage.raycastTarget = false;

            float y = -PreviewTop - PreviewHeight - 24f;

            _previewTitle = CreateText(root, "PreviewTitle", 34, TextAnchor.MiddleLeft, TextMain, FontStyle.Bold);
            _previewTitle.text = "";
            SetRect(_previewTitle.rectTransform, Left, y, 700f, 42f);

            y -= 46f;
            _previewEnglish = CreateText(root, "PreviewEnglish", 18, TextAnchor.MiddleLeft, AccentColor, FontStyle.Normal);
            _previewEnglish.text = "";
            SetRect(_previewEnglish.rectTransform, Left, y, 700f, 26f);

            y -= 32f;
            _previewTags = CreateText(root, "PreviewTags", 16, TextAnchor.MiddleLeft, TextMuted, FontStyle.Normal);
            _previewTags.text = "";
            SetRect(_previewTags.rectTransform, Left, y, 900f, 24f);

            y -= 40f;
            _previewDescription = CreateText(root, "PreviewDescription", 18, TextAnchor.UpperLeft, TextMain, FontStyle.Normal);
            _previewDescription.text = "";
            _previewDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(_previewDescription.rectTransform, Left, y, 1100f, 64f, TextAnchorBox.TopLeft);

            // 进入按钮
            var buttonGo = new GameObject("EnterButton",
                typeof(RectTransform), typeof(Image), typeof(Button));
            var buttonRt = (RectTransform)buttonGo.transform;
            buttonRt.SetParent(root, false);
            SetRect(buttonRt, Left, y - 84f, 240f, 56f);

            var buttonImage = buttonGo.GetComponent<Image>();
            buttonImage.color = AccentColor;

            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(EnterSelected);

            var label = CreateText(buttonRt, "Label", 20, TextAnchor.MiddleCenter,
                new Color(0.04f, 0.06f, 0.09f, 1f), FontStyle.Bold);
            label.text = "进入演示  ▶";
            var labelRt = label.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------
        // 选中与进入
        // ------------------------------------------------------------------

        internal void Select(int index)
        {
            if (GalleryCatalog.Entries.Length == 0)
            {
                return;
            }

            _selectedIndex = Mathf.Clamp(index, 0, GalleryCatalog.Entries.Length - 1);

            for (int i = 0; i < _cards.Count; i++)
            {
                bool active = i == _selectedIndex;
                _cards[i].Background.color = active ? CardActive : CardIdle;
                _cards[i].Accent.color = new Color(AccentColor.r, AccentColor.g, AccentColor.b, active ? 1f : 0f);
            }

            var entry = GalleryCatalog.Entries[_selectedIndex];
            _previewTitle.text = entry.DisplayName;
            _previewEnglish.text = entry.EnglishName;
            _previewTags.text = entry.Tags;
            _previewDescription.text = entry.Description;

            var tex = Resources.Load<Texture2D>(entry.Thumbnail);
            if (tex != null)
            {
                _previewImage.texture = tex;
                _previewImage.color = Color.white;
            }
            else
            {
                _previewImage.texture = null;
                _previewImage.color = new Color(0.12f, 0.14f, 0.18f, 1f);
                Debug.LogWarning("[GalleryHubUI] 找不到缩略图: Resources/" + entry.Thumbnail);
            }

            EnsureSelectedVisible();
        }

        /// <summary>让当前选中卡片保持在左侧滚动视口内（按布局参数精确计算，不依赖当帧布局重建）。</summary>
        private void EnsureSelectedVisible()
        {
            if (_scrollRect == null || _contentRt == null || _scrollRect.viewport == null)
            {
                return;
            }

            float viewH = _scrollRect.viewport.rect.height;
            if (viewH <= 1f)
            {
                return;
            }

            int count = GalleryCatalog.Entries.Length;
            float contentH = count * CardHeight + Mathf.Max(0, count - 1) * CardSpacing;
            float maxOffset = Mathf.Max(0f, contentH - viewH);
            if (maxOffset <= 0.01f)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
                return;
            }

            float cardTop = _selectedIndex * (CardHeight + CardSpacing);
            float cardBottom = cardTop + CardHeight;
            float currentOffset = (1f - Mathf.Clamp01(_scrollRect.verticalNormalizedPosition)) * maxOffset;

            if (cardTop < currentOffset)
            {
                currentOffset = cardTop;
            }
            else if (cardBottom > currentOffset + viewH)
            {
                currentOffset = cardBottom - viewH;
            }

            currentOffset = Mathf.Clamp(currentOffset, 0f, maxOffset);
            _scrollRect.verticalNormalizedPosition = 1f - currentOffset / maxOffset;
        }

        internal void Hover(int index, bool isHover)
        {
            if (index < 0 || index >= _cards.Count || index == _selectedIndex)
            {
                return;
            }

            _cards[index].Background.color = isHover ? CardHover : CardIdle;
        }

        private void EnterSelected()
        {
            if (GalleryCatalog.Entries.Length == 0)
            {
                return;
            }

            _navigator.OpenEntry(GalleryCatalog.Entries[_selectedIndex]);
        }

        // ------------------------------------------------------------------
        // 工具
        // ------------------------------------------------------------------

        private enum TextAnchorBox
        {
            TopLeft,
            TopRight,
            BottomLeft
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static Image CreateFullScreenImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateStretchedImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static Text CreateText(RectTransform parent, string name, int size,
            TextAnchor anchor, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>左上角锚定（x,y 为相对左上角的偏移，y 向下为正偏移量取负）。</summary>
        private static void SetRect(RectTransform rt, float x, float y, float w, float h,
            TextAnchorBox anchorBox = TextAnchorBox.TopLeft, float extraX = 0f)
        {
            switch (anchorBox)
            {
                case TextAnchorBox.TopRight:
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(extraX, y);
                    break;

                case TextAnchorBox.BottomLeft:
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(x, extraX);
                    break;

                default:
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.anchoredPosition = new Vector2(x, y);
                    break;
            }

            rt.sizeDelta = new Vector2(w, h);
        }
    }

    /// <summary>卡片内部引用。</summary>
    internal sealed class CardView
    {
        public Image Background;
        public Image Accent;
    }

    /// <summary>卡片悬停高亮。</summary>
    public class CardHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private int _index;
        private GalleryHubUI _hub;

        public void Init(int index, GalleryHubUI hub, Image background, Image accent)
        {
            _index = index;
            _hub = hub;
        }

        public void OnPointerEnter(PointerEventData eventData) => _hub.Hover(_index, true);

        public void OnPointerExit(PointerEventData eventData) => _hub.Hover(_index, false);
    }
}


