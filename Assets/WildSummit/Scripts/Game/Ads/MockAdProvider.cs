using System;

namespace WildSummit.Game.Ads
{
    /// <summary>Editor/test provider: no network, everything succeeds at once (MONETIZATION_GUIDE §6, MockAdProvider).</summary>
    public sealed class MockAdProvider : IAdProvider
    {
        public bool BannerVisible { get; private set; }
        public int InterstitialsShown { get; private set; }
        public int RewardedShown { get; private set; }
        public bool GrantRewards = true;
        public bool PrivacyRequired;

        public void Initialize(Action<bool> ready) => ready?.Invoke(true);
        public void LoadBanner(string id, Action<bool> loaded) => loaded?.Invoke(true);
        public void SetBannerVisible(bool visible) { BannerVisible = visible; BannerChanged?.Invoke(); }
        public bool HasBanner => true;
        public float MockBannerHeight;   // tests can simulate a banner of a given height
        public float BannerHeightPixels => BannerVisible ? MockBannerHeight : 0f;
        public event Action BannerChanged;
        public void LoadInterstitial(string id, Action<bool> loaded) => loaded?.Invoke(true);
        public bool InterstitialReady => true;
        public void ShowInterstitial(Action closed) { InterstitialsShown++; closed?.Invoke(); }
        public void LoadRewarded(string id, Action<bool> loaded) => loaded?.Invoke(true);
        public bool RewardedReady => true;
        public void ShowRewarded(Action<bool> finished) { RewardedShown++; finished?.Invoke(GrantRewards); }
        public bool PrivacyOptionsRequired => PrivacyRequired;
        public void ShowPrivacyOptions(Action done) => done?.Invoke();
    }
}
