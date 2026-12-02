using UnityEngine;
using UnityEngine.Rendering;

namespace WildSummit.Player
{
    /// <summary>
    /// Drives Rowan's full-body Animator from <see cref="PlayerMotor"/> (D-57): locomotion speed (idle/walk/run/sprint),
    /// crouch, jump/fall/land, directional climbing and mantle. Measures real displacement (not intended velocity), so
    /// walking into a wall shows idle. Visual only; gameplay stays in the motor.
    /// </summary>
    public sealed class ThirdPersonAnimator : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("Smoothing for the Speed parameter (seconds).")]
        public float speedDamp = 0.08f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        public const float SprintClipSpeed = 5.0f;   // RowanRigBuilder: sprint clip threshold
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int ClimbingId = Animator.StringToHash("Climbing");
        private static readonly int ClimbXId = Animator.StringToHash("ClimbX");
        private static readonly int ClimbYId = Animator.StringToHash("ClimbY");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        private static readonly int MantleId = Animator.StringToHash("Mantle");

        private PlayerMotor _motor;
        private Vector3 _last;
        private bool _hasLast;
        private Renderer[] _renderers;

        /// <summary>Last horizontal speed fed to the Animator (m/s); for tests/diagnostics.</summary>
        public float CurrentSpeed { get; private set; }

        public void Bind(PlayerMotor motor)
        {
            Unbind();
            _motor = motor;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (_motor == null) return;
            GetComponent<ClimbIK>()?.Bind(_motor);
            _motor.Jumped += OnJumped;
            _motor.MantleStarted += OnMantle;
            _hasLast = false;
        }

        private void Unbind()
        {
            if (_motor == null) return;
            _motor.Jumped -= OnJumped;
            _motor.MantleStarted -= OnMantle;
            _motor = null;
        }

        private void OnDestroy() => Unbind();

        private void OnJumped() { if (animator) animator.SetTrigger(JumpId); }
        private void OnMantle() { if (animator) animator.SetTrigger(MantleId); }

        /// <summary>First person: keep only the body's shadow (the camera sits inside the head).</summary>
        public void SetFirstPerson(bool firstPerson)
        {
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _renderers) if (r) r.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        private void Update()
        {
            if (_motor == null || animator == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = _motor.transform.position;
            Vector3 v = _hasLast ? (p - _last) / dt : Vector3.zero;
            _last = p; _hasLast = true;
            if (v.sqrMagnitude > 900f) v = Vector3.zero;   // teleport / respawn

            var state = _motor.State;
            float h = state == MotorState.Grounded ? new Vector2(v.x, v.z).magnitude : 0f;
            CurrentSpeed = h;
            animator.SetFloat(SpeedId, h, speedDamp, dt);
            // the sprint clip was authored for 5 m/s (blend threshold): above that, play it faster so the feet keep up (no sliding)
            float rate = state == MotorState.Grounded && !_motor.Crouching && h > SprintClipSpeed ? Mathf.Min(1.3f, h / SprintClipSpeed) : 1f;
            animator.speed = Mathf.MoveTowards(animator.speed, rate, dt * 2f);
            animator.SetBool(GroundedId, state == MotorState.Grounded || state == MotorState.Incapacitated || state == MotorState.Respawning);
            animator.SetBool(ClimbingId, state == MotorState.Climbing);
            animator.SetFloat(ClimbXId, _motor.ClimbInput.x, 0.08f, dt);
            animator.SetFloat(ClimbYId, _motor.ClimbInput.y, 0.08f, dt);
            animator.SetBool(CrouchId, _motor.Crouching);
        }
    }
}
