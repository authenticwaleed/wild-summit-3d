using UnityEngine;
using UnityEngine.EventSystems;
using WildSummit.Core.Input;

namespace WildSummit.UI
{
    /// <summary>
    /// Dynamic virtual stick: the first finger that touches the area owns it until release (pointer ownership, master §5).
    /// </summary>
    public sealed class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        public RectTransform Base;
        public float RadiusPixels = 120f;   // in reference units, scaled by canvas
        private int _pointer = int.MinValue;
        private Vector2 _origin;
        public Vector2 Value { get; private set; }

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointer != int.MinValue) return;
            _pointer = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out _origin);
            if (Base) { Base.anchoredPosition = _origin; Base.gameObject.SetActive(true); }
            UpdateValue(e);
        }

        public void OnDrag(PointerEventData e) { if (e.pointerId == _pointer) UpdateValue(e); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == _pointer) Release(); }

        private void UpdateValue(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            Vector2 d = Vector2.ClampMagnitude(p - _origin, RadiusPixels);
            Value = d / RadiusPixels;
            if (Knob) Knob.anchoredPosition = _origin + d;
        }

        public void Release()
        {
            _pointer = int.MinValue; Value = Vector2.zero;
            if (Knob && Base) Knob.anchoredPosition = Base.anchoredPosition;
            if (Base) Base.gameObject.SetActive(false);
            if (Knob) Knob.anchoredPosition = Base ? Base.anchoredPosition : Vector2.zero;
        }

        private void OnDisable() => Release();
    }

    /// <summary>Drag-to-look area. Accumulates degrees from the owning finger's drag (normalized to the 1920-wide reference).</summary>
    public sealed class LookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float DegreesPerReferencePixel = 0.16f;
        public float Sensitivity = 1f;
        public bool InvertY;
        private int _pointer = int.MinValue;
        private Vector2 _accum;

        public void OnPointerDown(PointerEventData e) { if (_pointer == int.MinValue) _pointer = e.pointerId; }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == _pointer) _pointer = int.MinValue; }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != _pointer) return;
            float scale = UiKit.Reference.x / Mathf.Max(1f, Screen.width);
            Vector2 d = e.delta * (scale * DegreesPerReferencePixel * Sensitivity);
            if (InvertY) d.y = -d.y;
            _accum += d;
        }

        public Vector2 Consume() { var v = _accum; _accum = Vector2.zero; return v; }
        public void Release() { _pointer = int.MinValue; _accum = Vector2.zero; }
        private void OnDisable() => Release();
    }

    /// <summary>Touch button with hold state and press edge; owned by one finger at a time.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private int _pointer = int.MinValue;
        private bool _edge;
        public bool Held => _pointer != int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointer != int.MinValue) return;
            _pointer = e.pointerId; _edge = true;
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == _pointer) _pointer = int.MinValue; }
        public bool ConsumePress() { bool v = _edge; _edge = false; return v; }
        public void Release() { _pointer = int.MinValue; _edge = false; }
        private void OnDisable() => Release();
    }

    /// <summary>Feeds the on-screen controls into the InputHub (Core). Cleared on pause/focus loss/scene unload.</summary>
    public sealed class TouchInputSource : IInputSource
    {
        public VirtualStick Stick;
        public LookArea Look;
        public HoldButton Grab, Jump, Use, Sprint, Pause, Inventory;
        public HoldButton[] Slots = new HoldButton[4];

        public void Sample(ref RawInput raw)
        {
            if (Stick) raw.Move += Stick.Value;
            if (Look) raw.Look += Look.Consume();
            if (Grab) { raw.GrabDown |= Grab.Held; raw.GrabPressedEdge |= Grab.ConsumePress(); }
            if (Jump) raw.JumpPressed |= Jump.ConsumePress();
            if (Use) raw.InteractPressed |= Use.ConsumePress();
            if (Sprint) raw.SprintDown |= Sprint.Held;
            if (Pause) raw.PausePressed |= Pause.ConsumePress();
            if (Inventory) raw.InventoryPressed |= Inventory.ConsumePress();
            for (int i = 0; i < Slots.Length; i++) if (Slots[i] && Slots[i].ConsumePress()) raw.UseSlot = i;
        }

        public void ResetAll()
        {
            if (Stick) Stick.Release();
            if (Look) Look.Release();
            foreach (var b in new[] { Grab, Jump, Use, Sprint, Pause, Inventory }) if (b) b.Release();
            foreach (var s in Slots) if (s) s.Release();
        }
    }
}
