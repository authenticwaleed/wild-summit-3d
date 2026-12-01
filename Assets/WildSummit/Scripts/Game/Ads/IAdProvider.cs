using System;

namespace WildSummit.Game.Ads
{
    /// <summary>Ad network abstraction (MONETIZATION_GUIDE §6): AdMob on devices, a mock in the editor and tests.</summary>
    public interface IAdProvider
    {
        /// <summary>Consent check, then SDK start; <paramref name="ready"/> is false when ads may not be requested.</summary>
        void Initialize(Action<bool> ready);
        void LoadBanner(string adUnitId, Action<bool> loaded);
        void SetBannerVisible(bool visible);
        /// <summary>A banner view exists (loaded or loading).</summary>
        bool HasBanner { get; }
        /// <summary>Height of the banner on screen in pixels while it is loaded and shown, else 0.</summary>
        float BannerHeightPixels { get; }
        /// <summary>Banner loaded, shown, hidden or resized.</summary>
        event Action BannerChanged;
        void LoadInterstitial(string adUnitId, Action<bool> loaded);
        bool InterstitialReady { get; }
        void ShowInterstitial(Action closed);
        void LoadRewarded(string adUnitId, Action<bool> loaded);
        bool RewardedReady { get; }
        /// <summary>Calls back once the ad closes: true only if the SDK granted the reward.</summary>
        void ShowRewarded(Action<bool> finished);
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions(Action done);
    }
}
