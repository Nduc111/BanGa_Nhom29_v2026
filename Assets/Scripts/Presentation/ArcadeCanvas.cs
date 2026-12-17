using System;
using CI.Core.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CI.Presentation
{
    internal sealed class ArcadeCanvas
    {
        internal static readonly Color Night = ColorOf("#070D1F"), Panel = ColorOf("#151B2D"),
            Raised = ColorOf("#23293D"), Border = ColorOf("#3B494C"), Ink = ColorOf("#DCE1FB"),
            Muted = ColorOf("#BAC9CC"), Cyan = ColorOf("#00E5FF"), Amber = ColorOf("#FFB95F"),
            Error = ColorOf("#FFB4AB"), Success = ColorOf("#6EE7B7");
        internal static readonly Color HudFace = ColorOf("#0A1020"), HudSurface = ColorOf("#111D33"),
            HudInk = ColorOf("#EAF4FF"), HudMuted = ColorOf("#8FA7C4"), HudCyan = ColorOf("#39E6FF"),
            HudViolet = ColorOf("#8575FF"), HudGold = ColorOf("#FFD166"), HudAlert = ColorOf("#FF4F78");
        private static readonly Color HudDangerFace = ColorOf("#1A0A18");
        private readonly Font _body, _display, _mono;
        private readonly EventSystem _events;
        public RectTransform Screen { get; }
        public RectTransform Overlay { get; }
        public RectTransform Stage { get; }
        public Texture2D Space { get; }
        public Action MenuSound { get; set; }

        public ArcadeCanvas(Transform parent)
        {
            var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform fullscreen = Stretch("Viewport", root.transform);
            fullscreen.gameObject.AddComponent<Image>().color = Color.black;
            Stage = Rect("1920 × 1080", fullscreen, 0, 0, 1920, 1080);
            Stage.anchorMin = Stage.anchorMax = new Vector2(.5f, .5f);
            Stage.pivot = new Vector2(.5f, .5f);
            Stage.anchoredPosition = Vector2.zero;
            Stage.gameObject.AddComponent<RectMask2D>();
            Screen = Stretch("Screen", Stage);
            Overlay = Stretch("Overlay", Stage);
            Space = Resources.Load<Texture2D>("Art/StitchSpace");
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _body = Font.CreateDynamicFontFromOSFont(new[] { "Be Vietnam Pro", "Segoe UI", "Arial" }, 24) ?? fallback;
            _display = Font.CreateDynamicFontFromOSFont(new[] { "Chakra Petch", "Bahnschrift", "Segoe UI" }, 48) ?? _body;
            _mono = Font.CreateDynamicFontFromOSFont(new[] { "JetBrains Mono", "Consolas", "Segoe UI" }, 24) ?? _body;
            var system = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            system.transform.SetParent(parent, false);
            _events = system.GetComponent<EventSystem>();
        }

        public void Focus(Selectable selectable)
        {
            _events.SetSelectedGameObject(selectable != null ? selectable.gameObject : null);
        }
        public void DrawBackdrop(RectTransform parent, float imageOpacity = .55f, Texture2D background = null,
            float shadeOpacity = .26f)
        {
            Box(parent, "Nền", 0, 0, 1920, 1080, Night);
            RawImage backdrop = Texture(parent, "Ảnh nền", background != null ? background : Space,
                0, 0, 1920, 1080, new Color(1, 1, 1, imageOpacity));
            if (background != null)
            {
                const float viewportAspect = 1920f / 1080f;
                float imageAspect = (float)background.width / background.height;
                float width = Mathf.Min(1, viewportAspect / imageAspect);
                float height = Mathf.Min(1, imageAspect / viewportAspect);
                backdrop.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
            }
            if (shadeOpacity > 0)
                Box(parent, "Lớp phủ", 0, 0, 1920, 1080, new Color(.02f, .035f, .09f, shadeOpacity));
        }
        public Text Text(RectTransform parent, string value, float x, float y, float width, float height,
            int size = 27, Color? color = null, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft,
            bool numeric = false, bool wrap = false)
        {
            var node = Rect("Nhãn", parent, x, y, width, height);
            Text text = node.gameObject.AddComponent<Text>();
            text.font = numeric ? _mono : bold ? _display : _body;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = anchor;
            text.color = color ?? Ink;
            text.supportRichText = false;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = wrap ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }
        public Button Button(RectTransform parent, string value, float x, float y, float width, float height,
            Action click, bool main = false, bool enabled = true, Color? accent = null, int size = 28,
            bool tab = false, bool playIcon = false)
        {
            Color highlight = accent ?? HudCyan;
            bool danger = highlight == HudAlert;
            Color face = tab ? (main ? HudSurface : HudFace) :
                main ? Color.Lerp(HudFace, highlight, .44f) : danger ? HudDangerFace : HudFace;
            RectTransform node = Rect(value, parent, x, y, width, height);
            var surface = node.gameObject.AddComponent<NeonHudGraphic>();
            NeonHudShape shape = tab ? NeonHudShape.Tab : main ? NeonHudShape.PrimaryButton : NeonHudShape.SecondaryButton;
            surface.Configure(shape, face, highlight, tab && main, playIcon);
            Color ink = (danger && !main) || (tab && main) ? highlight : HudInk;
            Text label = Text(node, value, 10, 0, width - 20, height, size, ink, true, TextAnchor.MiddleCenter);
            var button = node.gameObject.AddComponent<NeonHudButton>();
            button.Configure(surface, label, ink);
            button.interactable = enabled;
            if (click != null)
            {
                button.onClick.AddListener(() =>
                {
                    MenuSound?.Invoke();
                    click();
                });
                var navigation = new EventTrigger.Entry { eventID = EventTriggerType.Move };
                navigation.callback.AddListener(_ =>
                {
                    if (_events.currentSelectedGameObject != node.gameObject) MenuSound?.Invoke();
                });
                node.gameObject.AddComponent<EventTrigger>().triggers.Add(navigation);
            }
            return button;
        }
        public Slider Slider(RectTransform parent, float initial, float x, float y, float width, Action<float> onChange)
        {
            RectTransform node = Rect("Âm lượng", parent, x, y, width, 44);
            Box(node, "Viền rãnh", 8, 15, width - 16, 14, NeonHudGraphic.Opacity(HudViolet, .55f));
            Box(node, "Rãnh", 10, 17, width - 20, 10, HudSurface);
            RectTransform fill = Box(node, "Mức âm lượng", 10, 18, 0, 8, HudCyan).rectTransform;
            RectTransform handle = Box(node, "Núm", 0, 9, 14, 26, HudInk).rectTransform;
            RectTransform hit = Stretch("Vùng kéo", node);
            Image hitImage = hit.gameObject.AddComponent<Image>();
            hitImage.color = new Color(0, 0, 0, 0);
            var slider = node.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(value => onChange(value));
            return slider;
        }
        public Image Box(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            Image image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        public RectTransform Card(RectTransform parent, string name, float x, float y, float w, float h,
            Color? background = null, Color? accent = null)
        {
            var node = Box(parent, name, x, y, w, h, background ?? Panel).rectTransform;
            Box(node, "Viền", 0, 0, w, 2, accent ?? Border);
            return node;
        }
        public RectTransform MenuCard(RectTransform parent, string name, float x, float y, float w, float h,
            Color? background = null, Color? accent = null, NeonHudShape shape = NeonHudShape.Panel, bool selected = false)
        {
            RectTransform node = Rect(name, parent, x, y, w, h);
            var surface = node.gameObject.AddComponent<NeonHudGraphic>();
            surface.Configure(shape, background ?? HudFace, accent ?? HudCyan, selected);
            surface.raycastTarget = false;
            return node;
        }
        public RawImage Texture(RectTransform parent, string name, Texture texture, float x, float y, float w, float h, Color color)
        {
            RawImage image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.enabled = texture != null;
            image.raycastTarget = false;
            return image;
        }
        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
            node.pivot = node.anchorMin = node.anchorMax = Vector2.up;
            node.anchoredPosition = new Vector2(x, -y);
            node.sizeDelta = new Vector2(w, h);
            return node;
        }
        private static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform child = Rect(name, parent, 0, 0, 0, 0);
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.offsetMin = child.offsetMax = Vector2.zero;
            return child;
        }
        public static void Clear(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject item = parent.GetChild(i).gameObject;
                item.SetActive(false);
                Object.Destroy(item);
            }
        }
        public static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color value);
            return value;
        }
    }
}
