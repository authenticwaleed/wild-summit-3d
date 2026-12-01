using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace WildSummit.Game.Ads
{
    /// <summary>
    /// Google AdMob via the official Google Mobile Ads Unity plugin 11.7.0 (owner-approved, D-71). Order per Google: UMP consent
    /// update → consent form if required → MobileAds.Initialize only when ads may be requested. SDK callbacks can arrive on a
    /// background thread, so every one is marshalled to Unity's main thread with MobileAdsEventExecutor.
    /// </summary>
    public sealed class AdMobProvider : IAdProvider
    {
        private bool _initStarted, _sdkReady;
        /// <summary>Children-only audience (D-74): child-directed requests, G rating, consent tagged under age.</summary>
        public bool ChildDirected = true;
        private BannerView _banner;
        private bool _bannerLoaded, _bannerWanted;
        private InterstitialAd _interstitial;
        private RewardedAd _rewarded;

        public void Initialize(Action<bool> ready)
        {
            void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = ChildDirected };
            ConsentInformation.Update(request, updateError =>
            {
                if (updateError != null) Debug.LogWarning("[WS-ADS] consent update: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("[WS-ADS] consent form: " + formError.Message);
                    Main(() => StartSdk(ready));
                });
            });
            // consent from an earlier session: start right away (the update above refreshes it)
            if (ConsentInformation.CanRequestAds()) StartSdk(ready);
        }

        private void StartSdk(Action<bool> ready)
        {
            if (_initStarted) return;
            if (!ConsentInformation.CanRequestAds()) { ready?.Invoke(false); return; }
            _initStarted = true;
            MobileAds.SetRequestConfiguration(ChildDirected
                ? new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G, AgeRestrictedTreatment = AgeRestrictedTreatment.Child }   // Families policy (D-74)
                : new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.PG });
            MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _sdkReady = status != null;
                Debug.Log("[WS-ADS] SDK ready=" + _sdkReady);
                ready?.Invoke(_sdkReady);
            }));
        }

        // ------------------------------------------------------------------ banner (anchored adaptive, bottom)
        public void LoadBanner(string adUnitId, Action<bool> loaded)
        {
            if (!_sdkReady) { loaded?.Invoke(false); return; }
            _banner?.Destroy();
            var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(SafeWidthDp());
            _banner = new BannerView(adUnitId, size, AdPosition.Bottom);
            _banner.OnBannerAdLoaded += () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _bannerLoaded = true;
                if (Debug.isDebugBuild && _banner != null)
                    Debug.Log($"[WS-ADS] banner geometry {_banner.GetWidthInPixels():0}x{_banner.GetHeightInPixels():0}px screen {Screen.width}x{Screen.height} safe {Screen.safeArea} scale {MobileAds.Utils.GetDeviceScale():0.###} safeDp {MobileAds.Utils.GetDeviceSafeWidth()}");
                if (_bannerWanted) _banner?.Show(); else _banner?.Hide();
                loaded?.Invoke(true);
                BannerChanged?.Invoke();
            });
            _banner.OnBannerAdLoadFailed += err => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning("[WS-ADS] banner load failed: " + err?.GetMessage());
                if (_bannerLoaded) return;          // a background refresh failed: keep showing the last ad (SDK retries itself)
                _banner?.Destroy(); _banner = null;
                loaded?.Invoke(false);
            });
            _banner.Hide();
            _banner.LoadAd(new AdRequest());
        }

        public bool HasBanner => _banner != null;
        public float BannerHeightPixels => _banner != null && _bannerLoaded && _bannerWanted ? _banner.GetHeightInPixels() : 0f;
        public event Action BannerChanged;

        /// <summary>
        /// Banner width in dp that fits the screen's SAFE area. Measured on a cutout phone (D-73): the plugin's
        /// GetDeviceSafeWidth returned the full width (914 dp) while Android's safe area was 2272 px (865 dp at 2.625),
        /// so the banner ran 128 px past the right edge. Unity's Screen.safeArea is authoritative.
        /// </summary>
        private static int SafeWidthDp()
        {
            float scale = MobileAds.Utils.GetDeviceScale();
            float safePx = Screen.safeArea.width;
            if (scale > 0.1f && safePx > 0f) return Mathf.Max(320, Mathf.FloorToInt(safePx / scale));
            int dp = MobileAds.Utils.GetDeviceSafeWidth();
            return dp > 0 ? dp : AdSize.FullWidth;
        }

        public void SetBannerVisible(bool visible)
        {
            if (Debug.isDebugBuild && visible != _bannerWanted) Debug.Log($"[WS-ADS] banner {(visible ? "show" : "hide")} (loaded={_bannerLoaded})");
            _bannerWanted = visible;
            if (_banner == null || !_bannerLoaded) return;
            if (visible) _banner.Show(); else _banner.Hide();
            BannerChanged?.Invoke();
        }

        // ------------------------------------------------------------------ interstitial
        public bool InterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        public void LoadInterstitial(string adUnitId, Action<bool> loaded)
        {
            if (!_sdkReady) { loaded?.Invoke(false); return; }
            InterstitialAd.Load(adUnitId, new AdRequest(), (ad, err) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (err != null || ad == null) { Debug.LogWarning("[WS-ADS] interstitial failed: " + err?.GetMessage()); loaded?.Invoke(false); return; }
                _interstitial?.Destroy();
                _interstitial = ad;
                loaded?.Invoke(true);
            }));
        }

        public void ShowInterstitial(Action closed)
        {
            var ad = _interstitial;
            if (ad == null || !ad.CanShowAd()) { closed?.Invoke(); return; }
            _interstitial = null;
            bool done = false;
            void Finish() { if (done) return; done = true; ad.Destroy(); closed?.Invoke(); }
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.Show();
        }

        // ------------------------------------------------------------------ rewarded
        public bool RewardedReady => _rewarded != null && _rewarded.CanShowAd();

        public void LoadRewarded(string adUnitId, Action<bool> loaded)
        {
            if (!_sdkReady) { loaded?.Invoke(false); return; }
            RewardedAd.Load(adUnitId, new AdRequest(), (ad, err) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (err != null || ad == null) { Debug.LogWarning("[WS-ADS] rewarded failed: " + err?.GetMessage()); loaded?.Invoke(false); return; }
                _rewarded?.Destroy();
                _rewarded = ad;
                loaded?.Invoke(true);
            }));
        }

        public void ShowRewarded(Action<bool> finished)
        {
            var ad = _rewarded;
            if (ad == null || !ad.CanShowAd()) { finished?.Invoke(false); return; }
            _rewarded = null;
            bool earned = false, done = false;
            void Finish() { if (done) return; done = true; ad.Destroy(); finished?.Invoke(earned); }   // one result, never twice
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(() => earned = true));
        }

        // ------------------------------------------------------------------ privacy options (UMP)
        public bool PrivacyOptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions(Action done)
        {
            ConsentForm.ShowPrivacyOptionsForm(err => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (err != null) Debug.LogWarning("[WS-ADS] privacy options: " + err.Message);
                done?.Invoke();
            }));
        }
    }
}
