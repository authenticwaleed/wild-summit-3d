using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WildSummit.Core;
using WildSummit.Core.Input;
using WildSummit.Game;
using WildSummit.Game.Level;
using WildSummit.Player;

namespace WildSummit.Tests.PlayMode
{
    /// <summary>
    /// Route bots (M1-32): boot the real game, start a level and drive the player through input only.
    /// Evidence that each level is completable from CP0 and after a CP1 retry. NOT a substitute for human playtests.
    /// </summary>
    public class RouteBotTests
    {
        private GameRoot _root;
        private GameplayController _gc;
        private ScriptedInputSource _bot;
        private string _saveDir;
        private const float TimeScale = 3f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _saveDir = Path.Combine(Application.temporaryCachePath, "ws-routebot-" + Guid.NewGuid().ToString("N"));
            GameRoot.AutoLoadMenu = false;
            GameRoot.SaveDirectoryOverride = _saveDir;
            GameRoot.PauseOnFocusLoss = false;      // results must not depend on desktop focus
            WildSummit.Game.Level.LevelIntro.Enabled = false;   // bots start playing at once; the intro has its own test
            WildSummit.Game.LevelCoach.Enabled = false;          // the "how to play" cards pause the game; they have their own test
            WildSummit.Game.LevelRuntime.StuckPromptOverride = 100000f;   // bots wait out hazards; the stuck card has its own test
            WildSummit.Game.LevelRuntime.RequireGear = false;             // shortcut tests; full-route runs switch the gear lock back on
            Application.runInBackground = true;      // keep simulating while the Editor window is in the background
            SceneManager.LoadScene("Boot");
            yield return null; yield return null;
            _root = GameRoot.Current;
            Assert.IsNotNull(_root, "GameRoot missing in Boot scene");
            _bot = new ScriptedInputSource();
            _root.Input.Add(_bot);
            _root.Keyboard.MouseEnabled = false;   // the real mouse must not disturb the bot
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            WildSummit.Game.Level.LevelIntro.Enabled = true;
            WildSummit.Game.LevelCoach.Enabled = true;
            WildSummit.Game.LevelRuntime.StuckPromptOverride = 0f;
            WildSummit.Game.LevelRuntime.RequireGear = true;
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            if (EventSystem.current != null) UnityEngine.Object.Destroy(EventSystem.current.gameObject);
            GameRoot.AutoLoadMenu = true;
            GameRoot.SaveDirectoryOverride = null;
            GameRoot.PauseOnFocusLoss = true;
            Application.runInBackground = false;
            yield return null;
            try { if (Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true); } catch (IOException) { }
        }

        // ------------------------------------------------------------------ helpers
        [UnityTest]
        public IEnumerator Audio_WalkAndJump_PlaysFootstepsAndJumpEvent()
        {
            Assert.IsNotNull(_root.Audio, "AudioDirector created by GameRoot");
            Assert.IsTrue(_root.Audio.Ready, "AudioSet linked (Wild Summit/Audio/Build Audio Set)");
            yield return StartLevel("WS001");
            int jumps = 0;
            _gc.Motor.Jumped += () => jumps++;
            int steps0 = _root.Audio.StepsPlayed;
            yield return MoveTo(0f, 0f, 8f);                      // walk ~8 m across the sand
            Assert.GreaterOrEqual(_root.Audio.StepsPlayed - steps0, 6, "footsteps play while walking");
            _bot.PressJump();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, jumps, "Jumped event fires once per jump (jump sound hook)");
        }

        [UnityTest]
        public IEnumerator Movement_AnalogStick_MovesAtAnyAngle_360()
        {
            yield return StartLevel("WS001");
            var motor = _gc.Motor;
            foreach (float angle in new[] { 45f, 135f, 225f, 300f })
            {
                EnsureRunning();
                motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);           // facing +Z
                yield return null; yield return null;
                Vector3 start = motor.transform.position;
                float rad = angle * Mathf.Deg2Rad;
                _bot.Move = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));   // stick pushed at `angle` (0 = forward, 90 = right)
                yield return new WaitForSeconds(0.35f);
                _bot.Move = Vector2.zero;
                Vector3 d = motor.transform.position - start;
                Assert.Greater(new Vector2(d.x, d.z).magnitude, 0.5f, $"moved at {angle}°");
                float moved = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(moved, angle)), 6f, $"stick {angle}° → moved {moved:0}°");
            }
        }

        [UnityTest]
        public IEnumerator Guide_FollowsRouteWaypoints_ThenObjective_AndShowsOnHud()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            yield return new WaitForSecondsRealtime(0.3f);
            var target = _gc.Level.GuideTarget();
            Assert.IsTrue(target.HasValue, "guide has a target");
            var wp1 = GameObject.Find("wp_01");
            Assert.IsNotNull(wp1, "route waypoints generated");
            Assert.AreEqual(0, _gc.Level.WaypointReached, "the CP0 waypoint counts as reached at the start");
            // D-81: the first stretch's climbing gear comes before the first waypoint
            bool onFirstGear = false;
            foreach (var g in _gc.Level.Gear)
                if (g.Section == 1 && Vector3.Distance(target.Value, g.transform.position + Vector3.up) < 0.1f) onFirstGear = true;
            Assert.IsTrue(onFirstGear, "arrow points at a piece of gear from the first stretch");
            foreach (var g in _gc.Level.Gear) g.SetCollected(true, false);   // with the gear found, the arrow follows the route
            yield return null;
            target = _gc.Level.GuideTarget();
            Assert.Less(Vector3.Distance(target.Value, wp1.transform.position), 1f, "arrow follows the route, not a straight line through the cliffs");
            Assert.IsTrue(_gc.Hud.GuideVisible, "waypoint marker visible on the HUD");
            // near the end of the route the arrow switches to the objective itself
            Motor.Teleport(new Vector3(0f, 12.25f, 90f), 180f);
            yield return null; yield return null;
            var receiver = GameObject.Find("pk_receiver");
            Assert.Less(Vector3.Distance(_gc.Level.GuideTarget().Value, receiver.transform.position), 1f, "last waypoint passed: arrow points at the receiver");
            _root.Settings.guideMarkers = false; yield return null; yield return null;
            Assert.IsFalse(_gc.Hud.GuideVisible, "setting hides the guide");
            _root.Settings.guideMarkers = true;
        }

        [UnityTest]
        public IEnumerator QuickMute_SilencesMusic_AndRestores()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Greater(_root.Audio.MusicSourceVolume, 0f, "music audible");
            _root.ToggleMute();
            yield return null;
            Assert.IsTrue(_root.Muted);
            Assert.AreEqual(0f, _root.Audio.MusicSourceVolume, 1e-4f, "muted");
            _root.ToggleMute();
            yield return null;
            Assert.IsFalse(_root.Muted);
            Assert.Greater(_root.Audio.MusicSourceVolume, 0f, "restored");
        }

        [UnityTest]
        public IEnumerator Map_OpensWithRender_AndClosingResumes()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            _gc.OpenMap();
            yield return null;
            Assert.IsTrue(_gc.Overlays.MapOpen, "map open");
            Assert.IsTrue(_gc.IsPaused, "game paused while the map is open");
            var raw = _gc.Overlays.Canvas.transform.Find("Map/Card/Frame/Clip/Image").GetComponent<UnityEngine.UI.RawImage>();
            Assert.IsNotNull(raw.texture, "top-down render shown");
            _gc.Overlays.HideMap();
            yield return null;
            Assert.IsFalse(_gc.Overlays.MapOpen);
            Assert.IsFalse(_gc.IsPaused, "closing the map resumes");
        }

        // ------------------------------------------------------------------ third person (D-57)
        [UnityTest]
        public IEnumerator ThirdPerson_MoveAndOrbitCamera_Simultaneously()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            Assert.IsTrue(_gc.CameraRig.ThirdPerson && _gc.Motor.ThirdPerson, "third person is the default");
            var motor = _gc.Motor;
            motor.Teleport(new Vector3(0f, 0.05f, 7f), 0f);
            yield return null; yield return null;
            Vector3 start = motor.transform.position;
            float yaw0 = motor.ViewYaw;
            for (int i = 0; i < 40; i++) { _bot.Move = Vector2.up; _bot.Look = new Vector2(2f, 0f); yield return null; }   // left stick + right drag together
            _bot.Move = Vector2.zero;
            float turned = Mathf.DeltaAngle(yaw0, motor.ViewYaw);
            Assert.That(turned, Is.InRange(70f, 90f), "camera orbited while moving");
            Assert.Greater(Vector3.Distance(start, motor.transform.position), 1.0f, "moved while orbiting");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y, motor.ViewYaw)), 30f, "running forward = toward the camera direction");
        }

        [UnityTest]
        public IEnumerator ThirdPerson_BodyTurnsSmoothlyTowardMovement_CameraStays()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var motor = _gc.Motor;
            motor.Teleport(new Vector3(0f, 0.05f, 7f), 0f);
            yield return null; yield return null;
            _bot.Move = Vector2.right;                    // stick right while the camera looks north
            yield return null;
            float firstFrame = Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y, 90f));
            Assert.Greater(firstFrame, 20f, "turn is smoothed, not instant");
            float end = Time.time + 1.0f;
            while (Time.time < end && Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y, 90f)) > 5f) yield return null;
            _bot.Move = Vector2.zero;
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y, 90f)), 5f, "body faces the movement direction");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(motor.ViewYaw, 0f)), 0.5f, "camera did not turn");
        }

        [UnityTest]
        public IEnumerator Crouch_TogglesHeightAndSpeed_ThenStandsUp()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var motor = _gc.Motor;
            var cc = motor.GetComponent<CharacterController>();
            motor.Teleport(new Vector3(0f, 0.05f, 6f), 0f);
            yield return new WaitForSecondsRealtime(0.2f);
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsTrue(motor.Crouching, "crouched");
            Assert.Less(cc.height, 1.3f, "capsule lowered");
            float t0 = Time.time; Vector3 p0 = motor.transform.position;
            while (Time.time - t0 < 0.8f) { _bot.Move = Vector2.up; yield return null; }
            _bot.Move = Vector2.zero;
            float speed = new Vector2(motor.transform.position.x - p0.x, motor.transform.position.z - p0.z).magnitude / (Time.time - t0);
            Assert.That(speed, Is.InRange(1.2f, 2.2f), $"crouch speed ≈ half walk (got {speed:0.00} m/s)");
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsFalse(motor.Crouching, "stood up");
            Assert.Greater(cc.height, 1.7f, "capsule restored");
        }

        [UnityTest]
        public IEnumerator ThirdPerson_CameraCollision_StaysInsideTheCanyon()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var motor = _gc.Motor;
            motor.Teleport(new Vector3(-7.2f, 0.05f, 9f), 90f);   // back to the west cliff (inner face x = -8)
            for (int i = 0; i < 30; i++) yield return null;
            Vector3 cam = _gc.CameraRig.Camera.transform.position;
            Assert.Greater(cam.x, -8.0f, $"camera pulled in front of the rock wall (camera x = {cam.x:0.00})");
            Assert.Less(Vector3.Distance(cam, motor.CameraTarget.position), 3.0f, "follow distance shortened by the wall");
        }

        [UnityTest]
        public IEnumerator ViewToggle_SwitchesFirstAndThirdPerson()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var arms = _gc.CameraRig.Camera.transform.Find("FirstPersonArms");
            Assert.IsNotNull(arms, "arms exist under the camera");
            Assert.IsFalse(arms.gameObject.activeSelf, "arms hidden in third person");
            _gc.ToggleView(); yield return null;
            Assert.IsFalse(_gc.CameraRig.ThirdPerson); Assert.IsFalse(_gc.Motor.ThirdPerson); Assert.IsTrue(arms.gameObject.activeSelf, "first person shows arms");
            _gc.ToggleView(); yield return null;
            Assert.IsTrue(_gc.CameraRig.ThirdPerson); Assert.IsTrue(_root.Settings.thirdPerson, "choice saved in settings");
        }

        [UnityTest]
        public IEnumerator ThirdPerson_AnimatorFollowsRunAndStop()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var motor = _gc.Motor;
            var body = motor.GetComponentInChildren<ThirdPersonAnimator>();
            Assert.IsNotNull(body, "Rowan body spawned");
            motor.Teleport(new Vector3(0f, 0.05f, 5f), 0f);
            yield return null;
            float t0 = Time.time;
            while (Time.time - t0 < 0.6f) { _bot.Move = Vector2.up; _bot.Sprint = true; yield return null; }
            Assert.Greater(body.CurrentSpeed, 4f, "sprinting speed reaches the Animator");
            Assert.Greater(body.animator.GetFloat("Speed"), 2.5f);
            _bot.Move = Vector2.zero; _bot.Sprint = false;
            yield return new WaitForSeconds(0.5f);
            Assert.Less(body.animator.GetFloat("Speed"), 0.5f, "back to idle");
        }

        /// <summary>
        /// Regression (emulator, 2026-11-30): after finishing the last built level the save points at the next level,
        /// whose scene is not in this build. Continue must not try to load it (it hung on the loading screen with
        /// NullReferenceExceptions); a failed scene load must fall back to the main menu.
        /// </summary>
        [UnityTest]
        public IEnumerator Continue_WhenSavedLevelNotBuilt_StaysSafe_AndFailedLoadReturnsToMenu()
        {
            string unbuilt = null;
            for (int n = 1; n <= Ids.LevelCount && unbuilt == null; n++) if (!_root.IsPlayable(Ids.Level(n))) unbuilt = Ids.Level(n);
            if (unbuilt == null) Assert.Ignore("every level is built");
            _root.Save.campaign.currentLevelId = unbuilt;
            _root.Save.campaign.checkpoint = null;

            Assert.IsFalse(_root.CanContinue, "Continue knows the saved level is not available");
            Assert.IsFalse(_root.Continue(), "Continue declines");
            _root.StartLevel(unbuilt, LevelEntryMode.Campaign);   // any other caller is refused too
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreNotEqual(GameState.Loading, _root.State.Current, "not stuck loading");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<GameplayController>(), "no gameplay started");

            // a scene that cannot load (here: not in the build) must bring the player back to the main menu
            _root.StartCoroutine(_root.Flow.LoadLevel(_root.Manifest(unbuilt).sceneName));
            float end = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < end && _root.State.Current != GameState.MainMenu) yield return null;
            Assert.AreEqual(GameState.MainMenu, _root.State.Current, "returned to the main menu");
            Assert.AreEqual(SceneFlow.MainMenu, SceneManager.GetActiveScene().name);
        }

        /// <summary>Owner request (D-59): skippable intro fly-over on a fresh level start; never on continue or retry.</summary>
        [UnityTest]
        public IEnumerator Intro_PlaysOnFreshStart_LocksInput_SkipReturnsControl()
        {
            WildSummit.Game.Level.LevelIntro.Enabled = true;
            _root.StartLevel("WS001", LevelEntryMode.Campaign);
            float end = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < end)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == "WS001") break;
                yield return null;
            }
            EnsureRunning();
            yield return null; yield return null;
            Assert.IsTrue(_gc.IntroPlaying, "intro plays on a fresh campaign start");
            Assert.IsTrue(_gc.CameraRig.IntroPlaying, "intro camera live");
            Assert.AreEqual(GameState.Cutscene, _root.State.Current);
            Assert.IsTrue(_root.Input.Suspended, "player input locked during the intro");
            Assert.IsFalse(_gc.Hud.Canvas.gameObject.activeSelf, "HUD hidden during the intro");
            float t0 = _gc.Level.Elapsed; Vector3 p0 = Motor.transform.position;
            _bot.Move = Vector2.up;
            yield return new WaitForSecondsRealtime(1.0f);
            Assert.AreEqual(t0, _gc.Level.Elapsed, 0.001f, "level timer frozen during the intro");
            Assert.Less(Vector3.Distance(p0, Motor.transform.position), 0.05f, "Rowan does not move during the intro");
            _bot.Move = Vector2.zero;

            _gc.SkipIntro();
            end = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < end && _gc.IntroPlaying) yield return null;
            Assert.IsFalse(_gc.IntroPlaying, "skip ends the intro (after the blend back)");
            Assert.AreEqual(GameState.Playing, _root.State.Current);
            Assert.IsFalse(_root.Input.Suspended, "control returned");
            Assert.IsTrue(_gc.Hud.Canvas.gameObject.activeSelf, "HUD back");

            _gc.Level.RetryFromCheckpoint(false);
            yield return null; yield return null;
            Assert.IsFalse(_gc.IntroPlaying, "no intro after a checkpoint retry");
        }

        /// <summary>
        /// KI-014 regression: on a phone the keyboard device is created by the first Back press, and that press's down and
        /// up arrive in the same update as the device. The first press must still open the pause menu.
        /// </summary>
        [UnityTest]
        public IEnumerator AndroidBack_FirstPressOnNewKeyboardDevice_OpensPause()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            Time.timeScale = 1f;
            Assert.IsFalse(_gc.IsPaused);
            var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("AndroidBackTestKeyboard");
            try
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null; yield return null; yield return null;
                Assert.IsTrue(_gc.IsPaused, "first Back press on a brand-new keyboard device opens pause");
                Assert.IsTrue(_gc.Overlays.PauseOpen);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null; yield return null; yield return null;
                Assert.IsFalse(_gc.IsPaused, "second press resumes (one toggle per press)");
            }
            finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(kb); }
        }

        // ------------------------------------------------------------------ route guide line + selection ring (D-62)
        [UnityTest]
        public IEnumerator PathLine_ShowsStretchAhead_FollowsProgress_RespectsGuideSetting()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            for (int i = 0; i < 5; i++) yield return null;
            var route = _gc.Level.Route;
            Assert.IsNotNull(route, "WS001 has a route guide line");
            Assert.Greater(route.TotalLength, 150f, "line covers the whole route");
            Assert.Less(route.ProgressDistance, 3f, "progress starts at CP0");
            int visible = route.VisibleChunkCount;
            Assert.Greater(visible, 0, "the stretch ahead is drawn");
            Assert.Less(visible, route.chunks.Length / 2, "only the stretch ahead is drawn, not the whole level");
            Assert.IsTrue(route.chunks[0].activeSelf, "first chunk visible at the start");

            Motor.Teleport(new Vector3(-24f, 0.95f, 68f), 0f);   // CP1 on the shelf
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Greater(route.ProgressDistance, 80f, "progress follows the player");
            Assert.IsFalse(route.chunks[0].activeSelf, "the stretch behind is hidden");

            _root.Settings.guideMarkers = false;
            yield return null; yield return null;
            Assert.AreEqual(0, route.VisibleChunkCount, "Guide setting off hides the line");
            _root.Settings.guideMarkers = true;
            yield return null; yield return null;
            Assert.Greater(route.VisibleChunkCount, 0, "and turning it on shows it again");
        }

        [UnityTest]
        public IEnumerator FocusRing_CirclesTheItemInFocus_AndHidesWhenLookingAway()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var ring = _gc.Level.FocusRing;
            Assert.IsNotNull(ring, "level has a selection ring");
            Assert.IsFalse(ring.gameObject.activeSelf, "hidden while nothing is in focus");
            yield return MoveTo(2.5f, 0f, 12.2f);
            yield return Face(new Vector3(2.5f, 0.25f, 13f));
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsNotNull(_gc.Level.Focus, "food in focus");
            Assert.IsTrue(ring.gameObject.activeSelf, "ring shown on the focused item");
            var food = _gc.Level.Focus.transform.position;
            Vector3 r = ring.transform.position;
            Assert.Less(new Vector2(r.x - food.x, r.z - food.z).magnitude, 0.2f, "ring centred under the item");
            Assert.AreEqual(0.03f, r.y, 0.1f, "ring sits on the sand");
            yield return Face(new Vector3(2.5f, 1.5f, 2f));   // look back toward the camp
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsNull(_gc.Level.Focus);
            Assert.IsFalse(ring.gameObject.activeSelf, "ring hidden when looking away");
        }

        // ------------------------------------------------------------------ phase 2: climbing presentation (D-58)
        [UnityTest]
        public IEnumerator Climbing_PlantsHandsAndFeetOnWall_ThenReleasesAfterMantle()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            var motor = _gc.Motor;
            var ik = motor.GetComponentInChildren<ClimbIK>();
            var body = motor.GetComponentInChildren<ThirdPersonAnimator>();
            Assert.IsNotNull(ik, "ClimbIK on the body");
            motor.Teleport(new Vector3(-24.5f, 2.15f, 84.8f), 0f);      // on the low ledge, facing the practice wall (face z = 86)
            for (int i = 0; i < 10; i++) yield return null;
            yield return Face(new Vector3(-24.5f, 3.6f, 86f));
            _bot.Grab = true; yield return null;
            Assert.AreEqual(MotorState.Climbing, motor.State, "grabbed the plateau face");
            for (int i = 0; i < 4; i++) { _bot.Grab = true; _bot.Move = Vector2.up; yield return null; }   // climb a little, keep holding
            _bot.Move = Vector2.zero;
            for (int i = 0; i < 8; i++) { _bot.Grab = true; yield return null; }
            Assert.AreEqual(MotorState.Climbing, motor.State, "still on the wall");
            Assert.Greater(ik.Weight, 0.9f, "IK fully active while climbing");
            Assert.IsTrue(body.animator.GetCurrentAnimatorStateInfo(0).IsName("Climb"), "Animator in Climb state");
            foreach (var hand in new[] { ik.LeftHand, ik.RightHand })
            {
                Assert.Less(Mathf.Abs(hand.position.z - 86f), 0.25f, $"{hand.name} planted on the wall (z = {hand.position.z:0.00})");
                Assert.Greater(hand.position.y, motor.transform.position.y + 1.2f, $"{hand.name} above the chest");
            }
            Assert.Less(Mathf.Abs(ik.LeftFoot.position.z - 86f), 0.35f, "foot on the wall");
            // finish the climb: mantle onto the plateau, IK hands off
            float end = Time.time + 8f;
            while (Time.time < end && motor.State != MotorState.Grounded) { _bot.Grab = true; _bot.Move = Vector2.up; yield return null; }
            _bot.Grab = false; _bot.Move = Vector2.zero;
            Assert.AreEqual(MotorState.Grounded, motor.State, "mantled onto the plateau");
            yield return new WaitForSeconds(0.6f);
            Assert.Less(ik.Weight, 0.05f, "IK released after the mantle");
        }

        /// <summary>
        /// QA evidence only (explicit, never part of the normal suite): renders close-ups of the climbing IK, the
        /// directional climb and the mantle to Docs/QA/Captures/climb.
        /// </summary>
        [UnityTest, Explicit("QA capture"), Category("QACapture")]
        public IEnumerator QA_CaptureClimbingPoses()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            Time.timeScale = 1f;
            var motor = _gc.Motor;
            string dir = Path.Combine(Application.dataPath, "..", "Docs", "QA", "Captures", "climb");
            Directory.CreateDirectory(dir);
            motor.Teleport(new Vector3(-24.5f, 2.15f, 84.8f), 0f);
            for (int i = 0; i < 10; i++) yield return null;
            yield return Face(new Vector3(-24.5f, 3.6f, 86f));
            _bot.Grab = true; yield return null;
            Assert.AreEqual(MotorState.Climbing, motor.State);
            for (int i = 0; i < 30; i++) { _bot.Grab = true; yield return null; }
            yield return Shot(dir, "01_hold_side", motor, new Vector3(2.4f, 1.3f, -1.1f));
            yield return Shot(dir, "02_hold_back", motor, new Vector3(0.9f, 1.6f, -3.2f));
            for (int i = 0; i < 12; i++) { _bot.Grab = true; _bot.Move = Vector2.up; yield return null; }
            yield return Shot(dir, "03_climb_up_a", motor, new Vector3(2.4f, 1.3f, -1.1f));
            for (int i = 0; i < 9; i++) { _bot.Grab = true; _bot.Move = Vector2.up; yield return null; }
            yield return Shot(dir, "04_climb_up_b", motor, new Vector3(2.4f, 1.3f, -1.1f));
            for (int i = 0; i < 25; i++) { _bot.Grab = true; _bot.Move = Vector2.right; yield return null; }
            yield return Shot(dir, "05_climb_right_back", motor, new Vector3(0.9f, 1.6f, -3.2f));
            yield return Shot(dir, "06_game_camera", motor, Vector3.zero, useGameCamera: true);
            float end = Time.time + 6f; bool shotMantle = false;
            while (Time.time < end && motor.State != MotorState.Grounded)
            {
                _bot.Grab = true; _bot.Move = Vector2.up;
                if (!shotMantle && motor.State == MotorState.Mantling && motor.MantleProgress > 0.3f)
                { shotMantle = true; _bot.Move = Vector2.zero; yield return Shot(dir, "07_mantle", motor, new Vector3(2.4f, 1.0f, -1.6f)); }
                yield return null;
            }
            _bot.Grab = false; _bot.Move = Vector2.zero;
            Debug.Log("[WS-CLIMBCAP] wrote captures to " + Path.GetFullPath(dir) + " mantleShot=" + shotMantle);
        }

        /// <summary>QA evidence only (explicit): the selection ring under the focused food and the path line, from the game camera.</summary>
        [UnityTest, Explicit("QA capture"), Category("QACapture")]
        public IEnumerator QA_CaptureGuideAndFocusRing()
        {
            yield return StartLevel("WS001");
            EnsureRunning();
            Time.timeScale = 1f;
            string dir = Path.Combine(Application.dataPath, "..", "Docs", "QA", "Captures", "levels");
            Directory.CreateDirectory(dir);
            yield return MoveTo(2.0f, 0f, 11.6f);   // about 1.5 m from the food: in interaction reach
            yield return Face(new Vector3(2.5f, 0.25f, 13f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(_gc.Level.FocusRing.gameObject.activeSelf, "ring visible for the capture");
            yield return Shot(dir, "WS001_focus_ring", Motor, Vector3.zero, useGameCamera: true);
            yield return Shot(dir, "WS001_focus_ring_close", Motor, new Vector3(-0.6f, 1.6f, -1.2f));
        }

        private static IEnumerator Shot(string dir, string name, PlayerMotor motor, Vector3 offset, bool useGameCamera = false)
        {
            yield return new WaitForEndOfFrame();
            var rt = new RenderTexture(960, 720, 24);
            Camera cam; GameObject tmp = null;
            if (useGameCamera) cam = Camera.main;
            else
            {
                tmp = new GameObject("QA_ClimbCam"); cam = tmp.AddComponent<Camera>();
                cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f;
                Vector3 chest = motor.transform.position + Vector3.up * 1.15f;
                cam.transform.position = motor.transform.position + offset;
                cam.transform.LookAt(chest);
            }
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            RenderTexture.active = active;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex); rt.Release(); UnityEngine.Object.Destroy(rt);
            if (tmp) UnityEngine.Object.Destroy(tmp);
        }

        /// <summary>The game auto-pauses when the Editor loses focus (correct app behaviour); new tests resume first.</summary>
        private void EnsureRunning() { if (_gc != null && _gc.IsPaused) _gc.Resume(); }

        private IEnumerator StartLevel(string id, LevelEntryMode mode = LevelEntryMode.Campaign)
        {
            _root.StartLevel(id, mode);
            float end = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < end)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == id) break;
                yield return null;
            }
            Assert.IsNotNull(_gc?.Level, "level did not start: " + id);
            yield return new WaitForSeconds(0.3f);
            Time.timeScale = TimeScale;
        }

        /// <summary>
        /// D-76 (owner: players are under 13): the first play of a level opens animated "how to play" cards with the game frozen; the last
        /// card hands control back and the 3D guide arrows appear; the cards are remembered (not shown again) but can be replayed from pause.
        /// </summary>
        [UnityTest]
        public IEnumerator KidsGuide_FirstPlayCards_FreezeGame_ThenArrows_RememberedAndReplayable()
        {
            WildSummit.Game.LevelCoach.Enabled = true;
            _root.Settings.coachSeen.Clear();
            _root.StartLevel("WS001", LevelEntryMode.Campaign);
            yield return WaitForLevel("WS001");
            yield return null;
            Assert.IsTrue(_gc.CoachOpen, "cards open on the first play");
            Assert.AreEqual(0f, Time.timeScale, "game frozen while reading");
            Assert.IsTrue(_root.Input.Suspended);
            Assert.AreEqual(5, _gc.Coach.Count, "walk, look, jump, gear, arrows");
            Assert.IsTrue(_gc.Coach.RingVisible, "card 1 highlights the move stick");
            var hud = _gc.Hud;
            for (int i = 0; i < 3; i++) _gc.Coach.Next();
            Assert.IsFalse(_gc.Coach.RingVisible, "the gear card has no control to highlight");
            _gc.Coach.Next();
            Assert.IsFalse(_gc.Coach.RingVisible, "the arrows card has no control to highlight");
            _gc.Coach.Next();
            Assert.IsFalse(_gc.CoachOpen, "closed after the last card");
            Assert.AreEqual(1f, Time.timeScale, "time runs again");
            Assert.IsFalse(_root.Input.Suspended);
            CollectionAssert.Contains(_root.Settings.coachSeen, "WS001", "remembered");
            yield return null; yield return null;
            Assert.IsNotNull(_gc.Level.Arrows, "3D arrows created");
            Assert.IsTrue(_gc.Level.Arrows.Showing, "start arrows show after the cards");
            Assert.Greater(_gc.Level.Arrows.RemainingSeconds, 5f);
            // replay from the pause menu
            _gc.Pause();
            _gc.Overlays.OnHowToPlay?.Invoke();
            Assert.IsTrue(_gc.CoachOpen, "How to play replays the cards");
            _gc.Coach.Close();
            Assert.IsTrue(_gc.IsPaused, "back to the pause menu, still paused");
            _gc.Resume();
            // second play: no cards
            _root.StartLevel("WS001", LevelEntryMode.Campaign);
            yield return WaitForLevel("WS001");
            yield return null;
            Assert.IsFalse(_gc.CoachOpen, "not shown again");
            Assert.AreEqual(1f, Time.timeScale);
        }

        /// <summary>D-76: no progress toward the goal for a while brings the arrows back (longer wait on the "find your own way" WS005).</summary>
        [UnityTest]
        public IEnumerator KidsGuide_StuckHint_BringsArrowsBack()
        {
            yield return StartLevel("WS002");
            Time.timeScale = 1f;
            var arrows = _gc.Level.Arrows;
            Assert.IsNotNull(arrows);
            arrows.HideNow();
            Assert.AreEqual(25f, _gc.Level.StuckSeconds);
            Time.timeScale = 8f;                                  // stand still for 25+ game seconds
            float end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end && !arrows.Showing) yield return null;
            Time.timeScale = 1f;
            Assert.IsTrue(arrows.Showing, "stuck: the arrows come back");
            yield return StartLevel("WS005");
            Assert.IsFalse(_gc.Level.StartArrowsAllowed, "WS005 stays 'find your own way'");
            Assert.AreEqual(40f, _gc.Level.StuckSeconds);
        }

        /// <summary>
        /// Regression (owner's phone, 2026-12-01, KI-031): after the WS003 waterfall swept Rowan away, the setback card showed under the
        /// 85 % fade layer, which also caught every tap, so no button worked and the game looked frozen. The card must be on top, bright,
        /// fully inside its panel (with the optional revive button) and take real taps; Android Back retries.
        /// </summary>
        [UnityTest]
        public IEnumerator FailCard_TakesRealTaps_NotBlockedByFade_AllButtonsInsideCard()
        {
            yield return StartLevel("WS003");
            Time.timeScale = 1f;
            _gc.Level.Fail("fail.surge");
            float end = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < end && (!_gc.Overlays.FailOpen || _gc.Overlays.FadeAlpha > 0.01f)) yield return null;
            Assert.IsTrue(_gc.Overlays.FailOpen, "setback card shown");
            Assert.Less(_gc.Overlays.FadeAlpha, 0.02f, "the fade layer is cleared once the card is up");
            _gc.Overlays.SetReviveAvailable(true);                         // worst case: three buttons
            yield return null;
            var root = _gc.Overlays.Canvas.transform.Find("Fail/Card");
            Assert.IsNotNull(root, "Fail/Card");
            var card = (RectTransform)root;
            var cc = new Vector3[4]; card.GetWorldCorners(cc);
            foreach (var name in new[] { "Retry", "Revive", "Quit" })
            {
                var b = (RectTransform)root.Find("Col/" + name);
                Assert.IsNotNull(b, name);
                var bc = new Vector3[4]; b.GetWorldCorners(bc);
                Assert.GreaterOrEqual(bc[0].y, cc[0].y - 1f, name + " stays inside the card (bottom)");
                Assert.LessOrEqual(bc[1].y, cc[1].y + 1f, name + " stays inside the card (top)");
                var ped = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, b.TransformPoint(b.rect.center)) };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(ped, hits);
                Assert.IsNotEmpty(hits, name + ": the tap hits something");
                Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(b), $"{name}: a tap reaches the button (top hit was '{hits[0].gameObject.name}')");
            }
            // a real tap on Retry gets the player going again
            var retry = (RectTransform)root.Find("Col/Retry");
            var tap = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, retry.TransformPoint(retry.rect.center)) };
            var top = new System.Collections.Generic.List<RaycastResult>(); EventSystem.current.RaycastAll(tap, top);
            ExecuteEvents.ExecuteHierarchy(top[0].gameObject, tap, ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(_gc.Level.Failed, "retried from the checkpoint");
            Assert.IsFalse(_gc.Overlays.FailOpen);
            Assert.IsFalse(_root.Input.Suspended, "controls work again");
            // Android Back on the card also retries
            _gc.Level.Fail("fail.surge");
            end = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < end && !_gc.Overlays.FailOpen) yield return null;
            _gc.Overlays.OnFailRetry?.Invoke();   // the Back key path calls the same action (GameplayController.Update)
            yield return null;
            Assert.IsFalse(_gc.Level.Failed);
        }

        /// <summary>
        /// Regression (owner's phone, 2026-12-01, KI-032): dropping off the WS004 start shelf into the small ground pocket below left the
        /// player boxed in by 2-9 m walls. The pocket now has a 1.4 m step: from it the next ledge is a short mantle and the route goes on.
        /// </summary>
        [UnityTest]
        public IEnumerator WS004_PocketBelowShelf_IsNoLongerATrap_ClimbOutToTheRoute()
        {
            yield return StartLevel("WS004");
            Time.timeScale = 1f;
            Motor.Teleport(new Vector3(-3f, 1.45f, 5.5f), 0f);   // inside the former pocket
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(Motor.transform.position.y, 1.3f, "standing on the new step, not on the 0 m pocket floor");
            // a child just runs at the ledge and taps Jump: 0.6 m up onto ledge_3 (top 2.0)
            yield return MoveTo(-3f, 1.4f, 7.3f, timeout: 6f);
            yield return JumpTo(new Vector3(-3f, 2.0f, 9.2f));
            Assert.GreaterOrEqual(Motor.transform.position.y, 1.95f, "jumped out of the pocket");
            // grabbing the ledge works too
            Motor.Teleport(new Vector3(-3f, 1.45f, 7.2f), 0f);
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            yield return Mantle(new Vector3(-3f, 2.2f, 8.05f), 1.95f);
            yield return MoveTo(-3f, 2.0f, 11.0f, timeout: 6f);
            yield return MoveTo(-3f, 0.8f, 13.6f, timeout: 8f);          // down to ledge_4 = the route (wp_01)
            Assert.Less(Vector3.Distance(Motor.transform.position, new Vector3(-3f, 0.8f, 13.6f)), 1.2f, "back on the route");
        }

        /// <summary>KI-032 safety net: a long time without progress toward the goal offers "go back to the last checkpoint flag?".</summary>
        [UnityTest]
        public IEnumerator Stuck_ForAWhile_OffersCheckpoint_YesTakesYouBack()
        {
            WildSummit.Game.LevelRuntime.StuckPromptOverride = 3f;
            try
            {
                yield return StartLevel("WS004");
                Time.timeScale = 1f;
                Motor.Teleport(new Vector3(-3f, 1.45f, 5.5f), 0f);
                float end = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < end && !_gc.Level.StuckPromptOpen) yield return null;
                Assert.IsTrue(_gc.Level.StuckPromptOpen, "the stuck card appears");
                Assert.IsTrue(_gc.Overlays.ConfirmOpen);
                var yes = _gc.Overlays.Canvas.transform.Find("Confirm/Card/Col/Row/Yes")?.GetComponent<UnityEngine.UI.Button>();
                Assert.IsNotNull(yes, "Yes button");
                yes.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.IsFalse(_gc.Level.StuckPromptOpen);
                var cp0 = _gc.Level.Checkpoints["CP0"].transform.position;
                Assert.Less(Vector3.Distance(Motor.transform.position, cp0), 3f, "back at the checkpoint flag");
                // "No" keeps exploring and closes the card
                Motor.Teleport(new Vector3(-3f, 1.45f, 5.5f), 0f);
                end = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < end && !_gc.Level.StuckPromptOpen) yield return null;
                Assert.IsTrue(_gc.Level.StuckPromptOpen);
                _gc.Overlays.Canvas.transform.Find("Confirm/Card/Col/Row/No").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsFalse(_gc.Level.StuckPromptOpen, "No closes it");
            }
            finally { WildSummit.Game.LevelRuntime.StuckPromptOverride = 100000f; }
        }

        /// <summary>D-81: the WS001 exit stays shut until all 10 pieces are found; the guide points at the missing one; checkpoints keep them.</summary>
        [UnityTest]
        public IEnumerator WS001_ExitLockedUntilAllTenGear_GuideFindsTheMissingPiece()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS001");
            Time.timeScale = 1f;
            var gear = _gc.Level.Gear;
            Assert.AreEqual(10, gear.Count);
            // receiver first (the original objective)
            Motor.Teleport(new Vector3(6f, 12.2f, 80.0f), 180f);
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            yield return Interact(new Vector3(6f, 13.26f, 78.8f));
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            // collect 9 of 10 by visiting them
            for (int i = 0; i < gear.Count - 1; i++)
            {
                Motor.Teleport(gear[i].transform.position + Vector3.up * 0.05f, 0f);
                for (int f = 0; f < 3; f++) yield return null;
            }
            Assert.AreEqual(9, _gc.Level.GearCollected);
            var missing = gear[gear.Count - 1];
            var target = _gc.Level.GuideTarget();
            Assert.IsTrue(target.HasValue);
            Assert.Less(Vector3.Distance(target.Value, missing.transform.position), 1.5f, "the guide points at the last missing piece");
            // the exit refuses
            Motor.Teleport(new Vector3(12f, 12.2f, 92f), 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(_gc.Level.Finished, "exit locked with a piece missing");
            // collect the last one, then the exit opens
            Motor.Teleport(missing.transform.position + Vector3.up * 0.05f, 0f);
            for (int f = 0; f < 3; f++) yield return null;
            Assert.AreEqual(10, _gc.Level.GearCollected);
            Motor.Teleport(new Vector3(12f, 12.2f, 88f), 0f);
            for (int f = 0; f < 4; f++) yield return new WaitForFixedUpdate();
            yield return MoveTo(12f, 12.2f, 92f);
            yield return WaitFinished();
        }

        /// <summary>
        /// D-83 (owner request): forgotten gear is easy to find. The map always pins every missing piece; once the locked exit
        /// refuses, a tall red beam rises from each missing piece and goes out as soon as that piece is collected.
        /// </summary>
        [UnityTest]
        public IEnumerator WS001_ForgottenGear_RedBeamsAtTheLockedExit_AndPinnedOnTheMap()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;
            yield return StartLevel("WS001");
            Time.timeScale = 1f;
            var gear = _gc.Level.Gear;
            Assert.AreEqual(10, gear.Count);
            Motor.Teleport(new Vector3(6f, 12.2f, 80.0f), 180f);   // receiver first (the original objective)
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            yield return Interact(new Vector3(6f, 13.26f, 78.8f));
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            for (int i = 0; i < 7; i++)
            {
                Motor.Teleport(gear[i].transform.position + Vector3.up * 0.05f, 0f);
                for (int f = 0; f < 3; f++) yield return null;
            }
            Assert.AreEqual(7, _gc.Level.GearCollected);
            Assert.IsFalse(_gc.Level.GearBeaconsOn, "no beams before the exit (kids explore first)");
            foreach (var g in gear) Assert.IsFalse(g.BeamVisible, g.Id + ": no beam yet");

            // the map pins the 3 missing pieces
            _gc.OpenMap();
            yield return null;
            Assert.IsTrue(_gc.Overlays.MapOpen);
            Assert.AreEqual(3, _gc.Overlays.MapGearMarks, "map pins every missing piece");
            StringAssert.Contains("7/10", _gc.Overlays.MapTitleText);
            _gc.Overlays.HideMap();
            yield return null;
            Time.timeScale = 1f;

            // the locked exit refuses and lights the beams
            Motor.Teleport(new Vector3(12f, 12.2f, 92f), 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(_gc.Level.Finished, "exit locked with pieces missing");
            Assert.IsTrue(_gc.Level.GearBeaconsOn);
            for (int i = 0; i < gear.Count; i++) Assert.AreEqual(i >= 7, gear[i].BeamVisible, gear[i].Id + (i >= 7 ? ": red beam" : ": collected, no beam"));
            var beam = gear[9].Beam.GetComponent<MeshRenderer>();
            Assert.AreEqual("WildSummit/GearBeam", beam.sharedMaterial.shader.name);
            Assert.Greater(beam.bounds.max.y - gear[9].transform.position.y, 60f, "the beam rises high over the level");
            var cam = Camera.main;
            Vector3 toCam = cam.transform.position - gear[9].Beam.position; toCam.y = 0f;
            Assert.Greater(Vector3.Dot(gear[9].Beam.forward, toCam.normalized), 0.98f, "the beam faces the camera");
            Assert.GreaterOrEqual(gear[9].Beam.localScale.x, WildSummit.Game.Level.GearPickup.MinBeamWidth, "bold, and wider far away so it stays visible");

            // collecting a piece puts its beam out; the others stay lit
            Motor.Teleport(gear[7].transform.position + Vector3.up * 0.05f, 0f);
            for (int f = 0; f < 3; f++) yield return null;
            Assert.IsTrue(gear[7].Collected);
            Assert.IsFalse(gear[7].BeamVisible, "collected: beam out");
            Assert.IsTrue(gear[8].BeamVisible && gear[9].BeamVisible, "the others still shine");

            // a retry from the checkpoint keeps the beams over the pieces still missing
            _gc.Level.RetryFromCheckpoint(false);
            yield return new WaitForSeconds(0.5f);
            Time.timeScale = 1f;
            foreach (var g in gear) Assert.AreEqual(!g.Collected, g.BeamVisible, g.Id + ": beam shows exactly while missing");

            _gc.OpenMap();
            yield return null;
            Assert.AreEqual(10 - _gc.Level.GearCollected, _gc.Overlays.MapGearMarks);
            _gc.Overlays.HideMap();
            yield return null;
        }

        /// <summary>D-81: gear collected before a checkpoint stays collected after a retry; gear after it comes back.</summary>
        [UnityTest]
        public IEnumerator WS001_Gear_RestoresFromCheckpoint()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS001");
            Time.timeScale = 1f;
            var gear = _gc.Level.Gear;
            Motor.Teleport(gear[0].transform.position + Vector3.up * 0.05f, 0f);   // rope (before CP1)
            for (int f = 0; f < 3; f++) yield return null;
            Motor.Teleport(new Vector3(-24f, 0.9f, 68f), 0f);                        // CP1
            for (int f = 0; f < 6; f++) yield return new WaitForFixedUpdate();
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId);
            Motor.Teleport(gear[7].transform.position + Vector3.up * 0.05f, 0f);   // harness (after CP1)
            for (int f = 0; f < 3; f++) yield return null;
            Assert.AreEqual(2, _gc.Level.GearCollected);
            _gc.Level.RetryFromCheckpoint(false);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(gear[0].Collected, "rope (saved at CP1) stays collected");
            Assert.IsFalse(gear[7].Collected, "harness (after CP1) is back to find again");
            Assert.IsTrue(gear[7].gameObject.activeSelf);
        }

        private IEnumerator WaitForLevel(string id)
        {
            float end = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < end)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == id) break;
                yield return null;
            }
            Assert.IsTrue(_gc != null && _gc.Level != null && _gc.Level.LevelId == id, "level did not start: " + id);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private PlayerMotor Motor => _gc.Motor;

        private void LookAt(Vector3 point, bool levelPitch = false)
        {
            var cam = Motor.AimOrigin;
            Vector3 d = point - cam;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float dyaw = Mathf.DeltaAngle(Motor.ViewYaw, yaw);
            float pitch = levelPitch ? 0f : -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            _bot.Look = new Vector2(dyaw, Motor.Pitch - pitch);
        }

        private IEnumerator MoveTo(float x, float y, float z, float tolerance = 0.45f, float timeout = 25f)
        {
            var target = new Vector3(x, y, z);
            float end = Time.time + timeout;
            while (Time.time < end)
            {
                if (_gc.Level.Finished) { _bot.Move = Vector2.zero; yield break; }   // reached the exit on the way
                Vector3 p = Motor.transform.position;
                Vector2 flat = new Vector2(target.x - p.x, target.z - p.z);
                if (flat.magnitude <= tolerance) break;
                LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), levelPitch: true);
                _bot.Move = Vector2.up;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            var q = Motor.transform.position;
            Assert.LessOrEqual(new Vector2(target.x - q.x, target.z - q.z).magnitude, tolerance + 0.3f,
                $"MoveTo({x},{y},{z}) did not arrive; at {q} state {Motor.State}");
        }

        private IEnumerator Face(Vector3 point)
        {
            for (int i = 0; i < 3; i++) { LookAt(point); yield return null; }
        }

        private IEnumerator Interact(Vector3 point)
        {
            yield return Face(point);
            _bot.PressInteract();
            yield return null; yield return null;
        }

        private IEnumerator Mantle(Vector3 ledgeFace, float minY)
        {
            yield return Face(ledgeFace);
            _bot.Grab = true; yield return null; _bot.Grab = false;
            float end = Time.time + 6f;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY)) yield return null;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(Motor.transform.position.y, minY, $"mantle failed; state {Motor.State}");
        }

        private IEnumerator Climb(Vector3 wallPoint, float minY, float timeout = 20f)
        {
            yield return Face(wallPoint);
            _bot.Grab = true;
            yield return null;
            // a short face may be pulled up directly (mantle) instead of climbed; both are valid
            Assert.IsTrue(Motor.State == MotorState.Climbing || Motor.State == MotorState.Mantling, $"grab failed at {wallPoint} (state {Motor.State})");
            _bot.Move = Vector2.up;
            float end = Time.time + timeout;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY))
            {
                Assert.AreNotEqual(MotorState.Airborne, Motor.State, $"fell off while climbing (stamina {Motor.Vitals.Stamina:0})");
                yield return null;
            }
            _bot.Move = Vector2.zero; _bot.Grab = false;
            yield return null;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();   // let trigger events (reach volumes) arrive
            Assert.GreaterOrEqual(Motor.transform.position.y, minY, $"climb to {minY} failed; state {Motor.State}");
        }

        /// <summary>WS001 v2 beach section: crouch under the palm, jump the trunk, cross the stepping stones, stop on CP1.</summary>
        private IEnumerator WS001_BeachToCP1()
        {
            yield return MoveTo(1f, 0f, 34.6f);
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsTrue(Motor.Crouching, "crouched");
            yield return MoveTo(1f, 0f, 37.6f, timeout: 10f);        // under the fallen palm (underside 1.35 m)
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsFalse(Motor.Crouching, "stood up after the palm");
            yield return MoveTo(5f, 0f, 45.6f);
            yield return JumpTo(new Vector3(5f, 0f, 48.6f));          // trunk at z = 47
            yield return MoveTo(-6.8f, 0f, 61.6f);
            yield return JumpTo(new Vector3(-9.6f, 0.45f, 61.6f));
            yield return JumpTo(new Vector3(-11.8f, 0.45f, 62.5f));
            yield return JumpTo(new Vector3(-14.0f, 0.45f, 61.5f));
            yield return JumpTo(new Vector3(-16.2f, 0.45f, 62.4f));
            yield return JumpTo(new Vector3(-18.6f, 0.9f, 63f));      // up onto the shelf
            yield return MoveTo(-24f, 0.9f, 68f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId, "CP1 before the principal challenge");
        }

        /// <summary>Run toward <paramref name="target"/> and jump at once; done when grounded within 0.6 m of it (height checked).</summary>
        private IEnumerator JumpTo(Vector3 target, float timeout = 4f)
        {
            LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), levelPitch: true);
            yield return null;
            _bot.Move = Vector2.up; _bot.PressJump();
            float end = Time.time + timeout; bool left = false;
            while (Time.time < end)
            {
                Vector3 p = Motor.transform.position;
                if (Motor.State == MotorState.Airborne) left = true;
                float d = new Vector2(target.x - p.x, target.z - p.z).magnitude;
                LookAt(new Vector3(target.x, Motor.AimOrigin.y, target.z), levelPitch: true);
                _bot.Move = d > 0.35f ? Vector2.up : Vector2.zero;
                if (left && Motor.State == MotorState.Grounded && d < 0.6f) break;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            yield return null;
            var q = Motor.transform.position;
            Assert.IsTrue(left, "never left the ground (jump did not fire)");
            Assert.Less(new Vector2(target.x - q.x, target.z - q.z).magnitude, 0.8f, $"jump to {target} landed at {q}");
            Assert.Greater(q.y, target.y - 0.15f, $"jump to {target} ended too low at {q}");
        }

        /// <summary>Grab, climb up until blocked, move right along the wall past <paramref name="rightUntilX"/>, then climb out on top.</summary>
        private IEnumerator Traverse(Vector3 wallPoint, float rightUntilX, float minY, float timeout = 20f)
        {
            yield return Face(wallPoint);
            _bot.Grab = true; yield return null;
            Assert.AreEqual(MotorState.Climbing, Motor.State, "grab failed at " + wallPoint);
            float end = Time.time + timeout;
            // up into the traverse band (the overhang stops further progress)
            float upEnd = Time.time + 1.2f;
            _bot.Move = Vector2.up;
            while (Time.time < upEnd) { Assert.AreEqual(MotorState.Climbing, Motor.State, "fell while climbing up"); yield return null; }
            // sideways
            _bot.Move = Vector2.right;
            while (Time.time < end && Motor.transform.position.x < rightUntilX)
            {
                Assert.AreEqual(MotorState.Climbing, Motor.State, $"fell during the traverse at {Motor.transform.position} (stamina {Motor.Vitals.Stamina:0})");
                yield return null;
            }
            Assert.GreaterOrEqual(Motor.transform.position.x, rightUntilX, $"traverse stalled at {Motor.transform.position}");
            // up and over
            _bot.Move = Vector2.up;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY))
            {
                Assert.AreNotEqual(MotorState.Airborne, Motor.State, "fell after the traverse");
                yield return null;
            }
            _bot.Move = Vector2.zero; _bot.Grab = false;
            yield return null;
            Assert.GreaterOrEqual(Motor.transform.position.y, minY, $"climb-out after traverse failed; state {Motor.State} at {Motor.transform.position}");
        }

        private IEnumerator Rest(float stamina = 95f)
        {
            float end = Time.time + 15f;
            while (Time.time < end && Motor.Vitals.Stamina < stamina) yield return null;
        }

        private IEnumerator WaitFinished()
        {
            float end = Time.time + 8f;
            while (Time.time < end && !_gc.Level.Finished) yield return null;
            Assert.IsTrue(_gc.Level.Finished, "level did not finish");
            Assert.IsTrue(_gc.Overlays.ResultsOpen, "results screen not shown");
        }

        // ------------------------------------------------------------------ L1
        [UnityTest]
        public IEnumerator WS001_WreckedShore_CompletesFromCP0_WithToken()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS001");
            Assert.IsFalse(Motor.Vitals.DamageEnabled, "WS001 is a safe level (no damage)");
            Assert.AreEqual(10, _gc.Level.GearTotal, "10 pieces of climbing gear (D-81)");

            // 0: climbing gear behind the start (rope by the boat)
            yield return MoveTo(2.5f, 0f, -2.6f);
            Assert.AreEqual(1, _gc.Level.GearCollected, "rope collected by walking into it");

            // 1-3: wrecked camp, crew note (optional token), helmet by the tent, supplies
            yield return MoveTo(-6f, 0f, -1.7f);
            yield return Interact(new Vector3(-6f, 0.85f, -3f));
            Assert.IsTrue(_gc.Overlays.NoteOpen, "crew note opened");
            _gc.Overlays.CloseNote();
            Assert.IsTrue(_gc.Level.TokenFound, "crew note awards the optional token");
            yield return MoveTo(-6.4f, 0f, 3.0f);
            yield return MoveTo(-6.4f, 0f, 5.6f);
            Assert.AreEqual(2, _gc.Level.GearCollected, "helmet by the tent");
            yield return MoveTo(2.5f, 0f, 12.2f);
            yield return Interact(new Vector3(2.5f, 0.25f, 13f));
            yield return MoveTo(-2.5f, 0f, 14.2f);
            yield return Interact(new Vector3(-2.5f, 0.25f, 15f));
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Food));
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Bandage));

            // 5-7: crouch under the palm, jump the trunk and the stepping stones, reach CP1
            yield return WS001_BeachToCP1();
            yield return MoveTo(-24f, 0.9f, 71.2f);
            yield return Mantle(new Vector3(-24f, 1.6f, 72f), 2.0f);

            // 8: practice wall; 9: traverse under the overhang; 10: rest + summit wall
            yield return MoveTo(-24.5f, 2.1f, 85.2f);
            yield return Climb(new Vector3(-24.5f, 3.6f, 86f), 5.0f);
            yield return Rest();
            yield return MoveTo(-20f, 5.1f, 95.2f);
            yield return Traverse(new Vector3(-20f, 6.6f, 96f), rightUntilX: -13.4f, minY: 9.0f);
            yield return Rest();
            yield return MoveTo(-13f, 9.1f, 98.2f);
            yield return Climb(new Vector3(-13f, 10.4f, 98.8f), 12.0f);

            // 11: receiver at the shelter; 12: CP2 + exit
            yield return MoveTo(-7.5f, 12.2f, 101.5f);   // east first: the plateau west of x = -10 ends at z = 99
            yield return MoveTo(-2f, 12.2f, 90f);
            Assert.AreNotEqual("tut.rest", _gc.Level.ActivePromptKey, "rest prompt cleared after climbing out (mantle disables trigger exits)");
            yield return MoveTo(6f, 12.2f, 81.6f);
            yield return MoveTo(6f, 12.2f, 80.0f, tolerance: 0.3f);   // step into the shelter, in reach of the crate
            yield return Interact(new Vector3(6f, 13.26f, 78.8f));
            Assert.IsTrue(_gc.Level.Inventory.HasTool(Ids.Tools.Receiver), "receiver recovered");
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            Assert.AreEqual(10, _gc.Level.GearCollected, "every piece of gear lies on the route (or a short detour)");
            yield return MoveTo(12f, 12.2f, 84.2f);
            Assert.AreEqual("CP2", _gc.Level.LastSnapshot.checkpointId);
            yield return MoveTo(12f, 12.2f, 92f);
            yield return WaitFinished();

            Assert.IsTrue(_root.Progression.IsCompleted("WS001"));
            Assert.IsTrue(_root.Progression.IsUnlocked("WS002"), "successor unlocked");
            Assert.IsTrue(_root.Progression.HasToken("WS001.OPT"));
            Assert.Contains(Ids.Flags.ReceiverAcquired, _root.Save.campaign.flags);
            Assert.AreEqual("WS002", _root.Save.campaign.currentLevelId);
            Assert.IsTrue(File.Exists(Path.Combine(_saveDir, "campaign.json")), "campaign saved to disk");

            // Transition to the successor (results "Next"): carried inventory and the receiver come along.
            Time.timeScale = 1f;
            _gc.Overlays.HideResults();
            _root.PlayFromSelect("WS002");
            yield return WaitForLevel("WS002");
            Assert.IsTrue(_gc.Level.Inventory.HasTool(Ids.Tools.Receiver), "receiver carried into WS002");
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Food), "food carried");
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Bandage), "bandage carried");
            Assert.AreEqual(LevelEntryMode.Campaign, _gc.Level.Mode);
        }

        [UnityTest]
        public IEnumerator WS001_SaveAtCP1_ContinueAfterRestart_RestoresCheckpoint()
        {
            yield return StartLevel("WS001");
            yield return MoveTo(2.5f, 0f, 12.2f);
            yield return Interact(new Vector3(2.5f, 0.25f, 13f));
            yield return WS001_BeachToCP1();
            Time.timeScale = 1f;

            // Simulate an app restart: tear down the composition root and boot again from the same save folder.
            UnityEngine.Object.Destroy(_root.gameObject);
            if (EventSystem.current != null) UnityEngine.Object.Destroy(EventSystem.current.gameObject);
            yield return null;
            SceneManager.LoadScene("Boot");
            yield return null; yield return null;
            _root = GameRoot.Current;
            Assert.IsNotNull(_root);
            Assert.IsTrue(_root.HasProgress, "save survived the restart");
            _bot = new ScriptedInputSource(); _root.Input.Add(_bot); _root.Keyboard.MouseEnabled = false;

            WildSummit.Game.Level.LevelIntro.Enabled = true;   // a checkpoint continue must not replay the intro
            _root.Continue();
            yield return WaitForLevel("WS001");
            Assert.AreEqual(LevelEntryMode.Continue, _gc.Level.Mode);
            Assert.IsFalse(_gc.IntroPlaying, "no intro when continuing from a checkpoint");
            WildSummit.Game.Level.LevelIntro.Enabled = false;
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId, "resumed at the saved checkpoint");
            Assert.AreEqual(68f, Motor.transform.position.z, 1.0f, "spawned at CP1 (z)");
            Assert.AreEqual(-24f, Motor.transform.position.x, 1.0f, "spawned at CP1 (x)");
            Assert.AreEqual(0.9f, Motor.transform.position.y, 0.3f, "spawned on the shelf");
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Food), "inventory restored from the checkpoint snapshot");
        }

        [UnityTest]
        public IEnumerator WS001_Pause_FreezesSimulationAndResumes()
        {
            yield return StartLevel("WS001");
            _bot.PressPause();
            yield return null; yield return null;
            Assert.IsTrue(_gc.IsPaused); Assert.IsTrue(_root.Clock.Paused); Assert.IsTrue(_gc.Overlays.PauseOpen);
            Vector3 p = Motor.transform.position;
            _bot.Move = Vector2.up;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Less(Vector3.Distance(p, Motor.transform.position), 0.001f, "no movement while paused");
            _bot.PressPause();
            yield return null; yield return null;
            Assert.IsFalse(_gc.IsPaused); Assert.IsFalse(_root.Clock.Paused);
            _bot.Move = Vector2.zero;
        }

        // ------------------------------------------------------------------ L2
        [UnityTest]
        public IEnumerator WS002_FernTrail_FollowsFiveMarkers_SafeRoutes_Completes()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS002");
            Assert.IsTrue(Motor.Vitals.EnergyEnabled, "energy on from L2 (D-05)");
            Assert.IsTrue(_gc.Level.MarkerBeamVisible(1) && !_gc.Level.MarkerBeamVisible(2), "only the current marker shows its beam");

            // fern maze: east of wall 1, west of wall 2 (old survey camp story note, no token), east of wall 3
            yield return MoveTo(0f, 0f, 6f);
            yield return MoveTo(10f, 0f, 10f);
            yield return MoveTo(10f, 0f, 19.5f);
            yield return MoveTo(-10f, 0f, 20f);
            yield return MoveTo(-10f, 0f, 27f);
            yield return MoveTo(-11.6f, 0f, 29.5f);
            yield return Interact(new Vector3(-13f, 0.82f, 29.5f));
            Assert.IsTrue(_gc.Overlays.NoteOpen, "story note opened");
            _gc.Overlays.CloseNote();
            Assert.IsFalse(_gc.Level.TokenFound, "story notes award no token (one token per level)");
            yield return MoveTo(-10f, 0f, 30.5f);
            yield return MoveTo(10f, 0f, 30.5f);
            yield return MoveTo(10f, 0f, 38.5f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS002.OBJ.marker_1"));
            Assert.IsTrue(_gc.Level.MarkerBeamVisible(2) && !_gc.Level.MarkerBeamVisible(1), "beam moves to marker 2");
            yield return MoveTo(6.9f, 0f, 39.5f);
            yield return Interact(new Vector3(6f, 0.25f, 39.5f));
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Food));

            // stream: up the bank steps, across the fallen log, marker 2 on the north bank
            yield return MoveTo(-8f, 0.9f, 48.6f);
            yield return MoveTo(-8f, 0.95f, 55.4f);
            Assert.Greater(Motor.transform.position.y, 0.8f, "crossed on the log without slipping into the stream");
            yield return MoveTo(0f, 0.9f, 57.5f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS002.OBJ.marker_2"));

            // crawl gap under the rocks, then CP1
            yield return MoveTo(5f, 0f, 71.6f);
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsTrue(Motor.Crouching);
            yield return MoveTo(5f, 0f, 76.4f, timeout: 10f);
            _bot.PressCrouch(); yield return null; yield return null;
            Assert.IsFalse(Motor.Crouching, "stood up after the crawl");
            yield return MoveTo(0f, 0f, 88.5f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId, "CP1 before the low ledges");

            // terraces (low ledges): T1, T2, T3 + marker 3, T4a, ledge hop to T4b, T5 + marker 4
            float hp0 = Motor.Vitals.Health;
            yield return MoveTo(-10f, 0f, 90.3f);
            yield return Climb(new Vector3(-10f, 1.0f, 91f), 1.5f);
            yield return MoveTo(-10f, 1.6f, 96.3f);
            yield return Climb(new Vector3(-10f, 3.1f, 97f), 3.9f);
            yield return MoveTo(-10f, 4.0f, 102.3f);
            yield return Climb(new Vector3(-10f, 5.5f, 103f), 5.5f);
            yield return MoveTo(-10f, 5.6f, 106f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS002.OBJ.marker_3"));
            yield return Rest();
            yield return MoveTo(-10f, 5.6f, 108.3f);
            yield return Climb(new Vector3(-10f, 7.1f, 109f), 8.1f);
            // death trap (D-64): skip the rotten bridge, take the safe climb at the west end
            Assert.AreEqual(CollapsingBridge.State.Intact, _gc.Level.Bridges[0].Current);
            yield return MoveTo(-16f, 8.2f, 116.0f);
            yield return Climb(new Vector3(-16f, 9.7f, 116.7f), 9.9f);
            yield return MoveTo(10f, 10f, 121f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS002.OBJ.marker_4"));

            // descent by the step ledges: no damage
            yield return MoveTo(15.5f, 10f, 125f);
            yield return MoveTo(15.5f, 8.7f, 127f);
            yield return MoveTo(15.5f, 7.4f, 129f);
            yield return MoveTo(15.5f, 6.0f, 131.5f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(hp0, Motor.Vitals.Health, 0.01f, "climbing the terraces and taking the step ledges costs no health");

            // upper jungle: Sol's note, fern overlook climb, marker 5, CP2, exit
            yield return MoveTo(-0.8f, 6.0f, 131.2f);
            yield return Interact(new Vector3(-2f, 6.82f, 132f));
            Assert.IsTrue(_gc.Overlays.NoteOpen, "Sol's note opened");
            _gc.Overlays.CloseNote();
            yield return MoveTo(-19f, 6.0f, 133.3f);
            yield return Climb(new Vector3(-19f, 7.5f, 134f), 9.4f);
            yield return MoveTo(-19f, 9.5f, 138.6f);
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            yield return MoveTo(-19f, 9.5f, 141.5f);
            Assert.AreEqual("CP2", _gc.Level.LastSnapshot.checkpointId);
            yield return MoveTo(-19f, 9.5f, 143.4f);
            yield return WaitFinished();
            Assert.AreEqual(10, _gc.Level.GearCollected, "all 10 pieces of gear collected on the route (D-81)");
            Assert.IsFalse(_gc.Level.TokenFound, "survey tag deliberately skipped");
            Assert.IsTrue(_root.Progression.IsUnlocked("WS003"));
        }

        /// <summary>Low-ledges hazard: the 4 m drop off the top terrace hurts; the step ledges beside it are safe.</summary>
        [UnityTest]
        public IEnumerator WS002_LongDrop_Hurts_StepLedgesAreSafe()
        {
            yield return StartLevel("WS002");
            EnsureRunning();
            Motor.Teleport(new Vector3(0f, 10.05f, 124.6f), 0f);
            for (int i = 0; i < 10; i++) yield return null;
            float hp = Motor.Vitals.Health;
            yield return MoveTo(0f, 6f, 129f, timeout: 6f);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Motor.Vitals.Health, hp - 5f, "4 m drop costs health");
            Assert.Greater(Motor.Vitals.Health, 40f, "but is never fatal from full health");
            Motor.Teleport(new Vector3(15.5f, 10.05f, 124.6f), 0f);
            for (int i = 0; i < 10; i++) yield return null;
            hp = Motor.Vitals.Health;
            yield return MoveTo(15.5f, 8.7f, 127f);
            yield return MoveTo(15.5f, 7.4f, 129f);
            yield return MoveTo(15.5f, 6.0f, 131.5f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(hp, Motor.Vitals.Health, 0.01f, "step ledges (each drop <= 1.4 m) are safe");
        }

        // ------------------------------------------------------------------ L3
        // ------------------------------------------------------------------ L3 (layout v2, D-63)
        /// <summary>WS003 death trap (D-64): wait at the edge of the surge zone for a calm long enough, then cross it.</summary>
        private IEnumerator CrossWaterfallSurge()
        {
            yield return MoveTo(-8.5f, 14f, 61.6f);
            var surge = _gc.Level.Surges[0];
            float end = Time.time + 25f;
            while (Time.time < end && !(surge.Phase == WildSummit.Hazards.HazardPhase.Idle && surge.TimeUntilActive > 3.4f)) yield return null;
            Assert.IsTrue(surge.Phase == WildSummit.Hazards.HazardPhase.Idle && surge.TimeUntilActive > 3.4f, "found a calm window");
            yield return MoveTo(-8.5f, 14f, 70.2f);
            Assert.IsFalse(_gc.Level.Failed, "crossed in the calm, not swept");
        }

        /// <summary>WS003 v2 opening: overlook steps down (safe), bandage, dry practice wall, stop on CP1.</summary>
        private IEnumerator WS003_ToCP1()
        {
            float hp = Motor.Vitals.Health;
            yield return MoveTo(0f, 6f, 3.5f);
            yield return MoveTo(0f, 4.8f, 5.6f);
            yield return MoveTo(0f, 3.6f, 8.1f);
            yield return MoveTo(0f, 2.4f, 10.6f);
            yield return MoveTo(0f, 1.2f, 13.1f);
            yield return MoveTo(0f, 0f, 15f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(hp, Motor.Vitals.Health, 0.01f, "the dry steps down are safe (1.2 m drops)");
            yield return MoveTo(3f, 0f, 17.2f);
            yield return Interact(new Vector3(3f, 0.25f, 18f));
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Bandage));
            yield return MoveTo(0f, 0f, 25.2f);
            yield return Climb(new Vector3(0f, 1.5f, 26f), 2.9f);
            yield return MoveTo(0f, 3f, 29.6f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId, "CP1 before the moss ledges");
        }

        [UnityTest]
        public IEnumerator WS003_MossSteps_DryRouteToken_SteppedLine_Completes()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS003");
            yield return WS003_ToCP1();
            yield return MoveTo(0f, 3f, 30.3f);
            float s0 = Motor.Vitals.Stamina;
            yield return Climb(new Vector3(0f, 4.5f, 31f), 6.9f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS003.OBJ.ledge_1"));
            Assert.Less(Motor.Vitals.Stamina, s0 - 15f, "4 m of moss drains stamina");
            yield return Rest();
            yield return MoveTo(0f, 7f, 44.4f, tolerance: 0.25f);
            yield return JumpTo(new Vector3(0f, 7f, 47.3f));
            // dry alternate route (optional token) on the right of the second wall
            yield return MoveTo(9f, 7f, 51.3f);
            yield return Climb(new Vector3(9f, 8.5f, 52f), 13.9f);
            Assert.IsTrue(_gc.Level.TokenFound, "dry alternate route found");
            yield return MoveTo(0f, 14f, 57f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS003.OBJ.ledge_2"));
            yield return CrossWaterfallSurge();
            yield return MoveTo(0f, 14f, 75.3f);
            yield return Mantle(new Vector3(0f, 14.6f, 76f), 15.1f);
            yield return Rest();
            // third wall, stepped line: three short climbs with rests
            yield return MoveTo(0f, 15.2f, 79.3f);
            yield return Climb(new Vector3(0f, 16.7f, 80f), 18.6f);
            yield return Rest();
            yield return MoveTo(0f, 18.7f, 80.9f);
            yield return Climb(new Vector3(0f, 20.2f, 81.5f), 22.1f);
            yield return Rest();
            yield return MoveTo(0f, 22.2f, 82.4f);
            yield return Climb(new Vector3(0f, 23.7f, 83f), 25.1f);
            Assert.IsTrue(_gc.Level.Objectives.AllComplete, "three wet ledges climbed");
            yield return MoveTo(0f, 25.2f, 100f);
            Assert.AreEqual("CP2", _gc.Level.LastSnapshot.checkpointId);
            yield return MoveTo(0f, 25.2f, 146.6f);
            yield return WaitFinished();
            Assert.AreEqual(10, _gc.Level.GearCollected, "all 10 pieces of gear collected on the route (D-81)");
            Assert.IsTrue(_root.Progression.HasToken("WS003.OPT"));
        }

        [UnityTest]
        public IEnumerator WS003_FailAfterCP1_Retry_SteppedAndBareLines_Complete()
        {
            yield return StartLevel("WS003");
            yield return WS003_ToCP1();
            yield return MoveTo(0f, 3f, 30.3f);
            yield return Climb(new Vector3(0f, 4.5f, 31f), 6.9f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS003.OBJ.ledge_1"));

            _gc.Level.Fail("fail.out_of_bounds");
            yield return new WaitForSecondsRealtime(1.2f);   // fade runs on unscaled time
            Assert.IsTrue(_gc.Level.Failed); Assert.IsTrue(_gc.Overlays.FailOpen, "fail screen explains the cause");
            _gc.Level.RetryFromCheckpoint(true);
            _root.Input.Suspended = false;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(_gc.Level.Failed);
            Assert.AreEqual(29.6f, Motor.transform.position.z, 1.0f, "respawned at CP1");
            Assert.IsFalse(_gc.Level.Objectives.IsComplete("WS003.OBJ.ledge_1"), "progress after CP1 rolled back");
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Bandage), "inventory restored from snapshot");
            Assert.AreEqual(1, _gc.Level.Falls, "the setback counted once");

            yield return MoveTo(0f, 3f, 30.3f);
            yield return Climb(new Vector3(0f, 4.5f, 31f), 6.9f);
            yield return Rest();
            yield return MoveTo(0f, 7f, 44.4f, tolerance: 0.25f);
            yield return JumpTo(new Vector3(0f, 7f, 47.3f));
            // second wall, stepped line (rest on the notch)
            yield return MoveTo(1.5f, 7f, 51.3f);
            yield return Climb(new Vector3(1.5f, 8.5f, 52f), 10.4f);
            yield return Rest();
            yield return MoveTo(1.5f, 10.5f, 52.9f);
            yield return Climb(new Vector3(1.5f, 12f, 53.5f), 13.9f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS003.OBJ.ledge_2"));
            yield return CrossWaterfallSurge();
            yield return MoveTo(0f, 14f, 75.3f);
            yield return Mantle(new Vector3(0f, 14.6f, 76f), 15.1f);
            yield return Rest(99f);
            // third wall, bare direct line on the right: 10 m of moss in one go
            yield return MoveTo(9f, 15.2f, 79.3f);
            yield return Climb(new Vector3(9f, 16.7f, 80f), 25.1f);
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            yield return MoveTo(0f, 25.2f, 100f);
            yield return MoveTo(0f, 25.2f, 146.6f);
            yield return WaitFinished();
            Assert.IsFalse(_gc.Level.TokenFound, "dry route not taken");
        }

        // ------------------------------------------------------------------ WS005 Broken Crossing (D-70) and Daily Climb (D-69)
        [UnityTest]
        public IEnumerator WS005_BrokenCrossing_AnchorClimbPlanksWreck_Completes()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS005");
            EnsureRunning();
            Assert.IsNull(_gc.Level.Route, "no route guide line (D-65)");
            Assert.AreEqual(4, _gc.Level.Bridges.Count, "four cracked planks");
            yield return WS005_ToCP1();
            yield return WS005_Bridge(wreck: true);
            yield return WaitFinished();
            Assert.AreEqual(10, _gc.Level.GearCollected, "all 10 pieces of gear collected on the route (D-81)");
            Assert.AreEqual(3, _gc.Level.LastStars.Count, "clean run with the wreck = 3 stars");
        }

        [UnityTest]
        public IEnumerator WS005_CrackedPlank_GivesWayAfter2s_GorgeFall_RetryAtCP1_PlanksRestored()
        {
            yield return StartLevel("WS005");
            EnsureRunning();
            string cause = null;
            _gc.Level.FailedWithCause += c => cause = c;
            Motor.Teleport(new Vector3(-24.5f, 0.05f, 41.5f), 270f);
            for (int i = 0; i < 6; i++) yield return null;
            yield return MoveTo(-26f, 0f, 41.5f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId);
            var plank = _gc.Level.Bridges[0];
            Motor.Teleport(new Vector3(-26f, 0.05f, 48.15f), 0f);              // standing on the first cracked plank
            float end = Time.time + 2f;
            while (Time.time < end && plank.Current == CollapsingBridge.State.Intact) yield return null;
            Assert.AreEqual(CollapsingBridge.State.Warning, plank.Current, "stepping on a cracked plank starts its warning");
            Assert.AreEqual("trap.plank_warning", plank.warningKey);
            float t0 = Time.time;
            end = Time.time + 5f;
            while (Time.time < end && plank.Current == CollapsingBridge.State.Warning) yield return null;
            Assert.GreaterOrEqual(Time.time - t0, 1.9f, "2 s to get off (master §19)");
            end = Time.time + 5f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            Assert.IsTrue(_gc.Level.Failed); Assert.AreEqual("fail.gorge", cause);
            yield return new WaitForSecondsRealtime(1.2f);
            _gc.Overlays.OnFailRetry?.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.Less(Vector3.Distance(Motor.transform.position, new Vector3(-26f, 0f, 41.5f)), 2.5f, "respawned at CP1");
            Assert.AreEqual(CollapsingBridge.State.Intact, plank.Current, "plank restored on respawn");
        }

        private IEnumerator WS005_ToCP1()
        {
            yield return MoveTo(0f, 0f, 30f);
            yield return MoveTo(-4.5f, 0f, 38.6f);
            yield return MoveTo(-4.5f, -1.3f, 41.3f);                          // 1.3 m drops: safe
            yield return MoveTo(-7.5f, -2.6f, 41.3f);
            yield return MoveTo(-10.5f, -3.9f, 41.3f);
            yield return MoveTo(-13f, -5.2f, 41.3f);
            yield return MoveTo(-15.4f, -6.5f, 41.6f);
            yield return Interact(new Vector3(-16.2f, -6.25f, 41.6f));
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS005.OBJ.anchor"), "anchor recovered");
            Assert.AreEqual(1, _gc.Level.Inventory.Count(Ids.Items.Anchor), "anchor in the pack");
            Assert.AreEqual(100f, Motor.Vitals.Health, 0.01f, "the ledge path is safe");
            yield return MoveTo(-17.4f, -6.5f, 41.5f, 0.25f);
            yield return Climb(new Vector3(-18f, -5.0f, 41.5f), -3.3f);
            yield return Rest();
            yield return MoveTo(-19.4f, -3.2f, 41.5f, 0.25f);
            yield return Climb(new Vector3(-20f, -1.7f, 41.5f), -0.1f);
            yield return MoveTo(-26f, 0f, 41.5f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId);
        }

        private IEnumerator WS005_Bridge(bool wreck)
        {
            yield return MoveTo(-26f, 0f, 44.6f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 46.8f));
            yield return MoveTo(-26f, 0f, 48.55f, 0.2f);                       // over cracked plank 1: keep moving
            yield return JumpTo(new Vector3(-26f, 0f, 50.6f));
            yield return MoveTo(-26f, 0f, 53.9f);                              // across cracked 2 and 3 to the rest spot
            if (wreck)
            {
                yield return MoveTo(-26.65f, 0f, 53.9f, 0.2f);
                yield return JumpTo(new Vector3(-29.6f, 0f, 53.4f));
                yield return Interact(new Vector3(-30.1f, 0.82f, 54.4f));
                Assert.IsTrue(_gc.Level.TokenFound, "supply cart wreck inspected");
                _gc.Overlays.CloseNote();
                yield return MoveTo(-28.85f, 0f, 53.9f, 0.2f);
                yield return JumpTo(new Vector3(-26f, 0f, 53.9f));
            }
            yield return MoveTo(-26f, 0f, 54.5f, 0.2f);
            _bot.Sprint = true; yield return JumpTo(new Vector3(-26f, 0f, 58.0f)); _bot.Sprint = false;
            yield return MoveTo(-26f, 0f, 58.45f, 0.2f);
            yield return JumpTo(new Vector3(-26f, 0f, 60.9f));
            yield return MoveTo(-26f, 0f, 61.45f, 0.2f);
            _bot.Sprint = true; yield return JumpTo(new Vector3(-26f, 0f, 65.6f)); _bot.Sprint = false;
            Assert.IsFalse(_gc.Level.Failed, "crossed the service bridge");
            yield return MoveTo(-20f, 0f, 67f);
            yield return MoveTo(-2f, 0f, 66.5f);
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS005.OBJ.post"), "reached the bridge post");
            yield return MoveTo(0f, 0f, 69.8f);
            Assert.AreEqual("CP2", _gc.Level.LastSnapshot.checkpointId);
            yield return MoveTo(0f, 0f, 75.3f);
        }

        private IEnumerator StartDailyRun(WildSummit.Progression.DailyPick pick)
        {
            _root.StartDaily(pick);
            float end = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < end)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == pick.LevelId && _gc.Level.IsDaily) break;
                yield return null;
            }
            Assert.IsTrue(_gc != null && _gc.Level != null && _gc.Level.IsDaily, "daily run started");
            yield return new WaitForSeconds(0.3f);
            Time.timeScale = TimeScale;
        }

        /// <summary>D-71/D-39: the fail card offers an optional rewarded revive (full health, run marked ad-assisted); never in a daily.</summary>
        [UnityTest]
        public IEnumerator Ads_FailCard_RewardedRevive_FullHealth_AdAssisted_BannersOnlyOffGameplay()
        {
            yield return StartLevel("WS004");
            EnsureRunning();
            Assert.IsNotNull(_root.Ads, "ad manager exists");
            Assert.IsTrue(_root.Ads.Provider is WildSummit.Game.Ads.MockAdProvider, "editor uses the mock provider (no network)");
            Assert.IsFalse(_root.Ads.BannerWanted, "no banner during gameplay");
            Motor.Vitals.Damage(60f);
            Motor.Teleport(new Vector3(-6f, 0.05f, 72f), 0f);
            float end = Time.time + 8f;
            while (Time.time < end && !_gc.Level.Failed)
            {
                LookAt(new Vector3(-6f, Motor.AimOrigin.y, 90f), levelPitch: true);
                _bot.Move = Vector2.up;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            Assert.IsTrue(_gc.Level.Failed);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(_gc.Overlays.ReviveVisible, "rewarded revive offered on the fail card");
            _gc.Overlays.OnFailRevive?.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(_gc.Level.Failed, "revived");
            Assert.AreEqual(Motor.Vitals.HealthMax, Motor.Vitals.Health, 0.01f, "full health after the reward");
            Assert.IsTrue(_gc.Level.AdAssisted, "the run is ad-assisted (no best times, D-39)");
            Assert.AreEqual(1, ((WildSummit.Game.Ads.MockAdProvider)_root.Ads.Provider).RewardedShown);
        }

        /// <summary>Owner requests D-73/D-74: every 2nd Next level tap shows a skippable interstitial, then the next level loads.</summary>
        [UnityTest]
        public IEnumerator Ads_NextLevel_Every2ndTap_ShowsInterstitialThenLoadsNextLevel()
        {
            yield return StartLevel("WS004");
            EnsureRunning();
            var mock = (WildSummit.Game.Ads.MockAdProvider)_root.Ads.Provider;
            _root.Ads.ResetPacing(600f);
            _root.Progression.Unlock("WS004"); _root.Progression.Unlock("WS005");   // real play unlocks them by finishing levels; the test jumps straight to results
            int before = mock.InterstitialsShown;
            _gc.ShowResults("t", "f", "d", false, "WS005", null, new LevelStars { Finished = true }, false);
            Assert.IsTrue(_root.Ads.BannerWanted, "results show the banner");
            _gc.Overlays.OnNext?.Invoke();
            Assert.AreEqual(before, mock.InterstitialsShown, "1st Next tap: no ad (every 2nd tap for kids, D-74)");
            float wait = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < wait)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == "WS005") break;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            _gc.ShowResults("t", "f", "d", false, "WS004", null, new LevelStars { Finished = true }, false);
            _gc.Overlays.OnNext?.Invoke();
            Assert.AreEqual(before + 1, mock.InterstitialsShown, "2nd Next tap: interstitial");
            Assert.IsFalse(_root.Ads.BannerWanted, "banner hidden for the next level");
            float end = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < end)
            {
                _gc = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
                if (_gc != null && _gc.Level != null && _gc.Level.LevelId == "WS004") break;
                yield return null;
            }
            Assert.AreEqual("WS004", _gc.Level.LevelId, "next level loads after the ad");
        }

        [UnityTest]
        public IEnumerator Ads_Daily_NoReviveOffer()
        {
            _root.Save.records.daily = new WildSummit.Core.Data.DailyRecord();
            yield return StartDailyRun(new WildSummit.Progression.DailyPick { Date = 20261203, LevelId = "WS004", Twist = WildSummit.Progression.DailyTwist.Explorer });
            EnsureRunning();
            Motor.Teleport(new Vector3(-6f, 0.05f, 72f), 0f);
            float end = Time.time + 8f;
            while (Time.time < end && !_gc.Level.Failed)
            {
                LookAt(new Vector3(-6f, Motor.AimOrigin.y, 90f), levelPitch: true);
                _bot.Move = Vector2.up;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            Assert.IsTrue(_gc.Level.Failed);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(_gc.Overlays.ReviveVisible, "no ad offers inside a Daily Climb");
        }

        /// <summary>D-69: a daily run is an isolated replay with no checkpoints; finishing it extends the streak.</summary>
        [UnityTest]
        public IEnumerator Daily_Explorer_NoArrow_NoCheckpoints_Isolated_FinishExtendsStreak()
        {
            _root.Save.records.daily = new WildSummit.Core.Data.DailyRecord();
            string campaignLevel = _root.Save.campaign.currentLevelId;
            int completedBefore = _root.Save.campaign.completedLevels.Count;
            yield return StartDailyRun(new WildSummit.Progression.DailyPick { Date = 20261201, LevelId = "WS003", Twist = WildSummit.Progression.DailyTwist.Explorer });
            EnsureRunning();
            Time.timeScale = 1f;
            Assert.AreEqual(LevelEntryMode.Replay, _gc.Level.Mode, "daily = replay");
            Assert.IsFalse(_gc.Level.GuideAllowed, "explorer: no guide arrow");
            Motor.Teleport(new Vector3(0f, 3.05f, 28.8f), 0f);
            yield return MoveTo(0f, 3f, 29.9f, timeout: 4f);                  // through CP1's volume
            Assert.AreEqual("CP0", _gc.Level.LastSnapshot.checkpointId, "no checkpoints in a daily");
            foreach (var p in new[] { new Vector3(0f, 7.05f, 35.5f), new Vector3(0f, 14.05f, 57f), new Vector3(0f, 25.25f, 90f) })
            {
                Motor.Teleport(p, 0f);
                for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
            }
            Motor.Teleport(new Vector3(0f, 25.25f, 144.8f), 0f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return MoveTo(0f, 25.2f, 146.8f, timeout: 6f);
            float end = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < end && !_gc.Overlays.ResultsOpen) yield return null;
            Assert.IsTrue(_gc.Level.LastDailySucceeded, "explorer twist met");
            Assert.AreEqual(1, _root.DailyRecord.streak, "streak started");
            Assert.AreEqual(20261201, _root.DailyRecord.lastDate);
            Assert.AreEqual(campaignLevel, _root.Save.campaign.currentLevelId, "campaign untouched");
            Assert.AreEqual(completedBefore, _root.Save.campaign.completedLevels.Count, "a daily never completes campaign levels");
        }

        /// <summary>D-69: in a no-setbacks daily one rock hit ends the attempt; the retry is a fresh run from the start.</summary>
        [UnityTest]
        public IEnumerator Daily_NoSetbacks_RockHit_EndsAttempt_RetryStartsFresh()
        {
            _root.Save.records.daily = new WildSummit.Core.Data.DailyRecord();
            yield return StartDailyRun(new WildSummit.Progression.DailyPick { Date = 20261202, LevelId = "WS004", Twist = WildSummit.Progression.DailyTwist.NoSetbacks });
            EnsureRunning();
            string cause = null;
            _gc.Level.FailedWithCause += c => cause = c;
            Motor.Teleport(new Vector3(-2f, 0.05f, 29f), 0f);
            float end = Time.time + 25f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            Assert.IsTrue(_gc.Level.Failed, "a setback ends a no-setbacks daily");
            Assert.AreEqual("daily.fail.setback", cause);
            yield return new WaitForSecondsRealtime(1.2f);
            _gc.Overlays.OnFailRetry?.Invoke();
            Assert.Less(_gc.Level.Elapsed, 0.05f, "the clock restarts");
            Assert.AreEqual(0, _gc.Level.Hits); Assert.AreEqual(0, _gc.Level.Falls);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.Less(Vector3.Distance(Motor.transform.position, new Vector3(-8f, 6f, -6f)), 2.5f, "back at the start (CP0)");
            Assert.AreEqual(0, _root.DailyRecord.streak, "no streak for a failed attempt");
        }

        // ------------------------------------------------------------------ WS004 River Bend (D-60 rockfall, D-65 no guide line, D-66 35 damage)
        [UnityTest]
        public IEnumerator WS004_RiverBend_RockfallInCover_StonesAndCrate_Completes()
        {
            WildSummit.Game.LevelRuntime.RequireGear = true;   // D-81: every piece of gear required
            yield return StartLevel("WS004");
            EnsureRunning();
            Assert.IsNull(_gc.Level.Route, "no route guide line from Level 4 on (D-65)");
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<RouteLine>(), "no route ribbon in the scene");
            Assert.AreEqual(3, _gc.Level.Rockfalls.Count, "three rockfall stretches");
            yield return WS004_DescentAndRockfall();
            yield return WS004_Stones(crate: true);
            yield return WaitFinished();
            Assert.AreEqual(10, _gc.Level.GearCollected, "all 10 pieces of gear collected on the route (D-81)");
            Assert.AreEqual(100f, Motor.Vitals.Health, 0.01f, "a careful run takes no damage");
        }

        [UnityTest]
        public IEnumerator WS004_FallInRiver_SweptAway_RetryAtCP1_StonesComplete()
        {
            yield return StartLevel("WS004");
            EnsureRunning();
            string cause = null;
            _gc.Level.FailedWithCause += c => cause = c;
            Motor.Teleport(new Vector3(-6f, 0.05f, 59f), 0f);
            for (int i = 0; i < 6; i++) yield return null;
            yield return MoveTo(-6f, 0f, 66f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId);
            float end = Time.time + 8f;                                   // walk straight off the beach into the river
            while (Time.time < end && !_gc.Level.Failed)
            {
                LookAt(new Vector3(-6f, Motor.AimOrigin.y, 90f), levelPitch: true);
                _bot.Move = Vector2.up;
                yield return null;
            }
            _bot.Move = Vector2.zero;
            Assert.IsTrue(_gc.Level.Failed, "the river is a reset boundary");
            Assert.AreEqual("fail.river", cause);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(_gc.Overlays.FailOpen, "fail screen");
            _gc.Overlays.OnFailRetry?.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.Less(Vector3.Distance(Motor.transform.position, new Vector3(-6f, 0f, 64f)), 2.5f, "respawned at CP1");
            yield return WS004_Stones(crate: false);
            yield return WaitFinished();
        }

        [UnityTest]
        public IEnumerator WS004_Rockfall_WarnsWithShadowAndPebbles_Hits35_AlcoveIsCover()
        {
            yield return StartLevel("WS004");
            EnsureRunning();
            var a = Rock("rockfall_a");
            var b = Rock("rockfall_b");
            int warnBuzz = 0, hitBuzz = 0;
            Action<HapticKind> hk = k => { if (k == HapticKind.Warning) warnBuzz++; if (k == HapticKind.Hit) hitBuzz++; };
            Haptics.Pulsed += hk;
            Motor.Teleport(new Vector3(-2f, 0.05f, 29f), 0f);              // standing in stretch A
            for (int i = 0; i < 4; i++) yield return null;
            float hp0 = Motor.Vitals.Health;
            bool warned = false, shadow = false, pebbles = false, falling = false;
            float warnStart = -1f, end = Time.time + 25f;
            while (Time.time < end && a.Phase != WildSummit.Hazards.HazardPhase.Active)
            {
                if (a.Phase == WildSummit.Hazards.HazardPhase.Warning)
                {
                    if (!warned) warnStart = Time.time;
                    warned = true;
                    shadow |= a.ShadowAlpha > 0.3f;
                    pebbles |= a.pebbles != null && a.pebbles.isPlaying;
                    falling |= a.RocksVisible;
                }
                yield return null;
            }
            Assert.AreEqual(WildSummit.Hazards.HazardPhase.Active, a.Phase, "rocks landed");
            Assert.IsTrue(warned, "warning before the rocks land");
            Assert.GreaterOrEqual(Time.time - warnStart, 2.0f, "warning lasts at least 2 s (master §19)");
            Assert.IsTrue(shadow, "darkening shadow on the landing zone");
            Assert.IsTrue(pebbles, "pebble trickle during the warning");
            Assert.IsTrue(falling, "rocks seen falling before impact");
            yield return null; yield return null;
            Assert.AreEqual(hp0 - 35f, Motor.Vitals.Health, 0.01f, "one rock hit costs 35 health (D-66)");
            Assert.IsFalse(_gc.Level.Failed, "a hit is heavy damage, not instant death");
            Assert.AreEqual(1, _gc.Level.Hits, "the hit counts as a setback (no-setbacks star, D-67)");
            Haptics.Pulsed -= hk;
            Assert.Greater(warnBuzz, 0, "the rockfall warning vibrates (D-68)");
            Assert.AreEqual(1, hitBuzz, "the rock hit vibrates once");

            // cover: in the alcove beside stretch B, both A and B drop rocks again without touching Rowan
            Motor.Teleport(new Vector3(-5.6f, 0.05f, 33.5f), 270f);
            float hp1 = Motor.Vitals.Health;
            bool prevA = true, prevB = b.Phase == WildSummit.Hazards.HazardPhase.Active, newA = false, newB = false;
            end = Time.time + 40f;
            while (Time.time < end && !(newA && newB))
            {
                bool actA = a.Phase == WildSummit.Hazards.HazardPhase.Active, actB = b.Phase == WildSummit.Hazards.HazardPhase.Active;
                if (actA && !prevA) newA = true;
                if (actB && !prevB) newB = true;
                prevA = actA; prevB = actB;
                yield return null;
            }
            Assert.IsTrue(newA && newB, "both stretches dropped rocks while Rowan waited");
            Assert.AreEqual(hp1, Motor.Vitals.Health, 0.01f, "the alcove is cover");
        }

        [UnityTest]
        public IEnumerator WS004_Rockfall_FatalHit_FailsWithRockfallCause_RespawnResetsRocks()
        {
            yield return StartLevel("WS004");
            EnsureRunning();
            string cause = null;
            _gc.Level.FailedWithCause += c => cause = c;
            int failBuzz = 0;
            Action<HapticKind> fk = k => { if (k == HapticKind.Fail) failBuzz++; };
            Haptics.Pulsed += fk;
            Motor.Vitals.Damage(70f);                                      // 30 left: the next hit is fatal
            var c3 = Rock("rockfall_c");
            Motor.Teleport(new Vector3(-2f, 0.05f, 47f), 0f);
            float end = Time.time + 25f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            Assert.IsTrue(_gc.Level.Failed, "a fatal rock hit fails the level");
            Assert.AreEqual("fail.rockfall", cause, "the fail screen names the rockfall");
            Haptics.Pulsed -= fk;
            Assert.AreEqual(1, failBuzz, "failing vibrates once (D-68)");
            yield return new WaitForSecondsRealtime(1.2f);
            _gc.Overlays.OnFailRetry?.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(WildSummit.Hazards.HazardPhase.Idle, c3.Phase, "rockfall cycle reset on respawn");
            Assert.IsFalse(c3.RocksVisible, "fallen rocks cleared on respawn");
            Assert.Greater(Motor.Vitals.Health, 0f);
        }

        private RockfallHazard Rock(string id)
        {
            foreach (var r in _gc.Level.Rockfalls) if (r.name == id) return r;
            Assert.Fail("no rockfall " + id);
            return null;
        }

        /// <summary>Waits (in cover) until the stretch is calm for long enough to cross (only the idle phase gives an exact time).</summary>
        private IEnumerator WaitRockCalm(string id, float need = 4.2f)
        {
            var r = Rock(id);
            float end = Time.time + 40f;
            while (Time.time < end && !(r.Phase == WildSummit.Hazards.HazardPhase.Idle && r.TimeUntilActive > need)) yield return null;
            Assert.IsTrue(r.Phase == WildSummit.Hazards.HazardPhase.Idle && r.TimeUntilActive > need, "calm window at " + id);
        }

        /// <summary>WS004 from CP0: rocky descent, food, the rockfall stretch alcove to alcove, CP1.</summary>
        private IEnumerator WS004_DescentAndRockfall()
        {
            yield return MoveTo(-10f, 6f, 3.2f);
            yield return MoveTo(-10f, 4.8f, 6f);                          // 1.2 m drops: safe
            yield return MoveTo(-10f, 3.4f, 10f);
            yield return MoveTo(-3f, 2f, 10f);
            yield return MoveTo(-3f, 0.8f, 13.5f);
            yield return MoveTo(-2f, 0f, 17.2f);
            yield return Interact(new Vector3(-2f, 0.25f, 18f));
            Assert.AreEqual(100f, Motor.Vitals.Health, 0.01f, "the marked descent is safe");
            yield return MoveTo(-2f, 0f, 24f);
            yield return WaitRockCalm("rockfall_a");
            _bot.Sprint = true;
            yield return MoveTo(-2.5f, 0f, 33.2f);
            yield return MoveTo(-5.6f, 0f, 33.5f, 0.3f);
            _bot.Sprint = false;
            yield return WaitRockCalm("rockfall_b");
            _bot.Sprint = true;
            yield return MoveTo(-2.5f, 0f, 33.9f);
            yield return MoveTo(-2.5f, 0f, 42.2f);
            yield return MoveTo(-5.6f, 0f, 42.5f, 0.3f);
            _bot.Sprint = false;
            yield return WaitRockCalm("rockfall_c");
            _bot.Sprint = true;
            yield return MoveTo(-2.5f, 0f, 42.9f);
            yield return MoveTo(-2.5f, 0f, 52.5f);
            _bot.Sprint = false;
            Assert.AreEqual(100f, Motor.Vitals.Health, 0.01f, "crossed the rockfall stretch without a hit");
            yield return MoveTo(-5f, 0f, 63.8f);
            Assert.AreEqual("CP1", _gc.Level.LastSnapshot.checkpointId);
        }

        /// <summary>WS004 stepping stones from the beach to the river landing (optionally via the supply-crate islet).</summary>
        private IEnumerator WS004_Stones(bool crate)
        {
            yield return MoveTo(-2f, 0f, 73.5f, 0.2f);
            yield return JumpTo(new Vector3(-2f, -0.2f, 75.9f));
            yield return MoveTo(-2f, -0.2f, 76.7f, 0.2f);
            yield return JumpTo(new Vector3(-2f, -0.2f, 79.4f));
            yield return MoveTo(-1.66f, -0.2f, 80.2f, 0.2f);
            yield return JumpTo(new Vector3(-0.5f, -0.2f, 82.9f));
            yield return MoveTo(-0.5f, -0.2f, 83.6f, 0.2f);
            yield return JumpTo(new Vector3(-0.5f, -0.1f, 86.4f));
            if (crate)
            {
                yield return MoveTo(-1.7f, -0.1f, 86.6f, 0.2f);
                _bot.Sprint = true; yield return JumpTo(new Vector3(-5.8f, -0.1f, 86.2f)); _bot.Sprint = false;
                yield return Interact(new Vector3(-5.8f, 0.72f, 87.3f));
                Assert.IsTrue(_gc.Level.TokenFound, "supply crate found (optional discovery)");
                _gc.Overlays.CloseNote();
                yield return MoveTo(-4.6f, -0.1f, 86.4f, 0.2f);
                _bot.Sprint = true; yield return JumpTo(new Vector3(-0.5f, -0.1f, 86.6f)); _bot.Sprint = false;
            }
            yield return MoveTo(1.0f, -0.1f, 88.1f, 0.2f);
            _bot.Sprint = true; yield return JumpTo(new Vector3(1.0f, -0.2f, 91.8f)); _bot.Sprint = false;
            yield return MoveTo(1.21f, -0.2f, 92.5f, 0.2f);
            yield return JumpTo(new Vector3(2.0f, -0.2f, 95.2f));
            yield return MoveTo(1.82f, -0.2f, 95.8f, 0.2f);
            yield return JumpTo(new Vector3(1.0f, -0.2f, 98.6f));
            yield return MoveTo(0.86f, -0.2f, 99.2f, 0.2f);
            _bot.Sprint = true; yield return JumpTo(new Vector3(0f, -0.2f, 102.8f)); _bot.Sprint = false;
            yield return MoveTo(0f, -0.2f, 103.4f, 0.2f);
            yield return JumpTo(new Vector3(0f, 0f, 106.5f));
            Assert.IsTrue(_gc.Level.Objectives.IsComplete("WS004.OBJ.cross"), "crossed the stepping stones");
            yield return MoveTo(0f, 0f, 111f);
            Assert.AreEqual("CP2", _gc.Level.LastSnapshot.checkpointId);
            yield return MoveTo(5f, 0f, 123.3f);
        }

        // ------------------------------------------------------------------ death traps (owner, D-64)
        [UnityTest]
        public IEnumerator WS002_RottenBridge_WarnsTwoSeconds_Collapses_RespawnRestoresIt()
        {
            yield return StartLevel("WS002");
            EnsureRunning();
            var bridge = _gc.Level.Bridges[0];
            Motor.Teleport(new Vector3(-6.5f, 8.25f, 113f), 90f);   // on terrace 4a, facing the bridge
            for (int i = 0; i < 6; i++) yield return null;
            _bot.Move = Vector2.up;
            float end = Time.time + 4f;
            while (Time.time < end && bridge.Current == CollapsingBridge.State.Intact) yield return null;
            float t0 = Time.time;                                      // warning started
            float walkOn = Time.time + 0.6f;                           // the warning starts at the bridge's edge: walk well onto the planks
            while (Time.time < walkOn) yield return null;
            _bot.Move = Vector2.zero;                                  // stop on the planks
            Assert.Greater(Motor.transform.position.x, -4.2f, "standing on the bridge, not on the terrace edge");
            Assert.AreEqual(CollapsingBridge.State.Warning, bridge.Current, "stepping on starts the warning");
            end = Time.time + 5f;
            while (Time.time < end && bridge.Current == CollapsingBridge.State.Warning) yield return null;
            Assert.AreEqual(CollapsingBridge.State.Collapsed, bridge.Current);
            Assert.GreaterOrEqual(Time.time - t0, 1.9f, "at least 2 s of warning before the collapse (master §19)");
            end = Time.time + 5f;
            while (Time.time < end && !_gc.Level.Failed) yield return null;
            Assert.IsTrue(_gc.Level.Failed, "falling into the ravine is a death (fade back to the checkpoint)");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(_gc.Overlays.FailOpen);
            _gc.Level.RetryFromCheckpoint(true);
            _root.Input.Suspended = false;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(CollapsingBridge.State.Intact, bridge.Current, "bridge restored on respawn");
            Assert.IsTrue(bridge.GetComponent<BoxCollider>().enabled);
        }

        [UnityTest]
        public IEnumerator WS002_RottenBridge_SprintAcross_BeatsTheCollapse()
        {
            yield return StartLevel("WS002");
            EnsureRunning();
            var bridge = _gc.Level.Bridges[0];
            Motor.Teleport(new Vector3(-8f, 8.25f, 113f), 90f);
            for (int i = 0; i < 6; i++) yield return null;
            _bot.Sprint = true;
            yield return MoveTo(5.5f, 8.2f, 113f, timeout: 6f);
            _bot.Sprint = false;
            Assert.IsFalse(_gc.Level.Failed, "a sprint gets across before the planks give way");
            Assert.Greater(Motor.transform.position.x, 3.5f, "on terrace 4b");
            Assert.AreNotEqual(CollapsingBridge.State.Intact, bridge.Current, "the bridge still gives way behind you");
        }

        [UnityTest]
        public IEnumerator WS003_WaterfallSurge_WarnsThenSweepsAnyoneInTheZone()
        {
            yield return StartLevel("WS003");
            EnsureRunning();
            var surge = _gc.Level.Surges[0];
            Motor.Teleport(new Vector3(-8.5f, 14.05f, 66f), 0f);      // standing in front of the waterfall
            float end = Time.time + 15f;
            bool sawWarning = false;
            while (Time.time < end && !_gc.Level.Failed)
            {
                if (surge.Phase == WildSummit.Hazards.HazardPhase.Warning) sawWarning = true;
                Assert.IsFalse(surge.Phase == WildSummit.Hazards.HazardPhase.Active && !sawWarning, "never active without a warning first");
                yield return null;
            }
            Assert.IsTrue(sawWarning, "warning phase before the surge");
            Assert.IsTrue(_gc.Level.Failed, "the surge sweeps anyone in its zone");
            yield return new WaitForSecondsRealtime(1.2f);
            _gc.Level.RetryFromCheckpoint(true);
            _root.Input.Suspended = false;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(WildSummit.Hazards.HazardPhase.Idle, surge.Phase, "surge cycle reset on respawn");
        }

        /// <summary>
        /// D-67/D-68: finishing earns stars (finished + no setbacks; the discovery is missed here), they pop in one by one with
        /// a chime and a vibration per earned star, and the best count is saved for the level map.
        /// </summary>
        [UnityTest]
        public IEnumerator Stars_FinishWithoutDiscovery_TwoStars_RevealWithVibration_Saved()
        {
            int starBuzz = 0, successBuzz = 0, objectiveBuzz = 0;
            Action<HapticKind> h = k =>
            {
                if (k == HapticKind.Star) starBuzz++;
                if (k == HapticKind.Success) successBuzz++;
                if (k == HapticKind.Checkpoint) objectiveBuzz++;
            };
            Haptics.Pulsed += h;
            yield return StartLevel("WS003");
            EnsureRunning();
            Time.timeScale = 1f;
            foreach (var p in new[] { new Vector3(0f, 7.05f, 35.5f), new Vector3(0f, 14.05f, 57f), new Vector3(0f, 25.25f, 90f) })
            {
                Motor.Teleport(p, 0f);
                for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(_gc.Level.Objectives.AllComplete);
            Assert.GreaterOrEqual(objectiveBuzz, 3, "each objective vibrates");
            Motor.Teleport(new Vector3(0f, 25.25f, 144.8f), 0f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return MoveTo(0f, 25.2f, 146.8f, timeout: 6f);
            float end = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < end && !_gc.Overlays.ResultsOpen) yield return null;
            Assert.IsTrue(_gc.Overlays.ResultsOpen, "results shown");
            var s = _gc.Level.LastStars;
            Assert.IsTrue(s.Finished, "finished");
            Assert.IsTrue(s.NoSetbacks, "no falls, no hits");
            Assert.IsFalse(s.Discovery, "the dry route was not taken");
            Assert.AreEqual(1, successBuzz, "level complete vibrates");
            end = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < end && _gc.Overlays.StarsRevealed < 3) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            Haptics.Pulsed -= h;
            Assert.AreEqual(3, _gc.Overlays.StarsRevealed, "all three stars revealed");
            Assert.AreEqual(2, starBuzz, "one chime + vibration per earned star");
            Assert.AreEqual(WildSummit.UI.UiPalette.Gold, _gc.Overlays.ResultStar(1).color, "no-setbacks star earned");
            Assert.AreEqual(WildSummit.UI.StarReveal.Dim, _gc.Overlays.ResultStar(2).color, "missed discovery star stays dim");
            Assert.Greater(_gc.Overlays.ResultStar(1).transform.localScale.x, 0.95f, "earned star settled at full size");
            Assert.AreEqual(2, _root.Progression.StarsFor("WS003", "WS003.OPT"), "best stars saved for the level map");
            Assert.IsTrue(_root.Ads.BannerWanted, "banner shows on the results screen (D-71)");
        }

        /// <summary>Owner request (D-63): panoramic camera pan at the lookout before the results screen.</summary>
        [UnityTest]
        public IEnumerator WS003_Outro_PanoramaPlaysBeforeResults_AndSkips()
        {
            WildSummit.Game.Level.LevelIntro.Enabled = true;
            yield return StartLevel("WS003");
            EnsureRunning();
            Time.timeScale = 1f;
            Assert.IsFalse(_gc.IntroPlaying, "WS003 has no intro");
            foreach (var p in new[] { new Vector3(0f, 7.05f, 35.5f), new Vector3(0f, 14.05f, 57f), new Vector3(0f, 25.25f, 90f) })
            {
                Motor.Teleport(p, 0f);
                for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(_gc.Level.Objectives.AllComplete, "reach volumes completed");
            Motor.Teleport(new Vector3(0f, 25.25f, 144.8f), 0f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return MoveTo(0f, 25.2f, 146.8f, timeout: 6f);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(_gc.Level.Finished, "exit reached");
            Assert.IsTrue(_gc.IntroPlaying, "panorama plays before the results");
            Assert.IsFalse(_gc.Overlays.ResultsOpen, "results wait for the panorama");
            yield return new WaitForSecondsRealtime(1.5f);
            _gc.SkipIntro();
            float end = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < end && !_gc.Overlays.ResultsOpen) yield return null;
            Assert.IsTrue(_gc.Overlays.ResultsOpen, "results shown after the panorama");
            Assert.IsFalse(_gc.IntroPlaying);
        }

        /// <summary>
        /// Regression (found by the Android autoplay, 2026-12-01): leaving WS003 while its outro pan is still playing destroyed
        /// the pan camera with the level scene (NullReferenceException) and left the cutscene state stuck, so WS004 started
        /// with input suspended. The pan now survives/stops cleanly and the next level is fully playable.
        /// </summary>
        [UnityTest]
        public IEnumerator WS003_LeaveDuringOutro_NextLevelStartsCleanAndPlayable()
        {
            WildSummit.Game.Level.LevelIntro.Enabled = true;
            yield return StartLevel("WS003");
            EnsureRunning();
            Time.timeScale = 1f;
            foreach (var p in new[] { new Vector3(0f, 7.05f, 35.5f), new Vector3(0f, 14.05f, 57f), new Vector3(0f, 25.25f, 90f) })
            {
                Motor.Teleport(p, 0f);
                for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
            }
            Motor.Teleport(new Vector3(0f, 25.25f, 144.8f), 0f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return MoveTo(0f, 25.2f, 146.8f, timeout: 6f);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(_gc.IntroPlaying, "outro pan playing");
            yield return new WaitForSecondsRealtime(1.0f);
            WildSummit.Game.Level.LevelIntro.Enabled = false;            // WS004 has no intro anyway; keep the next start plain
            yield return StartLevel("WS004");                            // leave mid-pan
            EnsureRunning();
            float end = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < end && _gc.IntroPlaying) yield return null;
            Assert.IsFalse(_gc.IntroPlaying, "no cutscene state left over");
            Assert.IsFalse(_root.Input.Suspended, "input handed back");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(_gc.Overlays.ResultsOpen, "stale WS003 results never pop up over WS004");
            Assert.AreEqual("WS004", _gc.Level.LevelId);
            Vector3 before = Motor.transform.position;
            yield return MoveTo(-10f, 6f, 1f, timeout: 6f);
            Assert.Greater(Vector3.Distance(before, Motor.transform.position), 2f, "Rowan moves in WS004");
        }
    }
}
