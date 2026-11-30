using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Input
{
    /// <summary>One frame of player intent. Look is in degrees (yaw, pitch), already sensitivity-scaled.</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;          // -1..1 (x = strafe, y = forward)
        public Vector2 Look;          // degrees this frame
        public bool GrabHeld;         // resolved hold state (toggle mode already applied)
        public bool GrabPressed;      // grab became held this frame
        public bool GrabReleased;     // grab stopped being held this frame
        public bool JumpPressed;
        public bool InteractPressed;
        public bool SprintHeld;
        public bool PausePressed;
        public bool InventoryPressed;
        public bool CrouchPressed;    // toggle crouch (D-57)
        public int UseSlot;           // -1 = none, 0..3 quick slots
    }

    /// <summary>Raw device state sampled from one source. Buttons report "is down" and "went down since last sample".</summary>
    public struct RawInput
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool GrabDown, GrabPressedEdge, JumpPressed, InteractPressed, SprintDown, PausePressed, InventoryPressed, CrouchPressed;
        public int UseSlot;
    }

    /// <summary>A device adapter (keyboard/mouse, touch, scripted bot). Implementations live outside Core.</summary>
    public interface IInputSource
    {
        void Sample(ref RawInput raw);   // merge this source's state into raw (OR buttons, add vectors)
        void ResetAll();                 // clear held state (pause, focus loss, scene unload)
    }

    public enum GrabMode { Hold, Toggle }

    /// <summary>
    /// Merges all sources once per frame into a single <see cref="PlayerInputFrame"/> (Guide §6, master §5).
    /// Owns grab hold/toggle resolution so gameplay never sees device details.
    /// </summary>
    public sealed class InputHub
    {
        private readonly List<IInputSource> _sources = new List<IInputSource>();
        private bool _toggleLatched;
        private bool _prevGrabHeld;
        private bool _suspended;

        public GrabMode GrabMode { get; set; } = GrabMode.Hold;
        public PlayerInputFrame Current { get; private set; }

        public void Add(IInputSource source) { if (source != null && !_sources.Contains(source)) _sources.Add(source); }
        public void Remove(IInputSource source) => _sources.Remove(source);

        /// <summary>While suspended (pause, menus, transitions) gameplay sees neutral input except Pause.</summary>
        public bool Suspended
        {
            get => _suspended;
            set { if (value && !_suspended) ResetAll(); _suspended = value; }
        }

        public void Tick()
        {
            var raw = new RawInput { UseSlot = -1 };
            for (int i = 0; i < _sources.Count; i++) _sources[i].Sample(ref raw);

            var f = new PlayerInputFrame { UseSlot = -1, PausePressed = raw.PausePressed };
            if (!_suspended)
            {
                f.Move = Vector2.ClampMagnitude(raw.Move, 1f);
                f.Look = raw.Look;
                f.JumpPressed = raw.JumpPressed;
                f.InteractPressed = raw.InteractPressed;
                f.SprintHeld = raw.SprintDown;
                f.InventoryPressed = raw.InventoryPressed;
                f.CrouchPressed = raw.CrouchPressed;
                f.UseSlot = raw.UseSlot;

                bool held;
                if (GrabMode == GrabMode.Hold) held = raw.GrabDown;
                else
                {
                    if (raw.GrabPressedEdge) _toggleLatched = !_toggleLatched;
                    held = _toggleLatched;
                }
                f.GrabHeld = held;
                f.GrabPressed = held && !_prevGrabHeld;
                f.GrabReleased = !held && _prevGrabHeld;
                _prevGrabHeld = held;
            }
            Current = f;
        }

        /// <summary>Called by gameplay when the grip is lost for game reasons (stamina 0) so toggle mode re-arms.</summary>
        public void ForceReleaseGrab() { _toggleLatched = false; }

        public void ResetAll()
        {
            for (int i = 0; i < _sources.Count; i++) _sources[i].ResetAll();
            _toggleLatched = false;
            _prevGrabHeld = false;
            Current = new PlayerInputFrame { UseSlot = -1 };
        }
    }

    /// <summary>Scripted source for tests and route bots. Set fields each frame; edges are consumed on sample.</summary>
    public sealed class ScriptedInputSource : IInputSource
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Grab;
        public bool Sprint;
        private bool _jump, _interact, _pause, _inventory, _grabEdge, _crouch;
        private int _useSlot = -1;
        private bool _prevGrab;

        public void PressJump() => _jump = true;
        public void PressInteract() => _interact = true;
        public void PressPause() => _pause = true;
        public void PressInventory() => _inventory = true;
        public void PressCrouch() => _crouch = true;
        public void UseSlot(int slot) => _useSlot = slot;

        public void Sample(ref RawInput raw)
        {
            raw.Move += Move;
            raw.Look += Look;
            if (Grab && !_prevGrab) _grabEdge = true;
            _prevGrab = Grab;
            raw.GrabDown |= Grab;
            raw.GrabPressedEdge |= _grabEdge;
            raw.SprintDown |= Sprint;
            raw.JumpPressed |= _jump;
            raw.InteractPressed |= _interact;
            raw.PausePressed |= _pause;
            raw.InventoryPressed |= _inventory;
            raw.CrouchPressed |= _crouch;
            if (_useSlot >= 0) raw.UseSlot = _useSlot;
            _jump = _interact = _pause = _inventory = _grabEdge = _crouch = false;
            _useSlot = -1;
            Look = Vector2.zero; // look is a per-frame delta
        }

        public void ResetAll()
        {
            Move = Look = Vector2.zero;
            Grab = Sprint = false;
            _jump = _interact = _pause = _inventory = _grabEdge = _prevGrab = _crouch = false;
            _useSlot = -1;
        }
    }
}
