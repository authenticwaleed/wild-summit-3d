using UnityEngine;
using WildSummit.Climbing;
using WildSummit.Core.Data;
using WildSummit.Core.Definitions;
using WildSummit.Player;
using WildSummit.UI;

namespace WildSummit.Game
{
    /// <summary>
    /// Persistent audio (D-52), owned by GameRoot: looping music (ducked in gameplay, keeps playing while paused),
    /// per-chapter ambience, surface-aware footsteps (sand / grass / rock), jump, land, grab, climbing grips, pickups,
    /// checkpoints, level complete and UI clicks. Volumes follow SettingsData (master × music / sfx).
    /// Owns the game's ONLY AudioListener (scene cameras have none) and moves it with the active camera, so there is
    /// always exactly one listener (no Unity listener warnings across Boot → menu → gameplay).
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private AudioSet _set;
        private AudioSource _music, _ambient;
        private readonly AudioSource[] _sfx = new AudioSource[6];
        private int _next;
        private float _master = 1f, _musicVol = 0.8f, _sfxVol = 1f, _duck = 1f, _duckTarget = 1f, _ambientGain = 0.55f;
        private PlayerMotor _motor;
        private Vector3 _lastPos;
        private float _stride, _climbAccum;
        private string _surface = "sand";
        private AudioListener _listener;

        public bool Ready => _set != null;
        public float MusicSourceVolume => _music != null ? _music.volume : 0f;   // tests/diagnostics
        public int StepsPlayed { get; private set; }   // test/diagnostic counter

        public void Init(AudioSet set, SettingsData settings)
        {
            _set = set;
            _music = NewSource("Music", true); _music.ignoreListenerPause = true; _music.priority = 0;
            _ambient = NewSource("Ambient", true); _ambient.priority = 32;
            for (int i = 0; i < _sfx.Length; i++) _sfx[i] = NewSource("Sfx" + i, false);
            var lgo = new GameObject("Listener"); lgo.transform.SetParent(transform, false);
            _listener = lgo.AddComponent<AudioListener>();
            if (settings != null) ApplySettings(settings); else UpdateVolumes();
            if (_set != null && _set.music != null) { _music.clip = _set.music; _music.Play(); }
            UiKit.ButtonClicked += OnUiClick;
        }

        private AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            return s;
        }

        private void OnDestroy()
        {
            UiKit.ButtonClicked -= OnUiClick;
            Unbind();
        }

        public void ApplySettings(SettingsData s)
        {
            _master = Mathf.Clamp01(s.masterVolume);
            _musicVol = s.musicOn ? Mathf.Clamp01(s.musicVolume) : 0f;   // quick mute / Settings On-Off
            _sfxVol = s.soundOn ? Mathf.Clamp01(s.sfxVolume) : 0f;
            UpdateVolumes();
        }

        private void UpdateVolumes()
        {
            if (_music) _music.volume = 0.5f * _master * _musicVol * _duck;
            if (_ambient) _ambient.volume = _ambientGain * _master * _sfxVol;
        }

        // ------------------------------------------------------------------ scene state
        public void EnterMenu()
        {
            Unbind();
            _duckTarget = 1f;
            SetAmbient(_set != null ? _set.ambientOcean : null, 0.35f);   // waves under the beach menu backdrop
            AudioListener.pause = false;
        }

        /// <summary>Gameplay: duck the music, pick ambience + default footstep surface from the chapter.</summary>
        public void EnterLevel(string chapterId)
        {
            bool beach = string.IsNullOrEmpty(chapterId) || chapterId.StartsWith("tutorial");
            _surface = beach ? "sand" : "grass";
            _duckTarget = 0.6f;
            SetAmbient(_set == null ? null : beach ? _set.ambientOcean : _set.ambientJungle, 0.55f);
        }

        private void SetAmbient(AudioClip clip, float gain)
        {
            _ambientGain = gain;
            UpdateVolumes();
            if (_ambient == null || _ambient.clip == clip) return;
            _ambient.clip = clip;
            if (clip != null) _ambient.Play(); else _ambient.Stop();
        }

        public void SetPaused(bool paused) => AudioListener.pause = paused;   // music ignores the listener pause

        public void Bind(PlayerMotor motor)
        {
            Unbind();
            _motor = motor;
            if (_motor == null) return;
            _motor.Jumped += OnJumped; _motor.Landed += OnLanded; _motor.Grabbed += OnGrabbed; _motor.MantleStarted += OnMantle;
            _lastPos = _motor.transform.position;
        }

        public void Unbind()
        {
            if (_motor == null) return;
            _motor.Jumped -= OnJumped; _motor.Landed -= OnLanded; _motor.Grabbed -= OnGrabbed; _motor.MantleStarted -= OnMantle;
            _motor = null;
        }

        // ------------------------------------------------------------------ one-shots
        public void Play(AudioClip clip, float volume = 1f, float pitchVariance = 0.04f)
        {
            if (clip == null || _set == null) return;
            var s = _sfx[_next++ % _sfx.Length];
            s.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
            s.PlayOneShot(clip, volume * _master * _sfxVol);
        }

        private void PlayRandom(AudioClip[] clips, float volume, float pitchVariance = 0.06f)
        {
            if (clips == null || clips.Length == 0) return;
            Play(clips[Random.Range(0, clips.Length)], volume, pitchVariance);
        }

        public void PlayPickup() => Play(_set != null ? _set.pickup : null, 0.7f, 0.02f);
        public void PlayCheckpoint() => Play(_set != null ? _set.checkpoint : null, 0.7f, 0f);
        public void PlayComplete() => Play(_set != null ? _set.complete : null, 0.85f, 0f);
        public void PlayTrapCreak() => Play(_set != null ? _set.trapCreak : null, 0.9f, 0.03f);
        public void PlayTrapRumble() => Play(_set != null ? _set.trapRumble : null, 0.9f, 0f);
        public void PlayTrapRockfall() => Play(_set != null ? _set.trapRockfall : null, 1f, 0.05f);
        /// <summary>Results star chime, rising per star (D-67).</summary>
        public void PlayStar(int index) => Play(_set != null && _set.stars != null && _set.stars.Length > 0 ? _set.stars[Mathf.Clamp(index, 0, _set.stars.Length - 1)] : null, 0.85f, 0f);
        private void OnUiClick() => Play(_set != null ? _set.uiClick : null, 0.5f, 0.03f);
        private void OnJumped() => Play(_set.jump, 0.55f, 0.06f);
        private void OnGrabbed() => PlayRandom(_set.grab, 0.75f);
        private void OnMantle() => PlayRandom(_set.grab, 0.6f);
        private void OnLanded(float speed, float damage)
        {
            if (speed < 3.5f) return;
            Play(_set.land, Mathf.Clamp01(0.25f + speed / 14f) * (damage > 0f ? 1f : 0.8f), 0.05f);
            _stride = 0f;
        }

        // ------------------------------------------------------------------ continuous: footsteps, climbing grips, ducking
        private void Update()
        {
            if (Mathf.Abs(_duck - _duckTarget) > 0.001f) { _duck = Mathf.MoveTowards(_duck, _duckTarget, Time.unscaledDeltaTime * 0.5f); UpdateVolumes(); }
            if (_motor == null || _set == null || AudioListener.pause) return;

            Vector3 p = _motor.transform.position, d = p - _lastPos;
            _lastPos = p;
            if (d.sqrMagnitude > 4f) return;                 // teleport / respawn
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float h = new Vector2(d.x, d.z).magnitude;

            if (_motor.State == MotorState.Grounded && h / dt > 0.6f)
            {
                _stride += h;
                float stride = _motor.Sprinting ? 0.85f : 0.62f;
                if (_stride >= stride)
                {
                    _stride = 0f;
                    string surf = SurfaceUnder();
                    PlayRandom(surf == "rock" ? _set.stepRock : surf == "grass" ? _set.stepGrass : _set.stepSand, _motor.Sprinting ? 0.7f : 0.5f, 0.08f);
                    StepsPlayed++;
                }
            }
            else if (_motor.State != MotorState.Grounded) _stride = 0.45f;   // first step comes quickly after landing

            if (_motor.State == MotorState.Climbing)
            {
                _climbAccum += d.magnitude;
                if (_climbAccum > 0.45f) { _climbAccum = 0f; PlayRandom(_set.grab, 0.35f, 0.1f); }
            }
            else _climbAccum = 0f;
        }

        private string SurfaceUnder()
        {
            if (Physics.Raycast(_motor.transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponent<ClimbSurface>() != null) return "rock";
            return _surface;
        }

        private void LateUpdate()
        {
            // follow the active camera so future positional sounds are heard from the player's point of view
            var cam = Camera.main;
            if (_listener != null && cam != null) _listener.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
        }
    }
}
