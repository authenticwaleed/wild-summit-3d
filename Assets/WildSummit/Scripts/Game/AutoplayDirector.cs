#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Input;
using WildSummit.Player;

namespace WildSummit.Game
{
    /// <summary>
    /// DEVELOPMENT BUILDS ONLY (excluded from release by the #if): plays New Expedition → WS001 → … → WS005 by input,
    /// mirroring the PlayMode route bots, so an emulator can verify the real Android build end to end (D-47).
    /// Trigger on Android: adb shell am start -n com.yourstudio.wildsummit/com.unity3d.player.UnityPlayerGameActivity --es ws_autoplay 1
    /// Trigger in the editor: command-line argument -wsAutoplay. Uses a separate save folder. Logs "[WS-AUTOPLAY] …".
    /// </summary>
    public sealed class AutoplayDirector : MonoBehaviour
    {
        private const string Tag = "[WS-AUTOPLAY]";
        private GameRoot _root;
        private GameplayController _gc;
        private ScriptedInputSource _bot;
        private bool _failed;
        private readonly List<string> _summary = new List<string>();
        private static string s_mode = "";   // "traps" = owner preview of the death traps (D-64)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (!Requested()) return;
            GameRoot.SaveDirectoryOverride = Path.Combine(Application.persistentDataPath, "autoplay-save");
            try { if (Directory.Exists(GameRoot.SaveDirectoryOverride)) Directory.Delete(GameRoot.SaveDirectoryOverride, true); } catch (IOException) { }
            var go = new GameObject("AutoplayDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoplayDirector>();
            Debug.Log($"{Tag} requested; isolated save at {GameRoot.SaveDirectoryOverride}");
        }

        private static bool Requested()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = act.Call<AndroidJavaObject>("getIntent"))
                {
                    s_mode = intent.Call<string>("getStringExtra", "ws_autoplay") ?? "";
                    return s_mode.Length > 0;
                }
            }
            catch (Exception e) { Debug.LogWarning($"{Tag} intent check failed: {e.Message}"); return false; }
#else
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-wsTrapDemo") >= 0) { s_mode = "traps"; return true; }
            return Array.IndexOf(Environment.GetCommandLineArgs(), "-wsAutoplay") >= 0;
#endif
        }

        private IEnumerator Start()
        {
            float t0 = Time.realtimeSinceStartup;
            while (GameRoot.Current == null || GameRoot.Current.State.Current != GameState.MainMenu)
            {
                if (Time.realtimeSinceStartup - t0 > 60f) { Fail("main menu never appeared"); yield break; }
                yield return null;
            }
            _root = GameRoot.Current;
            _bot = new ScriptedInputSource();
            _root.Input.Add(_bot);
            _root.Keyboard.MouseEnabled = false;
            _root.Settings.ratePromptShown = true;   // keep the one-time rating ask out of robot runs and showcase shots
            LevelCoach.Enabled = s_mode == "guide";              // the cards pause the game: only the guide preview shows them
            LevelRuntime.ArrowsEnabled = s_mode != "stats" && s_mode != "storeshots";   // render counters / store shots show the level itself
            LevelRuntime.StuckPromptOverride = 100000f;          // robots wait out hazards: no "stuck?" card
            yield return new WaitForSecondsRealtime(1f);
            if (s_mode == "traps") { yield return TrapDemo(); yield break; }
            if (s_mode == "ads") { yield return AdsSmoke(); yield break; }
            if (s_mode == "stats") { yield return RenderStats(); yield break; }
            if (s_mode == "guide") { yield return GuidePreview(); yield break; }
            if (s_mode == "failcard") { yield return FailCardCheck(); yield break; }
            if (s_mode == "beams") { yield return GearBeamsCheck(); yield break; }
            if (s_mode == "storeshots") { yield return StoreShots(); yield break; }
            Debug.Log($"{Tag} main menu reached after {Time.realtimeSinceStartup - t0:0.0}s; starting New Expedition");
            if (s_mode == "shots") StartCoroutine(ShotWatcher());   // store screenshots during the real robot playthrough
            _root.NewExpedition();

            yield return Level("WS001", RouteWS001());
            if (!_failed) yield return Next("WS002");
            if (!_failed) yield return Level("WS002", RouteWS002());
            if (!_failed) yield return Next("WS003");
            if (!_failed) yield return Level("WS003", RouteWS003());
            if (!_failed) yield return Next("WS004");
            if (!_failed) yield return Level("WS004", RouteWS004());
            if (!_failed) yield return Next("WS005");
            if (!_failed) yield return Level("WS005", RouteWS005());
            Debug.Log(_failed ? $"{Tag} RESULT FAIL" : $"{Tag} RESULT PASS | {string.Join(" | ", _summary)}");
            if (!_failed && s_mode != "shots") yield return Showcase();
        }

        /// <summary>After a passing run: back to the menu, show the level map (earned stars) and Settings, for screenshots.</summary>
        private IEnumerator Showcase()
        {
            yield return new WaitForSecondsRealtime(2.5f);   // results of the last level stay visible (star reveal)
            _gc.Overlays.HideResults();
            _root.ReturnToMenu();
            MainMenuController menu = null;
            float end = Time.realtimeSinceStartup + 30f;
            while (menu == null && Time.realtimeSinceStartup < end) { menu = FindAnyObjectByType<MainMenuController>(); yield return null; }
            if (menu == null) yield break;
            yield return new WaitForSecondsRealtime(2f);
            menu.ShowLevelSelect();
            Debug.Log($"{Tag} SHOWCASE levels");
            yield return new WaitForSecondsRealtime(3f);
            menu.CloseAll();
            menu.ShowSettings();
            Debug.Log($"{Tag} SHOWCASE settings");
            yield return new WaitForSecondsRealtime(3f);
            menu.CloseAll();
            menu.OpenDaily();
            Debug.Log($"{Tag} SHOWCASE daily");
            yield return new WaitForSecondsRealtime(3f);
            menu.CloseAll();
            Debug.Log($"{Tag} SHOWCASE done");
        }

        // ------------------------------------------------------------------ routes (mirror RouteBotTests)
        private IEnumerable<IEnumerator> RouteWS001()
        {
            // WS001 v2 (D-59): camp, note, supplies, crouch, jumps, CP1, mantle, wall, traverse, rest, summit, receiver
            // + D-81 climbing gear: rope behind the start and helmet by the tent are short detours; the rest lie on the route
            yield return MoveTo(2.5f, 0f, -2.6f);
            yield return MoveTo(-6f, 0f, -1.7f);
            yield return Interact(new Vector3(-6f, 0.85f, -3f));
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(-6.4f, 0f, 3.0f);
            yield return MoveTo(-6.4f, 0f, 5.6f);
            yield return MoveTo(2.5f, 0f, 12.2f);
            yield return Interact(new Vector3(2.5f, 0.25f, 13f));
            yield return MoveTo(-2.5f, 0f, 14.2f);
            yield return Interact(new Vector3(-2.5f, 0.25f, 15f));
            yield return MoveTo(1f, 0f, 34.6f);
            yield return Do(() => _bot.PressCrouch());
            yield return MoveTo(1f, 0f, 37.6f);
            yield return Do(() => _bot.PressCrouch());
            yield return Expect(() => !Motor.Crouching, "crouched under the palm and stood up");
            yield return MoveTo(5f, 0f, 45.6f);
            yield return JumpTo(new Vector3(5f, 0f, 48.6f));
            yield return MoveTo(-6.8f, 0f, 61.6f);
            yield return JumpTo(new Vector3(-9.6f, 0.45f, 61.6f));
            yield return JumpTo(new Vector3(-11.8f, 0.45f, 62.5f));
            yield return JumpTo(new Vector3(-14.0f, 0.45f, 61.5f));
            yield return JumpTo(new Vector3(-16.2f, 0.45f, 62.4f));
            yield return JumpTo(new Vector3(-18.6f, 0.9f, 63f));
            yield return MoveTo(-24f, 0.9f, 68f);
            yield return Expect(() => _gc.Level.LastSnapshot.checkpointId == "CP1", "CP1 reached");
            yield return MoveTo(-24f, 0.9f, 71.2f);
            yield return Mantle(new Vector3(-24f, 1.6f, 72f), 2.0f);
            yield return MoveTo(-24.5f, 2.1f, 85.2f);
            yield return Climb(new Vector3(-24.5f, 3.6f, 86f), 5.0f);
            yield return Rest();
            yield return MoveTo(-20f, 5.1f, 95.2f);
            yield return Traverse(new Vector3(-20f, 6.6f, 96f), -13.4f, 9.0f);
            yield return Rest();
            yield return MoveTo(-13f, 9.1f, 98.2f);
            yield return Climb(new Vector3(-13f, 10.4f, 98.8f), 12.0f);
            yield return MoveTo(-7.5f, 12.2f, 101.5f);
            yield return MoveTo(-2f, 12.2f, 90f);
            yield return MoveTo(6f, 12.2f, 81.6f);
            yield return MoveTo(6f, 12.2f, 80.0f, 0.3f);
            yield return Interact(new Vector3(6f, 13.26f, 78.8f));
            yield return Expect(() => _gc.Level.Inventory.HasTool(Ids.Tools.Receiver), "receiver recovered");
            yield return MoveTo(12f, 12.2f, 84.2f);
            yield return MoveTo(12f, 12.2f, 92f);
        }

        private IEnumerable<IEnumerator> RouteWS002()
        {
            // WS002 v2 (D-61): fern maze, story note, 5 markers, stream log, crawl gap, terraces + hop, safe descent, overlook
            yield return MoveTo(0f, 0f, 6f);
            yield return MoveTo(10f, 0f, 10f);
            yield return MoveTo(10f, 0f, 19.5f);
            yield return MoveTo(-10f, 0f, 20f);
            yield return MoveTo(-10f, 0f, 27f);
            yield return MoveTo(-11.6f, 0f, 29.5f);
            yield return Interact(new Vector3(-13f, 0.82f, 29.5f));
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(-10f, 0f, 30.5f);
            yield return MoveTo(10f, 0f, 30.5f);
            yield return MoveTo(10f, 0f, 38.5f);
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS002.OBJ.marker_1"), "marker 1");
            yield return MoveTo(6.9f, 0f, 39.5f);
            yield return Interact(new Vector3(6f, 0.25f, 39.5f));
            yield return MoveTo(-8f, 0.9f, 48.6f);
            yield return MoveTo(-8f, 0.95f, 55.4f);
            yield return MoveTo(0f, 0.9f, 57.5f);
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS002.OBJ.marker_2"), "marker 2 (log crossing)");
            yield return MoveTo(5f, 0f, 71.6f);
            yield return Do(() => _bot.PressCrouch());
            yield return MoveTo(5f, 0f, 76.4f);
            yield return Do(() => _bot.PressCrouch());
            yield return MoveTo(0f, 0f, 88.5f);
            yield return Expect(() => _gc.Level.LastSnapshot.checkpointId == "CP1", "CP1 reached");
            yield return MoveTo(-10f, 0f, 90.3f);
            yield return Climb(new Vector3(-10f, 1.0f, 91f), 1.5f);
            yield return MoveTo(-10f, 1.6f, 96.3f);
            yield return Climb(new Vector3(-10f, 3.1f, 97f), 3.9f);
            yield return MoveTo(-10f, 4.0f, 102.3f);
            yield return Climb(new Vector3(-10f, 5.5f, 103f), 5.5f);
            yield return MoveTo(-10f, 5.6f, 106f);
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS002.OBJ.marker_3"), "marker 3");
            yield return Rest();
            yield return MoveTo(-10f, 5.6f, 108.3f);
            yield return Climb(new Vector3(-10f, 7.1f, 109f), 8.1f);
            yield return MoveTo(-16f, 8.2f, 116.0f);                 // safe route past the rotten-bridge trap (D-64)
            yield return Climb(new Vector3(-16f, 9.7f, 116.7f), 9.9f);
            yield return MoveTo(10f, 10f, 121f);
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS002.OBJ.marker_4"), "marker 4");
            yield return MoveTo(15.5f, 10f, 125f);
            yield return MoveTo(15.5f, 8.7f, 127f);
            yield return MoveTo(15.5f, 7.4f, 129f);
            yield return MoveTo(15.5f, 6.0f, 131.5f);
            yield return MoveTo(-0.8f, 6.0f, 131.2f);
            yield return Interact(new Vector3(-2f, 6.82f, 132f));
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(-19f, 6.0f, 133.3f);
            yield return Climb(new Vector3(-19f, 7.5f, 134f), 9.4f);
            yield return MoveTo(-19f, 9.5f, 138.6f);
            yield return Expect(() => _gc.Level.Objectives.AllComplete, "all five markers");
            yield return MoveTo(-19f, 9.5f, 141.5f);
            yield return MoveTo(-19f, 9.5f, 143.4f);
        }

        private IEnumerable<IEnumerator> RouteWS003()
        {
            // WS003 v2 (D-63): overlook steps, bandage, dry wall, CP1, moss 1, gap, dry token route, waterfall ledge, stepped moss 3, lookout
            yield return MoveTo(0f, 6f, 3.5f);
            yield return MoveTo(0f, 4.8f, 5.6f);
            yield return MoveTo(0f, 3.6f, 8.1f);
            yield return MoveTo(0f, 2.4f, 10.6f);
            yield return MoveTo(0f, 1.2f, 13.1f);
            yield return MoveTo(0f, 0f, 15f);
            yield return MoveTo(3f, 0f, 17.2f);
            yield return Interact(new Vector3(3f, 0.25f, 18f));
            yield return MoveTo(0f, 0f, 25.2f);
            yield return Climb(new Vector3(0f, 1.5f, 26f), 2.9f);
            yield return MoveTo(0f, 3f, 29.6f);
            yield return Expect(() => _gc.Level.LastSnapshot.checkpointId == "CP1", "CP1 reached");
            yield return MoveTo(0f, 3f, 30.3f);
            yield return Climb(new Vector3(0f, 4.5f, 31f), 6.9f);
            yield return Rest();
            yield return MoveTo(0f, 7f, 44.4f, 0.25f);
            yield return JumpTo(new Vector3(0f, 7f, 47.3f));
            yield return MoveTo(9f, 7f, 51.3f);
            yield return Climb(new Vector3(9f, 8.5f, 52f), 13.9f);
            yield return Expect(() => _gc.Level.TokenFound, "dry alternate route (token)");
            yield return MoveTo(0f, 14f, 57f);
            yield return MoveTo(-8.5f, 14f, 61.6f);                  // wait for a calm, then cross the surge zone (D-64)
            yield return WaitSurgeCalm();
            yield return MoveTo(-8.5f, 14f, 70.2f);
            yield return Expect(() => !_gc.Level.Failed, "crossed the waterfall in the calm");
            yield return MoveTo(0f, 14f, 75.3f);
            yield return Mantle(new Vector3(0f, 14.6f, 76f), 15.1f);
            yield return Rest();
            yield return MoveTo(0f, 15.2f, 79.3f);
            yield return Climb(new Vector3(0f, 16.7f, 80f), 18.6f);
            yield return Rest();
            yield return MoveTo(0f, 18.7f, 80.9f);
            yield return Climb(new Vector3(0f, 20.2f, 81.5f), 22.1f);
            yield return Rest();
            yield return MoveTo(0f, 22.2f, 82.4f);
            yield return Climb(new Vector3(0f, 23.7f, 83f), 25.1f);
            yield return Expect(() => _gc.Level.Objectives.AllComplete, "three wet ledges");
            yield return MoveTo(0f, 25.2f, 100f);
            yield return MoveTo(0f, 25.2f, 146.6f);
        }

        // ------------------------------------------------------------------ kids' guide preview: adb ... --es ws_autoplay guide (D-76)
        /// <summary>First play of WS001 and WS004: screenshots every "how to play" card and the 3D arrows that follow.</summary>
        private IEnumerator GuidePreview()
        {
            _root.Settings.coachSeen.Clear();
            foreach (var id in new[] { "WS001", "WS004" })
            {
                _root.StartLevel(id, LevelEntryMode.Campaign);
                float t0 = Time.realtimeSinceStartup;
                GameplayController gc = null;
                while (Time.realtimeSinceStartup - t0 < 60f) { gc = FindAnyObjectByType<GameplayController>(); if (gc != null && gc.Level != null && gc.Level.LevelId == id) break; yield return null; }
                if (gc == null || gc.Level == null) { Fail(id + " did not load"); yield break; }
                while ((gc.IntroPlaying || !gc.CoachOpen) && Time.realtimeSinceStartup - t0 < 60f) yield return null;
                if (!gc.CoachOpen) { Fail(id + " cards never opened"); yield break; }
                int n = 0;
                while (gc.CoachOpen && n < 8)
                {
                    yield return new WaitForSecondsRealtime(1.3f);
                    ScreenCapture.CaptureScreenshot($"guide_{id}_card{n}.png");
                    Debug.Log($"{Tag} GUIDE {id} card {n + 1}/{gc.Coach.Count} '{gc.Coach.CurrentTitle}' ring={gc.Coach.RingVisible} timeScale={Time.timeScale}");
                    yield return new WaitForSecondsRealtime(0.4f);
                    gc.Coach.Next(); n++;
                }
                yield return new WaitForSecondsRealtime(1.6f);
                ScreenCapture.CaptureScreenshot($"guide_{id}_arrows.png");
                var arrows = gc.Level.Arrows;
                Debug.Log($"{Tag} GUIDE {id} arrows showing={arrows != null && arrows.Showing} left={(arrows != null ? arrows.RemainingSeconds : 0f):0.0}s timeScale={Time.timeScale} seen={_root.Settings.coachSeen.Contains(id)}");
                yield return new WaitForSecondsRealtime(1f);
            }
            Debug.Log($"{Tag} RESULT PASS (guide)");
        }

        // ------------------------------------------------------------------ setback card with real taps: adb ... --es ws_autoplay failcard (KI-031)
        /// <summary>WS003 waterfall setback, then waits for a REAL tap (adb input tap) on Retry to bring the level back.</summary>
        private IEnumerator FailCardCheck()
        {
            yield return DemoLoad("WS003");
            if (_failed) yield break;
            _gc.Level.Fail("fail.surge");
            float t0 = Time.realtimeSinceStartup;
            while (!_gc.Overlays.FailOpen && Time.realtimeSinceStartup - t0 < 5f) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log($"{Tag} FAILCARD shown fade={_gc.Overlays.FadeAlpha:0.00} revive={_gc.Overlays.ReviveVisible}");
            t0 = Time.realtimeSinceStartup;
            while (_gc.Level.Failed && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            if (_gc.Level.Failed) { Fail("setback card did not respond to taps"); yield break; }
            Debug.Log($"{Tag} FAILCARD retried by tap; input suspended={_root.Input.Suspended}");
            Debug.Log($"{Tag} RESULT PASS (failcard)");
        }

        // ------------------------------------------------------------------ store screenshots: adb ... --es ws_autoplay shots
        // Captured during the normal robot playthrough of all five levels (real gameplay, nothing staged): the view at each level
        // start, the first climb, a gear badge up close, and each trap warning. Menus/results are skipped (they show a banner ad).
        private readonly HashSet<string> _shots = new HashSet<string>();
        private float _lastShot = -10f;

        private bool Shot(string name)
        {
            if (_shots.Contains(name) || Time.realtimeSinceStartup - _lastShot < 0.7f) return false;
            _shots.Add(name);
            _lastShot = Time.realtimeSinceStartup;
            string file = "shot_" + name + ".png";   // mobile: relative to persistentDataPath
            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? file : Path.Combine(Application.persistentDataPath, file));
            Debug.Log($"{Tag} SHOT {name} {Screen.width}x{Screen.height}");
            return true;
        }

        private IEnumerator ShotLater(string name, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            float end = Time.realtimeSinceStartup + 2f;
            while (!Shot(name) && !_shots.Contains(name) && Time.realtimeSinceStartup < end) yield return null;
        }

        private IEnumerator ShotWatcher()
        {
            string level = null; float levelT = 0f, climbT = 0f;
            while (!_failed)
            {
                var gc = FindAnyObjectByType<GameplayController>();
                var lv = gc != null ? gc.Level : null;
                if (lv == null || lv.Finished || lv.Failed || gc.IntroPlaying || gc.Overlays.AnyModalOpen) { yield return null; continue; }
                float now = Time.realtimeSinceStartup;
                if (lv.LevelId != level)
                {
                    level = lv.LevelId; levelT = now; climbT = 0f;
                    string id = level;
                    foreach (var b in FindObjectsByType<WildSummit.Game.Level.CollapsingBridge>(FindObjectsSortMode.None)) b.WarningStarted += _ => StartCoroutine(ShotLater(id + "_bridge", 0.8f));
                    foreach (var w in FindObjectsByType<WildSummit.Game.Level.SurgeHazard>(FindObjectsSortMode.None)) w.WarningStarted += _ => StartCoroutine(ShotLater(id + "_surge", 1.2f));
                    foreach (var r in FindObjectsByType<WildSummit.Game.Level.RockfallHazard>(FindObjectsSortMode.None)) r.WarningStarted += _ => StartCoroutine(ShotLater(id + "_rockfall", 1.9f));
                }
                if (now - levelT > 2.5f) Shot(level + "_start");
                if (gc.Motor != null && gc.Motor.State == MotorState.Climbing) { if (climbT == 0f) climbT = now; else if (now - climbT > 1.2f) Shot(level + "_climb"); }
                else climbT = 0f;
                var cam = Camera.main;
                if (cam != null)
                    foreach (var g in lv.Gear)
                    {
                        if (!g || g.Collected) continue;
                        Vector3 d = g.transform.position + Vector3.up * 1.1f - cam.transform.position;
                        float dist = d.magnitude;
                        if (dist > 3.5f && dist < 7.5f && Vector3.Dot(cam.transform.forward, d / dist) > 0.94f) { Shot(level + "_gear"); break; }
                    }
                yield return null;
            }
        }

        /// <summary>Store screenshot candidates, guide arrows off: each checkpoint view, and standing a few metres in front of gear badges.</summary>
        private IEnumerator StoreShots()
        {
            LevelRuntime.RequireGear = true;
            foreach (var id in new[] { "WS001", "WS002", "WS003", "WS004", "WS005" })
            {
                yield return DemoLoad(id);
                if (_failed) yield break;
                var cps = FindObjectsByType<WildSummit.Game.Level.CheckpointMarker>(FindObjectsSortMode.None);
                System.Array.Sort(cps, (a, b) => string.CompareOrdinal(a.checkpointId, b.checkpointId));
                foreach (var cp in cps)
                {
                    if (cp.assistOnly) continue;
                    Motor.Teleport(cp.transform.position + Vector3.up * 0.05f, cp.transform.eulerAngles.y);
                    yield return new WaitForSecondsRealtime(1.6f);
                    _lastShot = -10f; Shot($"{id}_{cp.checkpointId}");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                var gear = _gc.Level.Gear;
                var ps = _gc.Level.Scene.GetPhysicsScene();
                foreach (int i in new[] { 0, 2, 4, 6, 8 })
                {
                    if (i >= gear.Count || !gear[i]) continue;
                    Vector3 gp = gear[i].transform.position;
                    // stand 4.5 m from the badge, on the side facing the nearest checkpoint (the way the player arrives)
                    Vector3 from = cps.Length > 0 ? cps[0].transform.position : gp + Vector3.back;
                    float best = float.MaxValue;
                    foreach (var cp in cps) { float d = (cp.transform.position - gp).sqrMagnitude; if (d < best && d > 4f) { best = d; from = cp.transform.position; } }
                    Vector3 dir = from - gp; dir.y = 0f;
                    if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
                    dir.Normalize();
                    Vector3 stand = gp + dir * 4.5f;
                    if (!ps.Raycast(stand + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - gp.y) > 1.6f) continue;
                    Vector3 look = gp - hit.point; look.y = 0f;
                    float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + 14f;   // badge just right of Rowan, not behind him
                    Motor.Teleport(hit.point + Vector3.up * 0.05f, yaw);
                    yield return new WaitForSecondsRealtime(1.4f);
                    _lastShot = -10f; Shot($"{id}_gear{i}");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            Debug.Log($"{Tag} RESULT PASS (storeshots)");
        }

        // ------------------------------------------------------------------ forgotten gear: adb ... --es ws_autoplay beams (D-83)
        /// <summary>WS001: objective done and 3 pieces collected, the locked exit refuses, then screenshots of the red beams and the map pins.</summary>
        private IEnumerator GearBeamsCheck()
        {
            LevelRuntime.RequireGear = true;
            yield return DemoLoad("WS001");
            if (_failed) yield break;
            Motor.Teleport(new Vector3(6f, 12.2f, 80.0f), 180f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Interact(new Vector3(6f, 13.26f, 78.8f));
            var gear = _gc.Level.Gear;
            for (int i = 0; i < 3; i++) { Motor.Teleport(gear[i].transform.position + Vector3.up * 0.05f, 0f); yield return new WaitForSecondsRealtime(0.3f); }
            Motor.Teleport(new Vector3(12f, 12.2f, 92f), 0f);   // the exit refuses: beams on
            yield return new WaitForSecondsRealtime(0.8f);
            int lit = 0; foreach (var g in gear) if (g && g.BeamVisible) lit++;
            Debug.Log($"{Tag} BEAMS objective={_gc.Level.Objectives.AllComplete} gear={_gc.Level.GearCollected}/{_gc.Level.GearTotal} beaconsOn={_gc.Level.GearBeaconsOn} lit={lit} finished={_gc.Level.Finished}");
            Motor.Teleport(new Vector3(8f, 12.2f, 86f), 200f);   // on the cliff top, looking back over the level
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot("beams_cliff.png");
            yield return new WaitForSecondsRealtime(0.5f);
            Motor.Teleport(new Vector3(0f, 0f, -1f), 0f);        // back at the start, looking up the beach
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot("beams_start.png");
            yield return new WaitForSecondsRealtime(0.5f);
            _gc.OpenMap();
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot("beams_map.png");
            Debug.Log($"{Tag} BEAMS map pins={_gc.Overlays.MapGearMarks} title='{_gc.Overlays.MapTitleText}'");
            yield return new WaitForSecondsRealtime(0.5f);
            _gc.Overlays.HideMap();
            bool ok = _gc.Level.GearBeaconsOn && lit == gear.Count - _gc.Level.GearCollected && lit > 0 && _gc.Overlays.MapGearMarks == lit && !_gc.Level.Finished;
            if (!ok) { Fail("forgotten gear not highlighted"); yield break; }
            Debug.Log($"{Tag} RESULT PASS (beams)");
        }

        // ------------------------------------------------------------------ render stats: adb ... --es ws_autoplay stats (D-75)
        /// <summary>Device render counters (batches, SetPass, triangles, vertices, shadow casters) at CP0/CP1/CP2 of every level.</summary>
        private IEnumerator RenderStats()
        {
            var names = new[] { "Batches Count", "SetPass Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count" };
            foreach (var id in new[] { "WS001", "WS002", "WS003", "WS004", "WS005" })
            {
                yield return DemoLoad(id);
                if (_failed) yield break;
                var cps = FindObjectsByType<WildSummit.Game.Level.CheckpointMarker>(FindObjectsSortMode.None);
                System.Array.Sort(cps, (a, b) => string.CompareOrdinal(a.checkpointId, b.checkpointId));
                foreach (var cp in cps)
                {
                    Motor.Teleport(cp.transform.position + Vector3.up * 0.05f, cp.transform.eulerAngles.y);
                    yield return new WaitForSecondsRealtime(1.5f);
                    var recs = new Unity.Profiling.ProfilerRecorder[names.Length];
                    for (int i = 0; i < names.Length; i++) recs[i] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, names[i], 30);
                    for (int f = 0; f < 40; f++) yield return null;
                    var sb = new System.Text.StringBuilder($"{Tag} STATS {id} {cp.checkpointId}");
                    for (int i = 0; i < names.Length; i++)
                    {
                        long sum = 0; int n = recs[i].Count;
                        for (int s = 0; s < n; s++) sum += recs[i].GetSample(s).Value;
                        sb.Append($" | {names[i].Replace(" Count", "")}={(n > 0 ? sum / n : -1)}");
                        recs[i].Dispose();
                    }
                    sb.Append($" | fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}");
                    Debug.Log(sb.ToString());
                    // same view for before/after visual comparison (pulled with adb from the app's files folder)
                    string shot = $"stats_{id}_{cp.checkpointId}.png";   // mobile: relative to persistentDataPath
                    ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? shot : System.IO.Path.Combine(Application.persistentDataPath, shot));
                    for (int f = 0; f < 6; f++) yield return null;
                }
            }
            Debug.Log($"{Tag} RESULT PASS (render stats)");
        }

        // ------------------------------------------------------------------ ad smoke test: adb ... --es ws_autoplay ads (D-71)
        /// <summary>Real test ads on a device: menu banner, hidden in a level, back on the menu, then one test interstitial.</summary>
        private IEnumerator AdsSmoke()
        {
            var ads = _root.Ads;
            float end = Time.realtimeSinceStartup + 30f;
            while (ads != null && !ads.Ready && Time.realtimeSinceStartup < end) yield return null;
            Debug.Log($"{Tag} ADS ready={ads != null && ads.Ready}");
            yield return new WaitForSecondsRealtime(6f);
            Debug.Log($"{Tag} ADSHOT menu1 bannerWanted={ads?.BannerWanted}");
            yield return new WaitForSecondsRealtime(3f);
            _root.StartLevel("WS001", LevelEntryMode.Replay);
            end = Time.realtimeSinceStartup + 30f;
            while (FindAnyObjectByType<GameplayController>() == null && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSecondsRealtime(6f);
            Debug.Log($"{Tag} ADSHOT level bannerWanted={ads?.BannerWanted}");
            yield return new WaitForSecondsRealtime(3f);
            _root.ReturnToMenu();
            end = Time.realtimeSinceStartup + 30f;
            while (FindAnyObjectByType<MainMenuController>() == null && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSecondsRealtime(6f);
            Debug.Log($"{Tag} ADSHOT menu2 bannerWanted={ads?.BannerWanted} bannerPx={ads?.BannerHeightPixels:0}");
            yield return new WaitForSecondsRealtime(3f);
            // every menu screen that shows the banner, for a no-overlap check (owner report D-72)
            var menu = FindAnyObjectByType<MainMenuController>();
            if (menu != null)
            {
                menu.ShowLevelSelect(); yield return new WaitForSecondsRealtime(1.5f); Debug.Log($"{Tag} ADSHOT levels"); yield return new WaitForSecondsRealtime(2.5f);
                menu.CloseAll(); menu.OpenDaily(); yield return new WaitForSecondsRealtime(1.5f); Debug.Log($"{Tag} ADSHOT daily"); yield return new WaitForSecondsRealtime(2.5f);
                menu.CloseAll(); menu.ShowSettings(); yield return new WaitForSecondsRealtime(1.5f); Debug.Log($"{Tag} ADSHOT settings"); yield return new WaitForSecondsRealtime(2.5f);
                menu.CloseAll();
            }
            // results card with the banner (shown directly; development builds only)
            _root.StartLevel("WS004", LevelEntryMode.Replay);
            end = Time.realtimeSinceStartup + 30f;
            GameplayController gc = null;
            while ((gc == null || gc.Level == null) && Time.realtimeSinceStartup < end) { gc = FindAnyObjectByType<GameplayController>(); yield return null; }
            yield return new WaitForSecondsRealtime(3f);
            if (gc != null)
            {
                gc.ShowResults("Time: 0:55", "Falls: 0", "Discovery found", true, null, "You've finished every level in this version.",
                               new WildSummit.Core.LevelStars { Finished = true, NoSetbacks = true, Discovery = true }, false);
                yield return new WaitForSecondsRealtime(3f);
                Debug.Log($"{Tag} ADSHOT results bannerWanted={ads?.BannerWanted} bannerPx={ads?.BannerHeightPixels:0}");
                yield return new WaitForSecondsRealtime(2.5f);
                gc.Overlays.HideResults();
                // owner request D-73: Next level -> skippable interstitial -> next level loads
                _root.Progression.Unlock("WS005");
                ads?.ResetPacing(600f);
                gc.ShowResults("Time: 0:55", "Falls: 0", "Discovery found", true, "WS005", null,
                               new WildSummit.Core.LevelStars { Finished = true, NoSetbacks = true, Discovery = true }, false);
                yield return new WaitForSecondsRealtime(2f);
                Debug.Log($"{Tag} ADS tapping Next level twice (every 2nd tap shows the ad; interstitialReady={ads != null && ads.InterstitialReady})");
                gc.Overlays.OnNext?.Invoke();   // 1st tap: no ad, WS005 loads
                end = Time.realtimeSinceStartup + 30f;
                GameplayController mid = null;
                while (Time.realtimeSinceStartup < end) { mid = FindAnyObjectByType<GameplayController>(); if (mid != null && mid.Level != null && mid.Level.LevelId == "WS005") break; yield return null; }
                yield return new WaitForSecondsRealtime(2f);
                _root.Progression.Unlock("WS004");
                if (mid != null) { mid.ShowResults("t", "f", "d", false, "WS004", null, new WildSummit.Core.LevelStars { Finished = true }, false); yield return new WaitForSecondsRealtime(1f); mid.Overlays.OnNext?.Invoke(); }   // 2nd tap: ad
                end = Time.realtimeSinceStartup + 60f;
                GameplayController next = null;
                while (Time.realtimeSinceStartup < end) { next = FindAnyObjectByType<GameplayController>(); if (next != null && next.Level != null && next.Level.LevelId == "WS004") break; yield return null; }
                Debug.Log($"{Tag} ADS next level loaded={(next != null && next.Level != null ? next.Level.LevelId : "none")}");
                yield return new WaitForSecondsRealtime(2f);
            }
            _root.ReturnToMenu();
            end = Time.realtimeSinceStartup + 30f;
            while (FindAnyObjectByType<MainMenuController>() == null && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSecondsRealtime(4f);
            bool closed = false;
            Debug.Log($"{Tag} ADS interstitialReady={ads != null && ads.InterstitialReady}");
            ads?.DebugShowInterstitial(() => closed = true);
            yield return new WaitForSecondsRealtime(4f);
            Debug.Log($"{Tag} ADSHOT interstitial closed={closed}");
            end = Time.realtimeSinceStartup + 40f;
            while (!closed && Time.realtimeSinceStartup < end) yield return null;
            Debug.Log($"{Tag} ADS interstitial closed={closed}");
            yield return new WaitForSecondsRealtime(4f);
            Debug.Log($"{Tag} ADSHOT menu3 bannerWanted={ads?.BannerWanted}");
            Debug.Log(closed ? $"{Tag} RESULT PASS (ads smoke)" : $"{Tag} RESULT FAIL (ads smoke: interstitial never closed)");
        }

        // ------------------------------------------------------------------ trap demo: adb ... --es ws_autoplay traps
        /// <summary>Owner preview (D-64): each death trap the wrong way (fail screen, retry), then the right way.</summary>
        private IEnumerator TrapDemo()
        {
            Debug.Log($"{Tag} TRAP DEMO start");
            yield return DemoLoad("WS002");
            if (_failed) yield break;
            var bridge = _gc.Level.Bridges[0];
            // 1) walk onto the rotten bridge and stop: it creaks and shakes for 2 s, then gives way
            Motor.Teleport(new Vector3(-9.5f, 8.25f, 113f), 90f);
            yield return new WaitForSecondsRealtime(3f);
            _bot.Move = Vector2.up;
            float end = Time.time + 6f;
            while (Time.time < end && bridge.Current == WildSummit.Game.Level.CollapsingBridge.State.Intact) yield return null;
            yield return new WaitForSeconds(0.6f);
            _bot.Move = Vector2.zero;
            Debug.Log($"{Tag} demo: stopped on the bridge ({bridge.Current})");
            end = Time.time + 8f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            yield return Expect(() => _gc.Level.Failed, "demo: bridge collapsed, fell into the ravine");
            yield return new WaitForSecondsRealtime(4f);                     // fail screen with the cause
            yield return DemoRetry();
            // 2) sprint across: you make it, the planks still fall behind you
            Motor.Teleport(new Vector3(-9.5f, 8.25f, 113f), 90f);
            yield return new WaitForSecondsRealtime(2.5f);
            _bot.Sprint = true;
            yield return MoveTo(5.5f, 8.2f, 113f, 0.45f, 8f);
            _bot.Sprint = false;
            yield return Expect(() => !_gc.Level.Failed, "demo: sprinted across before the collapse");
            yield return Face(new Vector3(-1f, 6.5f, 113f));                   // look back at the gap
            _bot.Look = Vector2.zero;
            yield return new WaitForSecondsRealtime(3.5f);

            yield return DemoLoad("WS003");
            if (_failed) yield break;
            var surge = _gc.Level.Surges[0];
            // 3) step in front of the waterfall and stay: rumble + warning, then the surge sweeps Rowan away
            Motor.Teleport(new Vector3(-8.5f, 14.05f, 60.5f), 0f);
            yield return new WaitForSecondsRealtime(2f);
            end = Time.time + 20f;
            while (Time.time < end && surge.Phase != WildSummit.Hazards.HazardPhase.Idle) yield return null;
            yield return MoveTo(-8.5f, 14f, 65.5f);
            yield return Face(new Vector3(-12f, 15.5f, 69f));
            _bot.Look = Vector2.zero;
            end = Time.time + 15f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            yield return Expect(() => _gc.Level.Failed, "demo: swept away by the surge");
            yield return new WaitForSecondsRealtime(4f);
            yield return DemoRetry();
            // 4) the right way: watch one surge from the edge, wait for the calm, cross
            Motor.Teleport(new Vector3(-8.5f, 14.05f, 61.0f), 0f);
            yield return Face(new Vector3(-11f, 15.5f, 66f));
            _bot.Look = Vector2.zero;
            end = Time.time + 20f;
            while (Time.time < end && surge.Phase != WildSummit.Hazards.HazardPhase.Active) yield return null;
            Debug.Log($"{Tag} demo: watching a surge from the edge");
            yield return WaitSurgeCalm();
            yield return MoveTo(-8.5f, 14f, 70.2f);
            yield return Expect(() => !_gc.Level.Failed, "demo: crossed in the calm");
            yield return new WaitForSecondsRealtime(3f);

            yield return DemoLoad("WS004");
            if (_failed) yield break;
            WildSummit.Game.Level.RockfallHazard ra = null, rb = null;
            foreach (var x in _gc.Level.Rockfalls) { if (x.name == "rockfall_a") ra = x; if (x.name == "rockfall_b") rb = x; }
            // 5) stand on the path under the loose rocks: pebbles, shadow, rumble... then a 35-health hit
            Motor.Teleport(new Vector3(-2f, 0.05f, 24f), 0f);
            yield return new WaitForSecondsRealtime(1.5f);
            end = Time.time + 20f;
            while (Time.time < end && ra.Phase != WildSummit.Hazards.HazardPhase.Idle) yield return null;
            yield return MoveTo(-2f, 0f, 29f);
            float hp = Motor.Vitals.Health;
            end = Time.time + 20f;
            while (Time.time < end && Motor.Vitals.Health >= hp) yield return null;
            yield return Expect(() => Mathf.Abs(hp - Motor.Vitals.Health - 35f) < 0.1f, "demo: rock hit = -35 health");
            yield return new WaitForSecondsRealtime(1.5f);
            // 6) the right way: shelter in the alcove and watch the next stretch drop its rocks
            yield return MoveTo(-2.5f, 0f, 33.2f);
            yield return MoveTo(-5.6f, 0f, 33.5f, 0.3f);
            yield return Face(new Vector3(-1f, 0.5f, 38f));
            _bot.Look = Vector2.zero;
            float hp2 = Motor.Vitals.Health;
            end = Time.time + 20f;
            while (Time.time < end && rb.Phase != WildSummit.Hazards.HazardPhase.Active) yield return null;
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Expect(() => Motor.Vitals.Health >= hp2, "demo: safe in the alcove");
            Debug.Log(_failed ? $"{Tag} RESULT FAIL (trap demo)" : $"{Tag} RESULT PASS (trap demo)");
        }

        private IEnumerator DemoLoad(string id)
        {
            _gc?.Overlays.HideResults();
            _root.StartLevel(id, LevelEntryMode.Campaign);
            float t0 = Time.realtimeSinceStartup;
            while (true)
            {
                _gc = FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == id) break;
                if (Time.realtimeSinceStartup - t0 > 60f) { Fail($"{id} did not load"); yield break; }
                yield return null;
            }
            while (_gc.IntroPlaying && Time.realtimeSinceStartup - t0 < 30f) yield return null;
            yield return new WaitForSecondsRealtime(1f);
        }

        /// <summary>Same path as the fail screen's Retry button.</summary>
        private IEnumerator DemoRetry()
        {
            _gc.Overlays.OnFailRetry?.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
        }

        private IEnumerable<IEnumerator> RouteWS004()
        {
            // WS004 v1 (D-60/D-65/D-66): descent, food, rockfall stretch alcove to alcove, CP1, stepping stones + crate islet, landing
            yield return MoveTo(-10f, 6f, 3.2f);
            yield return MoveTo(-10f, 4.8f, 6f);
            yield return MoveTo(-10f, 3.4f, 10f);
            yield return MoveTo(-3f, 2f, 10f);
            yield return MoveTo(-3f, 0.8f, 13.5f);
            yield return MoveTo(-2f, 0f, 17.2f);
            yield return Interact(new Vector3(-2f, 0.25f, 18f));
            yield return MoveTo(-2f, 0f, 24f);
            yield return WaitRockCalm("rockfall_a");
            yield return Do(() => _bot.Sprint = true);
            yield return MoveTo(-2.5f, 0f, 33.2f);
            yield return MoveTo(-5.6f, 0f, 33.5f, 0.3f);
            yield return Do(() => _bot.Sprint = false);
            yield return WaitRockCalm("rockfall_b");
            yield return Do(() => _bot.Sprint = true);
            yield return MoveTo(-2.5f, 0f, 33.9f);
            yield return MoveTo(-2.5f, 0f, 42.2f);
            yield return MoveTo(-5.6f, 0f, 42.5f, 0.3f);
            yield return Do(() => _bot.Sprint = false);
            yield return WaitRockCalm("rockfall_c");
            yield return Do(() => _bot.Sprint = true);
            yield return MoveTo(-2.5f, 0f, 42.9f);
            yield return MoveTo(-2.5f, 0f, 52.5f);
            yield return Do(() => _bot.Sprint = false);
            yield return Expect(() => Motor.Vitals.Health >= 99.9f, "rockfall stretch crossed in cover, no hit");
            yield return MoveTo(-5f, 0f, 63.8f);
            yield return Expect(() => _gc.Level.LastSnapshot.checkpointId == "CP1", "CP1 reached");
            yield return MoveTo(-2f, 0f, 73.5f, 0.2f);
            yield return JumpTo(new Vector3(-2f, -0.2f, 75.9f));
            yield return MoveTo(-2f, -0.2f, 76.7f, 0.2f);
            yield return JumpTo(new Vector3(-2f, -0.2f, 79.4f));
            yield return MoveTo(-1.66f, -0.2f, 80.2f, 0.2f);
            yield return JumpTo(new Vector3(-0.5f, -0.2f, 82.9f));
            yield return MoveTo(-0.5f, -0.2f, 83.6f, 0.2f);
            yield return JumpTo(new Vector3(-0.5f, -0.1f, 86.4f));
            yield return MoveTo(-1.7f, -0.1f, 86.6f, 0.2f);
            yield return Do(() => _bot.Sprint = true);
            yield return JumpTo(new Vector3(-5.8f, -0.1f, 86.2f));
            yield return Do(() => _bot.Sprint = false);
            yield return Interact(new Vector3(-5.8f, 0.72f, 87.3f));
            yield return Expect(() => _gc.Level.TokenFound, "supply crate (optional discovery)");
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(-4.6f, -0.1f, 86.4f, 0.2f);
            yield return Do(() => _bot.Sprint = true);
            yield return JumpTo(new Vector3(-0.5f, -0.1f, 86.6f));
            yield return MoveTo(1.0f, -0.1f, 88.1f, 0.2f);
            yield return JumpTo(new Vector3(1.0f, -0.2f, 91.8f));
            yield return Do(() => _bot.Sprint = false);
            yield return MoveTo(1.21f, -0.2f, 92.5f, 0.2f);
            yield return JumpTo(new Vector3(2.0f, -0.2f, 95.2f));
            yield return MoveTo(1.82f, -0.2f, 95.8f, 0.2f);
            yield return JumpTo(new Vector3(1.0f, -0.2f, 98.6f));
            yield return MoveTo(0.86f, -0.2f, 99.2f, 0.2f);
            yield return Do(() => _bot.Sprint = true);
            yield return JumpTo(new Vector3(0f, -0.2f, 102.8f));
            yield return Do(() => _bot.Sprint = false);
            yield return MoveTo(0f, -0.2f, 103.4f, 0.2f);
            yield return JumpTo(new Vector3(0f, 0f, 106.5f));
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS004.OBJ.cross"), "crossed the stepping stones");
            yield return MoveTo(0f, 0f, 111f);
            yield return MoveTo(5f, 0f, 123.3f);
        }

        private IEnumerable<IEnumerator> RouteWS005()
        {
            // WS005 v1 (D-70): ledge path down to the anchor, climb to the service landing, missing/cracked planks, wreck, post
            yield return MoveTo(0f, 0f, 30f);
            yield return MoveTo(-4.5f, 0f, 38.6f);
            yield return MoveTo(-4.5f, -1.3f, 41.3f);
            yield return MoveTo(-7.5f, -2.6f, 41.3f);
            yield return MoveTo(-10.5f, -3.9f, 41.3f);
            yield return MoveTo(-13f, -5.2f, 41.3f);
            yield return MoveTo(-15.4f, -6.5f, 41.6f);
            yield return Interact(new Vector3(-16.2f, -6.25f, 41.6f));
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS005.OBJ.anchor"), "anchor recovered");
            yield return MoveTo(-17.4f, -6.5f, 41.5f, 0.25f);
            yield return Climb(new Vector3(-18f, -5.0f, 41.5f), -3.3f);
            yield return Rest();
            yield return MoveTo(-19.4f, -3.2f, 41.5f, 0.25f);
            yield return Climb(new Vector3(-20f, -1.7f, 41.5f), -0.1f);
            yield return MoveTo(-26f, 0f, 41.5f);
            yield return Expect(() => _gc.Level.LastSnapshot.checkpointId == "CP1", "CP1 reached");
            yield return MoveTo(-26f, 0f, 44.6f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 46.8f));
            yield return MoveTo(-26f, 0f, 48.55f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 50.6f));
            yield return MoveTo(-26f, 0f, 53.9f);
            yield return MoveTo(-26.65f, 0f, 53.9f, 0.2f);
            yield return JumpTo(new Vector3(-29.6f, 0f, 53.4f));
            yield return Interact(new Vector3(-30.1f, 0.82f, 54.4f));
            yield return Expect(() => _gc.Level.TokenFound, "supply cart wreck (optional discovery)");
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(-28.85f, 0f, 53.9f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 53.9f));
            yield return MoveTo(-26f, 0f, 54.5f, 0.2f);
            yield return Do(() => _bot.Sprint = true);
            yield return JumpTo(new Vector3(-26f, 0f, 58.0f));
            yield return Do(() => _bot.Sprint = false);
            yield return MoveTo(-26f, 0f, 58.45f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 60.9f));
            yield return MoveTo(-26f, 0f, 61.45f, 0.2f);
            yield return Do(() => _bot.Sprint = true);
            yield return JumpTo(new Vector3(-26f, 0f, 65.6f));
            yield return Do(() => _bot.Sprint = false);
            yield return Expect(() => !_gc.Level.Failed, "crossed the service bridge");
            yield return MoveTo(-20f, 0f, 67f);
            yield return MoveTo(-2f, 0f, 66.5f);
            yield return Expect(() => _gc.Level.Objectives.IsComplete("WS005.OBJ.post"), "reached the bridge post");
            yield return MoveTo(0f, 0f, 69.8f);
            yield return MoveTo(0f, 0f, 75.3f);
        }

        private IEnumerator WaitRockCalm(string id)
        {
            WildSummit.Game.Level.RockfallHazard r = null;
            foreach (var x in _gc.Level.Rockfalls) if (x.name == id) r = x;
            if (r == null) { Fail("no rockfall " + id); yield break; }
            float end = Time.time + 40f;
            while (Time.time < end && !(r.Phase == WildSummit.Hazards.HazardPhase.Idle && r.TimeUntilActive > 4.2f)) yield return null;
            if (Time.time >= end) Fail("no calm window at " + id);
        }

        // ------------------------------------------------------------------ runner
        private IEnumerator Level(string id, IEnumerable<IEnumerator> route)
        {
            float t0 = Time.realtimeSinceStartup;
            while (true)
            {
                _gc = FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == id) break;
                if (Time.realtimeSinceStartup - t0 > 60f) { Fail($"{id} did not load"); yield break; }
                yield return null;
            }
            if (_gc.IntroPlaying)
            {
                float i0 = Time.realtimeSinceStartup;   // let the intro fly-over play out (exercises the real end blend on device)
                while (_gc.IntroPlaying && Time.realtimeSinceStartup - i0 < 25f) yield return null;
                if (_gc.IntroPlaying) { Fail($"{id} intro never ended"); yield break; }
                Debug.Log($"{Tag} {id} intro played {Time.realtimeSinceStartup - i0:0.0}s");
            }
            yield return new WaitForSecondsRealtime(1.0f);
            Debug.Log($"{Tag} {id} started (load {Time.realtimeSinceStartup - t0:0.0}s, fps≈{1f / Mathf.Max(0.001f, Time.smoothDeltaTime):0})");
            int step = 0;
            foreach (var s in route)
            {
                step++;
                if (_failed) yield break;
                if (_gc.Level.Finished) break;
                yield return s;
                if (_failed) { Debug.LogError($"{Tag} {id} failed at step {step}"); yield break; }
            }
            float end = Time.realtimeSinceStartup + 10f;
            while (!_gc.Level.Finished && Time.realtimeSinceStartup < end) yield return null;
            if (!_gc.Level.Finished) { Fail($"{id} did not finish"); yield break; }
            string line = $"{id} DONE time={LevelRuntime.FormatTime(_gc.Level.Elapsed)} falls={_gc.Level.Falls} token={_gc.Level.TokenFound} hp={_gc.Motor.Vitals.Health:0}";
            _summary.Add(line);
            Debug.Log($"{Tag} {line}");
        }

        private IEnumerator Next(string id)
        {
            float end = Time.realtimeSinceStartup + 25f;      // like a player: wait for the outro pan to finish and the results to show
            while (!_gc.Overlays.ResultsOpen && Time.realtimeSinceStartup < end) yield return null;
            if (!_gc.Overlays.ResultsOpen) { Fail("results screen never appeared"); yield break; }
            yield return new WaitForSecondsRealtime(1.5f);   // leave the results screen visible briefly
            _gc.Overlays.HideResults();
            _root.PlayFromSelect(id);
        }

        private void Fail(string why) { _failed = true; _bot.Move = Vector2.zero; _bot.Grab = false; Debug.LogError($"{Tag} FAIL: {why}"); }

        private PlayerMotor Motor => _gc.Motor;

        private IEnumerator Do(Action a) { a(); yield return null; }

        private IEnumerator Expect(Func<bool> cond, string what) { if (!cond()) Fail("expected: " + what); else Debug.Log($"{Tag} ok: {what}"); yield return null; }

        private void LookAt(Vector3 point, bool levelPitch)
        {
            Vector3 d = point - Motor.AimOrigin;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = levelPitch ? 0f : -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            _bot.Look = new Vector2(Mathf.DeltaAngle(Motor.ViewYaw, yaw), Motor.Pitch - pitch);
        }

        private IEnumerator MoveTo(float x, float y, float z, float tolerance = 0.45f, float timeout = 30f)
        {
            var target = new Vector3(x, y, z);
            float end = Time.time + timeout;
            while (Time.time < end)
            {
                if (_gc.Level.Finished) { _bot.Move = Vector2.zero; yield break; }
                Vector3 p = Motor.transform.position;
                if (new Vector2(target.x - p.x, target.z - p.z).magnitude <= tolerance) break;
                LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), true);
                _bot.Move = Vector2.up;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            var q = Motor.transform.position;
            if (!_gc.Level.Finished && new Vector2(target.x - q.x, target.z - q.z).magnitude > tolerance + 0.3f)
                Fail($"MoveTo({x},{y},{z}) stuck at {q} state={Motor.State}");
        }

        private IEnumerator Face(Vector3 p) { for (int i = 0; i < 3; i++) { LookAt(p, false); yield return null; } }

        private IEnumerator Interact(Vector3 p) { yield return Face(p); _bot.PressInteract(); yield return null; yield return null; }

        private IEnumerator Mantle(Vector3 face, float minY)
        {
            yield return Face(face);
            _bot.Grab = true; yield return null; _bot.Grab = false;
            float end = Time.time + 6f;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY)) yield return null;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            if (Motor.transform.position.y < minY) Fail($"mantle to {minY} failed (state {Motor.State})");
        }

        private IEnumerator Climb(Vector3 wall, float minY, float timeout = 25f)
        {
            yield return Face(wall);
            _bot.Grab = true; yield return null;
            if (Motor.State != MotorState.Climbing && Motor.State != MotorState.Mantling) { Fail("grab failed at " + wall); yield break; }
            _bot.Move = Vector2.up;
            float end = Time.time + timeout;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY))
            {
                if (Motor.State == MotorState.Airborne) { Fail($"fell while climbing (stamina {Motor.Vitals.Stamina:0})"); yield break; }
                yield return null;
            }
            _bot.Move = Vector2.zero; _bot.Grab = false;
            yield return null;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();   // let reach/token triggers arrive
            if (Motor.transform.position.y < minY) Fail($"climb to {minY} failed (state {Motor.State})");
        }

        private IEnumerator JumpTo(Vector3 target, float timeout = 4f)
        {
            LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), true);
            yield return null;
            _bot.Move = Vector2.up; _bot.PressJump();
            float end = Time.time + timeout; bool left = false;
            while (Time.time < end)
            {
                Vector3 p = Motor.transform.position;
                if (Motor.State == MotorState.Airborne) left = true;
                float d = new Vector2(target.x - p.x, target.z - p.z).magnitude;
                LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), true);
                _bot.Move = d > 0.35f ? Vector2.up : Vector2.zero;
                if (left && Motor.State == MotorState.Grounded && d < 0.6f) break;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            var q = Motor.transform.position;
            if (!left || new Vector2(target.x - q.x, target.z - q.z).magnitude > 0.8f || q.y < target.y - 0.15f) Fail($"jump to {target} landed at {q}");
        }

        private IEnumerator Traverse(Vector3 wall, float rightUntilX, float minY, float timeout = 20f)
        {
            yield return Face(wall);
            _bot.Grab = true; yield return null;
            if (Motor.State != MotorState.Climbing) { Fail("grab failed at " + wall); yield break; }
            float end = Time.time + timeout, upEnd = Time.time + 1.2f;
            _bot.Move = Vector2.up;
            while (Time.time < upEnd) { if (Motor.State != MotorState.Climbing) { Fail("fell before the traverse"); yield break; } yield return null; }
            _bot.Move = Vector2.right;
            while (Time.time < end && Motor.transform.position.x < rightUntilX)
            {
                if (Motor.State != MotorState.Climbing) { Fail($"fell during the traverse at {Motor.transform.position}"); yield break; }
                yield return null;
            }
            _bot.Move = Vector2.up;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY))
            {
                if (Motor.State == MotorState.Airborne) { Fail("fell after the traverse"); yield break; }
                yield return null;
            }
            _bot.Move = Vector2.zero; _bot.Grab = false;
            yield return null;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            if (Motor.transform.position.y < minY) Fail($"traverse climb-out to {minY} failed at {Motor.transform.position}");
        }

        private IEnumerator WaitSurgeCalm()
        {
            var surge = _gc.Level.Surges.Count > 0 ? _gc.Level.Surges[0] : null;
            if (surge == null) yield break;
            float end = Time.time + 25f;
            while (Time.time < end && !(surge.Phase == WildSummit.Hazards.HazardPhase.Idle && surge.TimeUntilActive > 3.4f)) yield return null;
            if (Time.time >= end) Fail("no calm window at the waterfall");
        }

        private IEnumerator Rest() { float end = Time.time + 15f; while (Time.time < end && Motor.Vitals.Stamina < 95f) yield return null; }
    }
}
#endif
