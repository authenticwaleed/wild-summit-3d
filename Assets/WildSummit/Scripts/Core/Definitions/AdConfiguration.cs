using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>
    /// Ad settings (D-37/D-41/D-71, MONETIZATION_GUIDE). The repo holds Google's public TEST ids only; the owner's real AdMob
    /// ids live in the git-ignored .env and are written into the build by the release step, then restored.
    /// </summary>
    [CreateAssetMenu(menuName = "Wild Summit/Ad Configuration", fileName = "AdConfiguration")]
    public sealed class AdConfiguration : ScriptableObject
    {
        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestBanner = "ca-app-pub-3940256099942544/9214589741";        // adaptive banner
        public const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";

        public bool adsEnabled = true;
        [Header("Audience (owner: children only, under 13 → Google Play Families policy, D-74)")]
        public bool childDirected = true;           // child-directed requests, G rating, non-personalised, no advertising ID
        [Header("Ad unit ids (test ids in the repo)")]
        public string bannerId = TestBanner;
        public string interstitialId = TestInterstitial;
        public string rewardedId = TestRewarded;
        [Header("Interstitials (guide §4)")]
        public int firstEligibleLevel = 4;          // none during the tutorial or the first three levels
        public int interstitialEveryLevels = 3;     // after every 3 eligible completed levels
        public float cooldownSeconds = 120f;        // between any two full-screen ads
        public int maxPerTenMinutes = 3;
        public float afterLaunchGraceSeconds = 30f; // never right after the app starts
        [Header("Next level (owner request D-73)")]
        public bool interstitialOnNextLevel = true; // a skippable full-screen ad when the player taps Next level...
        public int nextLevelEvery = 2;              // ...on every 2nd tap (owner, kids audience D-74)
        public float nextLevelMinGapSeconds = 120f; // and never two full-screen ads within 2 minutes
        [Header("Privacy")]
        public string privacyPolicyUrl = "";   // public URL of the hosted policy (owner); empty = Settings hides the link
        [Header("Rewarded (guide §5)")]
        public bool rewardedRevive = true;          // fail screen: retry from the checkpoint with full health

        public bool UsesTestIds => bannerId == TestBanner && interstitialId == TestInterstitial && rewardedId == TestRewarded;
    }
}
