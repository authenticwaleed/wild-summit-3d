using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>One "how to play" card: big friendly text, an icon, and (optionally) the on-screen control it is about.</summary>
    public struct CoachCard
    {
        public string Title, Body;
        public Sprite Icon;
        public RectTransform Target;   // HUD control to highlight (null = none)
    }

    /// <summary>
    /// Level-start guide for young players (owner request, D-76): animated popup cards, one idea per card, with a pulsing ring and a
    /// bouncing arrow on the control being explained. The game is paused by the caller while the cards are open.
    /// Runs on unscaled time; the card bounces in each time it changes.
    /// </summary>
    public sealed class CoachOverlay : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _root, _card, _ring, _pointer;
        private TextMeshProUGUI _title, _body, _step;
        private Image _icon;
        private Button _next;
        private List<CoachCard> _cards;
        private int _index;
        private Action _done;
        private float _t;
        private string _nextText, _goText, _stepFormat;
        private Vector2 _pointerBase, _pointerDir;

        public int Index => _index;
        public int Count => _cards != null ? _cards.Count : 0;
        public string CurrentTitle => _title != null ? _title.text : null;
        public bool RingVisible => _ring != null && _ring.gameObject.activeSelf;
        public Canvas Canvas => _canvas;

        public static CoachOverlay Show(IList<CoachCard> cards, string nextText, string goText, string skipText, string stepFormat, Action onDone)
        {
            var th = UiKit.Theme;
            var canvas = UiKit.CreateCanvas("CoachOverlay", 45);
            var o = canvas.gameObject.AddComponent<CoachOverlay>();
            o._canvas = canvas;
            o._cards = new List<CoachCard>(cards);
            o._done = onDone; o._nextText = nextText; o._goText = goText; o._stepFormat = stepFormat;
            o._root = (RectTransform)canvas.transform;
            UiKit.Stretch(UiKit.Image(o._root, "Dim", new Color(0.02f, 0.06f, 0.12f, 0.5f), true).rectTransform);   // blocks the HUD underneath

            // highlight ring + pointing arrow (placed per card)
            var ring = th != null && th.ring != null ? UiKit.Icon(o._root, "Ring", th.ring, 200, UiPalette.Gold) : UiKit.Circle(o._root, "Ring", new Color(1f, 0.82f, 0.3f, 0.5f), 200);
            o._ring = ring.rectTransform;
            var ptr = th != null && th.glyphArrow != null ? UiKit.Icon(o._root, "Pointer", th.glyphArrow, 120, UiPalette.Gold) : UiKit.Circle(o._root, "Pointer", UiPalette.Gold, 60);
            o._pointer = ptr.rectTransform;
            UiKit.DropShadow(ptr, 6f, 0.5f);

            // the card
            var cardImg = UiKit.Panel(o._root, "Card", UiPalette.NavyCard, 40f, true);
            o._card = cardImg.rectTransform;
            UiKit.DropShadow(cardImg, 10f, 0.45f);
            var col = UiKit.Stretch(UiKit.Rect(o._card, "Col"), 44, 44, 34, 34);
            o._icon = UiKit.Icon(col, "Icon", th != null ? th.glyphStar : null, 110, UiPalette.Gold);
            UiKit.Place(o._icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(110, 110), new Vector2(0, -60), new Vector2(0.5f, 0.5f));
            o._title = UiKit.Title(col, "Title", "", 58, UiPalette.Gold);
            UiKit.Place(o._title.rectTransform, new Vector2(0.5f, 1f), new Vector2(720, 76), new Vector2(0, -160), new Vector2(0.5f, 0.5f));
            o._body = UiKit.Text(col, "Body", "", 42, UiPalette.Cream);
            o._body.enableWordWrapping = true;
            UiKit.Place(o._body.rectTransform, new Vector2(0.5f, 1f), new Vector2(720, 170), new Vector2(0, -290), new Vector2(0.5f, 0.5f));
            o._step = UiKit.Text(col, "Step", "", 30, UiPalette.Slate);
            UiKit.Place(o._step.rectTransform, new Vector2(0f, 0f), new Vector2(160, 50), new Vector2(90, 55), new Vector2(0.5f, 0.5f));
            o._next = UiKit.Button(col, "Next", nextText, o.Next, new Vector2(360, 104), 44, null, ButtonStyle.Primary, th != null ? th.glyphPlay : null);
            UiKit.Place((RectTransform)o._next.transform, new Vector2(1f, 0f), new Vector2(360, 104), new Vector2(-180, 52), new Vector2(0.5f, 0.5f));
            var skip = UiKit.Button(col, "Skip", skipText, o.Close, new Vector2(200, 72), 30, null, ButtonStyle.Secondary);
            UiKit.Place((RectTransform)skip.transform, new Vector2(0.5f, 0f), new Vector2(200, 72), new Vector2(-40, 52), new Vector2(0.5f, 0.5f));
            o.Apply();
            return o;
        }

        public void Next()
        {
            if (_index + 1 < Count) { _index++; Apply(); }
            else Close();
        }

        public void Close()
        {
            var done = _done; _done = null;
            if (_canvas != null) Destroy(_canvas.gameObject);
            done?.Invoke();
        }

        private void Apply()
        {
            var c = _cards[_index];
            _title.text = c.Title; _body.text = c.Body;
            if (c.Icon != null) { _icon.sprite = c.Icon; _icon.gameObject.SetActive(true); } else _icon.gameObject.SetActive(false);
            _step.text = string.Format(_stepFormat, _index + 1, Count);
            UiKit.SetLabel(_next, _index + 1 < Count ? _nextText : _goText);
            _t = 0f;

            Vector2 size = new Vector2(860, 560);
            Rect canvasRect = _root.rect;
            bool hasTarget = c.Target != null && c.Target.gameObject.activeInHierarchy;
            Vector2 cardPos = Vector2.zero;
            if (hasTarget)
            {
                // target centre and size in this canvas' units
                var corners = new Vector3[4];
                c.Target.GetWorldCorners(corners);
                var cam = TargetCamera(c.Target);
                Vector2 s0 = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), s2 = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, (s0 + s2) * 0.5f, null, out var centre);
                float scale = Mathf.Max(0.0001f, _canvas.scaleFactor);
                float diameter = Mathf.Clamp(Mathf.Max(s2.x - s0.x, s2.y - s0.y) / scale + 50f, 150f, 520f);
                _ring.gameObject.SetActive(true);
                _ring.anchorMin = _ring.anchorMax = new Vector2(0.5f, 0.5f);
                _ring.sizeDelta = Vector2.one * diameter;
                _ring.anchoredPosition = centre;
                // arrow points at the control from the screen centre side
                _pointerDir = centre.y < 0f ? Vector2.down : Vector2.up;
                _pointerBase = centre - _pointerDir * (diameter * 0.5f + 80f);
                _pointer.gameObject.SetActive(true);
                _pointer.anchorMin = _pointer.anchorMax = new Vector2(0.5f, 0.5f);
                _pointer.localRotation = Quaternion.Euler(0f, 0f, _pointerDir.y < 0f ? 180f : 0f);
                // card on the other half of the screen
                cardPos = new Vector2(centre.x < 0f ? canvasRect.width * 0.22f : -canvasRect.width * 0.22f, 40f);
            }
            else { _ring.gameObject.SetActive(false); _pointer.gameObject.SetActive(false); }
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = size;
            _card.anchoredPosition = cardPos;
            _card.SetAsLastSibling();
            Update();
        }

        private static Camera TargetCamera(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            canvas = canvas != null ? canvas.rootCanvas : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        /// <summary>easeOutBack: overshoots a little, then settles (a friendly "pop").</summary>
        public static float Bounce(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            _card.localScale = Vector3.one * Mathf.Max(0.01f, Bounce(_t / 0.45f));
            if (_ring.gameObject.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(_t * 5f) * 0.08f;
                _ring.localScale = Vector3.one * pulse * Mathf.Max(0.01f, Bounce(_t / 0.4f));
                _pointer.anchoredPosition = _pointerBase + _pointerDir * (Mathf.Abs(Mathf.Sin(_t * 4f)) * 26f);
            }
        }
    }
}
