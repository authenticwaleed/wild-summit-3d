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
        public string LastStepSurface { get; private set; }
        private bool _leftFoot;
        private AudioClip _lastStep;
        private readonly System.Collections.Generic.Dictionary<Collider, string> _surfaceCache = new System.Collections.Generic.Dictionary<Collider, string>();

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
            _surfaceCache.Clear();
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

            float speed = h / dt;
            if (_motor.State == MotorState.Grounded && speed > 0.6f)
            {
                // D-77: steps follow the gait: slow creeping = short, soft steps; walking = normal; running = long, heavier steps
                float pace = Mathf.InverseLerp(0.6f, 4.2f, speed);
                _stride += h;
                float stride = _motor.Sprinting ? 0.92f : Mathf.Lerp(0.48f, 0.68f, pace);
                if (_stride >= stride)
                {
                    _stride = 0f;
                    string surf = SurfaceUnder();
                    var clips = surf == "rock" ? _set.stepRock : surf == "grass" ? _set.stepGrass : surf == "wood" && _set.stepWood != null && _set.stepWood.Length > 0 ? _set.stepWood : _set.stepSand;
                    float vol = _motor.Sprinting ? 0.72f : Mathf.Lerp(0.32f, 0.55f, pace);
                    _leftFoot = !_leftFoot;
                    float pitch = (_leftFoot ? 1.025f : 0.975f) * (_motor.Sprinting ? 0.96f : 1f);   // left/right feet sound a little different
                    PlayStep(clips, vol, pitch);
                    LastStepSurface = surf;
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
            if (!Physics.Raycast(_motor.transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return _surface;
            if (!_surfaceCache.TryGetValue(hit.collider, out var s)) _surfaceCache[hit.collider] = s = Classify(hit.collider);
            return s ?? _surface;
        }

        /// <summary>Surface from what the collider is (names come from the level layouts): wood, rock, sand, grass, or null = chapter default.</summary>
        public static string Classify(Collider c)
        {
            if (c.GetComponentInParent<ClimbSurface>() != null) return "rock";
            for (var t = c.transform; t != null; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.StartsWith("__")) break;
                if (Has(n, "bridge", "deck", "plank", "board", "dock", "pier", "raft", "crate", "log", "wood")) return "wood";
                if (Has(n, "rock", "stone", "boulder", "cliff", "ledge", "step", "shelf", "slab", "wall", "face", "overlook", "pillar", "ruin", "cave")) return "rock";
                if (Has(n, "sand", "beach", "shore", "dune")) return "sand";
                if (Has(n, "grass", "meadow", "moss", "fern", "jungle", "trail", "clearing")) return "grass";
            }
            return null;
        }

        private static bool Has(string n, params string[] words) { foreach (var w in words) if (n.Contains(w)) return true; return false; }

        /// <summary>A step clip that is never the same as the last one, at the given pitch (+ a little random variation).</summary>
        private void PlayStep(AudioClip[] clips, float volume, float pitch)
        {
            if (clips == null || clips.Length == 0 || _set == null) return;
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && clips[i] == _lastStep) i = (i + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
            _lastStep = clips[i];
            var s = _sfx[_next++ % _sfx.Length];
            s.pitch = pitch * (1f + Random.Range(-0.04f, 0.04f));
            s.PlayOneShot(clips[i], volume * Random.Range(0.9f, 1f) * _master * _sfxVol);
        }

        private void LateUpdate()
        {
            // follow the active camera so future positional sounds are heard from the player's point of view
            var cam = Camera.main;
            if (_listener != null && cam != null) _listener.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
        }
    }
}
