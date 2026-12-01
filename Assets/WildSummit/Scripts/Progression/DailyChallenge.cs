using System;
using System.Collections.Generic;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Data;

namespace WildSummit.Progression
{
    /// <summary>The day's extra rule (D-69).</summary>
    public enum DailyTwist { TimeTrial, NoSetbacks, Explorer, Collector }

    /// <summary>Today's Daily Climb: which finished level, which twist, and the time to beat (time trial only).</summary>
    public struct DailyPick
    {
        public int Date;             // yyyymmdd (device local date)
        public string LevelId;       // null = nothing eligible yet
        public DailyTwist Twist;
        public float TargetSeconds;  // time trial only
        public bool Valid => !string.IsNullOrEmpty(LevelId);
    }

    /// <summary>
    /// Daily Climb (D-69): one already-finished level per day with a twist, chosen offline from the date so every player
    /// who has reached that level gets the same challenge. Runs are isolated replays (campaign untouched); a completed
    /// daily extends the streak. No coins or shop (D-40): rewards are the streak and badges.
    /// </summary>
    public static class DailyChallenge
    {
        public const string UnlockLevel = "WS002";          // finish Level 2 to unlock
        public const float TimeTrialFactor = 1.15f;         // your best time + 15 %, rounded up to 5 s
        public static readonly int[] StreakBadges = { 3, 7, 30 };

        public static int DateKey(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
        public static DateTime FromKey(int key) => new DateTime(key / 10000, key / 100 % 100, key % 100);
        public static int Today() => DateKey(DateTime.Now);

        public static bool Unlocked(ProgressionModel p) => p != null && p.IsCompleted(UnlockLevel);

        /// <summary>
        /// Picks the day's level from <paramref name="builtLevels"/> (playable levels in ID order) using a date seed; when the
        /// player has not finished the drawn level yet, the nearest finished level below it is used instead.
        /// </summary>
        public static DailyPick Pick(int dateKey, IList<string> builtLevels, Func<string, bool> completed, Func<string, float> bestTime)
        {
            var pick = new DailyPick { Date = dateKey };
            if (builtLevels == null || builtLevels.Count == 0 || completed == null) return pick;
            var rng = new Pcg32(Pcg32.SeedFrom("daily-climb", dateKey.ToString()));
            int idx = rng.Range(0, builtLevels.Count);
            var twist = (DailyTwist)rng.Range(0, 4);
            for (int i = idx; i >= 0 && pick.LevelId == null; i--) if (completed(builtLevels[i])) pick.LevelId = builtLevels[i];
            for (int i = idx + 1; i < builtLevels.Count && pick.LevelId == null; i++) if (completed(builtLevels[i])) pick.LevelId = builtLevels[i];
            if (pick.LevelId == null) return pick;
            float best = bestTime != null ? bestTime(pick.LevelId) : -1f;
            if (twist == DailyTwist.TimeTrial)
            {
                if (best > 0f) pick.TargetSeconds = Mathf.Ceil(best * TimeTrialFactor / 5f) * 5f;
                else twist = DailyTwist.Explorer;   // no time to beat yet
            }
            pick.Twist = twist;
            return pick;
        }

        /// <summary>Did a finished run meet the twist?</summary>
        public static bool Succeeded(DailyPick pick, float seconds, int falls, int hits, bool discovery)
        {
            switch (pick.Twist)
            {
                case DailyTwist.TimeTrial: return seconds <= pick.TargetSeconds + 0.001f;
                case DailyTwist.NoSetbacks: return falls <= 0 && hits <= 0;
                case DailyTwist.Collector: return discovery;
                default: return true;
            }
        }
    }

    /// <summary>Result of recording a completed daily.</summary>
    public struct DailyOutcome
    {
        public bool AlreadyDoneToday;
        public int Streak, BestStreak;
        public string NewBadge;   // badge id earned by this completion, or null
    }

    /// <summary>Daily streak bookkeeping (stored in the save's records).</summary>
    public static class DailyStreak
    {
        public static bool DoneOn(DailyRecord r, int dateKey) => r != null && r.lastDate == dateKey;

        /// <summary>Current streak as of <paramref name="dateKey"/>: 0 once a day has been missed.</summary>
        public static int Current(DailyRecord r, int dateKey)
        {
            if (r == null || r.lastDate <= 0) return 0;
            if (r.lastDate == dateKey) return r.streak;
            return DaysBetween(r.lastDate, dateKey) == 1 ? r.streak : 0;
        }

        public static DailyOutcome Record(DailyRecord r, int dateKey, ProgressionModel progression)
        {
            var o = new DailyOutcome();
            if (r.lastDate == dateKey) { o.AlreadyDoneToday = true; o.Streak = r.streak; o.BestStreak = r.bestStreak; return o; }
            r.streak = r.lastDate > 0 && DaysBetween(r.lastDate, dateKey) == 1 ? r.streak + 1 : 1;
            r.lastDate = dateKey;
            r.completions++;
            r.bestStreak = Math.Max(r.bestStreak, r.streak);
            o.Streak = r.streak; o.BestStreak = r.bestStreak;
            if (progression != null)
            {
                if (r.completions == 1 && progression.AwardBadge("badge.daily_first")) o.NewBadge = "badge.daily_first";
                foreach (int n in DailyChallenge.StreakBadges)
                    if (r.streak >= n && progression.AwardBadge("badge.daily_streak_" + n)) o.NewBadge = "badge.daily_streak_" + n;
            }
            return o;
        }

        public static int DaysBetween(int fromKey, int toKey)
        {
            try { return (int)Math.Round((DailyChallenge.FromKey(toKey) - DailyChallenge.FromKey(fromKey)).TotalDays); }
            catch (ArgumentException) { return int.MaxValue; }
        }
    }
}
