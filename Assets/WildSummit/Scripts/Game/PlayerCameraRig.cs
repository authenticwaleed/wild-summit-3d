using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Player;

namespace WildSummit.Game
{
    /// <summary>
    /// Player cameras (D-57), built with Cinemachine 3:
    /// - Third person (default): camera behind Rowan's right shoulder, orbiting with the camera target's yaw/pitch
    ///   (right-side drag), smooth follow damping, and obstacle avoidance so it never goes through rock walls.
    /// - First person: a virtual camera locked to the eye pivot (original view, arms visible).
    /// Switching blends smoothly. The Unity camera carries the CinemachineBrain.
    /// </summary>
    public sealed class PlayerCameraRig : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public bool ThirdPerson { get; private set; }
        public CinemachineCamera ThirdPersonCam => _tp;
        public CinemachineThirdPersonFollow Follow => _follow;

        private CinemachineBrain _brain;
        private CinemachineCamera _fp, _tp;
        private CinemachineThirdPersonFollow _follow;
        private PlayerMotor _motor;
        private GameObject _arms;
        private ThirdPersonAnimator _body;

        public static PlayerCameraRig Build(PlayerMotor motor)
        {
            var camGo = new GameObject("MainCamera", typeof(Camera)) { tag = "MainCamera" };   // AudioDirector owns the only AudioListener
            var rig = camGo.AddComponent<PlayerCameraRig>();
            rig._motor = motor;
            rig.Camera = camGo.GetComponent<Camera>();
            rig.Camera.transform.SetPositionAndRotation(motor.CameraPivot.position, motor.CameraPivot.rotation);
            rig._brain = camGo.AddComponent<CinemachineBrain>();
            rig._brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            // first person: locked to the eye pivot
            var fpGo = new GameObject("FP_VCam");
            fpGo.transform.SetParent(motor.CameraPivot, false);
            rig._fp = fpGo.AddComponent<CinemachineCamera>();
            var fpLens = LensSettings.Default; fpLens.FieldOfView = 70f; fpLens.NearClipPlane = 0.05f; fpLens.FarClipPlane = 650f;
            rig._fp.Lens = fpLens;

            // third person: over-the-shoulder follow with collision
            var tpGo = new GameObject("TP_VCam");
            rig._tp = tpGo.AddComponent<CinemachineCamera>();
            rig._tp.Target.TrackingTarget = motor.CameraTarget;
            var tpLens = LensSettings.Default; tpLens.FieldOfView = 62f; tpLens.NearClipPlane = 0.1f; tpLens.FarClipPlane = 650f;
            rig._tp.Lens = tpLens;
            rig._follow = tpGo.AddComponent<CinemachineThirdPersonFollow>();
            // framing: Rowan sits slightly left of centre and above the bottom HUD (quick slots, labels)
            rig._follow.ShoulderOffset = new Vector3(0.45f, 0.25f, 0f);
            rig._follow.VerticalArmLength = 0.4f;
            rig._follow.CameraSide = 1f;
            rig._follow.CameraDistance = 4.2f;
            rig._follow.Damping = new Vector3(0.05f, 0.25f, 0.15f);
            var avoid = rig._follow.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CollisionFilter = ObstacleMask();
            avoid.IgnoreTag = "";
            avoid.CameraRadius = 0.22f;
            avoid.DampingIntoCollision = 0.05f;
            avoid.DampingFromCollision = 0.45f;
            rig._follow.AvoidObstacles = avoid;
            var rot = tpGo.AddComponent<CinemachineRotateWithFollowTarget>();
            rot.Damping = 0f;

            motor.Teleported += rig.OnTeleported;
            return rig;
        }

        /// <summary>Everything solid except the player, triggers' layer and UI.</summary>
        public static LayerMask ObstacleMask()
        {
            int mask = ~0;
            int player = LayerMask.NameToLayer(Ids.Layers.Player); if (player >= 0) mask &= ~(1 << player);
            mask &= ~(1 << 2);   // Ignore Raycast
            int ui = LayerMask.NameToLayer("UI"); if (ui >= 0) mask &= ~(1 << ui);
            return mask;
        }

        public void Attach(GameObject firstPersonArms, ThirdPersonAnimator body) { _arms = firstPersonArms; _body = body; }

        /// <summary>Switch view. Smooth blend after the first frame of a level; instant on level start.</summary>
        public void SetThirdPerson(bool thirdPerson, bool instant = false)
        {
            ThirdPerson = thirdPerson;
            _motor.SetViewMode(thirdPerson);
            _tp.Priority = thirdPerson ? 20 : 0;
            _fp.Priority = thirdPerson ? 0 : 20;
            if (_arms) _arms.SetActive(!thirdPerson);
            if (_body) _body.SetFirstPerson(!thirdPerson);
            if (instant) { _tp.PreviousStateIsValid = false; _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f); StartCoroutine(EnableBlendNextFrames()); }
        }

        private IEnumerator EnableBlendNextFrames()
        {
            yield return null; yield return null;
            _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);
        }

        private void Update()
        {
            if (_motor == null || _follow == null || !ThirdPerson) return;
            bool climbing = _motor.State == MotorState.Climbing || _motor.State == MotorState.Mantling;
            float dt = Time.deltaTime, k = 1f - Mathf.Exp(-4f * dt);
            // pull back and up while climbing so the wall and the next holds are visible
            _follow.CameraDistance = Mathf.Lerp(_follow.CameraDistance, climbing ? 4.7f : 4.2f, k);
            _follow.VerticalArmLength = Mathf.Lerp(_follow.VerticalArmLength, climbing ? 0.55f : 0.4f, k);
            _follow.ShoulderOffset = Vector3.Lerp(_follow.ShoulderOffset, climbing ? new Vector3(0.6f, 0.25f, 0f) : new Vector3(0.45f, 0.25f, 0f), k);
            // swing the camera behind Rowan on the wall unless the player is steering it
            if (_motor.State == MotorState.Climbing && Time.unscaledTime - _motor.LastLookInputTime > 0.6f)
                _motor.SetCameraYawTowards(_motor.WallFacingYaw, 110f * dt);
        }

        // ------------------------------------------------------------------ level intro fly-over (D-59)
        /// <summary>True while an intro camera is live.</summary>
        public bool IntroPlaying { get; private set; }

        /// <summary>
        /// Flies a temporary camera along the intro keyframes, then blends back to the player camera.
        /// <paramref name="skip"/> is polled every frame; returning true ends the fly-over early (with the same blend back).
        /// </summary>
        public IEnumerator PlayIntro(WildSummit.Game.Level.LevelIntro intro, System.Func<bool> skip, float blendBack = 1.1f, float blendIn = 0f)
        {
            if (intro == null) yield break;
            IntroPlaying = true;
            var go = new GameObject("Intro_VCam");
            // live in the rig's scene: a level unloading mid-shot (quit during the outro) must not destroy the camera under us
            if (gameObject.scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(go);
            else if (gameObject.scene.IsValid() && go.scene != gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
            try
            {
                var cam = go.AddComponent<CinemachineCamera>();
                var lens = LensSettings.Default; lens.FieldOfView = 52f; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 900f;
                cam.Lens = lens;
                intro.Evaluate(0f, out var p0, out var l0);
                go.transform.SetPositionAndRotation(p0, Quaternion.LookRotation((l0 - p0).normalized, Vector3.up));
                _brain.DefaultBlend = blendIn > 0f
                    ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendIn)
                    : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
                cam.Priority = 100;
                float t = 0f, d = intro.Duration;
                while (t < d && !(skip != null && skip()))
                {
                    yield return null;
                    if (intro == null || go == null) yield break;   // the level was unloaded mid-shot: stop cleanly
                    t += Time.unscaledDeltaTime;
                    intro.Evaluate(t, out var p, out var l);
                    go.transform.SetPositionAndRotation(p, Quaternion.LookRotation((l - p).normalized, Vector3.up));
                }
                // hand back to the player camera with a smooth blend
                _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendBack);
                cam.Priority = -1;
                float end = Time.unscaledTime + blendBack + 0.05f;
                while (Time.unscaledTime < end) yield return null;
            }
            finally
            {
                if (go != null) Destroy(go);
                if (_brain != null) _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);
                IntroPlaying = false;
            }
        }

        private void OnTeleported()
        {
            // respawn/checkpoint: snap the follow camera instead of sweeping across the level
            if (_tp != null) _tp.PreviousStateIsValid = false;
        }

        private void OnDestroy() { if (_motor != null) _motor.Teleported -= OnTeleported; }
    }
}
