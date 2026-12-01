using System.Collections.Generic;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.Core.Ads
{
    /// <summary>Interstitial pacing rules (MONETIZATION_GUIDE §4), clock injected so they are testable.</summary>
    public sealed class AdFrequency
    {
        private readonly AdConfiguration _c;
        private readonly float _launch;
        private readonly List<float> _shown = new List<float>();
        private float _lastFullScreen = float.NegativeInfinity;

        public int EligibleSinceLast { get; private set; }

        public AdFrequency(AdConfiguration config, float now) { _c = config; _launch = now; }

        public void LevelCompleted(int levelNumber) { if (levelNumber >= _c.firstEligibleLevel) EligibleSinceLast++; }

        public bool InterstitialDue(float now)
        {
            if (_c == null || !_c.adsEnabled) return false;
            if (EligibleSinceLast < _c.interstitialEveryLevels) return false;
            if (now - _launch < _c.afterLaunchGraceSeconds) return false;
            if (now - _lastFullScreen < _c.cooldownSeconds) return false;
            _shown.RemoveAll(t => now - t >= 600f);
            return _shown.Count < _c.maxPerTenMinutes;
        }

        public void InterstitialShown(float now) { EligibleSinceLast = 0; NextTapsSinceAd = 0; _lastFullScreen = now; _shown.Add(now); }

        /// <summary>
        /// Owner request (D-73): a skippable interstitial on every Next level tap, with guardrails: not right after launch,
        /// at least <c>nextLevelMinGapSeconds</c> since the last full-screen ad (including a rewarded one).
        /// </summary>
        public bool NextLevelDue(float now)
        {
            if (_c == null || !_c.adsEnabled || !_c.interstitialOnNextLevel) return false;
            if (NextTapsSinceAd < Mathf.Max(1, _c.nextLevelEvery)) return false;
            if (now - _launch < _c.afterLaunchGraceSeconds) return false;
            return now - _lastFullScreen >= _c.nextLevelMinGapSeconds;
        }

        /// <summary>Next level taps since the last interstitial (every Nth tap may show one, D-74).</summary>
        public int NextTapsSinceAd { get; private set; }
        public void NextLevelTapped() => NextTapsSinceAd++;

        /// <summary>A rewarded ad also starts the cooldown: no interstitial right after it.</summary>
        public void RewardedShown(float now) => _lastFullScreen = now;
    }
}
