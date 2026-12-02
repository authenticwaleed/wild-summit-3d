using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using WildSummit.Core;
using WildSummit.Core.Data;
using WildSummit.Core.Definitions;
using WildSummit.Core.Input;
using WildSummit.Game.Level;
using WildSummit.Inventory;
using WildSummit.Player;
using WildSummit.Progression;
using WildSummit.UI;

namespace WildSummit.Game
{
    /// <summary>
    /// Runs one loaded level (Guide §6.8–6.10): entry state, checkpoints + snapshots, objectives, pickups, notes,
    /// optional token, receiver signal, fail/retry and completion. Plain C#, ticked by <see cref="GameplayController"/>.
    /// </summary>
    public sealed class LevelRuntime : IDisposable
    {
        private readonly GameRoot _root;
        private readonly GameplayController _host;
        private readonly HudView _hud;
        private readonly Overlays _ov;
        private readonly PlayerMotor _motor;
        private readonly PlayerVitals _vitals;
        private readonly Scene _scene;
        private readonly InventoryModel _inv;
        private readonly QuestFlags _flags = new QuestFlags();

        private LevelManifest _m;
        private LevelEntryMode _mode;
        private ObjectiveTracker _obj;
        private readonly Dictionary<string, CheckpointMarker> _checkpoints = new Dictionary<string, CheckpointMarker>();
        private readonly List<Interactable> _interactables = new List<Interactable>();
        private readonly List<PickupItem> _pickups = new List<PickupItem>();
        private readonly List<SignalMarker> _markers = new List<SignalMarker>();
        private readonly List<ReachTrigger> _reaches = new List<ReachTrigger>();
        private readonly List<InspectTarget> _inspects = new List<InspectTarget>();
        private readonly List<TutorialPrompt> _prompts = new List<TutorialPrompt>();
        private readonly List<ResetVolume> _resets = new List<ResetVolume>();
        private readonly List<ExitTrigger> _exits = new List<ExitTrigger>();
        private readonly List<GuideWaypoint> _waypoints = new List<GuideWaypoint>();
        private int _waypointReached = -1;
        private LevelIntro _intro, _outro;
        private RouteLine _route;
        private readonly List<CollapsingBridge> _bridges = new List<CollapsingBridge>();
        private readonly List<SurgeHazard> _surges = new List<SurgeHazard>();
        private readonly List<RockfallHazard> _rockfalls = new List<RockfallHazard>();
        private string _deathCause;
        private int _hits;            // hazard hits this run (count against the no-setbacks star, D-67)
        private bool _adAssisted;     // D-39: a rewarded revive was used this run (no best times; stars count only as finished)
        private bool _isDaily;        // D-69 Daily Climb run
        private DailyPick _daily;
        private int _dailyShownSecond = -1;   // set while a hazard applies damage, so a fatal hit names its cause
        private WildSummit.Core.Art.FocusRing _ring;
        // collectable climbing gear (D-81): every piece required before the exit opens
        private readonly List<GearPickup> _gear = new List<GearPickup>();
        public IReadOnlyList<GearPickup> Gear => _gear;
        public int GearTotal => _gear.Count;
        public int GearCollected { get { int n = 0; foreach (var g in _gear) if (g && g.Collected) n++; return n; } }
        public bool AllGearCollected => GearCollected >= _gear.Count;
        public event Action<GearPickup> GearPicked;
        /// <summary>Tests that take shortcuts (teleports, later checkpoints) switch the gear lock off; the full-route runs keep it.</summary>
        public static bool RequireGear = true;
        private static string GearKey(GearPickup g) => "gear:" + g.Id;
        /// <summary>D-83: red beams over the pieces still missing, switched on once the locked exit refuses (stays on for this run).</summary>
        public bool GearBeaconsOn { get; private set; }

        // kids' 3D guide arrows (D-76): at the start and whenever the player makes no progress for a while
        private GuideArrows _arrows;
        private Vector3 _stuckTarget; private float _bestDist, _lastProgress;
        public GuideArrows Arrows => _arrows;
        /// <summary>WS005 is the "find your own way" level (owner, D-70): no start arrows, a longer wait before the stuck hint.</summary>
        public bool StartArrowsAllowed => LevelId != "WS005";
        public float StuckSeconds => LevelId == "WS005" ? 40f : 25f;
        public const float StartArrowSeconds = 14f, StuckArrowSeconds = 12f;
        /// <summary>No progress toward the goal for this long (any level, guide on or off): offer to go back to the last checkpoint (KI-032).</summary>
        public float StuckPromptSeconds => StuckPromptOverride > 0f ? StuckPromptOverride : LevelId == "WS005" ? 80f : 60f;
        public static float StuckPromptOverride;   // tests
        private float _promptProgressTime, _promptBestDist = float.MaxValue; private Vector3 _promptTarget;
        public bool StuckPromptOpen { get; private set; }
        public static bool ArrowsEnabled = true;   // tests/bots switch the arrows off
        private int _surfaceMask = ~0;
        private readonly HashSet<string> _collected = new HashSet<string>();

        private CheckpointSnapshot _snapshot;
        private int _cpOrder = -1;
        private float _elapsed;
        private int _falls;
        private bool _token, _finished, _failed, _noteOpen;
        private TutorialPrompt _activePrompt;
        private Interactable _focus;

        public string LevelId => _m != null ? _m.levelId : null;
        public LevelEntryMode Mode => _mode;
        public bool Finished => _finished;
        public bool Failed => _failed;
        public float Elapsed => _elapsed;
        public int Falls => _falls;
        public bool TokenFound => _token;
        public InventoryModel Inventory => _inv;
        public ObjectiveTracker Objectives => _obj;
        public CheckpointSnapshot LastSnapshot => _snapshot;
        /// <summary>Intro fly-over to play now: present, enabled and the level started fresh (not a checkpoint continue).</summary>
        public LevelIntro PendingIntro => _intro != null && _intro.Valid && LevelIntro.Enabled && _mode != LevelEntryMode.Continue && !_isDaily ? _intro : null;
        /// <summary>End-of-level panorama to play before the results screen (D-63), if any.</summary>
        public LevelIntro PendingOutro => _outro != null && _outro.Valid && LevelIntro.Enabled ? _outro : null;
        /// <summary>Highest guide waypoint order reached (-1 = none); for tests/diagnostics.</summary>
        public int WaypointReached => _waypointReached;
        /// <summary>Route guide line (D-62), if the level has one.</summary>
        public RouteLine Route => _route;
        /// <summary>Selection ring under the focused item (D-62).</summary>
        public WildSummit.Core.Art.FocusRing FocusRing => _ring;
        /// <summary>The interactable currently in focus (prompt shown), or null.</summary>
        public Interactable Focus => _focus;
        /// <summary>Death traps in this level (D-64); for tests/diagnostics.</summary>
        public IReadOnlyList<CollapsingBridge> Bridges => _bridges;
        public IReadOnlyList<SurgeHazard> Surges => _surges;
        public IReadOnlyList<RockfallHazard> Rockfalls => _rockfalls;
        public int Hits => _hits;
        public bool IsDaily => _isDaily;
        public bool AdAssisted => _adAssisted;
        public DailyPick Daily => _daily;
        /// <summary>Whether the last finished Daily Climb met its twist (D-69).</summary>
        public bool LastDailySucceeded { get; private set; }
        public DailyOutcome LastDailyOutcome { get; private set; }
        /// <summary>Guide arrow / map marker allowed: the setting, minus the Explorer daily twist.</summary>
        public bool GuideAllowed => _root.Settings.guideMarkers && !(_isDaily && _daily.Twist == DailyTwist.Explorer);
        private bool DailyNoSetbacks => _isDaily && _daily.Twist == DailyTwist.NoSetbacks;
        /// <summary>Stars earned by the run that just finished (D-67).</summary>
        public LevelStars LastStars { get; private set; }
        public event Action<string> CheckpointSaved;
        public event Action Completed;
        public event Action<string> FailedWithCause;

        public LevelRuntime(GameRoot root, GameplayController host, HudView hud, Overlays ov, PlayerMotor motor, PlayerVitals vitals, Scene scene)
        {
            _root = root; _host = host; _hud = hud; _ov = ov; _motor = motor; _vitals = vitals; _scene = scene;
            _inv = new InventoryModel(new DatabaseItemCatalog(root.Db));
        }

        private string L(string key) => _root.L(key);
        private PlayerTuning T => _root.Db.tuning;

        // ------------------------------------------------------------------ begin
        public void Begin(LevelSession session)
        {
            _m = _root.Manifest(session.LevelId) ?? throw new InvalidOperationException("No manifest for " + session.LevelId);
            _mode = session.Mode;
            _isDaily = session.IsDaily && session.Mode == LevelEntryMode.Replay;
            _daily = session.Daily;
            Discover();
            _obj = new ObjectiveTracker(_m.objectiveSteps.Select(s => s.id));
            _vitals.DamageEnabled = !_m.safeLevel;
            _vitals.EnergyEnabled = _root.Db.EnergyEnabledFor(_m);
            _vitals.Died += OnDied;
            _motor.Landed += OnLanded;
            _inv.Changed += RefreshSlots;

            var campaign = _root.Save.campaign;
            var saved = campaign.checkpoint;
            if (_mode == LevelEntryMode.Continue && saved != null && saved.levelId == _m.levelId && _checkpoints.ContainsKey(saved.checkpointId))
            {
                _snapshot = saved;
                _elapsed = saved.elapsedSeconds; _falls = saved.falls; _hits = saved.hits;
                Restore(saved, respawnFloor: false);
            }
            else
            {
                if (_mode == LevelEntryMode.Replay)
                {
                    CanonicalEntry.ApplyTo(CanonicalEntry.Build(Ids.LevelNumber(_m.levelId)), _inv, _flags);
                    _vitals.Restore(T.healthMax, T.staminaMax, T.energyMax, false);
                }
                else
                {
                    _inv.Import(campaign.inventory);
                    _flags.Import(campaign.flags);
                    _vitals.Restore(Mathf.Max(campaign.health, T.respawnHealthFloor), T.staminaMax,
                                    _vitals.EnergyEnabled ? Mathf.Max(campaign.energy, T.levelEntryEnergyFloor) : T.energyMax, false);
                    campaign.currentLevelId = _m.levelId;
                }
                var cp0 = Checkpoint("CP0") ?? throw new InvalidOperationException(_m.levelId + " has no CP0");
                SpawnAt(cp0);
                TakeSnapshot(cp0, persist: _mode != LevelEntryMode.Replay);
            }
            RefreshSlots();
            UpdateObjectiveHud();
            if (_isDaily) _hud.ShowToast(string.Format(L("daily.start"), L("daily.twist." + _daily.Twist), DailyDescription()), 5f);
            int player = LayerMask.NameToLayer(Ids.Layers.Player);
            _surfaceMask = ~(1 << 2); if (player >= 0) _surfaceMask &= ~(1 << player);
            if (_route != null) { _route.ResetProgress(_motor.transform.position); _route.Tick(_motor.transform.position, GuideAllowed); }
        }

        private void Discover()
        {
            foreach (var go in _scene.GetRootGameObjects())
            {
                foreach (var c in go.GetComponentsInChildren<CheckpointMarker>(true)) { _checkpoints[c.checkpointId] = c; c.Entered += OnCheckpoint; }
                foreach (var p in go.GetComponentsInChildren<PickupItem>(true)) { _pickups.Add(p); _interactables.Add(p); }
                foreach (var i in go.GetComponentsInChildren<InspectTarget>(true)) { _inspects.Add(i); _interactables.Add(i); }
                foreach (var r in go.GetComponentsInChildren<ReachTrigger>(true)) { _reaches.Add(r); r.Entered += OnReach; }
                foreach (var t in go.GetComponentsInChildren<TutorialPrompt>(true)) { _prompts.Add(t); t.Changed += OnPrompt; }
                foreach (var v in go.GetComponentsInChildren<ResetVolume>(true)) { _resets.Add(v); v.Entered += OnReset; }
                foreach (var e in go.GetComponentsInChildren<ExitTrigger>(true)) { _exits.Add(e); e.Entered += OnExit; }
                _markers.AddRange(go.GetComponentsInChildren<SignalMarker>(true));
                _waypoints.AddRange(go.GetComponentsInChildren<GuideWaypoint>(true));
                foreach (var li in go.GetComponentsInChildren<LevelIntro>(true))
                {
                    if (li.isOutro) { if (_outro == null) _outro = li; }
                    else if (_intro == null) _intro = li;
                }
                if (_route == null) _route = go.GetComponentInChildren<RouteLine>(true);
                foreach (var b in go.GetComponentsInChildren<CollapsingBridge>(true)) { _bridges.Add(b); b.WarningStarted += OnBridgeWarning; b.CollapsedEvent += OnBridgeCollapsed; }
                foreach (var s in go.GetComponentsInChildren<SurgeHazard>(true)) { _surges.Add(s); s.WarningStarted += OnSurgeWarning; }
                foreach (var r in go.GetComponentsInChildren<RockfallHazard>(true)) { _rockfalls.Add(r); r.WarningStarted += OnRockfallWarning; r.Landed += OnRockfallLanded; }
                if (_ring == null) _ring = go.GetComponentInChildren<WildSummit.Core.Art.FocusRing>(true);
            }
            _markers.Sort((a, b) => a.order.CompareTo(b.order));
            _waypoints.Sort((a, b) => a.order.CompareTo(b.order));
            if (_gear.Count == 0)
            {
                var set = LevelGearSet.Load(LevelId);
                if (set != null)
                {
                    Mesh ringMesh = null; Material ringMat = null;
                    if (_ring != null && _ring.ring != null)
                    {
                        ringMesh = _ring.ring.GetComponent<MeshFilter>()?.sharedMesh;
                        ringMat = _ring.ring.GetComponent<MeshRenderer>()?.sharedMaterial;
                    }
                    var beamMat = Resources.Load<Material>("Gear/GearBeam");   // D-83: red beam over forgotten pieces
                    foreach (var e in set.items)
                    {
                        if (e == null || e.card == null) continue;
                        var g = GearPickup.Create(e, ringMesh, ringMat, beamMat);
                        SceneManager.MoveGameObjectToScene(g.gameObject, _scene);   // unloads with the level
                        _gear.Add(g);
                    }
                }
            }
            if (_arrows == null && _ring != null && _ring.pointer != null && ArrowsEnabled)
            {
                var pr = _ring.pointer.GetComponent<MeshRenderer>(); var pf = _ring.pointer.GetComponent<MeshFilter>();
                if (pr != null && pr.sharedMaterial != null)
                {
                    _arrows = GuideArrows.Create(pr.sharedMaterial, pf != null ? pf.sharedMesh : null, _surfaceMask);
                    SceneManager.MoveGameObjectToScene(_arrows.gameObject, _scene);   // unloads with the level
                }
            }
        }

        /// <summary>Start-of-level arrows (after the intro / how-to-play cards).</summary>
        public void ShowStartArrows()
        {
            _lastProgress = Time.time;
            if (_arrows != null && StartArrowsAllowed) _arrows.ShowFor(StartArrowSeconds);
        }

        /// <summary>Kids can drop into a spot they cannot climb out of: after a long time with no progress, offer the last checkpoint.</summary>
        private void UpdateStuckPrompt()
        {
            if (_finished || _failed || _noteOpen || (_host != null && _host.IsPaused) || _ov.AnyModalOpen || StuckPromptOpen) { _promptProgressTime = Time.time; return; }
            var target = GuideTarget();
            if (target == null) { _promptProgressTime = Time.time; return; }
            float dist = Vector3.Distance(_motor.transform.position, target.Value);
            if ((target.Value - _promptTarget).sqrMagnitude > 1f) { _promptTarget = target.Value; _promptBestDist = dist; _promptProgressTime = Time.time; return; }
            if (dist < _promptBestDist - 1.5f) { _promptBestDist = dist; _promptProgressTime = Time.time; return; }
            if (Time.time - _promptProgressTime < StuckPromptSeconds) return;
            StuckPromptOpen = true;
            _ov.Confirm(L("ui.stuck.ask"), () => { StuckPromptOpen = false; RetryFromCheckpoint(false); });
            _promptProgressTime = Time.time;   // "No" = keep exploring; asked again only after another full wait
        }

        /// <summary>Called when the stuck card closes with "No".</summary>
        public void StuckPromptDeclined() { StuckPromptOpen = false; _promptProgressTime = Time.time; }

        private void UpdateArrows(Vector3? target)
        {
            if (_arrows == null) return;
            Vector3 p = _motor.transform.position;
            _arrows.SetTarget(p, target);
            if (target == null) { _lastProgress = Time.time; return; }
            float dist = Vector3.Distance(p, target.Value);
            if ((target.Value - _stuckTarget).sqrMagnitude > 1f) { _stuckTarget = target.Value; _bestDist = dist; _lastProgress = Time.time; return; }
            if (dist < _bestDist - 1.5f) { _bestDist = dist; _lastProgress = Time.time; }
            else if (Time.time - _lastProgress > StuckSeconds)
            {
                _arrows.ShowFor(StuckArrowSeconds);   // seems stuck: show the way again
                _lastProgress = Time.time; _bestDist = dist;
            }
        }

        public void Dispose()
        {
            _vitals.Died -= OnDied;
            _motor.Landed -= OnLanded;
            _inv.Changed -= RefreshSlots;
            foreach (var c in _checkpoints.Values) if (c) c.Entered -= OnCheckpoint;
            foreach (var r in _reaches) if (r) r.Entered -= OnReach;
            foreach (var t in _prompts) if (t) t.Changed -= OnPrompt;
            foreach (var v in _resets) if (v) v.Entered -= OnReset;
            foreach (var e in _exits) if (e) e.Entered -= OnExit;
            foreach (var b in _bridges) if (b) { b.WarningStarted -= OnBridgeWarning; b.CollapsedEvent -= OnBridgeCollapsed; }
            foreach (var s in _surges) if (s) s.WarningStarted -= OnSurgeWarning;
            foreach (var r in _rockfalls) if (r) { r.WarningStarted -= OnRockfallWarning; r.Landed -= OnRockfallLanded; }
        }

        private CheckpointMarker Checkpoint(string id) => id != null && _checkpoints.TryGetValue(id, out var c) ? c : null;
        private static string IdOf(Component c) { var s = c.GetComponent<StableId>(); return s != null && !string.IsNullOrEmpty(s.id) ? s.id : c.name; }

        private void SpawnAt(CheckpointMarker cp)
        {
            _motor.SetIncapacitated(false);
            _motor.Teleport(cp.transform.position, cp.transform.eulerAngles.y);
            _waypointReached = -1;      // re-derived from the waypoint at this checkpoint on the next guide update
            TrackWaypoints();
            _lastProgress = Time.time; _bestDist = float.MaxValue;
            _promptProgressTime = Time.time; _promptBestDist = float.MaxValue;
            _route?.ResetProgress(cp.transform.position);
            foreach (var b in _bridges) if (b) b.ResetState();   // traps are deterministic: restored on every respawn
            foreach (var s in _surges) if (s) s.ResetState();
            foreach (var r in _rockfalls) if (r) r.ResetState();
        }

        /// <summary>Marks route waypoints within reach as passed (guidance only moves forward until a respawn).</summary>
        private void TrackWaypoints()
        {
            if (_waypoints.Count == 0) return;
            Vector3 p = _motor.transform.position;
            foreach (var w in _waypoints)
            {
                if (!w || w.order <= _waypointReached) continue;
                Vector3 d = w.transform.position - p;
                if (Mathf.Abs(d.y) < 4f && new Vector2(d.x, d.z).sqrMagnitude <= w.radius * w.radius) _waypointReached = w.order;
            }
        }

        // ------------------------------------------------------------------ checkpoints / snapshots
        private void TakeSnapshot(CheckpointMarker cp, bool persist)
        {
            _snapshot = new CheckpointSnapshot
            {
                levelId = _m.levelId, checkpointId = cp.checkpointId,
                health = _vitals.Health, stamina = _vitals.Stamina, energy = _vitals.Energy,
                inventory = _inv.Export(), flags = _flags.Export(), completedObjectives = _obj.Export(),
                collectedPickups = _collected.ToList(), tokenFound = _token,
                elapsedSeconds = _elapsed, falls = _falls, hits = _hits, assistUsed = _root.Settings.assistMode,
            };
            _cpOrder = cp.Order;
            if (persist)
            {
                _root.Save.campaign.checkpoint = _snapshot;
                _root.Save.campaign.currentLevelId = _m.levelId;
                _root.PersistCampaign();
            }
            CheckpointSaved?.Invoke(cp.checkpointId);
        }

        private void Restore(CheckpointSnapshot s, bool respawnFloor)
        {
            _inv.Import(s.inventory);
            _flags.Import(s.flags);
            _obj.Import(s.completedObjectives);
            _collected.Clear();
            foreach (var id in s.collectedPickups) _collected.Add(id);
            foreach (var p in _pickups) p.gameObject.SetActive(!_collected.Contains(IdOf(p)));
            foreach (var g in _gear) if (g) g.SetCollected(_collected.Contains(GearKey(g)), false);
            _token = s.tokenFound;
            _vitals.Restore(s.health, T.staminaMax, s.energy, respawnFloor);
            var cp = Checkpoint(s.checkpointId) ?? Checkpoint("CP0");
            SpawnAt(cp);
            _cpOrder = cp.Order;
            _activePrompt = null;
            UpdateObjectiveHud();
        }

        private void OnCheckpoint(CheckpointMarker cp)
        {
            if (_finished || _failed) return;
            if (_isDaily) return;   // Daily Climb: one clean go, no checkpoints (D-69)
            if (cp.assistOnly && !_root.Settings.assistMode) return;
            if (cp.Order <= _cpOrder) return;
            if (cp.checkpointId == "CP2" && !_obj.AllComplete) return;   // CP2 only after all required objectives (master §19)
            TakeSnapshot(cp, persist: _mode != LevelEntryMode.Replay);
            _hud.ShowToast(L("hud.checkpoint"), 1.5f);
            if (cp.Order > 0) { _root.Audio?.PlayCheckpoint(); _root.Events.RaiseCheckpoint(cp.checkpointId); }
        }

        // ------------------------------------------------------------------ objectives & triggers
        private void CompleteStep(string stepId)
        {
            if (string.IsNullOrEmpty(stepId) || !_obj.Complete(stepId)) return;
            _root.Events.RaiseObjective(stepId);
            UpdateObjectiveHud();
        }

        private void FoundToken()
        {
            if (_token) return;
            _token = true;
            _root.Events.RaiseToken(_m.optionalTokenId);
            _hud.ShowToast(L("ui.results.token_found"), 2.5f);
        }

        private void OnReach(ReachTrigger r)
        {
            if (_finished || _failed) return;
            CompleteStep(r.objectiveStepId);
            if (!string.IsNullOrEmpty(r.tokenId)) FoundToken();
            if (!string.IsNullOrEmpty(r.toastKey)) _hud.ShowToast(L(r.toastKey), 3f);
        }

        private void OnPrompt(TutorialPrompt p, bool inside)
        {
            if (inside)
            {
                if (p.requiresReceiver && !_inv.HasTool(Ids.Tools.Receiver)) return;
                _activePrompt = p;
            }
            else if (_activePrompt == p) _activePrompt = null;
        }

        private void OnBridgeWarning(CollapsingBridge b)
        {
            _hud.ShowToast(L(string.IsNullOrEmpty(b.warningKey) ? "trap.bridge_warning" : b.warningKey), 2f);
            _root.Audio?.PlayTrapCreak();
            Haptics.Play(HapticKind.Warning);
        }

        private void OnBridgeCollapsed(CollapsingBridge b)
        {
            if (Vector3.Distance(b.transform.position, _motor.transform.position) < 14f) Haptics.Play(HapticKind.Collapse);
        }

        private void OnSurgeWarning(SurgeHazard s)
        {
            if (Vector3.Distance(s.Zone.center, _motor.transform.position) > 30f) return;   // only warn when it matters
            _hud.ShowToast(L("trap.surge_warning"), 2.2f);
            _root.Audio?.PlayTrapRumble();
            Haptics.Play(HapticKind.Warning);
        }

        private void OnRockfallWarning(RockfallHazard r)
        {
            if (r.Zone.SqrDistance(_motor.transform.position) > 36f) return;   // only the stretch next to the player
            _hud.ShowToast(L("trap.rockfall_warning"), 2f);
            _root.Audio?.PlayTrapRumble();
            Haptics.Play(HapticKind.Warning);
        }

        private void OnRockfallLanded(RockfallHazard r)
        {
            if (r.Zone.SqrDistance(_motor.transform.position) > 400f) return;
            _root.Audio?.PlayTrapRockfall();
        }

        /// <summary>Rockfall hit (D-60/D-66): heavy damage, not instant death; a fatal hit fails with the rockfall cause.</summary>
        private void HitByRocks(RockfallHazard r)
        {
            _hud.ShowToast(L("trap.rockfall_hit"), 1.6f);
            _hits++;
            Haptics.Play(HapticKind.Hit);
            _deathCause = r.causeKey;
            _vitals.Damage(r.damage);
            _deathCause = null;
            if (DailyNoSetbacks && !_failed) Fail("daily.fail.setback");
        }

        private bool StillInside(TutorialPrompt p)
        {
            var c = p ? p.GetComponent<Collider>() : null;
            if (c == null) return false;
            var b = c.bounds; b.Expand(0.6f);
            return b.Contains(_motor.transform.position + Vector3.up * 0.9f);
        }

        /// <summary>Text key of the tutorial prompt currently shown (null = none); for tests/diagnostics.</summary>
        public string ActivePromptKey => _activePrompt != null ? _activePrompt.textKey : null;

        private void OnExit(ExitTrigger e)
        {
            if (_finished || _failed) return;
            if (!_obj.AllComplete) { _hud.ShowToast(L("prompt.exit_locked"), 2f); return; }
            int missing = RequireGear ? _gear.Count - GearCollected : 0;
            if (missing > 0)
            {
                ShowGearBeacons();                     // D-83: red light beams over every forgotten piece
                _hud.ShowToast(missing == 1 ? L("prompt.gear_missing_one") : string.Format(L("prompt.gear_missing"), missing), 3.5f);
                _arrows?.ShowFor(StuckArrowSeconds);   // the arrows lead to the closest missing piece
                return;
            }
            Complete();
        }

        private void OnReset(ResetVolume v) => Fail(v.causeKey);

        private void OnDied() => Fail(_deathCause ?? (_motor.State == MotorState.Airborne ? "fail.fall_too_far" : "fail.health_depleted"));

        private void OnLanded(float speed, float damage)
        {
            if (damage <= 0f || _vitals.IsDead) return;
            _falls++;
            if (DailyNoSetbacks) Fail("daily.fail.setback");
        }

        // ------------------------------------------------------------------ fail / retry (non-graphic, master §3)
        public void Fail(string causeKey)
        {
            if (_failed || _finished) return;
            _failed = true;
            _falls++;
            Haptics.Play(HapticKind.Fail);
            _motor.SetIncapacitated(true);
            _root.Input.Suspended = true;
            FailedWithCause?.Invoke(causeKey);
            _host.Fade(0.85f, 0.5f, () =>
            {
                _ov.ShowFail(L(causeKey));
                _ov.SetReviveAvailable(!_isDaily && _root.Ads != null && _root.Ads.RewardedReady);   // optional, never required (guide §5)
                // the fade layer sits above every card: clear it so the card is bright and its buttons take taps (the card dims the game itself)
                _host.Fade(0f, 0.25f, null, from: 0.85f);
            });
        }

        public void RetryFromCheckpoint(bool fromFail)
        {
            if (_finished || _snapshot == null) return;
            _ov.HideFail();
            Restore(_snapshot, respawnFloor: true);
            if (_isDaily) { _elapsed = 0f; _falls = 0; _hits = 0; _dailyShownSecond = -1; UpdateObjectiveHud(); }   // a fresh attempt
            _failed = false;
            _host.Fade(0f, 0.4f, null);
        }

        /// <summary>Rewarded revive (D-39/D-71): back to the checkpoint with full health; the run is marked ad-assisted.</summary>
        public void RetryFromCheckpointRevived()
        {
            if (_finished || _snapshot == null) return;
            _adAssisted = true;
            RetryFromCheckpoint(true);
            _vitals.Restore(T.healthMax, T.staminaMax, _vitals.Energy, false);
        }

        // ------------------------------------------------------------------ interaction & items
        private Interactable FindFocus()
        {
            if (_motor.CameraPivot == null) return null;
            Vector3 origin = _motor.AimOrigin, aim = _motor.AimForward;
            bool tp = _motor.ThirdPerson;
            Vector3 aimFlat = Vector3.ProjectOnPlane(aim, Vector3.up);
            Interactable best = null; float bestDist = float.MaxValue;
            foreach (var it in _interactables)
            {
                if (it == null || !it.Available) continue;
                Vector3 d = it.FocusPoint - origin;
                float dist = d.magnitude;
                if (dist > it.range) continue;
                // first person: within 40° of the crosshair; third person: roughly in the camera's horizontal direction
                bool facing = tp ? Vector3.Angle(aimFlat, Vector3.ProjectOnPlane(d, Vector3.up)) <= 60f : Vector3.Angle(aim, d) <= 40f;
                if (dist > 1.0f && !facing) continue;
                if (dist < bestDist) { bestDist = dist; best = it; }
            }
            return best;
        }

        public void Use(Interactable it)
        {
            switch (it)
            {
                case PickupItem p:
                    if (!_inv.CanAdd(p.itemId)) { _hud.ShowToast(L("hud.inventory_full"), 2f); return; }
                    _inv.TryAdd(p.itemId, p.count);
                    _collected.Add(IdOf(p));
                    p.gameObject.SetActive(false);
                    var def = _root.Db.Item(p.itemId);
                    _hud.ShowToast("+ " + (def != null ? L(def.displayNameKey) : p.itemId), 2f);
                    _root.Audio?.PlayPickup();
                    _root.Events.RaiseItem(p.itemId, p.count);
                    CompleteStep(p.objectiveStepId);
                    if (p.itemId == Ids.Tools.Receiver) _hud.ShowToast(L("tut.signal"), 4f);
                    break;
                case InspectTarget i:
                    _noteOpen = true;
                    _root.Input.Suspended = true;
                    _ov.OnNoteClosed = () => { _noteOpen = false; if (!_failed && !_finished) _root.Input.Suspended = false; };
                    _ov.ShowNote(L(i.titleKey), L(i.bodyKey));
                    if (!string.IsNullOrEmpty(i.tokenId)) FoundToken();
                    CompleteStep(i.objectiveStepId);
                    break;
            }
        }

        public void UseSlot(int slot)
        {
            var (id, count) = _inv.GetSlot(slot);
            if (count <= 0) return;
            var def = _root.Db.Item(id);
            if (def == null) return;
            switch (def.effect)
            {
                case ItemEffect.Heal:
                    if (_vitals.Health >= _vitals.HealthMax) { _hud.ShowToast(L("hud.health") + " 100", 1.5f); return; }
                    _vitals.Heal(def.effectAmount); _inv.RemoveFromSlot(slot);
                    break;
                case ItemEffect.Energy:
                    if (!_vitals.EnergyEnabled || _vitals.Energy >= _vitals.EnergyMax) { _hud.ShowToast(L("hud.energy") + " 100", 1.5f); return; }
                    _vitals.AddEnergy(def.effectAmount); _inv.RemoveFromSlot(slot);
                    break;
                default:
                    _hud.ShowToast(L(def.displayNameKey), 1.5f);
                    break;
            }
        }

        private void RefreshSlots()
        {
            for (int i = 0; i < InventoryModel.SlotCount; i++)
            {
                var (id, count) = _inv.GetSlot(i);
                var def = id != null ? _root.Db.Item(id) : null;
                _hud.SetSlot(i, def != null ? L(def.displayNameKey) : "", count, def != null ? def.icon : null);
            }
        }

        // ------------------------------------------------------------------ completion
        private void Complete()
        {
            _finished = true;
            _root.Audio?.PlayComplete();
            _motor.SetIncapacitated(true);
            _root.Input.Suspended = true;
            foreach (var f in _m.setsFlags) _flags.Set(f);
            bool replay = _mode == LevelEntryMode.Replay;
            if (_token) _root.Progression.AwardToken(_m.optionalTokenId);
            LastStars = LevelStars.Evaluate(true, _falls, _hits, _token);
            var result = _root.Progression.Complete(new LevelCompletion
            {
                LevelId = _m.levelId, Seconds = _elapsed, Falls = _falls, AssistUsed = _root.Settings.assistMode, IsReplay = replay,
                Stars = LastStars.Count, AdAssisted = _adAssisted,
            });
            _root.Ads?.NotifyLevelCompleted(Ids.LevelNumber(_m.levelId));
            string next = _m.definition != null && !string.IsNullOrEmpty(_m.definition.successor) ? _m.definition.successor : null;
            if (!replay)
            {
                var c = _root.Save.campaign;
                c.flags = _flags.Export(); c.inventory = _inv.Export();
                c.health = _vitals.Health; c.energy = _vitals.Energy;
                c.checkpoint = null; c.currentLevelId = next ?? _m.levelId;
            }
            string dailyNote = _isDaily ? FinishDaily() : null;
            _root.PersistCampaign();
            bool hasNext = !_isDaily && next != null && _root.IsPlayable(next);
            _root.Events.RaiseLevelCompleted();
            Completed?.Invoke();
            _host.ShowResults(
                string.Format(L("ui.results.time"), FormatTime(_elapsed)),
                string.Format(L("ui.results.falls"), _falls),
                L(_token ? "ui.results.token_found" : "ui.results.token_missed"),
                result.NewBestTime, hasNext ? next : null,
                dailyNote ?? (_gear.Count > 0 ? string.Format(L("ui.results.gear"), _gear.Count) : hasNext ? null : L("ui.results.campaign_end")), LastStars, result.NewBestStars);
        }

        // ------------------------------------------------------------------ Daily Climb (D-69)
        private string DailyDescription() => string.Format(L("daily.twist." + _daily.Twist + ".desc"), FormatTime(_daily.TargetSeconds));

        private string FinishDaily()
        {
            LastDailySucceeded = DailyChallenge.Succeeded(_daily, _elapsed, _falls, _hits, _token);
            if (!LastDailySucceeded)
                return _daily.Twist == DailyTwist.TimeTrial ? string.Format(L("daily.result.too_slow"), FormatTime(_daily.TargetSeconds)) : L("daily.result.no_discovery");
            var o = DailyStreak.Record(_root.DailyRecord, _daily.Date, _root.Progression);
            LastDailyOutcome = o;
            if (o.AlreadyDoneToday) return string.Format(L("daily.result.again"), o.Streak);
            return string.Format(L("daily.result.success"), o.Streak, o.BestStreak) + (o.NewBadge != null ? "  " + L("daily.result.badge") : string.Empty);
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ climbing gear (D-81)
        private void CollectGearInReach()
        {
            if (_gear.Count == 0) return;
            Vector3 body = _motor.transform.position + Vector3.up * 0.9f;
            float r2 = GearPickup.CollectRadius * GearPickup.CollectRadius;
            foreach (var g in _gear)
            {
                if (!g || g.Collected || (g.PickupPoint - body).sqrMagnitude > r2) continue;   // !g: level scene unloading
                g.SetCollected(true, animate: true);
                _collected.Add(GearKey(g));
                int got = GearCollected;
                _root.Audio?.PlayPickup();
                Haptics.Play(HapticKind.Tick);
                _hud.ShowToast(got >= _gear.Count ? L("toast.gear_all") : string.Format(L("toast.gear_got"), L(g.NameKey), got, _gear.Count), 1.8f);
                GearPicked?.Invoke(g);
                UpdateObjectiveHud();
            }
        }

        /// <summary>D-83: a tall red beam rises from every piece still missing (visible from anywhere in the level).</summary>
        public void ShowGearBeacons()
        {
            GearBeaconsOn = true;
            foreach (var g in _gear) if (g) g.SetBeacon(true);
        }

        /// <summary>The closest piece still missing whose route section is at or before <paramref name="maxSection"/> (null = none).</summary>
        private Vector3? NearestMissingGear(int maxSection)
        {
            Vector3 p = _motor.transform.position; Vector3? best = null; float bd = float.MaxValue;
            foreach (var g in _gear)
            {
                if (!g || g.Collected || g.Section > maxSection) continue;
                float d = (g.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = g.transform.position + Vector3.up * 1.0f; }
            }
            return best;
        }

        // ------------------------------------------------------------------ per frame
        public void Tick(float dt, in PlayerInputFrame f)
        {
            if (_m == null) return;
            bool active = !_finished && !_failed && !_noteOpen;
            if (active && dt > 0f) _elapsed += dt;

            if (active) CollectGearInReach();
            if (active)
            {
                _focus = FindFocus();
                if (f.InteractPressed && _focus != null) Use(_focus);
                if (f.UseSlot >= 0) UseSlot(f.UseSlot);
            }
            else _focus = null;
            if (_ring != null)
            {
                if (_focus != null) _ring.Show(_focus.transform, _surfaceMask);
                else _ring.Hide();
            }
            _route?.Tick(_motor.transform.position, GuideAllowed && !_finished);
            // death traps (D-64): ticked on the game clock so pause freezes them
            foreach (var b in _bridges) if (b) b.Tick(dt);
            foreach (var s in _surges)
            {
                if (!s) continue;
                s.Tick(dt);
                if (active && s.IsSweeping(_motor.transform.position)) Fail(s.causeKey);
            }
            foreach (var r in _rockfalls)
            {
                if (!r) continue;
                r.Tick(dt);
                if (active && r.TryHit(_motor.transform.position)) HitByRocks(r);
            }
            if (_isDaily && _daily.Twist == DailyTwist.TimeTrial && (int)_elapsed != _dailyShownSecond) { _dailyShownSecond = (int)_elapsed; UpdateObjectiveHud(); }

            // trigger exits are not reported while the motor has its controller disabled (mantle/teleport): re-check the zone
            if (_activePrompt != null && !StillInside(_activePrompt)) _activePrompt = null;
            string prompt = _focus != null ? L(_focus.PromptKey) : (_activePrompt != null ? L(_activePrompt.textKey) : string.Empty);
            _hud.SetPrompt(active ? prompt : string.Empty);
            _hud.SetVitals(_vitals.Health, _vitals.HealthMax, _vitals.Stamina, _vitals.StaminaMax, _vitals.Energy, _vitals.EnergyMax,
                           _vitals.EnergyEnabled, _vitals.StaminaLow && _motor.State == MotorState.Climbing);
            UpdateSignal();
            UpdateGuide();
        }

        private void UpdateObjectiveHud()
        {
            UpdateMarkerBeams();
            string step = _obj.CurrentStep;
            string text;
            if (step == null) text = L("hud.objective_done");
            else { var def = _m.objectiveSteps.FirstOrDefault(s => s.id == step); text = def != null ? L(def.textKey) : step; }
            if (_gear.Count > 0)
            {
                int got = GearCollected;
                string count = string.Format(L("hud.gear_count"), got, _gear.Count);
                if (got < _gear.Count) text = step == null ? $"{count}  ·  {L("hud.find_gear")}" : $"{count}  ·  {text}";
            }
            if (_isDaily && _daily.Twist == DailyTwist.TimeTrial) text += $"   {FormatTime(_elapsed)} / {FormatTime(_daily.TargetSeconds)}";
            _hud.SetObjective(text);
        }

        /// <summary>Only the marker that is the current target shows its light beam (D-61).</summary>
        private void UpdateMarkerBeams()
        {
            string step = _obj != null ? _obj.CurrentStep : null;
            foreach (var m in _markers)
            {
                if (!m) continue;
                var beam = m.transform.Find("Beam");
                if (beam != null) beam.gameObject.SetActive(step != null && m.objectiveStepId == step);
            }
        }

        /// <summary>True if marker <paramref name="order"/> currently shows its beam; for tests/diagnostics.</summary>
        public bool MarkerBeamVisible(int order)
        {
            foreach (var m in _markers) if (m && m.order == order) { var b = m.transform.Find("Beam"); return b != null && b.gameObject.activeSelf; }
            return false;
        }

        private Vector3? SignalTarget()
        {
            foreach (var m in _markers)
                if (m && (string.IsNullOrEmpty(m.objectiveStepId) || !_obj.IsComplete(m.objectiveStepId))) return m.transform.position;
            string step = _obj.CurrentStep;
            if (step != null)
            {
                foreach (var r in _reaches) if (r && r.objectiveStepId == step) return r.transform.position;
                foreach (var p in _pickups) if (p && p.gameObject.activeSelf && p.objectiveStepId == step) return p.transform.position;
                foreach (var i in _inspects) if (i && i.objectiveStepId == step) return i.transform.position;
            }
            foreach (var e in _exits) if (e) return e.transform.position;
            return null;
        }

        private void UpdateSignal()
        {
            bool has = _inv.HasTool(Ids.Tools.Receiver) && !_finished;
            var target = has ? SignalTarget() : null;
            if (target == null || _motor.CameraPivot == null) { _hud.SetSignal(false, 0, null); return; }
            Vector3 cam = _motor.AimOrigin;
            Vector3 to = Vector3.ProjectOnPlane(target.Value - cam, Vector3.up);
            Vector3 fwd = Vector3.ProjectOnPlane(_motor.AimForward, Vector3.up);
            float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
            _hud.SetSignal(true, angle, $"{L("hud.signal")} {Mathf.RoundToInt(to.magnitude)} m");
        }

        // ------------------------------------------------------------------ objective guide (waypoint + map marker)
        /// <summary>Where the player should go next: the current objective's target, else the exit. Hidden tokens are never shown.</summary>
        public Vector3? GuideTarget()
        {
            if (_obj == null) return null;   // level not started (e.g. its scene failed to load)
            string step = _obj.CurrentStep;
            if (step != null)
            {
                // winding routes: follow the next route waypoint first (D-59); climbing gear of this stretch comes before it (D-81)
                foreach (var w in _waypoints)
                    if (w && w.order > _waypointReached && (string.IsNullOrEmpty(w.objectiveStepId) || w.objectiveStepId == step))
                        return NearestMissingGear(w.order) ?? w.transform.position + Vector3.up * 0.5f;
                var gearLeft = NearestMissingGear(int.MaxValue);
                if (gearLeft != null) return gearLeft;
                foreach (var m in _markers) if (m && m.objectiveStepId == step) return m.transform.position;
                foreach (var r in _reaches) if (r && r.objectiveStepId == step) return r.transform.position;
                foreach (var p in _pickups) if (p && p.gameObject.activeSelf && p.objectiveStepId == step) return p.transform.position + Vector3.up * 0.3f;
                foreach (var i in _inspects) if (i && i.objectiveStepId == step) return i.transform.position + Vector3.up * 0.3f;
            }
            return NearestMissingGear(int.MaxValue) ?? ExitPosition();
        }

        public Vector3? ExitPosition()
        {
            foreach (var e in _exits) if (e) return e.transform.position;
            return null;
        }

        public Scene Scene => _scene;

        private void UpdateGuide()
        {
            TrackWaypoints();
            var cam = _host != null ? _host.ViewCamera : null;
            bool allowed = GuideAllowed && !_finished && !_failed && !_noteOpen && cam != null
                           && !(_host != null && _host.IsPaused) && !_ov.AnyModalOpen;
            var target = allowed ? GuideTarget() : null;
            UpdateArrows(target);
            if (StuckPromptOpen && !_ov.ConfirmOpen) StuckPromptDeclined();
            UpdateStuckPrompt();
            if (target == null) { _hud.SetGuide(false, Vector2.zero, false, null); return; }
            float dist = Vector3.Distance(_motor.transform.position, target.Value);
            if (dist < 2.2f) { _hud.SetGuide(false, Vector2.zero, false, null); return; }
            Vector3 vp = cam.WorldToViewportPoint(target.Value + Vector3.up * 0.6f);
            bool behind = vp.z < 0f;
            if (behind) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; }
            bool onScreen = !behind && vp.x > 0.07f && vp.x < 0.93f && vp.y > 0.12f && vp.y < 0.88f;
            _hud.SetGuide(true, new Vector2(vp.x, vp.y), onScreen, Mathf.RoundToInt(dist) + " m");
        }

        // ------------------------------------------------------------------ test/bot helpers
        public IReadOnlyDictionary<string, CheckpointMarker> Checkpoints => _checkpoints;
        public IReadOnlyList<Interactable> Interactables => _interactables;
    }
}
