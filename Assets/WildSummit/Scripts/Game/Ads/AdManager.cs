using System;
using System.Collections;
using UnityEngine;
using WildSummit.Core.Ads;
using WildSummit.Core.Definitions;

namespace WildSummit.Game.Ads
{
    /// <summary>
    /// One persistent ad manager for every level (MONETIZATION_GUIDE §6). Screens only say whether a banner may show;
    /// interstitials only at natural breaks, paced by <see cref="AdFrequency"/>; rewarded ads only on explicit player choice,
    /// reward granted only from the SDK callback. Offline or without consent nothing shows and nothing blocks the game.
    /// </summary>
    public sealed class AdManager : MonoBehaviour
    {
        /// <summary>Editor and tests use the mock (no network); devices use AdMob.</summary>
        public static Func<IAdProvider> ProviderFactory = () => Application.isEditor ? new MockAdProvider() : (IAdProvider)new AdMobProvider();
        static readonly float[] RetryDelays = { 15f, 30f, 60f, 120f };   // bounded retries per format

        private AdConfiguration _cfg;
        private AdFrequency _freq;
        private IAdProvider _p;
        private bool _ready, _bannerWanted, _bannerLoaded;
        private int _retryBanner, _retryInter, _retryReward;

        public bool Ready => _ready;
        public IAdProvider Provider => _p;
        public bool BannerWanted => _bannerWanted;
        public AdConfiguration Config => _cfg;
        public bool RewardedReady => _ready && _cfg.rewardedRevive && _p.RewardedReady;
        public bool PrivacyOptionsRequired => _p != null && _p.PrivacyOptionsRequired;

        public void Init(AdConfiguration config)
        {
            _cfg = config != null ? config : ScriptableObject.CreateInstance<AdConfiguration>();
            _freq = new AdFrequency(_cfg, Time.realtimeSinceStartup);
            if (!_cfg.adsEnabled) return;
            if (_cfg.UsesTestIds && !Application.isEditor) Debug.Log("[WS-ADS] using Google TEST ad ids (no real ad keys in this build)");
            _p = ProviderFactory();
            if (_p is AdMobProvider admob) admob.ChildDirected = _cfg.childDirected;
            _p.BannerChanged += PushBannerInset;
            _p.Initialize(ok =>
            {
                _ready = ok;
                if (!ok) return;
                LoadBanner(); LoadInterstitial(); LoadRewarded();
            });
        }

        /// <summary>Menus and results: true; gameplay, cutscenes, loading: false (guide §3).</summary>
        public void SetBannerVisible(bool visible)
        {
            _bannerWanted = visible;
            if (!_ready) return;
            if (visible && !_p.HasBanner && _retryBanner >= RetryDelays.Length) { _retryBanner = 0; LoadBanner(); }   // on-demand reload after retries ran out
            _p.SetBannerVisible(visible);
            PushBannerInset();
        }

        /// <summary>Development builds only: shows an interstitial now, ignoring the pacing rules (ad smoke test).</summary>
        public void DebugShowInterstitial(Action then)
        {
            if (!Debug.isDebugBuild || !_ready || !_p.InterstitialReady) { then?.Invoke(); return; }
            _p.SetBannerVisible(false);
            _p.ShowInterstitial(() => { LoadInterstitial(); _p.SetBannerVisible(_bannerWanted); then?.Invoke(); });
        }

        public bool InterstitialReady => _ready && _p.InterstitialReady;

        public void NotifyLevelCompleted(int levelNumber) => _freq?.LevelCompleted(levelNumber);

        /// <summary>At a natural break (leaving the results screen): shows an interstitial if one is due, then continues.</summary>
        public void TryShowInterstitial(Action then)
        {
            float now = Time.realtimeSinceStartup;
            if (!_ready || !_freq.InterstitialDue(now) || !_p.InterstitialReady) { then?.Invoke(); return; }
            _freq.InterstitialShown(now);
            _p.SetBannerVisible(false);
            _p.ShowInterstitial(() => { LoadInterstitial(); _p.SetBannerVisible(_bannerWanted); then?.Invoke(); });
        }

        /// <summary>Owner request (D-73): skippable interstitial when the player taps Next level, then the next level loads.</summary>
        public void TryShowNextLevelInterstitial(Action then)
        {
            float now = Time.realtimeSinceStartup;
            _freq?.NextLevelTapped();
            if (!_ready || !_freq.NextLevelDue(now) || !_p.InterstitialReady) { then?.Invoke(); return; }   // never blocks the player
            _freq.InterstitialShown(now);
            _p.SetBannerVisible(false);
            PushBannerInset();
            _p.ShowInterstitial(() => { LoadInterstitial(); then?.Invoke(); });   // the next level starts right after the ad closes
        }

        /// <summary>Only after an explicit player choice; <paramref name="done"/> gets true once the SDK granted the reward.</summary>
        public void ShowRewarded(Action<bool> done)
        {
            if (!RewardedReady) { done?.Invoke(false); return; }
            _freq.RewardedShown(Time.realtimeSinceStartup);
            _p.SetBannerVisible(false);
            _p.ShowRewarded(earned => { LoadRewarded(); _p.SetBannerVisible(_bannerWanted); done?.Invoke(earned); });
        }

        public void ShowPrivacyOptions() => _p?.ShowPrivacyOptions(null);

        /// <summary>Tests and dev tools: restart the pacing clock as if the app had been running this long.</summary>
        public void ResetPacing(float secondsSinceLaunch) => _freq = new AdFrequency(_cfg, Time.realtimeSinceStartup - secondsSinceLaunch);

        /// <summary>Visible banner height in screen pixels (0 when hidden or not loaded).</summary>
        public float BannerHeightPixels => _ready && _bannerWanted && _p != null ? _p.BannerHeightPixels : 0f;

        /// <summary>Tells every screen how much room the banner takes so no button or card sits under the ad.</summary>
        private void PushBannerInset() => WildSummit.UI.UiKit.ApplyBannerInset(BannerHeightPixels);

        // ------------------------------------------------------------------ loading with bounded retries
        private void LoadBanner() => _p.LoadBanner(_cfg.bannerId, ok =>
        {
            _bannerLoaded = ok;
            if (ok) { _retryBanner = 0; _p.SetBannerVisible(_bannerWanted); }
            else Retry(ref _retryBanner, LoadBanner);
        });

        private void LoadInterstitial() => _p.LoadInterstitial(_cfg.interstitialId, ok => { if (ok) _retryInter = 0; else Retry(ref _retryInter, LoadInterstitial); });
        private void LoadRewarded() => _p.LoadRewarded(_cfg.rewardedId, ok => { if (ok) _retryReward = 0; else Retry(ref _retryReward, LoadRewarded); });

        private void Retry(ref int attempt, Action load)
        {
            if (attempt >= RetryDelays.Length) return;   // give up for this session: no endless request loops offline
            StartCoroutine(After(RetryDelays[attempt++], load));
        }

        private static IEnumerator After(float seconds, Action a)
        {
            yield return new WaitForSecondsRealtime(seconds);
            a?.Invoke();
        }
    }
}
