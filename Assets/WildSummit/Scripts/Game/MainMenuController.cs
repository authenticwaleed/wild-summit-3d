using System.Collections.Generic;
using UnityEngine;
using WildSummit.Core;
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
            _view.SetLevelTiles(BuildLevelList());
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
        }
    }
}
