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
    /// DEVELOPMENT BUILDS ONLY (excluded from release by the #if): plays New Expedition → WS001 → WS002 → WS003 by input,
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
                    return !string.IsNullOrEmpty(intent.Call<string>("getStringExtra", "ws_autoplay"));
            }
            catch (Exception e) { Debug.LogWarning($"{Tag} intent check failed: {e.Message}"); return false; }
#else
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
            yield return new WaitForSecondsRealtime(1f);
            Debug.Log($"{Tag} main menu reached after {Time.realtimeSinceStartup - t0:0.0}s; starting New Expedition");
            _root.NewExpedition();

            yield return Level("WS001", RouteWS001());
            if (!_failed) yield return Next("WS002");
            if (!_failed) yield return Level("WS002", RouteWS002());
            if (!_failed) yield return Next("WS003");
            if (!_failed) yield return Level("WS003", RouteWS003());
            Debug.Log(_failed ? $"{Tag} RESULT FAIL" : $"{Tag} RESULT PASS | {string.Join(" | ", _summary)}");
        }

        // ------------------------------------------------------------------ routes (mirror RouteBotTests)
        private IEnumerable<IEnumerator> RouteWS001()
        {
            yield return MoveTo(-6f, 0f, -1.7f);
            yield return Interact(new Vector3(-6f, 0.85f, -3f));
            yield return Do(() => _gc.Overlays.CloseNote());
            yield return MoveTo(2.5f, 0f, 12.2f);
            yield return Interact(new Vector3(2.5f, 0.25f, 13f));
            yield return MoveTo(-2.5f, 0f, 14.2f);
            yield return Interact(new Vector3(-2.5f, 0.25f, 15f));
            yield return MoveTo(0f, 0f, 21.2f);
            yield return Mantle(new Vector3(0f, 0.8f, 23f), 1.15f);
            yield return MoveTo(0f, 1.2f, 29.2f);
            yield return Climb(new Vector3(0f, 2.9f, 31f), 3.6f);
            yield return MoveTo(0f, 3.7f, 45.6f);
            yield return Interact(new Vector3(0f, 4.76f, 46.8f));
            yield return Expect(() => _gc.Level.Inventory.HasTool(Ids.Tools.Receiver), "receiver recovered");
            yield return MoveTo(1.0f, 3.7f, 49f);
            yield return MoveTo(0f, 3.7f, 54f);
            yield return MoveTo(0f, 3.7f, 58f);
        }

        private IEnumerable<IEnumerator> RouteWS002()
        {
            yield return MoveTo(0f, 0f, 6f);
            yield return MoveTo(1.5f, 0f, 10f);
            yield return MoveTo(2.5f, 0f, 13.5f);
            yield return MoveTo(6f, 0f, 13.5f);
            yield return MoveTo(7f, 0f, 18f);
            yield return MoveTo(10f, 0f, 23f);
            yield return MoveTo(14f, 0f, 23f);
            yield return MoveTo(10f, 0f, 25.2f);
            yield return Interact(new Vector3(10f, 0.25f, 26f));
            yield return MoveTo(15f, 0f, 27.2f);
            yield return Mantle(new Vector3(15f, 0.8f, 29f), 1.15f);
            yield return MoveTo(15f, 1.2f, 44f);
            yield return MoveTo(15f, 1.2f, 47.2f);
            yield return Mantle(new Vector3(15f, 2.0f, 49f), 2.35f);
            yield return MoveTo(15f, 2.4f, 59.5f);
            yield return MoveTo(15f, 0f, 62.5f, timeout: 8f);
            yield return MoveTo(-10f, 0f, 65.2f);
            yield return Climb(new Vector3(-10f, 1.6f, 67f), 3.4f);
            yield return MoveTo(-10f, 3.5f, 71f);
            yield return MoveTo(-10f, 3.5f, 73.6f);
            yield return MoveTo(-10f, 3.5f, 75.2f);
        }

        private IEnumerable<IEnumerator> RouteWS003()
        {
            yield return MoveTo(3f, 0f, 5.2f);
            yield return Interact(new Vector3(3f, 0.25f, 6f));
            yield return MoveTo(0f, 0f, 13.2f);
            yield return Climb(new Vector3(0f, 1.6f, 15f), 3.9f);
            yield return Rest();
            yield return MoveTo(8f, 4f, 21.2f);
            yield return Climb(new Vector3(8f, 5.6f, 23f), 8.9f);
            yield return MoveTo(0f, 9f, 27f);
            yield return MoveTo(0f, 9f, 29.2f);
            yield return Rest();
            yield return Climb(new Vector3(0f, 10.6f, 31f), 13.9f);
            yield return MoveTo(0f, 14f, 35.6f);
            yield return MoveTo(0f, 14f, 37.3f);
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
            Vector3 d = point - Motor.CameraPivot.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = levelPitch ? 0f : -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            _bot.Look = new Vector2(Mathf.DeltaAngle(Motor.transform.eulerAngles.y, yaw), Motor.Pitch - pitch);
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
                LookAt(new Vector3(target.x, Motor.CameraPivot.position.y, target.z), true);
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
            if (Motor.transform.position.y < minY) Fail($"mantle to {minY} failed (state {Motor.State})");
        }

        private IEnumerator Climb(Vector3 wall, float minY, float timeout = 25f)
        {
            yield return Face(wall);
            _bot.Grab = true; yield return null;
            if (Motor.State != MotorState.Climbing) { Fail("grab failed at " + wall); yield break; }
            _bot.Move = Vector2.up;
            float end = Time.time + timeout;
            while (Time.time < end && !(Motor.State == MotorState.Grounded && Motor.transform.position.y >= minY))
            {
                if (Motor.State == MotorState.Airborne) { Fail($"fell while climbing (stamina {Motor.Vitals.Stamina:0})"); yield break; }
                yield return null;
            }
            _bot.Move = Vector2.zero; _bot.Grab = false;
            yield return null;
            if (Motor.transform.position.y < minY) Fail($"climb to {minY} failed (state {Motor.State})");
        }

        private IEnumerator Rest() { float end = Time.time + 15f; while (Time.time < end && Motor.Vitals.Stamina < 95f) yield return null; }
    }
}
#endif
