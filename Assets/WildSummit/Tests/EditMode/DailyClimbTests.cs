using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WildSummit.Core.Data;
using WildSummit.Progression;

namespace WildSummit.Tests.EditMode
{
    /// <summary>Daily Climb (D-69): date-seeded pick, twist rules, streaks and badges.</summary>
    public class DailyClimbTests
    {
        private static readonly List<string> Built = new List<string> { "WS001", "WS002", "WS003", "WS004", "WS005" };

        [Test]
        public void Pick_SameDateSamePick_VariesAcrossDays_OnlyFinishedLevels()
        {
            var done = new HashSet<string> { "WS001", "WS002", "WS003", "WS004", "WS005" };
            var a = DailyChallenge.Pick(20261201, Built, done.Contains, id => 80f);
            var b = DailyChallenge.Pick(20261201, Built, done.Contains, id => 80f);
            Assert.AreEqual(a.LevelId, b.LevelId); Assert.AreEqual(a.Twist, b.Twist);
            var levels = new HashSet<string>(); var twists = new HashSet<DailyTwist>();
            for (int d = 1; d <= 28; d++) { var p = DailyChallenge.Pick(20270200 + d, Built, done.Contains, id => 80f); levels.Add(p.LevelId); twists.Add(p.Twist); }
            Assert.GreaterOrEqual(levels.Count, 3, "different levels on different days");
            Assert.AreEqual(4, twists.Count, "all four twists show up within a month");
            var partial = new HashSet<string> { "WS001", "WS002" };
            for (int d = 1; d <= 28; d++)
                Assert.IsTrue(partial.Contains(DailyChallenge.Pick(20270300 + d, Built, partial.Contains, id => 80f).LevelId), "never a level the player has not finished");
            Assert.IsFalse(DailyChallenge.Pick(20261201, Built, id => false, id => -1f).Valid, "nothing finished = no daily");
        }

        [Test]
        public void TimeTrial_TargetIsBestPlus15PercentRoundedUpTo5s_NoBestFallsBackToExplorer()
        {
            var done = new HashSet<string>(Built);
            DailyPick tt = default; int date = 0;
            var day = new System.DateTime(2027, 1, 1);
            for (int i = 0; i < 365 && !tt.Valid; i++, day = day.AddDays(1))
            {
                int d = DailyChallenge.DateKey(day);
                var p = DailyChallenge.Pick(d, Built, done.Contains, id => 62f);
                if (p.Twist == DailyTwist.TimeTrial) { tt = p; date = d; }
            }
            Assert.IsTrue(tt.Valid, "time trials appear");
            Assert.AreEqual(75f, tt.TargetSeconds, 0.001f, "62 s * 1.15 = 71.3 -> 75 s");
            var noBest = DailyChallenge.Pick(date, Built, done.Contains, id => -1f);
            Assert.AreEqual(DailyTwist.Explorer, noBest.Twist, "no time to beat yet -> explorer");
        }

        [Test]
        public void Succeeded_FollowsTheTwist()
        {
            Assert.IsTrue(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.TimeTrial, TargetSeconds = 60 }, 59f, 3, 1, false));
            Assert.IsFalse(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.TimeTrial, TargetSeconds = 60 }, 61f, 0, 0, true));
            Assert.IsFalse(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.NoSetbacks }, 10f, 0, 1, true), "a hit is a setback");
            Assert.IsTrue(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.NoSetbacks }, 10f, 0, 0, false));
            Assert.IsFalse(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.Collector }, 10f, 0, 0, false));
            Assert.IsTrue(DailyChallenge.Succeeded(new DailyPick { Twist = DailyTwist.Explorer }, 999f, 5, 5, false));
        }

        [Test]
        public void Streak_ConsecutiveDaysGrow_SameDayCountsOnce_MissedDayResets_AcrossMonthAndYear()
        {
            var r = new DailyRecord(); var p = new ProgressionModel();
            var o1 = DailyStreak.Record(r, 20261230, p);
            Assert.AreEqual(1, o1.Streak); Assert.AreEqual("badge.daily_first", o1.NewBadge);
            Assert.AreEqual(2, DailyStreak.Record(r, 20261231, p).Streak);
            var o3 = DailyStreak.Record(r, 20270101, p);
            Assert.AreEqual(3, o3.Streak, "new year's day continues the streak"); Assert.AreEqual("badge.daily_streak_3", o3.NewBadge);
            Assert.IsTrue(DailyStreak.Record(r, 20270101, p).AlreadyDoneToday, "a second run the same day does not count");
            Assert.AreEqual(3, r.streak);
            Assert.AreEqual(0, DailyStreak.Current(r, 20270103), "a missed day shows streak 0");
            Assert.AreEqual(1, DailyStreak.Record(r, 20270103, p).Streak, "and restarts at 1");
            Assert.AreEqual(3, r.bestStreak, "best streak kept");
            Assert.AreEqual(4, r.completions);
            Assert.IsTrue(p.Badges.Contains("badge.daily_streak_3"));
            Assert.AreEqual(1, DailyStreak.DaysBetween(20270228, 20270301), "month boundary");
        }

        [Test]
        public void Unlock_AfterFinishingLevel2()
        {
            var p = new ProgressionModel();
            Assert.IsFalse(DailyChallenge.Unlocked(p));
            p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 60, Stars = 1 });
            Assert.IsFalse(DailyChallenge.Unlocked(p));
            p.Complete(new LevelCompletion { LevelId = "WS002", Seconds = 80, Stars = 1 });
            Assert.IsTrue(DailyChallenge.Unlocked(p));
        }
    }
}
