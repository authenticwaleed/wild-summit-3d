using System;
using UnityEngine;

namespace WildSummit.Core
{
    /// <summary>What happened, so each event gets its own feel.</summary>
    public enum HapticKind { Tick, Grab, Land, HardLanding, Hit, Warning, Collapse, Fail, Checkpoint, Star, Success }

    /// <summary>
    /// Phone vibration (D-68): short, distinct pulses for game events, switched by Settings → Vibration.
    /// In-house only (owner rule: no third-party code): Android's own Vibrator service through JNI, with amplitude control
    /// on API 26+ and the plain pattern API on older phones; Unity's built-in Handheld.Vibrate is the last fallback (and
    /// makes the build add the VIBRATE permission, a normal permission with no prompt). Does nothing in the editor.
    /// </summary>
    public static class Haptics
    {
        /// <summary>Master switch, bound to <c>SettingsData.vibration</c>.</summary>
        public static bool Enabled = true;

        /// <summary>Raised for every pulse that plays (also in the editor, where nothing vibrates); for tests and diagnostics.</summary>
        public static event Action<HapticKind> Pulsed;

        /// <summary>Pulses played since start (or the last <see cref="ResetStats"/>).</summary>
        public static int PulseCount { get; private set; }

        private const float MinGapSeconds = 0.06f;   // ignore the same pulse fired twice in one beat
        private static float _lastTime = -1f;
        private static HapticKind _lastKind;

        // waveform per kind: timings alternate off/on (ms), amplitudes 0..255 (0 = off)
        private static readonly long[][] Timings =
        {
            new long[] { 0, 12 },                          // Tick
            new long[] { 0, 18 },                          // Grab
            new long[] { 0, 24 },                          // Land
            new long[] { 0, 70 },                          // HardLanding
            new long[] { 0, 90, 50, 60 },                  // Hit
            new long[] { 0, 40, 90, 40, 90, 40 },          // Warning (rumble)
            new long[] { 0, 60, 40, 140 },                 // Collapse
            new long[] { 0, 200, 70, 120 },                // Fail
            new long[] { 0, 20, 70, 20 },                  // Checkpoint
            new long[] { 0, 26 },                          // Star
            new long[] { 0, 30, 60, 30, 60, 70 },          // Success
        };
        private static readonly int[][] Amplitudes =
        {
            new[] { 0, 60 },
            new[] { 0, 90 },
            new[] { 0, 110 },
            new[] { 0, 210 },
            new[] { 0, 255, 0, 170 },
            new[] { 0, 110, 0, 140, 0, 170 },
            new[] { 0, 160, 0, 230 },
            new[] { 0, 220, 0, 120 },
            new[] { 0, 120, 0, 140 },
            new[] { 0, 150 },
            new[] { 0, 110, 0, 160, 0, 220 },
        };

        public static int KindCount => Timings.Length;
        public static long TotalMilliseconds(HapticKind k) { long t = 0; foreach (var x in Timings[(int)k]) t += x; return t; }

        public static void Play(HapticKind kind)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (kind == _lastKind && _lastTime >= 0f && now - _lastTime < MinGapSeconds) return;
            _lastKind = kind; _lastTime = now;
            PulseCount++;
            Pulsed?.Invoke(kind);
#if UNITY_ANDROID && !UNITY_EDITOR
            Android.Vibrate(Timings[(int)kind], Amplitudes[(int)kind]);
#endif
        }

        public static void ResetStats() { PulseCount = 0; _lastTime = -1f; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static class Android
        {
            private static bool _init, _ok, _amp;
            private static int _sdk;
            private static AndroidJavaObject _vibrator;

            private static void Init()
            {
                _init = true;
                try
                {
                    using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = ver.GetStatic<int>("SDK_INT");
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    _ok = _vibrator != null && _vibrator.Call<bool>("hasVibrator");
                    _amp = _ok && _sdk >= 26 && _vibrator.Call<bool>("hasAmplitudeControl");
                    if (Debug.isDebugBuild) Debug.Log($"[WS-HAPTICS] vibrator={_ok} amplitude={_amp} sdk={_sdk}");
                }
                catch (Exception e) { _ok = false; Debug.LogWarning("[WS-HAPTICS] vibrator unavailable: " + e.Message); }
            }

            public static void Vibrate(long[] timings, int[] amplitudes)
            {
                if (!_init) Init();
                if (!_ok) return;
                try
                {
                    if (_sdk >= 26)
                    {
                        using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var effect = _amp
                                   ? ve.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1)
                                   : ve.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                            _vibrator.Call("vibrate", effect);
                    }
                    else _vibrator.Call("vibrate", timings, -1);
                }
                catch (Exception e)
                {
                    _ok = false;   // stop trying; fall back to the plain built-in buzz for strong events only
                    Debug.LogWarning("[WS-HAPTICS] vibrate failed, using fallback: " + e.Message);
                    Handheld.Vibrate();
                }
            }
        }
#endif
    }
}
