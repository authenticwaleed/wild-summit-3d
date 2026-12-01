using System.Collections.Generic;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Progression;
using WildSummit.UI;

namespace WildSummit.Game
{
    /// <summary>MainMenu.unity root: builds the menu, level select (built levels only) and settings (master §8).</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private GameRoot _root;
        private MainMenuView _view;
        private Overlays _ov;

        private void Start()
        {
            _root = GameRoot.Current;
            if (_root == null) { Debug.LogError("[WS] MainMenu must be started from Boot (GameRoot missing)."); enabled = false; return; }
            UiKit.EnsureEventSystem();
            Time.timeScale = 1f;
            _root.Input.Suspended = true;
            _root.Audio?.EnterMenu();
            _view = MainMenuView.Build(_root.L);
            _ov = Overlays.Build(_root.L, 15);
            _ov.SetFade(0f);
            _ov.Settings.OnChanged = s => _root.ApplySettings();
            _root.Ads?.SetBannerVisible(true);   // menus show the banner in the reserved bottom strip (D-41)
            WireAdSettings(_ov.Settings, _root);
            string policyUrl = _root.Ads != null && _root.Ads.Config != null ? _root.Ads.Config.privacyPolicyUrl : null;
            // Privacy Policy button (D-74): the hosted page once the owner gives the URL; until then a short in-game summary
            _view.OnPrivacyPolicy = () =>
            {
                if (!string.IsNullOrEmpty(policyUrl)) _ov.AskGrownUp(() => Application.OpenURL(policyUrl));   // leaves the app: grown-up check
                else _ov.ShowNote(_root.L("ui.privacy.title"), _root.L("ui.privacy.summary"));
            };
            _view.OnExit = AskToExit;
            _ov.Settings.OnCredits = _view.OpenCredits;
            _ov.Settings.OnRate = () => _ov.AskGrownUp(OpenStorePage);   // leaves the app: grown-up check (D-74)
            MaybeAskForRating();

            _view.SetContinueVisible(_root.HasProgress);
            _view.SetMuted(_root.Muted);
            _view.OnToggleMute = () => { _root.ToggleMute(); _view.SetMuted(_root.Muted); };
            _ov.Settings.OnClosed = () => _view.SetMuted(_root.Muted);
            _view.OnContinue = () =>
            {
                if (_root.Continue()) return;
                // the saved campaign level is not in this build yet: say so and offer the built levels
                _ov.OnNoteClosed = () => { _ov.OnNoteClosed = null; _view.OpenLevels(); };
                _ov.ShowNote(_root.L("ui.menu.more_coming.title"), _root.L("ui.menu.more_coming.body"));
            };
            _view.OnNewExpedition = () =>
            {
                if (_root.HasProgress) _ov.Confirm(_root.L("ui.confirm.new_expedition"), _root.NewExpedition);
                else _root.NewExpedition();
            };
            _view.OnSettings = () => _ov.Settings.Open(_root.Settings);
            _view.OnLevelChosen = _root.PlayFromSelect;
            _view.OnDailyOpen = OpenDaily;
            _view.OnDailyPlay = () => { if (_daily.Valid) _root.StartDaily(_daily); };
            _view.SetLevelTiles(BuildLevelList());
        }

        private DailyPick _daily;

        /// <summary>Exit button and Android Back on the bare main menu: confirm, then close the app.</summary>
        private void AskToExit() => _ov.Confirm(_root.L("ui.confirm.exit"), () =>
        {
            _root.PersistCampaign();
            Application.Quit();
        });

        /// <summary>ENG-6: our own rating link (no third-party review package, owner rule). Opens the game's Play Store page.</summary>
        public static string StoreUrl => "https://play.google.com/store/apps/details?id=" + Application.identifier;
        private static void OpenStorePage() => Application.OpenURL(StoreUrl);

        /// <summary>Ask once, at a good moment: after three finished levels, never during play, never with a reward attached.</summary>
        public static bool ShouldAskForRating(int completedLevels, bool alreadyShown) => !alreadyShown && completedLevels >= 3;

        private void MaybeAskForRating()
        {
            if (_root.Ads != null && _root.Ads.Config != null && _root.Ads.Config.childDirected) return;   // never nudge children to the store (D-74)
            if (!ShouldAskForRating(_root.Progression.CompletedCount, _root.Settings.ratePromptShown)) return;
            _root.Settings.ratePromptShown = true;
            _root.ApplySettings();
            _ov.Confirm(_root.L("ui.rate.prompt"), OpenStorePage);
        }

        /// <summary>Settings rows for ad privacy choices (UMP) and the privacy policy link (D-71).</summary>
        public static void WireAdSettings(SettingsView settings, GameRoot root)
        {
            settings.PrivacyOptionsAvailable = () => root.Ads != null && root.Ads.PrivacyOptionsRequired;
            settings.OnPrivacyOptions = () => root.Ads?.ShowPrivacyOptions();
        }

        /// <summary>Daily Climb card (D-69): today's level and twist, the streak, Play (or practice when already done).</summary>
        public void OpenDaily()
        {
            _daily = _root.TodaysDaily();
            var rec = _root.DailyRecord;
            int today = _daily.Date;
            bool unlocked = DailyChallenge.Unlocked(_root.Progression) && _daily.Valid;
            bool done = DailyStreak.DoneOn(rec, today);
            var date = DailyChallenge.FromKey(today).ToString("dddd d MMMM", System.Globalization.CultureInfo.InvariantCulture);
            _view.ShowDaily(new DailyCardData
            {
                Date = date,
                Level = unlocked ? $"{Ids.LevelNumber(_daily.LevelId)}. {_root.L($"level.{_daily.LevelId}.name")}" : string.Empty,
                Twist = unlocked ? _root.L("daily.twist." + _daily.Twist) : _root.L("daily.locked.title"),
                Description = unlocked ? string.Format(_root.L("daily.twist." + _daily.Twist + ".desc"), LevelRuntime.FormatTime(_daily.TargetSeconds)) : _root.L("daily.locked"),
                Streak = string.Format(_root.L("daily.streak"), DailyStreak.Current(rec, today), rec.bestStreak),
                Status = done ? _root.L("daily.done") : string.Empty,
                PlayLabel = done ? _root.L("daily.play_again") : _root.L("daily.play"),
                CanPlay = unlocked,
            });
        }

        /// <summary>Opens the level picker or the settings card (development autoplay showcase screenshots).</summary>
        public void ShowLevelSelect() => _view.OpenLevels();
        public void ShowSettings() => _ov.Settings.Open(_root.Settings);
        public void CloseAll() { _view.CloseModals(); _ov.Settings.Close(); }

        private IEnumerable<LevelTile> BuildLevelList()
        {
            for (int n = 1; n <= Ids.LevelCount; n++)
            {
                string id = Ids.Level(n);
                if (!_root.IsPlayable(id)) continue;   // only levels with built scenes
                var chapter = _root.Db.ChapterFor(n);
                yield return new LevelTile
                {
                    Id = id, Number = n, Name = _root.L($"level.{id}.name"),
                    Unlocked = _root.Progression.IsUnlocked(id), Completed = _root.Progression.IsCompleted(id),
                    Stars = _root.Progression.StarsFor(id, _root.Manifest(id)?.optionalTokenId),
                    Chapter = chapter != null ? _root.L(chapter.displayNameKey) : null,
                    Accent = chapter != null ? chapter.accent : UiPalette.Gold,
                    ChapterCard = chapter != null ? chapter.card : null,
                };
            }
        }

        private void Update()
        {
            // Android back / Escape on the main menu closes an open dialog (exit confirmation comes with M2 menus).
            if (_root == null || !_root.Input.Current.PausePressed) return;
            if (_ov.NoteOpen) _ov.CloseNote();
            else if (_ov.AnyModalOpen) _ov.CloseAll();
            else if (_view.AnyModalOpen) _view.CloseModals();
            else AskToExit();
        }
    }
}
