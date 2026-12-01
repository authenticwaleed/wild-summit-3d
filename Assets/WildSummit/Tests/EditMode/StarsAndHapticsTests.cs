using System;
using NUnit.Framework;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Data;
using WildSummit.Progression;

namespace WildSummit.Tests.EditMode
{
    /// <summary>Earned stars (D-67) and phone vibration (D-68).</summary>
    public class StarsAndHapticsTests
    {
        [Test]
        public void LevelStars_FinishedCleanDiscovery_RulesHold()
        {
            Assert.AreEqual(3, LevelStars.Evaluate(true, 0, 0, true).Count, "perfect run = 3 stars");
            var fell = LevelStars.Evaluate(true, 1, 0, true);
            Assert.IsTrue(fell.Finished); Assert.IsFalse(fell.NoSetbacks); Assert.IsTrue(fell.Discovery); Assert.AreEqual(2, fell.Count);
            Assert.IsFalse(LevelStars.Evaluate(true, 0, 1, false).NoSetbacks, "a hazard hit is a setback");
            Assert.AreEqual(1, LevelStars.Evaluate(true, 3, 2, false).Count, "finishing always earns one star");
            Assert.AreEqual(0, LevelStars.Evaluate(false, 0, 0, true).Count, "no stars without finishing");
        }

        [Test]
        public void Progression_KeepsBestStars_ReplaysImprove_WorseRunsNeverLower_AdAssistDoesNotCount()
        {
            var p = new ProgressionModel();
            var first = p.Complete(new LevelCompletion { LevelId = "WS002", Seconds = 90, Falls = 2, Stars = 1 });
            Assert.AreEqual(1, p.StarsFor("WS002", "WS002.OPT"));
            Assert.IsFalse(first.NewBestStars, "a first finish is not a 'record'");
            var replay = p.Complete(new LevelCompletion { LevelId = "WS002", Seconds = 95, Falls = 0, Stars = 3, IsReplay = true });
            Assert.IsTrue(replay.NewBestStars, "improving stars is announced");
            Assert.AreEqual(3, p.StarsFor("WS002", "WS002.OPT"), "replays can win missing stars");
            p.Complete(new LevelCompletion { LevelId = "WS002", Seconds = 80, Falls = 3, Stars = 1 });
            Assert.AreEqual(3, p.StarsFor("WS002", "WS002.OPT"), "a worse run never lowers stars");
            p.Complete(new LevelCompletion { LevelId = "WS003", Seconds = 70, Falls = 0, Stars = 3, AdAssisted = true });
            Assert.AreEqual(1, p.StarsFor("WS003", "WS003.OPT"), "ad-assisted runs only count as finished (D-39)");
            Assert.AreEqual(0, p.StarsFor("WS004", "WS004.OPT"), "never completed = no stars");
        }

        [Test]
        public void LegacySave_WithoutStarRecord_DerivesStarsFromFallsAndToken()
        {
            var d = new SaveData();
            d.campaign.unlockedLevels.Add("WS001"); d.campaign.unlockedLevels.Add("WS002"); d.campaign.unlockedLevels.Add("WS003");
            d.campaign.completedLevels.Add("WS001"); d.campaign.completedLevels.Add("WS002");
            d.records.levels.Add(new LevelRecord { levelId = "WS001", bestTimeNormal = 60f, bestFalls = 0, completions = 1 });
            d.records.levels.Add(new LevelRecord { levelId = "WS002", bestTimeNormal = 80f, bestFalls = 2, completions = 1 });
            d.records.tokens.Add("WS001.OPT");
            var p = new ProgressionModel();
            p.ImportFrom(d);
            Assert.AreEqual(3, p.StarsFor("WS001", "WS001.OPT"), "clean run + token in an old save = 3 stars");
            Assert.AreEqual(1, p.StarsFor("WS002", "WS002.OPT"), "falls and no token = 1 star");
            Assert.AreEqual(0, p.StarsFor("WS003", "WS003.OPT"), "unlocked but not finished = 0");
        }

        [Test]
        public void SaveJson_RoundTripsBestStars_OldJsonHasNoStarRecord()
        {
            var back = JsonUtility.FromJson<LevelRecord>(JsonUtility.ToJson(new LevelRecord { levelId = "WS004", bestStars = 2, completions = 1 }));
            Assert.AreEqual(2, back.bestStars);
            var old = JsonUtility.FromJson<LevelRecord>("{\"levelId\":\"WS001\",\"bestTimeNormal\":60,\"bestFalls\":0,\"completions\":1}");
            Assert.LessOrEqual(old.bestStars, 0, "saves from before stars carry no record (derived on read)");
            var snap = JsonUtility.FromJson<CheckpointSnapshot>("{\"levelId\":\"WS004\",\"checkpointId\":\"CP1\",\"falls\":1}");
            Assert.AreEqual(0, snap.hits, "old checkpoint saves load with zero hazard hits");
        }

        [Test]
        public void Haptics_SwitchedOff_PlaysNothing_SamePulseTwiceInOneBeatPlaysOnce()
        {
            int n = 0;
            Action<HapticKind> h = k => n++;
            bool was = Haptics.Enabled;
            Haptics.Pulsed += h;
            try
            {
                Haptics.Enabled = false;
                Haptics.Play(HapticKind.Hit);
                Assert.AreEqual(0, n, "Settings → Vibration off = no pulses");
                Haptics.Enabled = true;
                Haptics.ResetStats();
                Haptics.Play(HapticKind.Hit);
                Haptics.Play(HapticKind.Hit);
                Assert.AreEqual(1, n, "a duplicate pulse in the same beat is dropped");
                Haptics.Play(HapticKind.Grab);
                Assert.AreEqual(2, n, "a different pulse plays");
            }
            finally { Haptics.Pulsed -= h; Haptics.Enabled = was; }
        }

        [Test]
        public void Haptics_EveryEventHasAShortDistinctPattern()
        {
            var kinds = (HapticKind[])Enum.GetValues(typeof(HapticKind));
            Assert.AreEqual(kinds.Length, Haptics.KindCount, "one pattern per event kind");
            foreach (var k in kinds)
            {
                long ms = Haptics.TotalMilliseconds(k);
                Assert.Greater(ms, 0, k + " vibrates");
                Assert.LessOrEqual(ms, 450, k + " stays short (never a long buzz)");
            }
            Assert.Greater(Haptics.TotalMilliseconds(HapticKind.Hit), Haptics.TotalMilliseconds(HapticKind.Grab), "a hit feels stronger than a grab");
        }
    }
}
