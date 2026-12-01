using System;
using System.Collections.Generic;
using WildSummit.Core;
using WildSummit.Core.Data;
using WildSummit.Inventory;

namespace WildSummit.Progression
{
    /// <summary>Canonical entry state for level N: every §21 event from levels &lt; N (Guide App. B, D-17: zero consumables).</summary>
    public sealed class EntryState
    {
        public readonly List<string> Tools = new List<string>();
        public readonly Dictionary<string, QuestItemState> QuestItems = new Dictionary<string, QuestItemState>();
        public readonly List<string> Flags = new List<string>();
    }

    public static class CanonicalEntry
    {
        public static EntryState Build(int levelNumber)
        {
            var e = new EntryState();
            if (levelNumber < 1 || levelNumber > Ids.LevelCount) throw new ArgumentOutOfRangeException(nameof(levelNumber));
            bool Before(int eventLevel) => levelNumber > eventLevel;

            if (Before(1)) { e.Tools.Add(Ids.Tools.Receiver); e.Flags.Add(Ids.Flags.ReceiverAcquired); }
            if (Before(18)) { e.Tools.Add(Ids.Tools.Headlamp); e.Flags.Add(Ids.Flags.HeadlampAcquired); }

            Quest(e, Ids.Quest.RelayFuse, levelNumber, collected: 12, consumed: 16, Ids.Flags.FuseCollected);
            Quest(e, Ids.Quest.RelayBattery, levelNumber, collected: 23, consumed: 32, Ids.Flags.RelayBatteryCollected);
            Quest(e, Ids.Quest.PowerCell, levelNumber, collected: 42, consumed: 93, Ids.Flags.PowerCellCollected);
            Quest(e, Ids.Quest.AccessModule, levelNumber, collected: 61, consumed: 94, Ids.Flags.ModuleCollected);

            if (Before(16)) e.Flags.Add(Ids.Flags.Relay1);
            if (Before(32)) e.Flags.Add(Ids.Flags.Relay2);
            if (Before(48)) e.Flags.Add(Ids.Flags.Relay3);
            if (Before(63)) e.Flags.Add(Ids.Flags.Relay4);
            if (Before(80)) e.Flags.Add(Ids.Flags.Relay5);
            if (Before(92)) e.Flags.Add(Ids.Flags.RecoveredLogs);
            if (Before(93)) e.Flags.Add(Ids.Flags.PowerInstalled);
            if (Before(94)) e.Flags.Add(Ids.Flags.ModuleInstalled);
            if (Before(95)) e.Flags.Add(Ids.Flags.AlignmentComplete);
            if (Before(97)) e.Flags.Add(Ids.Flags.BeaconActive);
            if (Before(99)) e.Flags.Add(Ids.Flags.CrewReady);
            return e;
        }

        private static void Quest(EntryState e, string item, int level, int collected, int consumed, string collectedFlag)
        {
            if (level <= collected) return;
            e.Flags.Add(collectedFlag);
            e.QuestItems[item] = level > consumed ? QuestItemState.Consumed : QuestItemState.Held;
        }

        /// <summary>Applies the entry state to an inventory (clears it first: zero consumables, D-17).</summary>
        public static void ApplyTo(EntryState e, InventoryModel inv, QuestFlags flags)
        {
            inv.Clear();
            foreach (var t in e.Tools) inv.GrantTool(t);
            foreach (var kv in e.QuestItems) inv.SetQuestState(kv.Key, kv.Value);
            flags.Clear();
            foreach (var f in e.Flags) flags.Set(f);
        }
    }

    public sealed class QuestFlags
    {
        private readonly HashSet<string> _flags = new HashSet<string>();
        public event Action<string> FlagSet;
        public bool Has(string flag) => flag != null && _flags.Contains(flag);
        public bool Set(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !_flags.Add(flag)) return false;
            FlagSet?.Invoke(flag);
            return true;
        }
        public void Clear() => _flags.Clear();
        public List<string> Export() => new List<string>(_flags);
        public void Import(IEnumerable<string> flags) { _flags.Clear(); if (flags != null) foreach (var f in flags) if (!string.IsNullOrEmpty(f)) _flags.Add(f); }
        public bool HasAll(IEnumerable<string> required) { foreach (var r in required) if (!Has(r)) return false; return true; }
    }

    /// <summary>Objective steps for one level: each completes once (idempotent); all must complete before the exit counts (master §19).</summary>
    public sealed class ObjectiveTracker
    {
        private readonly List<string> _steps = new List<string>();
        private readonly HashSet<string> _done = new HashSet<string>();
        public event Action<string> StepCompleted;

        public ObjectiveTracker(IEnumerable<string> stepIds) { foreach (var s in stepIds) if (!string.IsNullOrEmpty(s) && !_steps.Contains(s)) _steps.Add(s); }

        public IReadOnlyList<string> Steps => _steps;
        public bool IsComplete(string id) => _done.Contains(id);
        public bool AllComplete => _done.Count >= _steps.Count;
        public string CurrentStep { get { foreach (var s in _steps) if (!_done.Contains(s)) return s; return null; } }

        /// <summary>Returns true only the first time a known step completes.</summary>
        public bool Complete(string id)
        {
            if (!_steps.Contains(id) || !_done.Add(id)) return false;
            StepCompleted?.Invoke(id);
            return true;
        }

        public List<string> Export() => new List<string>(_done);
        public void Import(IEnumerable<string> done) { _done.Clear(); if (done != null) foreach (var d in done) if (_steps.Contains(d)) _done.Add(d); }
    }

    public struct LevelCompletion
    {
        public string LevelId;
        public float Seconds;
        public int Falls;
        public bool AssistUsed;
        public bool AdAssisted;   // D-39: ad-assisted runs never set best times
        public bool IsReplay;
        public int Stars;         // D-67: stars earned this run (0 = not evaluated)
    }

    public struct CompletionResult
    {
        public bool NewBestTime;
        public bool NewBestStars;        // D-67: more stars than this level ever had
        public string UnlockedLevelId;   // null if nothing new unlocked
        public bool FirstCompletion;
    }

    /// <summary>Unlocks, completions and records (master §8, §19). Replay is isolated: it never changes campaign state.</summary>
    public sealed class ProgressionModel
    {
        private readonly HashSet<string> _unlocked = new HashSet<string>();
        private readonly HashSet<string> _completed = new HashSet<string>();
        private readonly Dictionary<string, LevelRecord> _records = new Dictionary<string, LevelRecord>();
        private readonly HashSet<string> _tokens = new HashSet<string>();
        private readonly HashSet<string> _badges = new HashSet<string>();

        public bool IsUnlocked(string levelId) => _unlocked.Contains(levelId);
        public bool IsCompleted(string levelId) => _completed.Contains(levelId);
        public bool HasToken(string tokenId) => _tokens.Contains(tokenId);
        public int TokenCount => _tokens.Count;
        public int CompletedCount => _completed.Count;
        public IEnumerable<string> Badges => _badges;

        public void Unlock(string levelId) { if (Ids.LevelNumber(levelId) > 0) _unlocked.Add(levelId); }

        /// <summary>A chapter is accessible when any of its levels is unlocked (master §8).</summary>
        public bool ChapterAccessible(int firstLevel, int lastLevel)
        {
            for (int n = firstLevel; n <= lastLevel; n++) if (_unlocked.Contains(Ids.Level(n))) return true;
            return false;
        }

        /// <summary>One token per unique ID; never duplicated (master §19).</summary>
        public bool AwardToken(string tokenId) => !string.IsNullOrEmpty(tokenId) && _tokens.Add(tokenId);
        public bool AwardBadge(string badgeId) => !string.IsNullOrEmpty(badgeId) && _badges.Add(badgeId);

        public LevelRecord RecordFor(string levelId)
        {
            if (!_records.TryGetValue(levelId, out var r)) { r = new LevelRecord { levelId = levelId }; _records[levelId] = r; }
            return r;
        }

        /// <summary>
        /// Best stars for a level (0 = never completed). Saves from before stars existed (D-67) have no star record:
        /// derive it from what they do store (finished, best falls, the level's discovery token).
        /// </summary>
        public int StarsFor(string levelId, string discoveryTokenId)
        {
            _records.TryGetValue(levelId, out var r);
            if (r != null && r.bestStars > 0) return Math.Min(3, r.bestStars);
            if (!_completed.Contains(levelId) && (r == null || r.completions <= 0)) return 0;
            return 1 + (r != null && r.bestFalls == 0 ? 1 : 0) + (HasToken(discoveryTokenId) ? 1 : 0);
        }

        public CompletionResult Complete(LevelCompletion c)
        {
            var result = new CompletionResult();
            int n = Ids.LevelNumber(c.LevelId);
            if (n < 1) throw new ArgumentException("Invalid level id " + c.LevelId);

            var rec = RecordFor(c.LevelId);
            rec.completions++;
            if (!c.AdAssisted)
            {
                if (c.AssistUsed)
                {
                    if (rec.bestTimeAssist < 0 || c.Seconds < rec.bestTimeAssist) { rec.bestTimeAssist = c.Seconds; result.NewBestTime = true; }
                }
                else if (rec.bestTimeNormal < 0 || c.Seconds < rec.bestTimeNormal) { rec.bestTimeNormal = c.Seconds; result.NewBestTime = true; }
                if (rec.bestFalls < 0 || c.Falls < rec.bestFalls) rec.bestFalls = c.Falls;
                if (c.Stars > 0 && c.Stars > rec.bestStars)
                {
                    result.NewBestStars = rec.bestStars > 0;   // improved on an earlier star record (not on a first finish)
                    rec.bestStars = Math.Min(3, c.Stars);
                }
            }

            if (c.IsReplay) return result; // isolated: records only

            result.FirstCompletion = _completed.Add(c.LevelId);
            if (n < Ids.LevelCount)
            {
                string next = Ids.Level(n + 1);
                if (_unlocked.Add(next)) result.UnlockedLevelId = next;
            }
            return result;
        }

        public void ExportTo(SaveData d)
        {
            d.campaign.unlockedLevels = new List<string>(_unlocked);
            d.campaign.completedLevels = new List<string>(_completed);
            d.records.levels = new List<LevelRecord>(_records.Values);
            d.records.tokens = new List<string>(_tokens);
            d.records.badges = new List<string>(_badges);
        }

        public void ImportFrom(SaveData d)
        {
            _unlocked.Clear(); _completed.Clear(); _records.Clear(); _tokens.Clear(); _badges.Clear();
            foreach (var l in d.campaign.unlockedLevels) Unlock(l);
            foreach (var l in d.campaign.completedLevels) if (Ids.LevelNumber(l) > 0) _completed.Add(l);
            foreach (var r in d.records.levels) if (r != null && Ids.LevelNumber(r.levelId) > 0) _records[r.levelId] = r;
            foreach (var t in d.records.tokens) AwardToken(t);
            foreach (var b in d.records.badges) AwardBadge(b);
            if (_unlocked.Count == 0) _unlocked.Add(Ids.Level(1));
        }
    }
}
