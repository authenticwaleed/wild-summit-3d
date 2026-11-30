using System;
using UnityEngine;
using WildSummit.Climbing;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.Core.Input;

namespace WildSummit.Player
{
    public enum MotorState { Grounded, Airborne, Climbing, Mantling, Incapacitated, Respawning }

    /// <summary>
    /// CharacterController with explicit states (master §6, Guide §6.1–6.2). Pivot is at the feet. All timing uses the
    /// pausable game clock; no Rigidbody player motion.
    /// View modes (D-57): first person (body yaw = view yaw, camera at the eye pivot) or third person (independent
    /// camera yaw/pitch on <see cref="CameraTarget"/>; movement is camera-relative and the body turns toward it).
    /// Climbing, mantling, stamina and damage are identical in both modes.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;

        private PlayerTuning _t;
        private IClock _clock;
        private InputHub _input;
        private PlayerVitals _vitals;
        private CharacterController _cc;
        private int _climbMask, _blockMask;

        private Vector3 _velocity;
        private float _pitch;
        private float _camYaw, _yawVel;           // third person: camera yaw independent of the body
        private Transform _camTarget;
        private float _lastGroundedAt = -10f, _jumpQueuedAt = -10f, _grabCooldownUntil;
        private bool _jumpedSinceGrounded;
        private float _maxFallSpeed;

        // climbing
        private Vector3 _wallNormal;
        private ClimbSurface _surface;
        private bool _attaching;
        private float _attachT;
        private Vector3 _attachFrom, _attachTo;

        // mantling
        private Vector3 _mantleFrom, _mantleMid, _mantleTo;
        private float _mantleT;

        public MotorState State { get; private set; } = MotorState.Airborne;
        public bool Sprinting { get; private set; }
        public bool IsInitialized => _t != null;
        public ClimbSurface CurrentSurface => State == MotorState.Climbing ? _surface : null;
        public float Pitch => _pitch;
        public Transform CameraPivot => cameraPivot;
        public PlayerVitals Vitals => _vitals;
        public Vector3 Velocity => _velocity;
        public float ChestHeight => _t.controllerHeight * _t.chestHeightFraction;

        // ---- view mode (D-57)
        public bool ThirdPerson { get; private set; }
        public bool Crouching { get; private set; }
        /// <summary>Climb stick input this frame (x = sideways, y = up), zero when not climbing (animation).</summary>
        public Vector2 ClimbInput { get; private set; }
        /// <summary>Yaw the player is looking along (camera yaw in third person, body yaw in first person).</summary>
        public float ViewYaw => ThirdPerson ? _camYaw : transform.eulerAngles.y;
        /// <summary>Third-person camera follow target (shoulder height; rotation = camera yaw/pitch).</summary>
        public Transform CameraTarget => _camTarget;
        /// <summary>Origin for interaction/aim: chest in third person, eye in first person.</summary>
        public Vector3 AimOrigin => ThirdPerson || cameraPivot == null ? transform.position + Vector3.up * (CurrentHeight * _t.chestHeightFraction) : cameraPivot.position;
        public Vector3 AimForward => Quaternion.Euler(_pitch, ViewYaw, 0f) * Vector3.forward;
        private float CurrentHeight => Crouching ? _t.crouchHeight : _t.controllerHeight;

        // ---- climbing presentation (IK / camera, phase 2)
        /// <summary>Normal of the wall being climbed (valid while Climbing).</summary>
        public Vector3 WallNormal => _wallNormal;
        /// <summary>Yaw that faces the climbed wall.</summary>
        public float WallFacingYaw { get { var f = Vector3.ProjectOnPlane(-_wallNormal, Vector3.up); return f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : transform.eulerAngles.y; } }
        public Vector3 MantleFrom => _mantleFrom;
        public Vector3 MantleTo => _mantleTo;
        /// <summary>0..1 progress of the current mantle.</summary>
        public float MantleProgress => _mantleT;
        public PlayerTuning Tuning => _t;
        /// <summary>Unscaled time of the last camera-look input (for auto-recentre).</summary>
        public float LastLookInputTime { get; private set; } = -10f;

        /// <summary>Third person: ease the camera yaw toward <paramref name="targetYaw"/> (degrees per call max).</summary>
        public void SetCameraYawTowards(float targetYaw, float maxDelta)
        {
            if (!ThirdPerson) return;
            _camYaw = Mathf.Repeat(Mathf.MoveTowardsAngle(_camYaw, targetYaw, maxDelta), 360f);
        }

        /// <summary>Extra drain/recovery multipliers from hazards/temperature (1 = none). Set by gameplay systems.</summary>
        public float ExtraDrainMultiplier { get; set; } = 1f;
        public float ExtraRecoveryMultiplier { get; set; } = 1f;
        public bool Resting { get; set; }

        public event Action<float, float> Landed;          // landing speed, damage applied
        public event Action Grabbed;
        public event Action Jumped;
        public event Action<bool> Released;                // true = forced (stamina)
        public event Action MantleStarted;
        public event Action MantleFinished;
        public event Action Teleported;

        public void Initialize(PlayerTuning tuning, IClock clock, InputHub input, PlayerVitals vitals)
        {
            _t = tuning; _clock = clock; _input = input; _vitals = vitals;
            _cc = GetComponent<CharacterController>();
            _cc.height = _t.controllerHeight;
            _cc.radius = _t.controllerRadius;
            _cc.center = new Vector3(0f, _t.controllerHeight * 0.5f, 0f);
            _cc.stepOffset = 0.3f;
            _cc.slopeLimit = 45f;
            _cc.skinWidth = Mathf.Max(0.01f, _t.controllerRadius * 0.1f);

            if (cameraPivot == null)
            {
                var pivot = new GameObject("CameraPivot").transform;
                pivot.SetParent(transform, false);
                cameraPivot = pivot;
            }
            cameraPivot.localPosition = new Vector3(0f, _t.eyeHeight, 0f);
            if (_camTarget == null)
            {
                _camTarget = new GameObject("CameraTarget").transform;
                _camTarget.SetParent(transform, false);
                _camTarget.localPosition = new Vector3(0f, _t.tpTargetHeight, 0f);
            }
            _camYaw = transform.eulerAngles.y;

            int climbLayer = LayerMask.NameToLayer(Ids.Layers.Climbable);
            int playerLayer = LayerMask.NameToLayer(Ids.Layers.Player);
            _climbMask = climbLayer >= 0 ? 1 << climbLayer : 0;
            _blockMask = ~0;
            if (playerLayer >= 0) { _blockMask &= ~(1 << playerLayer); gameObject.layer = playerLayer; }
            _blockMask &= ~(1 << 2);              // Ignore Raycast
            int ui = LayerMask.NameToLayer("UI"); if (ui >= 0) _blockMask &= ~(1 << ui);
            _blockMask &= ~_climbMask;            // climbable is tested separately (first-hit rule uses both)

            _vitals.Exhausted += OnExhausted;
            State = MotorState.Airborne;
        }

        private void OnDestroy() { if (_vitals != null) _vitals.Exhausted -= OnExhausted; }

        private void OnExhausted()
        {
            if (State != MotorState.Climbing) return;
            _input?.ForceReleaseGrab();
            Release(forced: true);
        }

        // ------------------------------------------------------------------ public control
        public void Teleport(Vector3 feet, float yaw)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            if (Crouching) SetCrouch(false);
            _cc.enabled = true;
            _pitch = ThirdPerson ? 10f : 0f; _camYaw = yaw; _yawVel = 0f; ApplyPitch();
            _velocity = Vector3.zero; _maxFallSpeed = 0f; _attaching = false; _surface = null;
            State = MotorState.Airborne;
            Teleported?.Invoke();
        }

        public void SetIncapacitated(bool on)
        {
            if (on) { if (State == MotorState.Mantling) _cc.enabled = true; State = MotorState.Incapacitated; _velocity = Vector3.zero; }
            else if (State == MotorState.Incapacitated) State = MotorState.Airborne;
        }

        public void ForceRelease() { if (State == MotorState.Climbing) Release(forced: true); }

        /// <summary>Switch first/third person, keeping the view direction continuous.</summary>
        public void SetViewMode(bool thirdPerson)
        {
            if (_t == null || thirdPerson == ThirdPerson) return;
            if (thirdPerson)
            {
                _camYaw = transform.eulerAngles.y;
                _pitch = Mathf.Clamp(_pitch, _t.tpPitchMin, _t.tpPitchMax);
            }
            else
            {
                if (State != MotorState.Climbing && State != MotorState.Mantling) transform.rotation = Quaternion.Euler(0f, _camYaw, 0f);
                _pitch = Mathf.Clamp(_pitch, _t.pitchMin, _t.pitchMax);
            }
            ThirdPerson = thirdPerson;
            ApplyPitch();
        }

        // ------------------------------------------------------------------ frame
        private void Update()
        {
            if (_t == null) return;
            float dt = _clock.DeltaTime;
            if (dt <= 0f) return;
            var f = _input.Current;
            if (State != MotorState.Incapacitated && State != MotorState.Respawning) ApplyLook(f.Look);
            if (f.JumpPressed) _jumpQueuedAt = _clock.Time;
            if (State != MotorState.Climbing) ClimbInput = Vector2.zero;

            switch (State)
            {
                case MotorState.Grounded: UpdateGrounded(f, dt); break;
                case MotorState.Airborne: UpdateAirborne(f, dt); break;
                case MotorState.Climbing: UpdateClimbing(f, dt); break;
                case MotorState.Mantling: UpdateMantling(dt); break;
            }
            TickVitals(dt);
        }

        private void ApplyLook(Vector2 look)
        {
            if (look.sqrMagnitude <= 0f) return;
            LastLookInputTime = Time.unscaledTime;
            if (ThirdPerson)
            {
                // camera orbits independently of the body (simultaneous move + look)
                _camYaw = Mathf.Repeat(_camYaw + look.x, 360f);
                _pitch = Mathf.Clamp(_pitch - look.y, _t.tpPitchMin, _t.tpPitchMax);
            }
            else
            {
                transform.Rotate(0f, look.x, 0f, Space.Self);
                _pitch = Mathf.Clamp(_pitch - look.y, _t.pitchMin, _t.pitchMax);
            }
            ApplyPitch();
        }

        private void ApplyPitch() { if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f); }

        private void LateUpdate()
        {
            if (_t == null || _camTarget == null) return;
            if (!ThirdPerson) _camYaw = transform.eulerAngles.y;
            float h = Crouching ? _t.tpTargetHeight - (_t.controllerHeight - _t.crouchHeight) : _t.tpTargetHeight;
            float k = 1f - Mathf.Exp(-12f * Mathf.Max(Time.deltaTime, 0f));
            _camTarget.localPosition = Vector3.Lerp(_camTarget.localPosition, new Vector3(0f, h, 0f), k);
            _camTarget.rotation = Quaternion.Euler(_pitch, _camYaw, 0f);
        }

        /// <summary>Stick → world direction: camera-relative in third person, body-relative in first person.</summary>
        private Vector3 WishDir(Vector2 move)
        {
            if (ThirdPerson) return Vector3.ClampMagnitude(Quaternion.Euler(0f, _camYaw, 0f) * new Vector3(move.x, 0f, move.y), 1f);
            return Vector3.ClampMagnitude(transform.right * move.x + transform.forward * move.y, 1f);
        }

        /// <summary>Third person: smoothly turn the body toward a world direction.</summary>
        private void FaceDirection(Vector3 dir, float smoothTime, float dt)
        {
            if (!ThirdPerson) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0025f) return;
            float target = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float y = Mathf.SmoothDampAngle(transform.eulerAngles.y, target, ref _yawVel, smoothTime, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Euler(0f, y, 0f);
        }

        // ------------------------------------------------------------------ crouch
        private void SetCrouch(bool on)
        {
            Crouching = on;
            float h = on ? _t.crouchHeight : _t.controllerHeight;
            _cc.height = h;
            _cc.center = new Vector3(0f, h * 0.5f, 0f);
            if (cameraPivot) cameraPivot.localPosition = new Vector3(0f, on ? _t.crouchEyeHeight : _t.eyeHeight, 0f);
        }

        /// <summary>Stand up if there is headroom; returns false (still crouched) under a low ceiling.</summary>
        private bool TryStand()
        {
            if (!Crouching) return true;
            float r = _cc.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (r + 0.05f);
            Vector3 top = transform.position + Vector3.up * (_t.controllerHeight - r);
            if (Physics.CheckCapsule(bottom, top, r, _blockMask | _climbMask, QueryTriggerInteraction.Ignore)) return false;
            SetCrouch(false);
            return true;
        }

        private void UpdateGrounded(in PlayerInputFrame f, float dt)
        {
            if (f.CrouchPressed) { if (Crouching) TryStand(); else SetCrouch(true); }
            if (f.GrabPressed && (TryStartGroundMantle() || TryGrab())) return;

            Vector3 wish = WishDir(f.Move);
            bool moving = wish.sqrMagnitude > 0.01f;
            bool sprintDir = ThirdPerson ? wish.magnitude > 0.3f : f.Move.y > 0.1f;   // third person: sprint in any direction (body faces it)
            Sprinting = f.SprintHeld && !Crouching && sprintDir && _vitals.Stamina > 0f && moving;
            float speed = Crouching ? _t.walkSpeed * _t.crouchSpeedMultiplier : Sprinting ? _t.sprintSpeed : _t.walkSpeed;
            _velocity.x = wish.x * speed; _velocity.z = wish.z * speed;
            if (moving) FaceDirection(wish, _t.tpTurnSmoothTime, dt);

            if (_clock.Time - _jumpQueuedAt <= _t.jumpBuffer && Crouching)
            {
                _jumpQueuedAt = -10f;   // jump while crouched = stand up (PUBG-style)
                TryStand();
            }
            if (_clock.Time - _jumpQueuedAt <= _t.jumpBuffer)
            {
                _jumpQueuedAt = -10f; _jumpedSinceGrounded = true;
                _velocity.y = _t.JumpVelocity; Jumped?.Invoke();
                State = MotorState.Airborne; _maxFallSpeed = 0f;
                Move(dt);
                return;
            }

            // Keep grounded on slopes/steps. The downward press is at least the skin width so ground contact
            // registers at any frame rate (a pure velocity*dt press fails at high fps).
            _velocity.y = -2f;
            float press = Mathf.Max(2f * dt, _cc.skinWidth + 0.02f);
            _cc.Move(new Vector3(_velocity.x * dt, -press, _velocity.z * dt));
            if (!_cc.isGrounded && !SnapToGround())
            {
                State = MotorState.Airborne; _lastGroundedAt = _clock.Time; _jumpedSinceGrounded = false;
                _velocity.y = 0f; _maxFallSpeed = 0f;
            }
        }

        private void UpdateAirborne(in PlayerInputFrame f, float dt)
        {
            Sprinting = false;
            if (f.GrabHeld && _clock.Time >= _grabCooldownUntil && TryGrab()) return;

            // coyote jump
            if (!_jumpedSinceGrounded && _clock.Time - _jumpQueuedAt <= _t.jumpBuffer && _clock.Time - _lastGroundedAt <= _t.coyoteTime)
            {
                _jumpQueuedAt = -10f; _jumpedSinceGrounded = true; _velocity.y = _t.JumpVelocity; Jumped?.Invoke();
            }

            if (Crouching) TryStand();
            Vector3 wish = WishDir(f.Move) * _t.walkSpeed;
            if (wish.sqrMagnitude > 0.01f) FaceDirection(wish, _t.tpAirTurnSmoothTime, dt);
            float accel = 10f * _t.airControl * dt;
            _velocity.x = Mathf.MoveTowards(_velocity.x, wish.x, accel);
            _velocity.z = Mathf.MoveTowards(_velocity.z, wish.z, accel);
            _velocity.y = Mathf.Max(_velocity.y + _t.gravity * dt, -_t.terminalFallSpeed);
            if (-_velocity.y > _maxFallSpeed) _maxFallSpeed = -_velocity.y;

            float impactSpeed = -_velocity.y;
            var flags = Move(dt);
            if ((flags & CollisionFlags.Above) != 0 && _velocity.y > 0f) _velocity.y = 0f;
            if (_cc.isGrounded && _velocity.y <= 0f)
            {
                float dmg = _vitals.ApplyFallDamage(Mathf.Max(0f, impactSpeed));
                State = MotorState.Grounded; _velocity.y = -2f; _jumpedSinceGrounded = false;
                Landed?.Invoke(Mathf.Max(0f, impactSpeed), dmg);
            }
        }

        private CollisionFlags Move(float dt) => _cc.enabled ? _cc.Move(_velocity * dt) : CollisionFlags.None;

        /// <summary>Walking off a small step or down a slope: snap to ground within step offset instead of going airborne.</summary>
        private bool SnapToGround()
        {
            float r = _cc.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (r + 0.05f);
            if (!Physics.SphereCast(origin, r, Vector3.down, out var hit, _cc.stepOffset + 0.1f, _blockMask | _climbMask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.7f) return false;
            _cc.Move(Vector3.down * (hit.distance + 0.01f));
            return true;
        }

        // ------------------------------------------------------------------ climbing
        private bool TryGrab()
        {
            if (_vitals.Stamina < _t.minGrabStamina || _clock.Time < _grabCooldownUntil || cameraPivot == null) return false;
            if (Crouching && !TryStand()) return false;
            if (!FindGrab(out var hit)) return false;

            Vector3 target = WallPose(hit.Point, hit.Normal);
            if ((target - transform.position).magnitude > _t.reach + 0.6f) return false;   // anti-teleport
            if (!ClimbQuery.CapsuleFits(target, _t.controllerHeight * 0.9f, _t.controllerRadius * 0.85f, _blockMask | _climbMask)) return false;

            State = MotorState.Climbing;
            _wallNormal = hit.Normal; _surface = hit.Surface;
            _attaching = true; _attachT = 0f; _attachFrom = transform.position; _attachTo = target;
            _velocity = Vector3.zero; Sprinting = false;
            Grabbed?.Invoke();
            return true;
        }

        /// <summary>
        /// First person: along the crosshair from the eye (unchanged). Third person: from the chest along the camera
        /// direction (downward pitch limited so it still meets walls), then along the body's facing. Same 1.5 m reach.
        /// </summary>
        private bool FindGrab(out GrabHit hit)
        {
            if (!ThirdPerson)
                return ClimbQuery.TryFindGrab(cameraPivot.position, cameraPivot.forward, _t.reach, _t.grabSphereRadius,
                                              _climbMask, _blockMask, _t.minWallAngle, _t.maxWallAngle, out hit);
            Vector3 chest = transform.position + Vector3.up * ChestHeight;
            Vector3 camDir = Quaternion.Euler(Mathf.Clamp(_pitch, -60f, 15f), _camYaw, 0f) * Vector3.forward;
            if (ClimbQuery.TryFindGrab(chest, camDir, _t.reach, _t.grabSphereRadius, _climbMask, _blockMask, _t.minWallAngle, _t.maxWallAngle, out hit)) return true;
            return ClimbQuery.TryFindGrab(chest, transform.forward, _t.reach, _t.grabSphereRadius, _climbMask, _blockMask, _t.minWallAngle, _t.maxWallAngle, out hit);
        }

        /// <summary>Feet position that puts the hands (chest) at <paramref name="point"/> with the body clear of the wall.</summary>
        private Vector3 WallPose(Vector3 point, Vector3 normal)
        {
            Vector3 flat = Vector3.ProjectOnPlane(normal, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) flat = normal;
            return point + flat.normalized * (_t.controllerRadius + _t.wallStandoff) - Vector3.up * ChestHeight;
        }

        private void UpdateClimbing(in PlayerInputFrame f, float dt)
        {
            if (!f.GrabHeld) { Release(forced: false); return; }
            if (f.JumpPressed) { _jumpQueuedAt = -10f; Release(forced: false); return; }

            FaceDirection(-_wallNormal, 0.06f, dt);   // third person: body faces the wall while climbing
            if (_attaching)
            {
                _attachT = Mathf.Min(1f, _attachT + dt / Mathf.Max(0.01f, _t.attachDuration));
                Vector3 p = Vector3.Lerp(_attachFrom, _attachTo, Mathf.SmoothStep(0f, 1f, _attachT));
                _cc.Move(p - transform.position);
                if (_attachT >= 1f) _attaching = false;
                return;
            }

            Vector2 m = f.Move;
            if (_surface != null && _surface.VerticalOnly) m.x = 0f;
            ClimbInput = m;
            if (m.sqrMagnitude < 0.0025f) return;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, _wallNormal).normalized;
            Vector3 right = Vector3.Cross(up, -_wallNormal).normalized;
            float step = _t.climbSpeed * dt;

            if (TryClimbStep((right * m.x + up * m.y) * step)) return;
            // Edge reached: try a mantle when pushing up, then slide along the remaining axis.
            if (m.y > 0.1f && TryStartWallMantle()) return;
            if (Mathf.Abs(m.x) > 0.05f) TryClimbStep(right * (m.x * step));
            if (Mathf.Abs(m.y) > 0.05f) TryClimbStep(up * (m.y * step));
        }

        private bool TryClimbStep(Vector3 delta)
        {
            Vector3 candidateChest = transform.position + delta + Vector3.up * ChestHeight;
            float probe = _t.controllerRadius + _t.wallStandoff + 0.6f;
            if (!ClimbQuery.ProbeWall(candidateChest - _wallNormal * 0.05f + _wallNormal * 0.3f, -_wallNormal, probe + 0.3f,
                                      _climbMask, _blockMask, _t.minWallAngle, _t.maxWallAngle, out var hit)) return false;

            Vector3 target = WallPose(hit.Point, hit.Normal);
            Vector3 move = target - transform.position;
            if (move.magnitude > delta.magnitude + 0.25f) return false;   // bounded velocity: no snapping across gaps
            var flags = _cc.Move(move);
            _wallNormal = Vector3.Slerp(_wallNormal, hit.Normal, 0.5f).normalized;
            if (hit.Surface != null) _surface = hit.Surface;

            if (delta.y < 0f && (flags & CollisionFlags.Below) != 0)
            {
                // Climbed down onto the ground: step off the wall.
                State = MotorState.Grounded; _velocity = Vector3.zero; _grabCooldownUntil = _clock.Time + _t.grabCooldown;
                Released?.Invoke(false);
            }
            return true;
        }

        private void Release(bool forced)
        {
            State = MotorState.Airborne;
            _attaching = false;
            _velocity = Vector3.ProjectOnPlane(_wallNormal, Vector3.up).normalized * _t.pushOffSpeed;
            _maxFallSpeed = 0f; _jumpedSinceGrounded = true;
            _grabCooldownUntil = _clock.Time + _t.grabCooldown;
            _surface = null;
            Released?.Invoke(forced);
        }

        // ------------------------------------------------------------------ mantling
        private bool TryStartWallMantle()
        {
            Vector3 chest = transform.position + Vector3.up * ChestHeight;
            if (!ClimbQuery.TryFindLedge(chest, -_wallNormal, _t.controllerRadius + _t.mantleForward, chest.y,
                                         -0.6f, _t.mantleMaxHeight, _t.controllerHeight, _t.controllerRadius, _blockMask | _climbMask, out var feet))
                return false;
            StartMantle(feet);
            return true;
        }

        private bool TryStartGroundMantle()
        {
            if (cameraPivot == null) return false;
            if (!ThirdPerson) return TryGroundMantleAlong(cameraPivot.forward);
            // third person: the camera's direction first, then the body's facing
            return TryGroundMantleAlong(Quaternion.Euler(0f, _camYaw, 0f) * Vector3.forward) || TryGroundMantleAlong(transform.forward);
        }

        private bool TryGroundMantleAlong(Vector3 dir)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(dir, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) return false;
            fwd.Normalize();
            if (Crouching && !TryStand()) return false;
            Vector3 waist = transform.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(waist, fwd, out var wall, _t.reach, _blockMask | _climbMask, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(wall.normal.y) > 0.3f || Vector3.Dot(fwd, -wall.normal) < 0.5f) return false;
            if (!ClimbQuery.TryFindLedge(wall.point, fwd, 0.35f, transform.position.y, 0.35f, _t.groundMantleMaxHeight,
                                         _t.controllerHeight, _t.controllerRadius, _blockMask | _climbMask, out var feet))
                return false;
            StartMantle(feet);
            return true;
        }

        private void StartMantle(Vector3 feet)
        {
            State = MotorState.Mantling;
            _cc.enabled = false;
            _mantleFrom = transform.position;
            _mantleTo = feet + Vector3.up * 0.05f;
            _mantleMid = new Vector3(_mantleFrom.x, _mantleTo.y + 0.1f, _mantleFrom.z);
            _mantleT = 0f; _velocity = Vector3.zero; _attaching = false; Sprinting = false;
            MantleStarted?.Invoke();
        }

        private void UpdateMantling(float dt)
        {
            _mantleT = Mathf.Min(1f, _mantleT + dt / Mathf.Max(0.05f, _t.mantleDuration));
            transform.position = _mantleT < 0.5f
                ? Vector3.Lerp(_mantleFrom, _mantleMid, Mathf.SmoothStep(0f, 1f, _mantleT * 2f))
                : Vector3.Lerp(_mantleMid, _mantleTo, Mathf.SmoothStep(0f, 1f, (_mantleT - 0.5f) * 2f));
            if (_mantleT < 1f) return;
            _cc.enabled = true;
            State = MotorState.Grounded; _velocity = new Vector3(0f, -2f, 0f);
            _grabCooldownUntil = _clock.Time + _t.grabCooldown; _surface = null;
            MantleFinished?.Invoke();
        }

        // ------------------------------------------------------------------ vitals
        private void TickVitals(float dt)
        {
            if (State == MotorState.Mantling || State == MotorState.Incapacitated || State == MotorState.Respawning) return;
            var ctx = new VitalsContext
            {
                Climbing = State == MotorState.Climbing,
                Sprinting = Sprinting && State == MotorState.Grounded,
                Grounded = State == MotorState.Grounded,
                Resting = Resting,
                SurfaceDrainMultiplier = _surface != null ? _surface.DrainMultiplier : 1f,
                ExtraDrainMultiplier = ExtraDrainMultiplier,
                ExtraRecoveryMultiplier = ExtraRecoveryMultiplier,
            };
            _vitals.Tick(dt, ctx);
        }
    }
}
