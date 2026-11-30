using UnityEngine;

namespace WildSummit.Player
{
    /// <summary>
    /// Rowan's first-person arms (orange sleeves, cream cuffs, dark gloves; master §6 first-person camera).
    /// Procedural pose animation driven by <see cref="PlayerMotor"/> state: idle breathing, walk/run sway, airborne lift,
    /// alternating climb reaches, a two-handed mantle push and a short reach on grab. Visual only (no gameplay effect).
    /// </summary>
    public sealed class FirstPersonArms : MonoBehaviour
    {
        public Transform armLeft;
        public Transform armRight;

        [Header("Rest pose (camera space)")]
        // hands well forward and slightly raised so the orange forearms show from the lower screen corners
        public Vector3 restLeft = new Vector3(-0.19f, -0.165f, 0.42f);
        public Vector3 restRight = new Vector3(0.19f, -0.165f, 0.42f);
        public Vector3 restEulerLeft = new Vector3(-6f, 15f, 6f);
        public Vector3 restEulerRight = new Vector3(-6f, -15f, -6f);
        [Tooltip("Higher = snappier pose changes.")]
        public float sharpness = 14f;

        private PlayerMotor _motor;
        private Vector3 _lastPos;
        private float _walkPhase, _climbPhase, _grabKick, _hidden = 1f;
        private float _mantleTime = -1f;

        public void Bind(PlayerMotor motor)
        {
            if (_motor != null) { _motor.Grabbed -= OnGrab; _motor.MantleStarted -= OnMantle; }
            _motor = motor;
            _motor.Grabbed += OnGrab;
            _motor.MantleStarted += OnMantle;
            _lastPos = motor.transform.position;
        }

        private void OnDestroy()
        {
            if (_motor == null) return;
            _motor.Grabbed -= OnGrab;
            _motor.MantleStarted -= OnMantle;
        }

        private void OnGrab() => _grabKick = 1f;
        private void OnMantle() => _mantleTime = 0f;

        private void LateUpdate()
        {
            if (_motor == null || armLeft == null || armRight == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 pos = _motor.transform.position;
            Vector3 vel = (pos - _lastPos) / dt;
            _lastPos = pos;
            if (vel.sqrMagnitude > 400f) vel = Vector3.zero;   // teleport / respawn
            float hSpeed = new Vector2(vel.x, vel.z).magnitude;
            float t = Time.time;

            Vector3 pl = restLeft, pr = restRight, el = restEulerLeft, er = restEulerRight;
            float hideTarget = 0f;

            switch (_motor.State)
            {
                case MotorState.Climbing:
                {
                    _climbPhase += (Mathf.Abs(vel.y) + hSpeed * 0.6f) * dt * 5.5f;
                    float s = Mathf.Sin(_climbPhase);
                    pl = new Vector3(-0.21f, -0.02f + s * 0.09f, 0.44f - Mathf.Max(0f, -s) * 0.06f);
                    pr = new Vector3(0.21f, -0.02f - s * 0.09f, 0.44f - Mathf.Max(0f, s) * 0.06f);
                    el = new Vector3(-48f + s * 10f, 10f, 4f);
                    er = new Vector3(-48f - s * 10f, -10f, -4f);
                    break;
                }
                case MotorState.Mantling:
                {
                    if (_mantleTime < 0f) _mantleTime = 0f;
                    _mantleTime += dt;
                    float k = Mathf.Clamp01(_mantleTime / 0.45f);
                    float y = Mathf.Lerp(-0.05f, -0.2f, k);
                    pl = new Vector3(-0.17f, y, 0.44f);
                    pr = new Vector3(0.17f, y, 0.44f);
                    el = new Vector3(Mathf.Lerp(-40f, 35f, k), 6f, 0f);
                    er = new Vector3(Mathf.Lerp(-40f, 35f, k), -6f, 0f);
                    break;
                }
                case MotorState.Airborne:
                    pl += new Vector3(-0.03f, 0.05f, 0.02f);
                    pr += new Vector3(0.03f, 0.05f, 0.02f);
                    el += new Vector3(-12f, 0f, 10f);
                    er += new Vector3(-12f, 0f, -10f);
                    break;
                case MotorState.Incapacitated:
                case MotorState.Respawning:
                    hideTarget = 1f;
                    break;
                default:   // Grounded
                {
                    _walkPhase += hSpeed * dt * 2.2f;
                    float amp = Mathf.Clamp01(hSpeed / 3.5f);
                    float sx = Mathf.Sin(_walkPhase) * 0.014f * amp;
                    float sy = -Mathf.Abs(Mathf.Cos(_walkPhase)) * 0.018f * amp;
                    float breathe = Mathf.Sin(t * 1.6f) * 0.004f;
                    pl += new Vector3(sx, sy + breathe, Mathf.Sin(_walkPhase) * 0.02f * amp);
                    pr += new Vector3(sx, -sy - 0.018f * amp + breathe, -Mathf.Sin(_walkPhase) * 0.02f * amp);
                    if (_motor.Sprinting) { pl += new Vector3(0f, -0.03f, -0.02f); pr += new Vector3(0f, -0.03f, -0.02f); }
                    break;
                }
            }
            if (_motor.State != MotorState.Mantling) _mantleTime = -1f;

            // grab reach: right hand punches forward briefly
            if (_grabKick > 0f)
            {
                pr += new Vector3(-0.02f, 0.03f, 0.08f) * _grabKick;
                pl += new Vector3(0.02f, 0.03f, 0.06f) * _grabKick;
                _grabKick = Mathf.Max(0f, _grabKick - dt * 5f);
            }

            float a = 1f - Mathf.Exp(-sharpness * dt);
            _hidden = Mathf.Lerp(_hidden, hideTarget, a * 0.6f);
            Vector3 hide = Vector3.down * 0.45f * _hidden;
            armLeft.localPosition = Vector3.Lerp(armLeft.localPosition, pl + hide, a);
            armRight.localPosition = Vector3.Lerp(armRight.localPosition, pr + hide, a);
            armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, Quaternion.Euler(el), a);
            armRight.localRotation = Quaternion.Slerp(armRight.localRotation, Quaternion.Euler(er), a);
        }
    }
}
