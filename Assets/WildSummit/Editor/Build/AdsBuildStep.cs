using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.EditorTools.Build
{
    /// <summary>
    /// Release builds only (D-71): writes the owner's AdMob App ID, ad unit ids and privacy-policy URL from the git-ignored .env
    /// into the Google Mobile Ads settings and the AdConfiguration asset just for the build, then restores the committed
    /// TEST values so real ids never reach git. Empty .env values keep Google's test ids (safe for closed testing).
    /// </summary>
    [InitializeOnLoad]
    public static class AdsBuildStep
    {
        public const string ConfigPath = "Assets/WildSummit/Data/AdConfiguration.asset";
        public const string GmaSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        static AdsBuildStep()
        {
            AndroidRelease.BeforeReleaseBuild += Apply;
            AndroidRelease.AfterReleaseBuild += Restore;
        }

        /// <summary>What the last release build used (for the build log; never the ids themselves).</summary>
        public static string LastSummary { get; private set; } = "";

        static void Apply(IReadOnlyDictionary<string, string> env)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<AdConfiguration>(ConfigPath);
            string V(string k) => env.TryGetValue(k, out var v) ? v : "";
            string appId = V("ADMOB_APP_ID_ANDROID");
            bool real = !string.IsNullOrEmpty(appId);
            SetGmaAppId(real ? appId : AdConfiguration.TestAppId);
            if (cfg != null)
            {
                if (!string.IsNullOrEmpty(V("ADMOB_BANNER_ANDROID"))) cfg.bannerId = V("ADMOB_BANNER_ANDROID");
                if (!string.IsNullOrEmpty(V("ADMOB_INTERSTITIAL_ANDROID"))) cfg.interstitialId = V("ADMOB_INTERSTITIAL_ANDROID");
                if (!string.IsNullOrEmpty(V("ADMOB_REWARDED_ANDROID"))) cfg.rewardedId = V("ADMOB_REWARDED_ANDROID");
                cfg.privacyPolicyUrl = V("PRIVACY_POLICY_URL");
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
            }
            LastSummary = real ? (cfg != null && !cfg.UsesTestIds ? "REAL AdMob ids from .env" : "real App ID, TEST ad units (fill the unit ids in .env)")
                               : "TEST ads (no AdMob keys in .env yet)";
            Debug.Log("[WS-RELEASE] ads: " + LastSummary + (cfg != null && !string.IsNullOrEmpty(cfg.privacyPolicyUrl) ? "; privacy policy link set" : "; no privacy policy URL"));
        }

        static void Restore()
        {
            SetGmaAppId(AdConfiguration.TestAppId);
            var cfg = AssetDatabase.LoadAssetAtPath<AdConfiguration>(ConfigPath);
            if (cfg != null)
            {
                cfg.bannerId = AdConfiguration.TestBanner; cfg.interstitialId = AdConfiguration.TestInterstitial; cfg.rewardedId = AdConfiguration.TestRewarded;
                cfg.privacyPolicyUrl = "";
                EditorUtility.SetDirty(cfg);
            }
            AssetDatabase.SaveAssets();
        }

        static void SetGmaAppId(string id)
        {
            var o = AssetDatabase.LoadAssetAtPath<ScriptableObject>(GmaSettingsPath);
            if (o == null) { Debug.LogWarning("[WS-RELEASE] Google Mobile Ads settings asset missing: " + GmaSettingsPath); return; }
            var so = new SerializedObject(o);
            var p = so.FindProperty("adMobAndroidAppId");
            if (p == null) return;
            p.stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(o);
        }
    }
}
