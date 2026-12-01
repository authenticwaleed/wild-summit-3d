using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace WildSummit.Player
{
    /// <summary>
    /// Android Back / Escape detection from the raw input event stream (KI-014). On a phone the keyboard device only
    /// exists after the first Back press, and that press's down/up arrive in the same frame as the device itself, so
    /// frame-based checks (wasPressed/ReleasedThisFrame) never saw it: the first Back press after launch was lost.
    /// Watching events catches every press, including the first, and fires once per press (on key down).
    /// </summary>
    public static class BackButton
    {
        private static bool _subscribed, _down, _pending;

        /// <summary>Starts listening (idempotent). Called by the composition root at startup.</summary>
        public static void Initialize()
        {
            if (_subscribed) return;
            InputSystem.onEvent += OnEvent;
            _subscribed = true;
        }

        /// <summary>True once per Back/Escape press since the last call.</summary>
        public static bool ConsumePressed()
        {
            bool p = _pending;
            _pending = false;
            return p;
        }

        private static void OnEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!(device is Keyboard kb)) return;
            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;
            if (!kb.escapeKey.ReadValueFromEvent(eventPtr, out float v)) return;
            bool down = v > 0.5f;
            if (Debug.isDebugBuild) Debug.Log($"[WS-INPUT] back/escape event down={down} (was {_down})");
            if (down && !_down) _pending = true;
            _down = down;
        }
    }
}
