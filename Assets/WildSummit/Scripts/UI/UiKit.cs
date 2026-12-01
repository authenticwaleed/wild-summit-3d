using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using WildSummit.Core.Definitions;

namespace WildSummit.UI
{
    /// <summary>Palette tokens (Guide §6.12, from the UI style board; matches §23 wording).</summary>
    public static class UiPalette
    {
        public static readonly Color Navy = Hex("#0D2A49");
        public static readonly Color NavyPanel = new Color(0.051f, 0.165f, 0.286f, 0.92f);
        public static readonly Color NavyCard = new Color(0.051f, 0.165f, 0.286f, 1f);   // modal cards: opaque so nothing shows through
        public static readonly Color NavyTranslucent = new Color(0.051f, 0.165f, 0.286f, 0.55f);
        public static readonly Color NavyLight = Hex("#2B5E91");
        public static readonly Color Cream = Hex("#F4EBD6");
        public static readonly Color Gold = Hex("#F2B33D");
        public static readonly Color GoldDark = Hex("#B97A12");
        public static readonly Color HealthRed = Hex("#E84B3C");
        public static readonly Color StaminaCyan = Hex("#58C6FF");
        public static readonly Color EnergyOrange = new Color(0.95f, 0.62f, 0.22f);
        public static readonly Color Slate = Hex("#6F7A8C");
        public static readonly Color ButtonFill = new Color(0.96f, 0.92f, 0.84f, 0.18f);
        public static readonly Color ButtonSolid = Hex("#215A8C");
        public static readonly Color Disabled = new Color(0.36f, 0.4f, 0.46f, 0.85f);
        public static readonly Color Outline = new Color(0.03f, 0.09f, 0.17f, 1f);
        public static readonly Color CardBorder = new Color(0.55f, 0.75f, 0.95f, 0.35f);

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }

    public enum ButtonStyle { Secondary, Primary }

    /// <summary>
    /// Runtime uGUI builder. Visuals come from <see cref="Theme"/> (generated shapes/glyphs + owner art, D-51);
    /// every builder falls back to flat shapes when the theme or a sprite is missing.
    /// </summary>
    public static class UiKit
    {
        public static readonly Vector2 Reference = new Vector2(1920, 1080);

        /// <summary>Set once at boot by GameRoot from GameDatabase.uiTheme.</summary>
        public static UiTheme Theme;

        /// <summary>Raised for every menu button press (audio click feedback). Not raised by gameplay touch buttons.</summary>
        public static event Action ButtonClicked;

        private const float SpriteCornerPx = 32f;   // corner radius baked into Theme.roundedRect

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

        /// <summary>Rounded 9-slice look with the given corner radius (reference units). No-op without a theme.</summary>
        public static Image Round(Image img, float cornerUnits)
        {
            if (Theme == null || Theme.roundedRect == null) return img;
            img.sprite = Theme.roundedRect;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SpriteCornerPx / Mathf.Max(1f, cornerUnits);
            return img;
        }

        public static Image Panel(Transform parent, string name, Color color, float corner = 24f, bool raycast = false)
        {
            var img = Image(parent, name, color, raycast);
            return Round(img, corner);
        }

        public static Image Circle(Transform parent, string name, Color color, float diameter, bool raycast = false)
        {
            var img = Image(parent, name, color, raycast);
            img.rectTransform.sizeDelta = new Vector2(diameter, diameter);
            if (Theme != null && Theme.circle != null) { img.sprite = Theme.circle; img.preserveAspect = true; }
            return img;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, float size, Color? color = null)
        {
            var img = Image(parent, name, color ?? Color.white);
            img.sprite = sprite; img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.enabled = sprite != null;
            return img;
        }

        public static void DropShadow(Graphic g, float distance = 6f, float alpha = 0.35f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(0, -distance);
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

        /// <summary>Headline text: bold with a dark outline (logo, modal titles, button labels over art).</summary>
        public static TextMeshProUGUI Title(Transform parent, string name, string text, float size, Color color, float outline = 0.18f,
                                            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Text(parent, name, text, size, color, align, true);
            // TMP's SetOutlineThickness uses a field that is only set in Awake, which hasn't run under an inactive parent
            // (hidden modals) → NullReferenceException (emulator + UiTests 2026-11-30). Apply now if active, else on first enable.
            if (t.gameObject.activeInHierarchy) { t.outlineWidth = outline; t.outlineColor = UiPalette.Outline; }
            else { var d = t.gameObject.AddComponent<DeferredTextOutline>(); d.Width = outline; d.Color = UiPalette.Outline; }
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Action onClick, Vector2 size, float fontSize = 40f, Color? fill = null,
                                    ButtonStyle style = ButtonStyle.Secondary, Sprite icon = null)
        {
            bool primary = style == ButtonStyle.Primary;
            var img = Image(parent, name, fill ?? (primary ? UiPalette.Gold : UiPalette.ButtonSolid), raycast: true);
            img.rectTransform.sizeDelta = size;
            Round(img, Mathf.Min(26f, size.y * 0.3f));
            if (Theme != null) DropShadow(img, 6f, 0.4f);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f); colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.9f);
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => { ButtonClicked?.Invoke(); onClick(); });
            if (Theme != null && Theme.sheenRounded != null)
            {
                // soft gloss: rounded highlight that fades out towards the middle of the button
                var sheen = Image(img.transform, "Sheen", new Color(1f, 1f, 1f, primary ? 0.45f : 0.22f));
                sheen.sprite = Theme.sheenRounded;
                sheen.type = UnityEngine.UI.Image.Type.Sliced;
                sheen.pixelsPerUnitMultiplier = SpriteCornerPx / Mathf.Max(1f, Mathf.Min(22f, size.y * 0.26f));
                Stretch(sheen.rectTransform, 5, 5, 3, size.y * 0.35f);
            }
            float iconSize = size.y * 0.5f;
            float textLeft = 12f;
            if (icon != null)
            {
                var ic = Icon(img.transform, "Icon", icon, iconSize, primary ? UiPalette.Navy : UiPalette.Cream);
                Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(iconSize, iconSize), new Vector2(size.y * 0.42f, 0f), new Vector2(0f, 0.5f));
                textLeft = size.y * 0.42f + iconSize;
            }
            var t = Text(img.transform, "Label", label, fontSize, primary ? UiPalette.Navy : UiPalette.Cream, TextAlignmentOptions.Center, primary);
            Stretch(t.rectTransform, textLeft, icon != null ? size.y * 0.3f : 12f, 6, 6);
            return b;
        }

        /// <summary>Round icon button (dark glass disc + ring + white glyph); raises ButtonClicked for audio feedback.</summary>
        public static Button IconButton(Transform parent, string name, Sprite icon, float size, Action onClick, string fallbackLabel = "")
        {
            var img = Circle(parent, name, new Color(0.02f, 0.07f, 0.13f, 0.6f), size, raycast: true);
            if (Theme != null && Theme.ring != null) { var r = Icon(img.transform, "Ring", Theme.ring, size, new Color(1f, 1f, 1f, 0.6f)); Stretch(r.rectTransform); }
            var g = Icon(img.transform, "Glyph", icon, size * 0.52f, UiPalette.Cream);
            Place(g.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.52f, size * 0.52f), Vector2.zero);
            if (icon == null && !string.IsNullOrEmpty(fallbackLabel))
            {
                var t = Title(img.transform, "Label", fallbackLabel, size * 0.3f, UiPalette.Cream, 0.12f); Stretch(t.rectTransform);
            }
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f); b.colors = colors;
            b.onClick.AddListener(() => { ButtonClicked?.Invoke(); onClick?.Invoke(); });
            return b;
        }

        public static void SetIcon(Button b, Sprite sprite)
        {
            var g = b != null ? b.transform.Find("Glyph") : null;
            if (g == null) return;
            var img = g.GetComponent<Image>(); img.sprite = sprite; img.enabled = sprite != null;
        }

        public static void SetLabel(Button b, string label)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t) t.text = label;
        }

        /// <summary>Restyles an existing button (e.g. promote "New Expedition" to primary when there is no save).</summary>
        public static void SetStyle(Button b, ButtonStyle style)
        {
            bool primary = style == ButtonStyle.Primary;
            b.image.color = primary ? UiPalette.Gold : UiPalette.ButtonSolid;
            var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t) { t.color = primary ? UiPalette.Navy : UiPalette.Cream; t.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal; }
            var ic = b.transform.Find("Icon");
            if (ic) ic.GetComponent<Image>().color = primary ? UiPalette.Navy : UiPalette.Cream;
            var sh = b.transform.Find("Sheen");
            if (sh) sh.GetComponent<Image>().color = new Color(1f, 1f, 1f, primary ? 0.45f : 0.22f);
        }

        /// <summary>Full-screen modal panel with a centered rounded navy card. Returns the card.</summary>
        // ------------------------------------------------------------------ banner-safe layout (D-72)
        private static readonly System.Collections.Generic.List<RectTransform> s_cards = new System.Collections.Generic.List<RectTransform>();
        /// <summary>Height of the visible ad banner at the bottom of the screen, in screen pixels (0 = none).</summary>
        public static float BannerInsetPixels { get; private set; }
        /// <summary>Raised when the banner appears, disappears or changes height (menus re-layout their bottom strip).</summary>
        public static event System.Action<float> BannerInsetChanged;

        /// <summary>Moves every modal card up above the banner (and shrinks it if it would not fit), keeping UI clear of the ad.</summary>
        public static void ApplyBannerInset(float pixels)
        {
            BannerInsetPixels = Mathf.Max(0f, pixels);
            s_cards.RemoveAll(c => c == null);
            foreach (var c in s_cards) FitAboveBanner(c);
            BannerInsetChanged?.Invoke(BannerInsetPixels);
        }

        /// <summary>Banner height converted to this canvas's units.</summary>
        public static float BannerInsetUnits(Canvas canvas)
        {
            if (canvas == null) return 0f;
            var root = canvas.rootCanvas;
            return BannerInsetPixels / Mathf.Max(0.01f, root.scaleFactor);
        }

        private static void FitAboveBanner(RectTransform card)
        {
            var canvas = card.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            float units = BannerInsetUnits(canvas);
            float canvasH = ((RectTransform)canvas.rootCanvas.transform).rect.height;
            float cardH = Mathf.Max(1f, card.sizeDelta.y);
            float avail = canvasH - units - 24f;
            float scale = units <= 0f ? 1f : Mathf.Clamp(avail / cardH, 0.6f, 1f);
            card.localScale = Vector3.one * scale;
            card.anchoredPosition = new Vector2(0f, units * 0.5f);
        }

        public static RectTransform Modal(Transform canvas, string name, Vector2 cardSize, out GameObject root)
        {
            var dim = Image(canvas, name, new Color(0.01f, 0.03f, 0.06f, 0.62f), raycast: true);
            Stretch(dim.rectTransform);
            root = dim.gameObject;
            var card = Image(dim.transform, "Card", UiPalette.NavyCard, raycast: true);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), cardSize, Vector2.zero);
            Round(card, 36f);
            if (Theme != null)
            {
                var o = card.gameObject.AddComponent<Outline>();
                o.effectColor = UiPalette.CardBorder; o.effectDistance = new Vector2(3f, -3f);
                DropShadow(card, 14f, 0.45f);
            }
            s_cards.Add(card.rectTransform);
            FitAboveBanner(card.rectTransform);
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

        /// <summary>A horizontal pill bar (icon or label + rounded track + fill + number).</summary>
        public sealed class Bar
        {
            public RectTransform Root; public Image Fill; public TextMeshProUGUI Value; public TextMeshProUGUI Label; public Image IconImage;
            public void Set(float current, float max)
            {
                float f = max > 0 ? Mathf.Clamp01(current / max) : 0f;
                Fill.rectTransform.anchorMax = new Vector2(f, 1f);
                Value.text = Mathf.CeilToInt(current).ToString();
            }
        }

        public static Bar MakeBar(Transform parent, string name, string label, Color color, Vector2 size, Sprite icon = null)
        {
            var root = Rect(parent, name); root.sizeDelta = size;
            bool themed = Theme != null && Theme.roundedRect != null;
            float left = icon != null ? size.y + 14f : 150f;
            var track = Image(root, "Bg", new Color(0.02f, 0.06f, 0.11f, 0.62f));
            Stretch(track.rectTransform, left, 74, 6, 6);
            Image fill;
            if (themed)
            {
                Round(track, (size.y - 12f) * 0.5f);
                track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                fill = Image(track.transform, "Fill", color);
                Stretch(fill.rectTransform, 3, 3, 3, 3);
                fill.rectTransform.anchorMax = new Vector2(1, 1);
                var gloss = Image(fill.transform, "Gloss", new Color(1f, 1f, 1f, 0.22f));
                gloss.sprite = Theme.sheen;
                Stretch(gloss.rectTransform, 0, 0, 0, (size.y - 12f) * 0.45f);
            }
            else
            {
                fill = Image(track.transform, "Fill", color); Stretch(fill.rectTransform);
                fill.rectTransform.anchorMax = new Vector2(1, 1);
            }
            TextMeshProUGUI lbl = null; Image ic = null;
            if (icon != null)
            {
                var badge = Circle(root, "IconBadge", new Color(0.02f, 0.06f, 0.11f, 0.7f), size.y);
                Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(size.y, size.y), Vector2.zero, new Vector2(0, 0.5f));
                ic = Icon(badge.transform, "Icon", icon, size.y * 0.62f, color);
                Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size.y * 0.62f, size.y * 0.62f), Vector2.zero);
            }
            else
            {
                lbl = Text(root, "Label", label, 26, UiPalette.Cream, TextAlignmentOptions.MidlineLeft, bold: true);
                Place(lbl.rectTransform, new Vector2(0, 0.5f), new Vector2(145, size.y), new Vector2(0, 0), new Vector2(0, 0.5f));
            }
            var val = Title(root, "Value", "100", 28, UiPalette.Cream, 0.15f, TextAlignmentOptions.MidlineRight);
            Place(val.rectTransform, new Vector2(1, 0.5f), new Vector2(68, size.y), Vector2.zero, new Vector2(1, 0.5f));
            return new Bar { Root = root, Fill = fill, Value = val, Label = lbl, IconImage = ic };
        }
    }

    /// <summary>Applies a TMP outline the first time the text becomes active (after TMP's own Awake/OnEnable).</summary>
    [DisallowMultipleComponent]
    public sealed class DeferredTextOutline : MonoBehaviour
    {
        public float Width;
        public Color Color;
        private bool _applied;

        private void OnEnable()
        {
            if (_applied) return;
            var t = GetComponent<TMP_Text>();
            if (t == null) return;
            t.outlineWidth = Width;
            t.outlineColor = Color;
            _applied = true;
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
