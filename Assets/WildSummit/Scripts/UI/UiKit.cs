using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>Palette tokens (Guide §6.12, from the UI board; matches §23 wording).</summary>
    public static class UiPalette
    {
        public static readonly Color Navy = Hex("#0D2A49");
        public static readonly Color NavyPanel = new Color(0.051f, 0.165f, 0.286f, 0.92f);
        public static readonly Color NavyCard = new Color(0.051f, 0.165f, 0.286f, 1f);   // modal cards: opaque so nothing shows through
        public static readonly Color NavyTranslucent = new Color(0.051f, 0.165f, 0.286f, 0.55f);
        public static readonly Color Cream = Hex("#F4EBD6");
        public static readonly Color Gold = Hex("#D6B04C");
        public static readonly Color HealthRed = Hex("#E84B3C");
        public static readonly Color StaminaCyan = Hex("#58C6FF");
        public static readonly Color EnergyOrange = new Color(0.95f, 0.62f, 0.22f);
        public static readonly Color Slate = Hex("#6F7A8C");
        public static readonly Color ButtonFill = new Color(0.96f, 0.92f, 0.84f, 0.18f);
        public static readonly Color ButtonSolid = Hex("#1F4A73");
        public static readonly Color Disabled = new Color(0.5f, 0.5f, 0.5f, 0.5f);

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }

    /// <summary>Minimal runtime uGUI builder (greybox UI; art pass later replaces visuals, not structure).</summary>
    public static class UiKit
    {
        public static readonly Vector2 Reference = new Vector2(1920, 1080);

        public static Canvas CreateCanvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchor at a normalized point with a pixel size (in reference units) and offset.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 offset, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
            return rt;
        }

        public static Image Image(Transform parent, string name, Color color, bool raycast = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
                                           TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Action onClick, Vector2 size, float fontSize = 40f, Color? fill = null)
        {
            var img = Image(parent, name, fill ?? UiPalette.ButtonSolid, raycast: true);
            img.rectTransform.sizeDelta = size;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.highlightedColor = new Color(1, 1, 1, 0.9f); colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = Text(img.transform, "Label", label, fontSize, UiPalette.Cream);
            Stretch(t.rectTransform, 12, 12, 6, 6);
            return b;
        }

        public static void SetLabel(Button b, string label)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t) t.text = label;
        }

        /// <summary>Full-screen modal panel with a centered navy card. Returns the card.</summary>
        public static RectTransform Modal(Transform canvas, string name, Vector2 cardSize, out GameObject root)
        {
            var dim = Image(canvas, name, new Color(0, 0, 0, 0.55f), raycast: true);
            Stretch(dim.rectTransform);
            root = dim.gameObject;
            var card = Image(dim.transform, "Card", UiPalette.NavyCard, raycast: true);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), cardSize, Vector2.zero);
            return card.rectTransform;
        }

        public static VerticalLayoutGroup VerticalLayout(RectTransform rt, float spacing, int padding)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = TextAnchor.UpperCenter; v.childControlWidth = true; v.childControlHeight = false;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement Layout(Component c, float height)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
            // Our layout groups don't control child height, so they position children by their rect height:
            // keep the rect in sync or containers (e.g. the level list) collapse and siblings overlap.
            if (c.transform is RectTransform rt) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            return le;
        }

        /// <summary>A horizontal bar (background + fill) whose fill is driven by SetFraction.</summary>
        public sealed class Bar
        {
            public RectTransform Root; public Image Fill; public TextMeshProUGUI Value; public TextMeshProUGUI Label;
            public void Set(float current, float max)
            {
                float f = max > 0 ? Mathf.Clamp01(current / max) : 0f;
                Fill.rectTransform.anchorMax = new Vector2(f, 1f);
                Value.text = Mathf.CeilToInt(current).ToString();
            }
        }

        public static Bar MakeBar(Transform parent, string name, string label, Color color, Vector2 size)
        {
            var root = Rect(parent, name); root.sizeDelta = size;
            var bg = Image(root, "Bg", new Color(0, 0, 0, 0.45f)); Stretch(bg.rectTransform, 150, 70, 8, 8);
            var fill = Image(bg.transform, "Fill", color); Stretch(fill.rectTransform);
            fill.rectTransform.anchorMax = new Vector2(1, 1);
            var lbl = Text(root, "Label", label, 26, UiPalette.Cream, TextAlignmentOptions.MidlineLeft, bold: true);
            Place(lbl.rectTransform, new Vector2(0, 0.5f), new Vector2(145, size.y), new Vector2(0, 0), new Vector2(0, 0.5f));
            var val = Text(root, "Value", "100", 28, UiPalette.Cream, TextAlignmentOptions.MidlineRight, bold: true);
            Place(val.rectTransform, new Vector2(1, 0.5f), new Vector2(64, size.y), Vector2.zero, new Vector2(1, 0.5f));
            return new Bar { Root = root, Fill = fill, Value = val, Label = lbl };
        }
    }

    /// <summary>Keeps a RectTransform inside Screen.safeArea (notches/cutouts, both landscape orientations).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect _applied;
        private Vector2Int _screen;

        private void OnEnable() => Apply();
        private void Update() { if (Screen.safeArea != _applied || Screen.width != _screen.x || Screen.height != _screen.y) Apply(); }

        private void Apply()
        {
            var rt = (RectTransform)transform;
            Rect sa = Screen.safeArea;
            _applied = sa; _screen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
