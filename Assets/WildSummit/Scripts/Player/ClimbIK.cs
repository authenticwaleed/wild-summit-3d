using UnityEngine;
using WildSummit.Core;

namespace WildSummit.Player
{
    /// <summary>Analytic two-bone IK (shoulder→elbow→wrist, hip→knee→ankle) applied on top of the animated pose.</summary>
    public static class TwoBoneIK
    {
        public static void Solve(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole, float weight)
        {
            if (weight <= 0f || a == null || b == null || c == null) return;
            Vector3 aPos = a.position, bPos = b.position, cPos = c.position;
            float lab = (bPos - aPos).magnitude, lbc = (cPos - bPos).magnitude;
            Vector3 toT = target - aPos;
            float lat = Mathf.Clamp(toT.magnitude, 1e-3f, lab + lbc - 1e-3f);
            Vector3 dir = toT.sqrMagnitude > 1e-8f ? toT.normalized : (cPos - aPos).normalized;
            Vector3 poleDir = Vector3.ProjectOnPlane(pole - aPos, dir);
            if (poleDir.sqrMagnitude < 1e-6f) poleDir = Vector3.ProjectOnPlane(bPos - aPos, dir);
            poleDir.Normalize();
            float cosA = Mathf.Clamp((lab * lab + lat * lat - lbc * lbc) / (2f * lab * lat), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            Vector3 elbow = aPos + (dir * Mathf.Cos(angA) + poleDir * Mathf.Sin(angA)) * lab;

            Quaternion qa = Quaternion.FromToRotation(bPos - aPos, elbow - aPos) * a.rotation;
            a.rotation = Quaternion.Slerp(a.rotation, qa, weight);
            bPos = b.position; cPos = c.position;
            Vector3 wrist = aPos + dir * lat;
            Quaternion qb = Quaternion.FromToRotation(cPos - bPos, wrist - bPos) * b.rotation;
            b.rotation = Quaternion.Slerp(b.rotation, qb, weight);
        }
    }

    /// <summary>
    /// Climbing presentation (phase 2, D-58): while climbing, Rowan's hands and feet are planted on the wall and stay
    /// put in world space while the body moves; when a limb drifts too far from its comfortable spot it reaches to a
    /// new hold on a short arc (one hand and one foot at a time, alternating). During a mantle both hands grip the
    /// ledge. Low stamina adds a tremble. Visual only: the motor's collision-tested climbing is unchanged.
    /// Runs in LateUpdate after the Animator.
    /// </summary>
    public sealed class ClimbIK : MonoBehaviour
    {
        [Tooltip("Hands rest this far above the chest contact point.")] public float handHeight = 0.42f;
        public float handSpread = 0.24f;
        public float footDrop = 1.0f;
        public float footSpread = 0.17f;
        public float handStepDistance = 0.3f;
        public float footStepDistance = 0.34f;
        public float stepTime = 0.17f;
        public float blendSpeed = 7f;
        [Tooltip("Visual shift of the body toward the wall while climbing (the capsule keeps its collision standoff).")]
        public float bodyToWall = 0.12f;

        private PlayerMotor _motor;
        private Transform _root;
        private Limb _lh, _rh, _lf, _rf;
        private Transform _hips;
        private float _w;
        private int _climbMask, _blockMask;
        private Vector3 _lastBody;

        /// <summary>Current IK weight (0..1); for tests/diagnostics.</summary>
        public float Weight => _w;
        public Transform LeftHand => _lh?.Tip;
        public Transform RightHand => _rh?.Tip;
        public Transform LeftFoot => _lf?.Tip;

        private sealed class Limb
        {
            public Transform Root, Mid, Tip;
            public Vector3 Planted, From, To;
            public bool HasPlant, Stepping;
            public float StepT;
            public bool IsHand; public float Side;
        }

        public void Bind(PlayerMotor motor)
        {
            _motor = motor;
            _root = transform;
            _lh = Find("LeftUpperArm", "LeftLowerArm", "LeftHand", true, -1f);
            _rh = Find("RightUpperArm", "RightLowerArm", "RightHand", true, 1f);
            _lf = Find("LeftUpperLeg", "LeftLowerLeg", "LeftFoot", false, -1f);
            _rf = Find("RightUpperLeg", "RightLowerLeg", "RightFoot", false, 1f);
            _hips = Deep(_root, "Hips");
            int climb = LayerMask.NameToLayer(Ids.Layers.Climbable);
            int player = LayerMask.NameToLayer(Ids.Layers.Player);
            _climbMask = climb >= 0 ? 1 << climb : 0;
            _blockMask = ~0; if (player >= 0) _blockMask &= ~(1 << player); _blockMask &= ~(1 << 2);
        }

        private Limb Find(string a, string b, string c, bool hand, float side)
        {
            Transform ta = Deep(_root, a), tb = Deep(_root, b), tc = Deep(_root, c);
            return ta && tb && tc ? new Limb { Root = ta, Mid = tb, Tip = tc, IsHand = hand, Side = side } : null;
        }

        private static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform ch in t) { var r = Deep(ch, name); if (r) return r; }
            return null;
        }

        private void LateUpdate()
        {
            if (_motor == null || _lh == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0f);
            var state = _motor.State;
            bool climbing = state == MotorState.Climbing, mantling = state == MotorState.Mantling;
            _w = Mathf.MoveTowards(_w, climbing || mantling ? 1f : 0f, dt * blendSpeed);
            if (_w <= 0.001f) { ResetPlants(); return; }

            Vector3 n = Vector3.ProjectOnPlane(_motor.WallNormal, Vector3.up);
            if (n.sqrMagnitude < 1e-4f) n = -_motor.transform.forward;
            n.Normalize();
            Vector3 facing = -n, up = Vector3.up, right = Vector3.Cross(up, facing).normalized;
            Vector3 body = _motor.transform.position;
            Vector3 chest = body + up * (_motor.Tuning != null ? _motor.Tuning.controllerHeight * _motor.Tuning.chestHeightFraction : 1.3f);
            Vector3 motion = body - _lastBody; _lastBody = body;
            if (_hips != null && climbing) _hips.position += facing * (bodyToWall * _w);   // hug the wall (before the limbs solve)

            float tremble = climbing && _motor.Vitals != null && _motor.Vitals.StaminaLow ? 0.012f : 0f;
            if (climbing)
            {
                UpdateLimb(_lh, chest + up * handHeight + right * (handSpread * _lh.Side), n, motion, handStepDistance, _rh, dt);
                UpdateLimb(_rh, chest + up * handHeight + right * (handSpread * _rh.Side), n, motion, handStepDistance, _lh, dt);
                UpdateLimb(_lf, chest - up * footDrop + right * (footSpread * _lf.Side), n, motion, footStepDistance, _rf, dt);
                UpdateLimb(_rf, chest - up * footDrop + right * (footSpread * _rf.Side), n, motion, footStepDistance, _lf, dt);
            }
            else
            {
                // mantle: hands grip the ledge edge between the start and the landing spot
                Vector3 back = Vector3.ProjectOnPlane(_motor.MantleFrom - _motor.MantleTo, up);
                Vector3 edgeDir = back.sqrMagnitude > 1e-4f ? back.normalized : n;
                Vector3 edge = _motor.MantleTo + edgeDir * 0.25f + up * 0.02f;
                foreach (var h in new[] { _lh, _rh }) { h.Planted = edge + right * (0.26f * h.Side); h.HasPlant = true; h.Stepping = false; }
            }

            float handW = climbing ? _w : _w * Mathf.Clamp01(1.6f - _motor.MantleProgress * 1.8f);   // release the ledge as he stands
            Solve(_lh, chest, right, n, up, handW, tremble, 0f);
            Solve(_rh, chest, right, n, up, handW, tremble, 1.7f);
            if (climbing)
            {
                Solve(_lf, chest, right, n, up, _w, 0f, 0f);
                Solve(_rf, chest, right, n, up, _w, 0f, 0f);
            }
        }

        private void UpdateLimb(Limb l, Vector3 ideal, Vector3 n, Vector3 motion, float stepDist, Limb partner, float dt)
        {
            if (l == null) return;
            Vector3 wallPoint = ProjectToWall(ideal, n);
            if (!l.HasPlant) { l.Planted = wallPoint; l.HasPlant = true; return; }
            if (l.Stepping)
            {
                l.StepT = Mathf.Min(1f, l.StepT + dt / stepTime);
                float k = Mathf.SmoothStep(0f, 1f, l.StepT);
                l.Planted = Vector3.Lerp(l.From, l.To, k) + n * (0.08f * Mathf.Sin(Mathf.PI * k));   // arc away from the wall
                if (l.StepT >= 1f) { l.Stepping = false; l.Planted = l.To; }
                return;
            }
            bool partnerBusy = partner != null && partner.Stepping;
            if (!partnerBusy && Vector3.Distance(l.Planted, wallPoint) > stepDist)
            {
                Vector3 lead = Vector3.ProjectOnPlane(motion, n);
                l.From = l.Planted;
                l.To = ProjectToWall(ideal + (lead.sqrMagnitude > 1e-6f ? lead.normalized * stepDist * 0.4f : Vector3.zero), n);
                l.Stepping = true; l.StepT = 0f;
            }
        }

        private Vector3 ProjectToWall(Vector3 p, Vector3 n)
        {
            if (Physics.Raycast(p + n * 0.7f, -n, out var hit, 1.4f, _climbMask | _blockMask, QueryTriggerInteraction.Ignore))
                return hit.point + hit.normal * 0.03f;
            return p - n * 0.3f;
        }

        private void Solve(Limb l, Vector3 chest, Vector3 right, Vector3 n, Vector3 up, float w, float tremble, float seed)
        {
            if (l == null || !l.HasPlant || w <= 0f) return;
            Vector3 target = l.Planted;
            if (tremble > 0f)
                target += (right * (Mathf.PerlinNoise(Time.time * 9f, seed) - 0.5f) + up * (Mathf.PerlinNoise(seed, Time.time * 9f) - 0.5f)) * (tremble * 2f);
            Vector3 pole = l.IsHand
                ? chest + right * (0.55f * l.Side) - up * 0.25f + n * 0.3f   // elbows out and back from the wall
                : chest - up * 0.7f + right * (0.45f * l.Side) + n * 0.25f;  // knees out
            TwoBoneIK.Solve(l.Root, l.Mid, l.Tip, target, pole, w);
            // feet: toes into the wall (hands keep the animated grip pose at the end of the IK chain)
            if (!l.IsHand) l.Tip.rotation = Quaternion.Slerp(l.Tip.rotation, Quaternion.LookRotation(-n, up), w);
        }

        private void ResetPlants()
        {
            foreach (var l in new[] { _lh, _rh, _lf, _rf }) if (l != null) { l.HasPlant = false; l.Stepping = false; }
            if (_motor != null) _lastBody = _motor.transform.position;
        }
    }
}
