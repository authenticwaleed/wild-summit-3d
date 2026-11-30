using System.Collections.Generic;
using WildSummit.Core;

namespace WildSummit.Progression
{
    /// <summary>One row of the §21 quest dependency matrix (+ headlamp, Guide App. B).</summary>
    public sealed class QuestRule
    {
        public int Level;
        public string[] Requires = new string[0];
        public string[] Sets = new string[0];
        public string Collects;      // quest item collected (Absent → Held)
        public string Consumes;      // quest item consumed once (Held → Consumed)
        public string GrantsTool;
        public string Note;
    }

    /// <summary>Master §21 encoded as data. Shared by runtime objectives and the content validator.</summary>
    public static class QuestMatrix
    {
        private static readonly string[] BeaconRequires =
        {
            Ids.Flags.Relay1, Ids.Flags.Relay2, Ids.Flags.Relay3, Ids.Flags.Relay4, Ids.Flags.Relay5,
            Ids.Flags.PowerInstalled, Ids.Flags.ModuleInstalled, Ids.Flags.AlignmentComplete,
        };

        public static readonly IReadOnlyList<QuestRule> Rules = new List<QuestRule>
        {
            new QuestRule { Level = 1,  GrantsTool = Ids.Tools.Receiver, Sets = new[] { Ids.Flags.ReceiverAcquired }, Note = "Receiver acquired; permanent quest tool" },
            new QuestRule { Level = 12, Collects = Ids.Quest.RelayFuse, Sets = new[] { Ids.Flags.FuseCollected }, Note = "Protected fuse; reserve until L16" },
            new QuestRule { Level = 16, Requires = new[] { Ids.Flags.FuseCollected }, Consumes = Ids.Quest.RelayFuse, Sets = new[] { Ids.Flags.Relay1 }, Note = "Consume fuse once; relay1" },
            new QuestRule { Level = 18, GrantsTool = Ids.Tools.Headlamp, Sets = new[] { Ids.Flags.HeadlampAcquired }, Note = "Headlamp (not in §21; Guide App. B)" },
            new QuestRule { Level = 23, Collects = Ids.Quest.RelayBattery, Sets = new[] { Ids.Flags.RelayBatteryCollected }, Note = "Quest battery distinct from headlamp charge" },
            new QuestRule { Level = 32, Requires = new[] { Ids.Flags.RelayBatteryCollected }, Consumes = Ids.Quest.RelayBattery, Sets = new[] { Ids.Flags.Relay2 }, Note = "Consume relay battery once; relay2; opens maintenance exit" },
            new QuestRule { Level = 42, Collects = Ids.Quest.PowerCell, Sets = new[] { Ids.Flags.PowerCellCollected }, Note = "Protected until L93; never a headlamp battery" },
            new QuestRule { Level = 48, Requires = new[] { Ids.Flags.PowerCellCollected }, Sets = new[] { Ids.Flags.Relay3 }, Note = "relay3; retain power cell" },
            new QuestRule { Level = 61, Collects = Ids.Quest.AccessModule, Sets = new[] { Ids.Flags.ModuleCollected }, Note = "Protected until L94" },
            new QuestRule { Level = 63, Requires = new[] { Ids.Flags.ModuleCollected }, Sets = new[] { Ids.Flags.Relay4 }, Note = "relay4; retain module" },
            new QuestRule { Level = 80, Requires = new[] { Ids.Flags.PowerCellCollected, Ids.Flags.ModuleCollected }, Sets = new[] { Ids.Flags.Relay5 }, Note = "relay5; retain cell and module" },
            new QuestRule { Level = 92, Sets = new[] { Ids.Flags.RecoveredLogs }, Note = "Research logs" },
            new QuestRule { Level = 93, Requires = new[] { Ids.Flags.PowerCellCollected }, Consumes = Ids.Quest.PowerCell, Sets = new[] { Ids.Flags.PowerInstalled }, Note = "Consume cell once" },
            new QuestRule { Level = 94, Requires = new[] { Ids.Flags.ModuleCollected }, Consumes = Ids.Quest.AccessModule, Sets = new[] { Ids.Flags.ModuleInstalled }, Note = "Consume module once" },
            new QuestRule { Level = 95, Sets = new[] { Ids.Flags.AlignmentComplete }, Note = "Signal alignment" },
            new QuestRule { Level = 97, Requires = BeaconRequires, Sets = new[] { Ids.Flags.BeaconActive }, Note = "Beacon" },
            new QuestRule { Level = 99, Requires = new[] { Ids.Flags.BeaconActive }, Sets = new[] { Ids.Flags.CrewReady }, Note = "Crew reunion" },
            new QuestRule
            {
                Level = 100,
                Requires = new[]
                {
                    Ids.Flags.ReceiverAcquired, Ids.Flags.Relay1, Ids.Flags.Relay2, Ids.Flags.Relay3, Ids.Flags.Relay4, Ids.Flags.Relay5,
                    Ids.Flags.RecoveredLogs, Ids.Flags.PowerInstalled, Ids.Flags.ModuleInstalled, Ids.Flags.AlignmentComplete,
                    Ids.Flags.BeaconActive, Ids.Flags.CrewReady,
                },
                Sets = new[] { Ids.Flags.CampaignComplete },
                Note = "Rescue; award badge once",
            },
        };

        public static QuestRule ForLevel(int level)
        {
            foreach (var r in Rules) if (r.Level == level) return r;
            return null;
        }

        /// <summary>
        /// Graph check (master §21): every required flag is set by an earlier level, every consumed item was collected
        /// earlier and is consumed at most once, and L100 is reachable. Returns human-readable errors (empty = valid).
        /// </summary>
        public static List<string> Validate()
        {
            var errors = new List<string>();
            var set = new HashSet<string>();
            var held = new HashSet<string>();
            var consumed = new HashSet<string>();
            for (int level = 1; level <= Ids.LevelCount; level++)
            {
                var r = ForLevel(level);
                if (r == null) continue;
                foreach (var req in r.Requires) if (!set.Contains(req)) errors.Add($"WS{level:000} requires '{req}' before it is set");
                if (r.Consumes != null)
                {
                    if (!held.Contains(r.Consumes)) errors.Add($"WS{level:000} consumes '{r.Consumes}' that was never collected");
                    if (!consumed.Add(r.Consumes)) errors.Add($"WS{level:000} consumes '{r.Consumes}' twice");
                    held.Remove(r.Consumes);
                }
                if (r.Collects != null && !held.Add(r.Collects)) errors.Add($"WS{level:000} collects '{r.Collects}' twice");
                foreach (var s in r.Sets) set.Add(s);
            }
            if (!set.Contains(Ids.Flags.CampaignComplete)) errors.Add("campaignComplete is unreachable");
            return errors;
        }
    }
}
