using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WildSummit.Core;
using WildSummit.Player;
using WildSummit.UI;

namespace WildSummit.Game
{
    /// <summary>
    /// Persistent gameplay shell (Gameplay.unity, Guide §5.2): builds the player rig, HUD and overlays once, then runs a
    /// <see cref="LevelRuntime"/> each time a level scene loads additively. Handles pause, Android back, app background.
    /// </summary>
    public sealed class GameplayController : MonoBehaviour
    {
        private GameRoot _root;
        private HudView _hud;
        private Overlays _ov;
        private PlayerMotor _motor;
        private PlayerVitals _vitals;
        private Camera _camera;
        private PlayerCameraRig _rig;
        private LevelRuntime _level;
        private Coroutine _fade;
        private string _nextLevel;
        private bool _paused;
        private bool _introPlaying, _skipIntro;

        public LevelRuntime Level => _level;
        public PlayerMotor Motor => _motor;
        public HudView Hud => _hud;
        public Overlays Overlays => _ov;
        public bool IsPaused => _paused;
        public Camera ViewCamera => _camera;
        public PlayerCameraRig CameraRig => _rig;
        /// <summary>True while the level intro fly-over runs (input locked, HUD hidden, level timer frozen).</summary>
        public bool IntroPlaying => _introPlaying;
        /// <summary>Ends the intro early (same as a tap); used by tests and autoplay.</summary>
        public void SkipIntro() { if (_introPlaying) _skipIntro = true; }

        private void Start()
        {
            _root = GameRoot.Current;
            if (_root == null) { Debug.LogError("[WS] Gameplay scene must be started from Boot (GameRoot missing)."); enabled = false; return; }
            UiKit.EnsureEventSystem();
            BuildRig();
            BuildUi();
            _root.Flow.LevelSceneLoaded += OnLevelLoaded;
            _root.SettingsChanged += ApplySettings;
            _root.AppPaused += OnAppPaused;
            ApplySettings(_root.Settings);
            if (!string.IsNullOrEmpty(_root.Flow.ActiveLevelScene) && !_root.Flow.IsLoading) OnLevelLoaded(_root.Flow.ActiveLevelScene);
        }

        private void OnDestroy()
        {
            HapticsBinding.Unbind();
            _level?.Dispose();
            if (_root == null) return;
            _root.Flow.LevelSceneLoaded -= OnLevelLoaded;
            _root.SettingsChanged -= ApplySettings;
            _root.AppPaused -= OnAppPaused;
            _root.Input.Remove(_hud?.Touch);
        }

        private void BuildRig()
        {
            var t = _root.Db.tuning;
            var go = new GameObject("Player");
            go.AddComponent<CharacterController>();
            _motor = go.AddComponent<PlayerMotor>();
            _vitals = new PlayerVitals(t);
            _motor.Initialize(t, _root.Clock, _root.Input, _vitals);
            // cameras (Cinemachine): third person behind Rowan by default, first person optional (D-57)
            _rig = PlayerCameraRig.Build(_motor);
            _camera = _rig.Camera;
            GameObject armsGo = null;
            if (_root.Db.firstPersonArms != null)
            {
                armsGo = Instantiate(_root.Db.firstPersonArms, _camera.transform, false);
                armsGo.name = "FirstPersonArms";
                armsGo.GetComponent<FirstPersonArms>()?.Bind(_motor);
            }
            ThirdPersonAnimator body = null;
            if (_root.Db.playerBody != null)
            {
                var bodyGo = Instantiate(_root.Db.playerBody, go.transform, false);
                bodyGo.name = "Body";
                body = bodyGo.GetComponent<ThirdPersonAnimator>();
                body?.Bind(_motor);
            }
            _rig.Attach(armsGo, body);
            _rig.SetThirdPerson(_root.Settings.thirdPerson, instant: true);
            _root.Audio?.Bind(_motor);
            HapticsBinding.Bind(_motor);   // D-68
        }

        private void BuildUi()
        {
            _hud = HudView.Build(_root.L);
            _root.Input.Add(_hud.Touch);
            _ov = Overlays.Build(_root.L);
            _ov.OnResume = Resume;
            _ov.OnRetry = () => { Resume(); _level?.RetryFromCheckpoint(false); };
            _ov.OnPauseSettings = () => { _ov.ShowPause(false); _ov.Settings.Open(_root.Settings); };
            _ov.OnHowToPlay = () => { if (_level != null) OpenCoach(_level.LevelId, fromPause: true); };
            _ov.Settings.OnChanged = s => _root.ApplySettings();
            _ov.Settings.OnClosed = () => { if (_paused) _ov.ShowPause(true); };
            _ov.OnQuit = () => _ov.Confirm(_root.L("ui.confirm.quit_level"), QuitToMenu);
            _ov.OnFailRetry = () => { _level?.RetryFromCheckpoint(true); _root.Input.Suspended = false; _root.State.Set(GameState.Playing); };
            _ov.OnFailQuit = QuitToMenu;
            _ov.OnNext = () =>
            {
                _ov.HideResults();
                _root.Ads?.SetBannerVisible(false);
                void Go() { if (_nextLevel != null) _root.PlayFromSelect(_nextLevel); }
                if (_root.Ads != null) _root.Ads.TryShowNextLevelInterstitial(Go); else Go();   // D-73: skippable ad before the next level
            };
            _ov.OnResultsMenu = () => { _ov.HideResults(); LeaveResults(QuitToMenu); };
            _ov.OnFailRevive = () => _root.Ads?.ShowRewarded(earned =>
            {
                if (!earned || _level == null) return;   // reward only from the SDK callback (guide §5)
                _level.RetryFromCheckpointRevived(); _root.Input.Suspended = false; _root.State.Set(GameState.Playing);
            });
            MainMenuController.WireAdSettings(_ov.Settings, _root);
            _ov.OnToggleMute = () => { _root.ToggleMute(); _ov.SetMuted(_root.Muted); };
            _ov.OnStarRevealed = i => { _root.Audio?.PlayStar(i); Haptics.Play(HapticKind.Star); };   // D-67/D-68
            _hud.OnMap = OpenMap;
            _hud.OnToggleView = ToggleView;
            _ov.SetFade(1f, _root.L("game.title"));
        }

        private void ApplySettings(Core.Data.SettingsData s)
        {
            if (_hud == null) return;
            _hud.ApplyLayout(s.leftHanded, s.buttonScale);
            _hud.Touch.Look.Sensitivity = s.lookSensitivity;
            _hud.Touch.Look.InvertY = s.invertY;
            _hud.SetSprintVisible(s.showSprintButton);
            if (_rig != null && _rig.ThirdPerson != s.thirdPerson) _rig.SetThirdPerson(s.thirdPerson);
        }

        private void OnLevelLoaded(string sceneName)
        {
            _level?.Dispose();
            _ov.CloseAll();
            _paused = false;
            var scene = SceneManager.GetSceneByName(sceneName);
            _level = new LevelRuntime(_root, this, _hud, _ov, _motor, _vitals, scene);
            _level.Begin(_root.PendingSession ?? new LevelSession { LevelId = sceneName.Substring(0, 5), Mode = LevelEntryMode.Campaign });
            var chapter = _root.Db.ChapterFor(Ids.LevelNumber(sceneName.Substring(0, 5)));
            _root.Audio?.EnterLevel(chapter != null ? chapter.id : null);
            _root.Input.ResetAll();
            _root.Input.Suspended = false;
            _root.State.Set(GameState.Playing);
            _hud.SetControlsVisible(true);
            Fade(0f, 0.6f, null);
            var intro = _level.PendingIntro;
            if (intro != null) StartCoroutine(PlayIntro(intro, sceneName.Substring(0, 5)));
            else MaybeShowCoach();
        }

        // ------------------------------------------------------------------ level intro (D-59)
        private IEnumerator PlayIntro(WildSummit.Game.Level.LevelIntro intro, string levelId)
        {
            _introPlaying = true; _skipIntro = false;
            _root.State.Set(GameState.Cutscene);
            _root.Input.Suspended = true;
            _hud.SetVisible(false);
            var chapter = _root.Db.ChapterFor(Ids.LevelNumber(levelId));
            string title = _root.L(string.IsNullOrEmpty(intro.titleKey) ? $"level.{levelId}.name" : intro.titleKey);
            string subtitle = !string.IsNullOrEmpty(intro.subtitleKey) ? _root.L(intro.subtitleKey) : chapter != null ? _root.L(chapter.displayNameKey) : null;
            var overlay = IntroOverlay.Build(title, subtitle, _root.L("ui.intro.skip"));
            try { yield return _rig.PlayIntro(intro, () => _skipIntro); }
            finally
            {
                // always hand control back, even if the level is torn down mid-intro
                if (overlay) overlay.Close();
                _hud.SetVisible(true);
                _root.Input.ResetAll();
                _root.Input.Suspended = false;
                if (_root.State.Current == GameState.Cutscene) _root.State.Set(GameState.Playing);
                _introPlaying = false;
            }
            MaybeShowCoach();   // only reached when the intro ended normally (not when the level was torn down)
        }

        // ------------------------------------------------------------------ kids' "how to play" cards + 3D arrows (D-76)
        private CoachOverlay _coach;
        public CoachOverlay Coach => _coach;
        public bool CoachOpen => _coach != null;

        private void MaybeShowCoach()
        {
            if (_level == null) return;
            string id = _level.LevelId;
            bool show = LevelCoach.Enabled && !_level.IsDaily && LevelCoach.Has(id) && !_root.Settings.coachSeen.Contains(id);
            if (show) OpenCoach(id, fromPause: false);
            else _level.ShowStartArrows();
        }

        /// <summary>Opens the cards; the game stays frozen until the last card (or Skip).</summary>
        public void OpenCoach(string id, bool fromPause)
        {
            if (_coach != null || _level == null) return;
            var cards = LevelCoach.Cards(id, _root.L, _hud);
            if (cards.Count == 0) { if (!fromPause) _level.ShowStartArrows(); return; }
            if (fromPause) _ov.ShowPause(false);
            else { Time.timeScale = 0f; _root.Clock.Pause(); _root.Input.Suspended = true; }
            _coach = CoachOverlay.Show(cards, _root.L("coach.next"), _root.L("coach.go"), _root.L("coach.skip"), _root.L("coach.step"), () =>
            {
                _coach = null;
                if (!_root.Settings.coachSeen.Contains(id)) { _root.Settings.coachSeen.Add(id); _root.ApplySettings(); }
                if (fromPause) { _ov.ShowPause(true); return; }
                if (_paused) return;   // the app was paused meanwhile: Resume() restores time
                Time.timeScale = 1f; _root.Clock.Resume();
                _root.Input.ResetAll(); _root.Input.Suspended = false;
                _level?.ShowStartArrows();
            });
        }

        private static bool AnySkipInput()
        {
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) return true;
            var ms = UnityEngine.InputSystem.Mouse.current;
            if (ms != null && ms.leftButton.wasPressedThisFrame) return true;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.anyKey.wasPressedThisFrame;   // includes Android Back (Escape)
        }

        private void Update()
        {
            if (_root == null) return;
            _hud.Tick();
            if (_introPlaying)
            {
                if (AnySkipInput()) _skipIntro = true;
                return;   // no level simulation, timer or pause handling during the fly-over
            }
            if (_coach != null)
            {
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null && k.escapeKey.wasPressedThisFrame) _coach.Next();   // Android Back = next card
                return;   // frozen while the cards are open
            }
            var f = _root.Input.Current;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame && !_paused && !_ov.AnyModalOpen) ToggleView();

            if (f.PausePressed)
            {
                if (_ov.FailOpen && !_ov.GateOpen) _ov.OnFailRetry?.Invoke();   // Android Back on the setback card = retry from the checkpoint
                else if (_ov.Settings.IsOpen) _ov.Settings.Close();
                else if (_paused) Resume();
                else if (_level != null && !_level.Finished && !_level.Failed && !_ov.AnyModalOpen) Pause();
            }

            bool modal = _ov.AnyModalOpen || _paused;
            _hud.SetControlsVisible(!modal);
            _level?.Tick(_root.Clock.DeltaTime, f);
            UpdateCursor(modal);
        }

        private void UpdateCursor(bool modal)
        {
            if (Application.isMobilePlatform) return;
            bool want = !modal && _level != null && !_level.Finished && !_level.Failed && Application.isFocused;
            var desired = want ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != desired) { Cursor.lockState = desired; Cursor.visible = !want; }
        }

        public void Pause()
        {
            if (_paused) return;
            _paused = true;
            _root.Audio?.SetPaused(true);
            _root.Clock.Pause();
            Time.timeScale = 0f;
            _root.Input.Suspended = true;
            _root.State.Set(GameState.Paused);
            _root.Events.RaisePause(true);
            _ov.ShowPause(true);
            _ov.SetMuted(_root.Muted);
        }

        public void Resume()
        {
            if (!_paused) return;
            _paused = false;
            _root.Audio?.SetPaused(false);
            _ov.ShowPause(false);
            _ov.Settings.Close();
            if (_ov.MapOpen) { _ov.OnMapClosed = null; _ov.HideMap(); }
            Time.timeScale = 1f;
            _root.Clock.Resume();
            _root.Input.ResetAll();
            _root.Input.Suspended = false;
            _root.State.Set(GameState.Playing);
            _root.Events.RaisePause(false);
        }

        /// <summary>HUD eye button / V key: swap third ↔ first person and remember it.</summary>
        public void ToggleView()
        {
            _root.Settings.thirdPerson = !_root.Settings.thirdPerson;
            _root.ApplySettings();
        }

        /// <summary>Map button: pause, render the level from above once, show it with markers. Closing resumes.</summary>
        public void OpenMap()
        {
            if (_paused || _level == null || _level.Finished || _level.Failed || _ov.AnyModalOpen) return;
            Pause();
            _ov.ShowPause(false);
            var rt = LevelMap.Render(_level.Scene, 768, out var area, out float half);
            Vector2 Uv(Vector3 p) => LevelMap.ToUv(p, area.center, half);
            var cps = new System.Collections.Generic.List<Vector2>();
            foreach (var cp in _level.Checkpoints.Values) if (cp && !cp.assistOnly) cps.Add(Uv(cp.transform.position));
            var target = _level.GuideTarget();
            var exit = _level.ExitPosition();
            // D-83: every piece of gear still missing is pinned on the map with its own picture
            var gear = new System.Collections.Generic.List<WildSummit.UI.Overlays.MapGear>();
            foreach (var g in _level.Gear) if (g && !g.Collected) gear.Add(new WildSummit.UI.Overlays.MapGear { Uv = Uv(g.transform.position), Icon = g.Icon });
            _ov.OnMapClosed = () => { if (rt != null) { rt.Release(); Destroy(rt); } Resume(); };
            _ov.ShowMap(rt, Uv(_motor.transform.position), _motor.transform.eulerAngles.y,
                        target.HasValue && (_level == null || _level.GuideAllowed) ? Uv(target.Value) : (Vector2?)null, cps,
                        exit.HasValue ? Uv(exit.Value) : (Vector2?)null, gear, _level.GearCollected, _level.GearTotal);
        }

        private void OnAppPaused()
        {
            if (_introPlaying) { _skipIntro = true; return; }   // leaving the app during the intro just skips it
            if (_level != null && !_level.Finished && !_level.Failed && !_paused) Pause();
        }

        private void QuitToMenu()
        {
            _ov.CloseAll();
            _paused = false;
            _root.Audio?.SetPaused(false);
            _root.ReturnToMenu();
        }

        public void ShowResults(string time, string falls, string token, bool newBest, string nextLevel, string note, LevelStars stars = default, bool newBestStars = false)
        {
            _nextLevel = nextLevel;
            var outro = _level != null ? _level.PendingOutro : null;
            if (outro != null && !_introPlaying)
            {
                // panoramic reward first (D-63), then the results screen
                StartCoroutine(PlayOutroThenResults(outro, () =>
                {
                    _root.State.Set(GameState.LevelComplete);
                    _ov.ShowResults(time, falls, token, newBest, nextLevel != null, note, stars, newBestStars); _root.Ads?.SetBannerVisible(true);
                }));
                return;
            }
            _root.State.Set(GameState.LevelComplete);
            _ov.ShowResults(time, falls, token, newBest, nextLevel != null, note, stars, newBestStars); _root.Ads?.SetBannerVisible(true);
        }

        private IEnumerator PlayOutroThenResults(WildSummit.Game.Level.LevelIntro outro, Action showResults)
        {
            _introPlaying = true; _skipIntro = false;
            _root.State.Set(GameState.Cutscene);
            _root.Input.Suspended = true;
            _hud.SetVisible(false);
            string levelId = _level.LevelId;
            string title = _root.L(string.IsNullOrEmpty(outro.titleKey) ? $"level.{levelId}.name" : outro.titleKey);
            string subtitle = !string.IsNullOrEmpty(outro.subtitleKey) ? _root.L(outro.subtitleKey) : null;
            var overlay = IntroOverlay.Build(title, subtitle, _root.L("ui.intro.skip"));
            var level = _level;
            try { yield return _rig.PlayIntro(outro, () => _skipIntro, 0.4f, 0.9f); }
            finally
            {
                if (overlay) overlay.Close();
                _hud.SetVisible(true);
                _root.Input.ResetAll();
                _root.Input.Suspended = false;
                _introPlaying = false;
            }
            if (_level == level && level != null && outro != null) showResults();   // not if the player left during the pan
        }

        /// <summary>Leaving the results screen is a natural break: an interstitial may show if one is due (guide §4).</summary>
        private void LeaveResults(Action next)
        {
            _root.Ads?.SetBannerVisible(false);
            if (_root.Ads != null) _root.Ads.TryShowInterstitial(next); else next?.Invoke();
        }

        /// <summary>Non-graphic fade using unscaled time so it works while paused.</summary>
        /// <param name="from">start alpha; negative = the classic full fade (0→to when darkening, 1→to when clearing)</param>
        public void Fade(float to, float seconds, Action done, float from = -1f)
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeRoutine(to, seconds, done, from));
        }

        private IEnumerator FadeRoutine(float to, float seconds, Action done, float fromAlpha)
        {
            float from = fromAlpha >= 0f ? fromAlpha : to > 0.5f ? 0f : 1f, t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; _ov.SetFade(Mathf.Lerp(from, to, t / seconds)); yield return null; }
            _ov.SetFade(to);
            _fade = null;
            done?.Invoke();
        }
    }
}
