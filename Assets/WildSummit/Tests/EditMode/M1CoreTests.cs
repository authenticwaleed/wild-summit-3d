using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Data;
using WildSummit.Core.Definitions;
using WildSummit.Core.Input;
using WildSummit.Hazards;
using WildSummit.Inventory;
using WildSummit.Persistence;
using WildSummit.Player;
using WildSummit.Progression;

namespace WildSummit.Tests.EditMode
{
    internal sealed class TestCatalog : IItemCatalog
    {
        private readonly Dictionary<string, (ItemCategory cat, int stack)> _items = new Dictionary<string, (ItemCategory, int)>
        {
            { Ids.Items.Food, (ItemCategory.Supply, 3) }, { Ids.Items.Bandage, (ItemCategory.Supply, 3) },
            { Ids.Items.Anchor, (ItemCategory.Supply, 3) }, { Ids.Items.Battery, (ItemCategory.Supply, 3) },
            { Ids.Items.ThermalPack, (ItemCategory.Supply, 3) },
            { Ids.Tools.Receiver, (ItemCategory.Tool, 1) }, { Ids.Tools.Headlamp, (ItemCategory.Tool, 1) },
            { Ids.Quest.RelayFuse, (ItemCategory.Quest, 1) }, { Ids.Quest.RelayBattery, (ItemCategory.Quest, 1) },
            { Ids.Quest.PowerCell, (ItemCategory.Quest, 1) }, { Ids.Quest.AccessModule, (ItemCategory.Quest, 1) },
        };
        public bool Exists(string id) => id != null && _items.ContainsKey(id);
        public ItemCategory Category(string id) => _items[id].cat;
        public int MaxStack(string id) => _items[id].stack;
    }

    public class CoreTests
    {
        [Test]
        public void Pcg32_SameSeedSameSequence_DifferentSeedDiffers()
        {
            var a = new Pcg32(42); var b = new Pcg32(42); var c = new Pcg32(43);
            bool anyDiff = false;
            for (int i = 0; i < 100; i++)
            {
                uint x = a.NextUInt(); Assert.AreEqual(x, b.NextUInt());
                if (x != c.NextUInt()) anyDiff = true;
            }
            Assert.IsTrue(anyDiff);
            var r = new Pcg32(7);
            for (int i = 0; i < 1000; i++) { float f = r.NextFloat(); Assert.That(f, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f)); }
        }

        [Test]
        public void SeedFrom_IsStable()
        {
            Assert.AreEqual(Pcg32.SeedFrom("WS009", "hz1", "CP1"), Pcg32.SeedFrom("WS009", "hz1", "CP1"));
            Assert.AreNotEqual(Pcg32.SeedFrom("WS009", "hz1", "CP1"), Pcg32.SeedFrom("WS009", "hz1", "CP2"));
        }

        [Test]
        public void GameClock_PausedDeltaIsZero_AndTimeStops()
        {
            var c = new GameClock();
            c.Tick(0.05f); Assert.AreEqual(0.05f, c.DeltaTime, 1e-6);
            c.Pause(); c.Tick(0.05f);
            Assert.AreEqual(0f, c.DeltaTime); Assert.AreEqual(0.05f, c.Time, 1e-6);
            c.Resume(); c.Tick(1f); Assert.AreEqual(0.1f, c.DeltaTime, 1e-6, "hitch clamp");
        }

        [Test]
        public void Ids_LevelRoundTrip()
        {
            Assert.AreEqual("WS007", Ids.Level(7));
            Assert.AreEqual(100, Ids.LevelNumber("WS100"));
            Assert.AreEqual(-1, Ids.LevelNumber("WS101"));
            Assert.AreEqual(-1, Ids.LevelNumber("XX001"));
        }

        [Test]
        public void StringTable_MissingKeyReturnsKey()
        {
            var t = StringTable.FromJson("{\"entries\":[{\"key\":\"ui.ok\",\"value\":\"OK\"}]}");
            Assert.AreEqual("OK", t.Get("ui.ok"));
            Assert.AreEqual("ui.missing", t.Get("ui.missing"));
        }

        [Test]
        public void InputHub_ToggleGrab_LatchesAndReleases()
        {
            var hub = new InputHub { GrabMode = GrabMode.Toggle };
            var s = new ScriptedInputSource(); hub.Add(s);
            s.Grab = true; hub.Tick(); Assert.IsTrue(hub.Current.GrabHeld); Assert.IsTrue(hub.Current.GrabPressed);
            s.Grab = false; hub.Tick(); Assert.IsTrue(hub.Current.GrabHeld, "toggle stays latched after button up");
            s.Grab = true; hub.Tick(); Assert.IsFalse(hub.Current.GrabHeld); Assert.IsTrue(hub.Current.GrabReleased);
        }

        [Test]
        public void InputHub_SuspendedGivesNeutralInputButPause()
        {
            var hub = new InputHub(); var s = new ScriptedInputSource(); hub.Add(s);
            hub.Suspended = true;
            s.Move = Vector2.up; s.Grab = true; s.PressPause(); hub.Tick();
            Assert.AreEqual(Vector2.zero, hub.Current.Move); Assert.IsFalse(hub.Current.GrabHeld); Assert.IsTrue(hub.Current.PausePressed);
        }
    }

    public class InventoryTests
    {
        private InventoryModel _inv;
        [SetUp] public void SetUp() => _inv = new InventoryModel(new TestCatalog());

        [Test]
        public void Supplies_StackToThree_AcrossFourSlots()
        {
            Assert.AreEqual(12, _inv.TryAdd(Ids.Items.Food, 20), "4 slots x 3");
            Assert.AreEqual(12, _inv.Count(Ids.Items.Food));
            Assert.AreEqual(0, _inv.TryAdd(Ids.Items.Bandage), "full inventory takes nothing");
            Assert.IsFalse(_inv.CanAdd(Ids.Items.Bandage));
        }

        [Test]
        public void MixedSupplies_FillExistingStacksFirst()
        {
            _inv.TryAdd(Ids.Items.Food, 2); _inv.TryAdd(Ids.Items.Bandage, 1); _inv.TryAdd(Ids.Items.Food, 1);
            Assert.AreEqual((Ids.Items.Food, 3), _inv.GetSlot(0));
            Assert.AreEqual((Ids.Items.Bandage, 1), _inv.GetSlot(1));
        }

        [Test]
        public void QuestItems_AreSeparate_NotDiscardable_ConsumedOnce()
        {
            _inv.TryAdd(Ids.Items.Food, 12);
            Assert.AreEqual(1, _inv.TryAdd(Ids.Quest.RelayFuse), "quest item ignores full supply slots");
            Assert.IsTrue(_inv.HasQuestItem(Ids.Quest.RelayFuse));
            for (int i = 0; i < InventoryModel.SlotCount; i++) Assert.AreNotEqual(Ids.Quest.RelayFuse, _inv.GetSlot(i).itemId);
            Assert.IsFalse(_inv.Remove(Ids.Quest.RelayFuse), "supply removal can't touch quest items");
            Assert.IsTrue(_inv.TryConsumeQuestItem(Ids.Quest.RelayFuse));
            Assert.IsFalse(_inv.TryConsumeQuestItem(Ids.Quest.RelayFuse), "never consumed twice (§21)");
            Assert.AreEqual(0, _inv.TryAdd(Ids.Quest.RelayFuse), "never collected twice");
        }

        [Test]
        public void Tools_GrantedOnce_AndSurviveExportImport()
        {
            _inv.TryAdd(Ids.Tools.Receiver); _inv.TryAdd(Ids.Items.Bandage, 2); _inv.TryAdd(Ids.Quest.PowerCell);
            var data = _inv.Export();
            var other = new InventoryModel(new TestCatalog()); other.Import(data);
            Assert.IsTrue(other.HasTool(Ids.Tools.Receiver));
            Assert.AreEqual(2, other.Count(Ids.Items.Bandage));
            Assert.AreEqual(QuestItemState.Held, other.GetQuestState(Ids.Quest.PowerCell));
        }

        [Test]
        public void Discard_OnlyRemovesSupplyStacks()
        {
            _inv.TryAdd(Ids.Items.Anchor, 2);
            Assert.IsTrue(_inv.Discard(0)); Assert.AreEqual(0, _inv.Count(Ids.Items.Anchor));
            Assert.IsFalse(_inv.Discard(0), "empty slot");
        }
    }

    public class ProgressionTests
    {
        [TestCase(1, false, false, null, null)]
        [TestCase(2, true, false, null, null)]
        [TestCase(13, true, false, "fuse:Held", null)]
        [TestCase(17, true, false, "fuse:Consumed", "relay1")]
        [TestCase(19, true, true, null, "headlampAcquired")]
        [TestCase(24, true, true, "relaybattery:Held", null)]
        [TestCase(33, true, true, "relaybattery:Consumed", "relay2")]
        [TestCase(49, true, true, "powercell:Held", "relay3")]
        [TestCase(64, true, true, "module:Held", "relay4")]
        [TestCase(81, true, true, "powercell:Held", "relay5")]
        [TestCase(93, true, true, "module:Held", "recoveredLogs")]
        [TestCase(94, true, true, "powercell:Consumed", "powerInstalled")]
        [TestCase(95, true, true, "module:Consumed", "moduleInstalled")]
        [TestCase(96, true, true, null, "alignmentComplete")]
        [TestCase(98, true, true, null, "beaconActive")]
        [TestCase(100, true, true, null, "crewReady")]
        public void CanonicalEntry_MatchesAppendixB(int level, bool receiver, bool headlamp, string quest, string flag)
        {
            var e = CanonicalEntry.Build(level);
            Assert.AreEqual(receiver, e.Tools.Contains(Ids.Tools.Receiver));
            Assert.AreEqual(headlamp, e.Tools.Contains(Ids.Tools.Headlamp));
            if (quest != null)
            {
                var parts = quest.Split(':');
                string id = parts[0] switch { "fuse" => Ids.Quest.RelayFuse, "relaybattery" => Ids.Quest.RelayBattery, "powercell" => Ids.Quest.PowerCell, _ => Ids.Quest.AccessModule };
                Assert.AreEqual(parts[1], e.QuestItems[id].ToString());
            }
            if (flag != null) Assert.Contains(flag, e.Flags);
        }

        [Test]
        public void CanonicalEntry_NoConsumptionBeforeOrigin_Level1IsEmpty()
        {
            var e1 = CanonicalEntry.Build(1);
            Assert.IsEmpty(e1.Tools); Assert.IsEmpty(e1.Flags); Assert.IsEmpty(e1.QuestItems);
            for (int n = 1; n <= 100; n++)
            {
                var e = CanonicalEntry.Build(n);
                if (e.Flags.Contains(Ids.Flags.Relay1)) Assert.Contains(Ids.Flags.FuseCollected, e.Flags);
                if (e.Flags.Contains(Ids.Flags.PowerInstalled)) Assert.Contains(Ids.Flags.PowerCellCollected, e.Flags);
                if (e.Flags.Contains(Ids.Flags.BeaconActive))
                    foreach (var f in new[] { "relay1", "relay2", "relay3", "relay4", "relay5", "powerInstalled", "moduleInstalled", "alignmentComplete" })
                        Assert.Contains(f, e.Flags, $"L{n} beacon requires {f}");
            }
        }

        [Test]
        public void Complete_UnlocksSuccessor_ReplayIsIsolated()
        {
            var p = new ProgressionModel(); p.ImportFrom(SaveService.NewGame());
            Assert.IsTrue(p.IsUnlocked("WS001")); Assert.IsFalse(p.IsUnlocked("WS002"));
            var r = p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 200f });
            Assert.AreEqual("WS002", r.UnlockedLevelId); Assert.IsTrue(r.NewBestTime);
            var replay = p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 150f, IsReplay = true });
            Assert.IsNull(replay.UnlockedLevelId); Assert.IsTrue(replay.NewBestTime);
            Assert.AreEqual(150f, p.RecordFor("WS001").bestTimeNormal);
            Assert.IsFalse(p.IsUnlocked("WS003"), "replay never advances the campaign");
        }

        [Test]
        public void BestTimes_SeparateForAssist_AdAssistedNeverCounts()
        {
            var p = new ProgressionModel(); p.ImportFrom(SaveService.NewGame());
            p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 300f, AssistUsed = true });
            p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 100f, AdAssisted = true });
            var rec = p.RecordFor("WS001");
            Assert.AreEqual(300f, rec.bestTimeAssist); Assert.AreEqual(-1f, rec.bestTimeNormal);
        }

        [Test]
        public void ChapterAccess_AndTokensOncePerId()
        {
            var p = new ProgressionModel(); p.ImportFrom(SaveService.NewGame());
            Assert.IsTrue(p.ChapterAccessible(1, 1)); Assert.IsFalse(p.ChapterAccessible(2, 18));
            p.Complete(new LevelCompletion { LevelId = "WS001", Seconds = 1 });
            Assert.IsTrue(p.ChapterAccessible(2, 18));
            Assert.IsTrue(p.AwardToken("WS001.OPT")); Assert.IsFalse(p.AwardToken("WS001.OPT")); Assert.AreEqual(1, p.TokenCount);
        }

        [Test]
        public void ObjectiveTracker_IsIdempotent()
        {
            var t = new ObjectiveTracker(new[] { "WS001.OBJ.a", "WS001.OBJ.b" });
            int events = 0; t.StepCompleted += _ => events++;
            Assert.AreEqual("WS001.OBJ.a", t.CurrentStep);
            Assert.IsTrue(t.Complete("WS001.OBJ.b")); Assert.IsFalse(t.Complete("WS001.OBJ.b")); Assert.IsFalse(t.Complete("unknown"));
            Assert.IsFalse(t.AllComplete); Assert.IsTrue(t.Complete("WS001.OBJ.a")); Assert.IsTrue(t.AllComplete);
            Assert.AreEqual(2, events);
        }
    }

    public class SaveTests
    {
        [Test]
        public void RoundTrip_PreservesCampaign()
        {
            var store = new MemoryStorage(); var svc = new SaveService(store);
            var d = SaveService.NewGame();
            d.campaign.flags.Add(Ids.Flags.ReceiverAcquired);
            d.campaign.checkpoint = new CheckpointSnapshot { levelId = "WS002", checkpointId = "CP1", health = 70 };
            svc.Save(d);
            var loaded = svc.Load(out var outcome);
            Assert.AreEqual(LoadOutcome.Loaded, outcome);
            Assert.Contains(Ids.Flags.ReceiverAcquired, loaded.campaign.flags);
            Assert.AreEqual("CP1", loaded.campaign.checkpoint.checkpointId);
            Assert.AreEqual(70f, loaded.campaign.checkpoint.health);
        }

        [Test]
        public void CorruptMain_RecoversFromBackup_BothCorrupt_Resets()
        {
            var store = new MemoryStorage(); var svc = new SaveService(store);
            var d = SaveService.NewGame(); d.campaign.completedLevels.Add("WS001"); svc.Save(d);
            svc.Save(d);                                        // second save creates .bak
            store.Files[SaveService.SaveFile] = "{ broken json";
            var rec = svc.Load(out var o1);
            Assert.AreEqual(LoadOutcome.RecoveredFromBackup, o1); Assert.Contains("WS001", rec.campaign.completedLevels);
            store.Files[SaveService.SaveFile + ".bak"] = "not json either";
            var fresh = svc.Load(out var o2);
            Assert.AreEqual(LoadOutcome.ResetAfterCorruption, o2); Assert.AreEqual("WS001", fresh.campaign.currentLevelId);
        }

        [Test]
        public void FutureVersion_IsRejected_MigrationFixtureRuns()
        {
            var store = new MemoryStorage(); var svc = new SaveService(store);
            store.Files[SaveService.SaveFile] = "{\"schemaVersion\":99}";
            svc.Load(out var o); Assert.AreEqual(LoadOutcome.ResetAfterCorruption, o);

            // v0 fixture → registered migration produces a valid v1 document
            store.Files.Clear();
            store.Files[SaveService.SaveFile] = "{\"schemaVersion\":0}";
            svc.RegisterMigration(0, _ => JsonUtility.ToJson(SaveService.NewGame()));
            var migrated = svc.Load(out var o2);
            Assert.AreEqual(LoadOutcome.Migrated, o2); Assert.Contains("WS001", migrated.campaign.unlockedLevels);
        }

        [Test]
        public void Settings_DefaultOnMissingOrCorrupt()
        {
            var store = new MemoryStorage(); var svc = new SaveService(store);
            Assert.AreEqual(1f, svc.LoadSettings().lookSensitivity);
            store.Files[SaveService.SettingsFile] = "garbage";
            Assert.AreEqual(1f, svc.LoadSettings().lookSensitivity);
            var s = new SettingsData { invertY = true }; svc.SaveSettings(s);
            Assert.IsTrue(svc.LoadSettings().invertY);
        }
    }

    public class VitalsTests
    {
        private PlayerTuning _t;
        [SetUp] public void SetUp() => _t = ScriptableObject.CreateInstance<PlayerTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_t);

        private static VitalsContext Climb(float surf = 1f) => new VitalsContext { Climbing = true, SurfaceDrainMultiplier = surf, ExtraDrainMultiplier = 1, ExtraRecoveryMultiplier = 1 };
        private static VitalsContext Ground() => new VitalsContext { Grounded = true, SurfaceDrainMultiplier = 1, ExtraDrainMultiplier = 1, ExtraRecoveryMultiplier = 1 };

        [Test]
        public void ClimbDrain_8PerSecond_ExhaustsAt12Point5Seconds()
        {
            var v = new PlayerVitals(_t); int exhausted = 0; v.Exhausted += () => exhausted++;
            for (int i = 0; i < 124; i++) v.Tick(0.1f, Climb());
            Assert.Greater(v.Stamina, 0f); Assert.AreEqual(0, exhausted);
            v.Tick(0.2f, Climb());
            Assert.AreEqual(0f, v.Stamina); Assert.AreEqual(1, exhausted);
            v.Tick(0.1f, Climb()); Assert.AreEqual(1, exhausted, "fires once");
        }

        [Test]
        public void MossDrainsFaster_ClampedAtMax()
        {
            var a = new PlayerVitals(_t); var b = new PlayerVitals(_t); var c = new PlayerVitals(_t);
            a.Tick(1f, Climb(1f)); b.Tick(1f, Climb(1.5f));
            var crazy = Climb(10f); crazy.ExtraDrainMultiplier = 10f; c.Tick(1f, crazy);
            Assert.AreEqual(92f, a.Stamina, 1e-4); Assert.AreEqual(88f, b.Stamina, 1e-4);
            Assert.AreEqual(100f - 8f * _t.maxDrainMultiplier, c.Stamina, 1e-4);
        }

        [Test]
        public void Recovery_12PerSecond_AfterDelay_AlwaysPossibleWhenSafe()
        {
            var v = new PlayerVitals(_t);
            v.Tick(5f, Climb());                       // 60
            v.Tick(0.4f, Ground());                    // inside delay
            Assert.AreEqual(60f, v.Stamina, 1e-4);
            v.Tick(1f, Ground());                      // delay passed (0.5) -> +12
            Assert.AreEqual(72f, v.Stamina, 1e-4);
            var cold = Ground(); cold.ExtraRecoveryMultiplier = 0.01f;
            v.Tick(1f, cold);
            Assert.Greater(v.Stamina, 72f, "clamp keeps recovery positive");
        }

        [Test]
        public void FallDamage_ThresholdAndCap()
        {
            Assert.AreEqual(0f, PlayerVitals.ComputeFallDamage(7.9f, _t));
            Assert.AreEqual(12f, PlayerVitals.ComputeFallDamage(10f, _t), 1e-4);
            Assert.AreEqual(60f, PlayerVitals.ComputeFallDamage(100f, _t));
        }

        [Test]
        public void SafeLevel_NoDamage_HealthZeroDies_RespawnFloor()
        {
            var v = new PlayerVitals(_t) { DamageEnabled = false };
            Assert.AreEqual(0f, v.ApplyFallDamage(50f)); Assert.AreEqual(100f, v.Health);
            v.DamageEnabled = true; int died = 0; v.Died += () => died++;
            v.Damage(60f); v.Damage(60f);
            Assert.IsTrue(v.IsDead); Assert.AreEqual(1, died);
            v.Restore(10f, 0f, 50f, applyRespawnFloor: true);
            Assert.AreEqual(50f, v.Health); Assert.IsFalse(v.IsDead);
        }

        [Test]
        public void Energy_DrainsOnlyWhenEnabled_FoodRestores()
        {
            var v = new PlayerVitals(_t);
            v.Tick(10f, Ground()); Assert.AreEqual(100f, v.Energy);
            v.EnergyEnabled = true; v.Tick(10f, Ground()); Assert.AreEqual(98.5f, v.Energy, 1e-3);
            v.AddEnergy(25f); Assert.AreEqual(100f, v.Energy);
        }
    }

    public class HazardTests
    {
        [Test]
        public void Warning_NeverShorterThanTwoSeconds()
        {
            var h = new HazardCycle(0.5f, 1f, 1f, 1f, 1f, 1);
            Assert.AreEqual(2f, h.WarningSeconds);
        }

        [Test]
        public void SameSeed_SameSchedule_AndWarningPrecedesActive()
        {
            var a = new HazardCycle(2.5f, 1f, 2f, 1f, 4f, 99); var b = new HazardCycle(2.5f, 1f, 2f, 1f, 4f, 99);
            var log = new List<(float t, HazardPhase p)>(); float t = 0;
            a.PhaseChanged += p => log.Add((t, p));
            for (int i = 0; i < 600; i++)
            {
                t += 0.05f; a.Tick(0.05f); b.Tick(0.05f);
                Assert.AreEqual(a.Phase, b.Phase);
            }
            for (int i = 0; i < log.Count; i++)
            {
                if (log[i].p != HazardPhase.Active) continue;
                Assert.Greater(i, 0); Assert.AreEqual(HazardPhase.Warning, log[i - 1].p);
                Assert.GreaterOrEqual(log[i].t - log[i - 1].t, 2f - 0.051f, "≥ 2 s warning");
            }
            Assert.Greater(a.CyclesCompleted, 0);
        }

        [Test]
        public void Reset_ReplaysTheSameSchedule()
        {
            var h = new HazardCycle(2f, 1f, 1f, 0.5f, 3f, 1234);
            var first = new List<HazardPhase>(); for (int i = 0; i < 200; i++) { h.Tick(0.05f); first.Add(h.Phase); }
            h.Reset(1234);
            for (int i = 0; i < 200; i++) { h.Tick(0.05f); Assert.AreEqual(first[i], h.Phase); }
        }
    }
}
