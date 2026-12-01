using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WildSummit.Core;

namespace WildSummit.UI
{
    /// <summary>
    /// Results-screen star reveal (D-67): the three stars pop in one after another; earned stars burst gold with a callback
    /// (chime + vibration by the game), missed stars settle small and dim with a faded caption so the player sees what to
    /// replay for. Runs on unscaled time.
    /// </summary>
    public sealed class StarReveal : MonoBehaviour
    {
        public const float FirstDelay = 0.35f, Interval = 0.38f, PopSeconds = 0.28f;
        public static readonly Color Dim = new Color(0.36f, 0.42f, 0.5f, 0.55f);

        private Image[] _stars;
        private TextMeshProUGUI[] _labels;
        private Action<int> _onEarned;
        private readonly bool[] _earned = new bool[3];
        private float _t = -1f;

        /// <summary>Stars shown so far (0-3) in the current reveal.</summary>
        public int Revealed { get; private set; }
        public bool Playing => _t >= 0f;

        public void Init(Image[] stars, TextMeshProUGUI[] labels, Action<int> onEarned)
        {
            _stars = stars; _labels = labels; _onEarned = onEarned;
        }

        public void Play(LevelStars s)
        {
            for (int i = 0; i < 3; i++)
            {
                _earned[i] = s[i];
                if (_stars[i] != null) { _stars[i].color = _earned[i] ? UiPalette.Gold : Dim; _stars[i].transform.localScale = Vector3.zero; }
                if (_labels[i] != null) { _labels[i].color = _earned[i] ? UiPalette.Cream : Dim; _labels[i].alpha = 0f; }
            }
            Revealed = 0;
            _t = 0f;
        }

        private void Update()
        {
            if (_t < 0f || _stars == null) return;
            _t += Time.unscaledDeltaTime;
            for (int i = 0; i < 3; i++)
            {
                float k = (_t - (FirstDelay + Interval * i)) / PopSeconds;
                if (k < 0f) continue;
                if (Revealed <= i) { Revealed = i + 1; if (_earned[i]) _onEarned?.Invoke(i); }
                float c = Mathf.Clamp01(k);
                if (_stars[i] != null) _stars[i].transform.localScale = Vector3.one * (_earned[i] ? Pop(c) : Mathf.Lerp(0f, 0.82f, c));
                if (_labels[i] != null) _labels[i].alpha = c * (_earned[i] ? 1f : 0.6f);
            }
            if (_t > FirstDelay + Interval * 2f + PopSeconds + 0.05f) _t = -1f;   // finished: final pose held
        }

        private static float Pop(float k) => k < 0.6f ? Mathf.Lerp(0f, 1.3f, k / 0.6f) : Mathf.Lerp(1.3f, 1f, (k - 0.6f) / 0.4f);
    }
}
