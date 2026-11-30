using UnityEngine;
using UnityEngine.InputSystem;
using WildSummit.Core.Input;

namespace WildSummit.Player
{
    /// <summary>
    /// Keyboard + mouse debug mapping for editor testing (master §5). Also carries the Android back button,
    /// which the Input System reports as the Escape key → Pause.
    /// WASD/arrows move · mouse look (cursor locked) · LMB or F grab · Space jump · E use · Shift run · Esc/P pause · Tab/I inventory · 1–4 slots.
    /// </summary>
    public sealed class KeyboardMouseSource : IInputSource
    {
        public float DegreesPerPixel = 0.12f;
        public float Sensitivity = 1f;
        public bool InvertY;
        public bool MouseEnabled = true;

        public void Sample(ref RawInput raw)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 m = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) m.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) m.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) m.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) m.x -= 1f;
                raw.Move += m;
                raw.GrabDown |= kb.fKey.isPressed;
                raw.GrabPressedEdge |= kb.fKey.wasPressedThisFrame;
                raw.JumpPressed |= kb.spaceKey.wasPressedThisFrame;
                raw.InteractPressed |= kb.eKey.wasPressedThisFrame;
                raw.SprintDown |= kb.leftShiftKey.isPressed;
                // Escape fires on RELEASE (Android Back semantics). On Android the keyboard device is created by the first
                // Back press, which swallowed that press's down edge (emulator test 2026-11-30); the up edge still arrives.
                raw.PausePressed |= kb.escapeKey.wasReleasedThisFrame || kb.pKey.wasPressedThisFrame;
                raw.InventoryPressed |= kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame;
                raw.CrouchPressed |= kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame;
                if (kb.digit1Key.wasPressedThisFrame) raw.UseSlot = 0;
                if (kb.digit2Key.wasPressedThisFrame) raw.UseSlot = 1;
                if (kb.digit3Key.wasPressedThisFrame) raw.UseSlot = 2;
                if (kb.digit4Key.wasPressedThisFrame) raw.UseSlot = 3;
            }

            var mouse = Mouse.current;
            if (MouseEnabled && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = mouse.delta.ReadValue() * (DegreesPerPixel * Sensitivity);
                if (InvertY) d.y = -d.y;
                raw.Look += d;
                raw.GrabDown |= mouse.leftButton.isPressed;
                raw.GrabPressedEdge |= mouse.leftButton.wasPressedThisFrame;
            }
        }

        public void ResetAll() { }
    }
}
