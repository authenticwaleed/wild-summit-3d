using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>
    /// Letterbox overlay for level intro fly-overs (D-59): black bars slide in, the level title fades in bottom-left and a
    /// "tap to skip" hint sits bottom-right. Visual only; skipping is detected by the gameplay controller.
    /// </summary>
    public sealed class IntroOverlay : MonoBehaviour
    {
        private RectTransform _top, _bottom;
        private CanvasGroup _text;
        private float _target, _amount;

        public static IntroOverlay Build(string title, string subtitle, string skipHint)
        {
            var canvas = UiKit.CreateCanvas("IntroOverlay", 40);
            var o = canvas.gameObject.AddComponent<IntroOverlay>();
            o._top = UiKit.Image(canvas.transform, "BarTop", Color.black).rectTransform;
            o._bottom = UiKit.Image(canvas.transform, "BarBottom", Color.black).rectTransform;
            foreach (var bar in new[] { o._top, o._bottom })
            {
                bool top = bar == o._top;
                bar.anchorMin = new Vector2(0f, top ? 1f : 0f); bar.anchorMax = new Vector2(1f, top ? 1f : 0f);
                bar.pivot = new Vector2(0.5f, top ? 1f : 0f);
                bar.sizeDelta = new Vector2(0f, 0f);
            }
            var textRoot = UiKit.Rect(canvas.transform, "Text");
            UiKit.Stretch(textRoot);
            o._text = textRoot.gameObject.AddComponent<CanvasGroup>();
            o._text.alpha = 0f;
            // all text sits inside the bottom bar (on black), never over the scene
            var t = UiKit.Title(textRoot, "Title", title, 54, UiPalette.Gold, 0.2f, TextAlignmentOptions.BottomLeft);
            UiKit.Place(t.rectTransform, new Vector2(0f, 0f), new Vector2(1100, 70), new Vector2(70, 62), new Vector2(0f, 0f));
            if (!string.IsNullOrEmpty(subtitle))
            {
                var s = UiKit.Text(textRoot, "Subtitle", subtitle, 30, UiPalette.Cream, TextAlignmentOptions.BottomLeft);
                UiKit.Place(s.rectTransform, new Vector2(0f, 0f), new Vector2(1100, 44), new Vector2(72, 20), new Vector2(0f, 0f));
            }
            var k = UiKit.Text(textRoot, "Skip", skipHint, 30, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.BottomRight);
            UiKit.Place(k.rectTransform, new Vector2(1f, 0f), new Vector2(600, 50), new Vector2(-70, 40), new Vector2(1f, 0f));
            o._target = 1f;
            return o;
        }

        /// <summary>Slide the bars out and destroy the overlay.</summary>
        public void Close() => _target = 0f;

        private void Update()
        {
            _amount = Mathf.MoveTowards(_amount, _target, Time.unscaledDeltaTime * 2.5f);
            float h = Mathf.SmoothStep(0f, 1f, _amount) * 150f;   // bar height in reference pixels (1920×1080 reference)
            _top.sizeDelta = new Vector2(0f, h);
            _bottom.sizeDelta = new Vector2(0f, h);
            _text.alpha = Mathf.Clamp01(_amount * 2f - 0.6f);
            if (_target <= 0f && _amount <= 0f) Destroy(gameObject);
        }
    }
}
