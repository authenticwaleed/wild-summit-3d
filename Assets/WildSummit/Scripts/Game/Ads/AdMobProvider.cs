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
        private BannerView _banner;
        private bool _bannerLoaded, _bannerWanted;
        private InterstitialAd _interstitial;
        private RewardedAd _rewarded;

        public void Initialize(Action<bool> ready)
        {
            void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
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
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.PG,   // general 13+ audience (D-71); not child-directed, so no age-restricted treatment
            });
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
            var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _banner = new BannerView(adUnitId, size, AdPosition.Bottom);
            _banner.OnBannerAdLoaded += () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _bannerLoaded = true;
                if (_bannerWanted) _banner?.Show(); else _banner?.Hide();
                loaded?.Invoke(true);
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

        public void SetBannerVisible(bool visible)
        {
            if (Debug.isDebugBuild && visible != _bannerWanted) Debug.Log($"[WS-ADS] banner {(visible ? "show" : "hide")} (loaded={_bannerLoaded})");
            _bannerWanted = visible;
            if (_banner == null || !_bannerLoaded) return;
            if (visible) _banner.Show(); else _banner.Hide();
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
