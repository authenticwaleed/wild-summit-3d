using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WildSummit.Core.Ads;
using WildSummit.Core.Definitions;

namespace WildSummit.Tests.EditMode
{
    /// <summary>Ads (D-71, MONETIZATION_GUIDE §4): interstitial pacing, .env handling, no real ids in the repo.</summary>
    public class AdsTests
    {
        private static AdConfiguration Cfg()
        {
            var c = ScriptableObject.CreateInstance<AdConfiguration>();
            c.afterLaunchGraceSeconds = 90f; c.cooldownSeconds = 120f; c.maxPerTenMinutes = 3; c.interstitialEveryLevels = 3; c.firstEligibleLevel = 4;
            return c;
        }

        [Test]
        public void Interstitial_NotInFirstThreeLevels_EveryThreeEligible_CooldownAndCap()
        {
            var f = new AdFrequency(Cfg(), 0f);
            f.LevelCompleted(1); f.LevelCompleted(2); f.LevelCompleted(3);
            Assert.IsFalse(f.InterstitialDue(1000f), "levels 1-3 never count");
            f.LevelCompleted(4); f.LevelCompleted(5);
            Assert.IsFalse(f.InterstitialDue(1000f), "only two eligible levels");
            f.LevelCompleted(4);
            Assert.IsTrue(f.InterstitialDue(1000f), "third eligible completion");
            Assert.IsFalse(new AdFrequency(Cfg(), 0f).InterstitialDue(1000f), "fresh session has nothing due");
            var early = new AdFrequency(Cfg(), 0f); early.LevelCompleted(4); early.LevelCompleted(4); early.LevelCompleted(4);
            Assert.IsFalse(early.InterstitialDue(30f), "never right after launch");
            f.InterstitialShown(1000f);
            Assert.AreEqual(0, f.EligibleSinceLast);
            for (int i = 0; i < 3; i++) f.LevelCompleted(5);
            Assert.IsFalse(f.InterstitialDue(1100f), "120 s cooldown");
            Assert.IsTrue(f.InterstitialDue(1121f));
        }

        [Test]
        public void Interstitial_AtMostThreePerTenMinutes_AndNotRightAfterRewarded()
        {
            var c = Cfg(); c.cooldownSeconds = 1f; c.interstitialEveryLevels = 1;
            var f = new AdFrequency(c, 0f);
            float t = 100f;
            for (int i = 0; i < 3; i++) { f.LevelCompleted(9); Assert.IsTrue(f.InterstitialDue(t)); f.InterstitialShown(t); t += 10f; }
            f.LevelCompleted(9);
            Assert.IsFalse(f.InterstitialDue(t), "cap: 3 per 10 minutes");
            Assert.IsTrue(f.InterstitialDue(100f + 600f), "window slides");
            var g = new AdFrequency(Cfg(), 0f);
            for (int i = 0; i < 3; i++) g.LevelCompleted(6);
            g.RewardedShown(500f);
            Assert.IsFalse(g.InterstitialDue(560f), "no interstitial right after a rewarded ad");
        }

        [Test]
        public void NextLevel_Every2ndTap_NotAfterLaunch_TwoMinutesApart()
        {
            var c = Cfg(); c.interstitialOnNextLevel = true; c.nextLevelEvery = 2; c.nextLevelMinGapSeconds = 120f; c.afterLaunchGraceSeconds = 30f;
            var f = new AdFrequency(c, 0f);
            f.NextLevelTapped();
            Assert.IsFalse(f.NextLevelDue(500f), "1st Next tap: no ad (kids: every 2nd tap, D-74)");
            f.NextLevelTapped();
            Assert.IsFalse(f.NextLevelDue(10f), "not right after launch");
            Assert.IsTrue(f.NextLevelDue(500f), "2nd Next tap: ad");
            f.InterstitialShown(500f);
            Assert.AreEqual(0, f.NextTapsSinceAd);
            f.NextLevelTapped(); f.NextLevelTapped();
            Assert.IsFalse(f.NextLevelDue(600f), "never two full-screen ads within 2 minutes");
            Assert.IsTrue(f.NextLevelDue(621f));
            f.RewardedShown(700f);
            Assert.IsFalse(f.NextLevelDue(760f), "not right after a rewarded ad");
            c.interstitialOnNextLevel = false;
            Assert.IsFalse(f.NextLevelDue(5000f), "switchable off");
        }

        [Test]
        public void ChildrenOnly_IsTheShippedSetting()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<AdConfiguration>("Assets/WildSummit/Data/AdConfiguration.asset");
            Assert.IsTrue(cfg.childDirected, "children-only audience: child-directed ads (Families policy, D-74)");
            Assert.AreEqual(2, cfg.nextLevelEvery);
            Assert.GreaterOrEqual(cfg.nextLevelMinGapSeconds, 120f);
            CollectionAssert.Contains(WildSummit.EditorTools.Build.AndroidManifestPatcher.RemovedPermissions, "com.google.android.gms.permission.AD_ID");
        }

        [Test]
        public void Disabled_ShowsNothing()
        {
            var c = Cfg(); c.adsEnabled = false;
            var f = new AdFrequency(c, 0f);
            for (int i = 0; i < 5; i++) f.LevelCompleted(10);
            Assert.IsFalse(f.InterstitialDue(5000f));
        }

        [Test]
        public void EnvFile_ParsesKeyValues_IgnoresCommentsAndBlanks()
        {
            string path = Path.Combine(Path.GetTempPath(), "ws_env_test.env");
            File.WriteAllText(path, "# comment\n\nWS_KEY_ALIAS=upload\nADMOB_APP_ID_ANDROID = ca-app-pub-1~2 \nEMPTY=\nQUOTED=\"x y\"\nnot a pair\n");
            var env = WildSummit.EditorTools.Build.AndroidRelease.LoadEnv(path);
            Assert.AreEqual("upload", env["WS_KEY_ALIAS"]);
            Assert.AreEqual("ca-app-pub-1~2", env["ADMOB_APP_ID_ANDROID"]);
            Assert.AreEqual("", env["EMPTY"]);
            Assert.AreEqual("x y", env["QUOTED"]);
            Assert.IsFalse(env.ContainsKey("not a pair"));
            File.Delete(path);
            Assert.AreEqual(0, WildSummit.EditorTools.Build.AndroidRelease.LoadEnv(path).Count, "missing file = empty");
        }

        [Test]
        public void Repo_HoldsOnlyGoogleTestIds_RealIdsComeFromEnv()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<AdConfiguration>("Assets/WildSummit/Data/AdConfiguration.asset");
            Assert.IsNotNull(cfg, "ad configuration asset");
            Assert.IsTrue(cfg.UsesTestIds, "committed config uses Google's test ad units");
            Assert.IsTrue(string.IsNullOrEmpty(cfg.privacyPolicyUrl), "policy URL is injected at release build time");
            var gma = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
            Assert.IsNotNull(gma, "Google Mobile Ads settings asset");
            Assert.AreEqual(AdConfiguration.TestAppId, new SerializedObject(gma).FindProperty("adMobAndroidAppId").stringValue, "committed App ID is Google's test App ID");
            Assert.IsTrue(File.ReadAllText(".gitignore").Contains("\n.env\n"), ".env is git-ignored");
        }
    }
}
