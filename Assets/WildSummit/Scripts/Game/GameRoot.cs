using System.Collections;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Data;
using WildSummit.Core.Definitions;
using WildSummit.Core.Input;
using WildSummit.Persistence;
using WildSummit.Player;
using WildSummit.Progression;

namespace WildSummit.Game
{
    public enum LevelEntryMode { Campaign, Continue, Replay }

    public sealed class LevelSession
    {
        public string LevelId;
        public LevelEntryMode Mode;
        public bool IsDaily;        // D-69: a Daily Climb run (always an isolated replay)
        public DailyPick Daily;
    }

    /// <summary>
    /// Composition root (Guide §5.1, D-35): the single place that creates services and owns the campaign save.
    /// Lives in Boot (build index 0) and persists. Scenes reach it through <see cref="Current"/> (the only global).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot Current { get; private set; }

        [SerializeField] private GameDatabase database;

        public GameDatabase Db => database;
        public AudioDirector Audio { get; private set; }
        public StringTable Strings { get; private set; }
        public SaveService Saves { get; private set; }
        public SaveData Save { get; private set; }
        public LoadOutcome LastLoadOutcome { get; private set; }
        public SettingsData Settings { get; private set; }
        public ProgressionModel Progression { get; private set; }
        public GameEvents Events { get; private set; }
        public WildSummit.Game.Ads.AdManager Ads { get; private set; }
        public GameStateMachine State { get; private set; }
        public GameClock Clock { get; private set; }
        public InputHub Input { get; private set; }
        public SceneFlow Flow { get; private set; }
        public KeyboardMouseSource Keyboard { get; private set; }
        public LevelSession PendingSession { get; private set; }

        /// <summary>When false (tests/bots), Start does not auto-load the main menu.</summary>
        public static bool AutoLoadMenu = true;

        /// <summary>Tests/bots set this so they never touch the player's real save files.</summary>
        public static string SaveDirectoryOverride;

        /// <summary>Auto-pause when the app loses focus/backgrounds (on by default). Automated tests turn it off so the
        /// result never depends on which desktop window happens to have focus.</summary>
        public static bool PauseOnFocusLoss = true;

        public string L(string key) => Strings != null ? Strings.Get(key) : key;

        private void Awake()
        {
            if (Current != null && Current != this) { Destroy(gameObject); return; }
            Current = this;
            DontDestroyOnLoad(gameObject);
            // URP's Rendering Debugger opens on a three-finger double tap in development builds: children trigger it by accident
            UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false;

            Strings = StringTable.FromJson(database && database.stringsEnglish ? database.stringsEnglish.text : null);
            WildSummit.UI.UiKit.Theme = database ? database.uiTheme : null;
            Saves = new SaveService(string.IsNullOrEmpty(SaveDirectoryOverride) ? AtomicFileStorage.Default() : new AtomicFileStorage(SaveDirectoryOverride));
            Save = Saves.Load(out var outcome);
            LastLoadOutcome = outcome;
            Settings = Saves.LoadSettings();
            Progression = new ProgressionModel();
            Progression.ImportFrom(Save);
            Events = new GameEvents();
            State = new GameStateMachine();
            Clock = new GameClock();
            Input = new InputHub();
            Keyboard = new KeyboardMouseSource();
            BackButton.Initialize();   // event-based Android Back (KI-014)
            Input.Add(Keyboard);
            Flow = new SceneFlow();
            Flow.LevelSceneFailed += _ => { PendingSession = null; ReturnToMenu(); };   // never hang on the loading screen
            Audio = gameObject.AddComponent<AudioDirector>();
            Audio.Init(database ? database.audio : null, Settings);
            HapticsBinding.BindEvents(Events);   // D-68
            Ads = gameObject.AddComponent<WildSummit.Game.Ads.AdManager>();   // D-71: consent, then AdMob (mock in the editor)
            Ads.Init(database ? database.ads : null);
            var driver = gameObject.AddComponent<FrameDriver>();
            driver.Clock = Clock; driver.Input = Input;

            Application.targetFrameRate = 60;   // 30 FPS is the floor target; capable devices get 60 (master §12, tuned in M4)
            QualitySettings.vSyncCount = 0;
            ApplySettings(save: false);
            if (outcome != LoadOutcome.Loaded && outcome != LoadOutcome.Fresh)
                Debug.LogWarning($"[WS] Save load outcome: {outcome}");
        }

        private IEnumerator Start()
        {
            if (!AutoLoadMenu) yield break;
            State.Set(GameState.Loading);
            yield return Flow.LoadMainMenu();
            State.Set(GameState.MainMenu);
        }

        // ------------------------------------------------------------------ settings
        /// <summary>True when both music and sound effects are switched off.</summary>
        public bool Muted => !Settings.musicOn && !Settings.soundOn;

        /// <summary>Quick mute button: mutes everything if anything is on, otherwise turns both back on.</summary>
        public void ToggleMute()
        {
            bool mute = Settings.musicOn || Settings.soundOn;
            Settings.musicOn = !mute; Settings.soundOn = !mute;
            ApplySettings();
        }

        public void ApplySettings(bool save = true)
        {
            Input.GrabMode = Settings.toggleGrab ? GrabMode.Toggle : GrabMode.Hold;
            Keyboard.Sensitivity = Settings.lookSensitivity;
            Keyboard.InvertY = Settings.invertY;
            if (save) Saves.SaveSettings(Settings);
            if (Audio != null) Audio.ApplySettings(Settings);
            bool vibrationWasOn = Haptics.Enabled;
            Haptics.Enabled = Settings.vibration;
            if (save && Settings.vibration && !vibrationWasOn) Haptics.Play(HapticKind.Tick);   // feel it when switching it on
            SettingsChanged?.Invoke(Settings);
        }

        public event System.Action<SettingsData> SettingsChanged;

        // ------------------------------------------------------------------ campaign flow
        public bool HasProgress => Save.campaign.completedLevels.Count > 0 || Save.campaign.checkpoint != null;

        public LevelManifest Manifest(string levelId) => database ? database.Level(levelId) : null;

        public bool IsPlayable(string levelId)
        {
            var m = Manifest(levelId);
            return m != null && m.stage >= LevelStage.Greybox && Application.CanStreamedLevelBeLoaded(m.sceneName);
        }

        public void NewExpedition()
        {
            Save = SaveService.NewGame();
            Progression.ImportFrom(Save);
            Saves.Save(Save);
            StartLevel(Ids.Level(1), LevelEntryMode.Campaign);
        }

        /// <summary>Level the Continue button resumes (the saved campaign level).</summary>
        public string ContinueLevelId => string.IsNullOrEmpty(Save.campaign.currentLevelId) ? Ids.Level(1) : Save.campaign.currentLevelId;

        /// <summary>False when the saved level is not in this build yet (every available level is finished).</summary>
        public bool CanContinue => IsPlayable(ContinueLevelId);

        /// <summary>Resumes the campaign; returns false (and does nothing) when the saved level is not built yet.</summary>
        public bool Continue()
        {
            if (!CanContinue) return false;
            StartLevel(ContinueLevelId, LevelEntryMode.Continue);
            return true;
        }

        /// <summary>Level select: completed levels replay in isolation; the current campaign level starts fresh at CP0.</summary>
        public void PlayFromSelect(string levelId)
        {
            if (!Progression.IsUnlocked(levelId)) return;
            bool isCurrent = levelId == Save.campaign.currentLevelId && !Progression.IsCompleted(levelId);
            if (isCurrent) Save.campaign.checkpoint = null;
            StartLevel(levelId, isCurrent ? LevelEntryMode.Campaign : (Progression.IsCompleted(levelId) ? LevelEntryMode.Replay : LevelEntryMode.Campaign));
        }

        public void StartLevel(string levelId, LevelEntryMode mode) => Launch(new LevelSession { LevelId = levelId, Mode = mode });

        /// <summary>Daily Climb (D-69): today's level as an isolated replay with the day's twist.</summary>
        public void StartDaily(DailyPick pick)
        {
            if (!pick.Valid) return;
            Launch(new LevelSession { LevelId = pick.LevelId, Mode = LevelEntryMode.Replay, IsDaily = true, Daily = pick });
        }

        /// <summary>Today's Daily Climb for this player (built levels, their progress and best times).</summary>
        public DailyPick TodaysDaily(int dateKey = 0)
        {
            var built = new System.Collections.Generic.List<string>();
            for (int n = 1; n <= Ids.LevelCount; n++) if (IsPlayable(Ids.Level(n))) built.Add(Ids.Level(n));
            return DailyChallenge.Pick(dateKey > 0 ? dateKey : DailyChallenge.Today(), built, Progression.IsCompleted,
                                       id => Progression.IsCompleted(id) ? Progression.RecordFor(id).bestTimeNormal : -1f);
        }

        public DailyRecord DailyRecord => Save.records.daily ?? (Save.records.daily = new DailyRecord());

        private void Launch(LevelSession session)
        {
            var m = Manifest(session.LevelId);
            if (m == null) { Debug.LogError("[WS] No manifest for " + session.LevelId); return; }
            if (!IsPlayable(session.LevelId)) { Debug.LogWarning("[WS] Level not available in this build: " + session.LevelId); return; }
            PendingSession = session;
            Ads?.SetBannerVisible(false);   // no banners while loading or playing (guide §3)
            ResetTime();
            State.Set(GameState.Loading);
            StartCoroutine(Flow.LoadLevel(m.sceneName));
        }

        public void ReturnToMenu()
        {
            ResetTime();
            PendingSession = null;
            State.Set(GameState.Loading);
            StartCoroutine(LoadMenu());
        }

        private IEnumerator LoadMenu()
        {
            yield return Flow.LoadMainMenu();
            State.Set(GameState.MainMenu);
        }

        private void ResetTime()
        {
            Time.timeScale = 1f;
            Clock.Resume();
            Input.Suspended = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void PersistCampaign()
        {
            Progression.ExportTo(Save);
            Saves.Save(Save);
        }

        // ------------------------------------------------------------------ lifecycle (master §11)
        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Input.ResetAll();
            if (PauseOnFocusLoss) AppPaused?.Invoke();
            PersistCampaign();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus || !PauseOnFocusLoss) return;
            Input.ResetAll();
            AppPaused?.Invoke();
        }

        /// <summary>Raised on background/focus loss so gameplay can open the pause menu.</summary>
        public event System.Action AppPaused;

        private void OnDestroy() { if (Current == this) Current = null; }
    }
}
