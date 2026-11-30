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
            _view = MainMenuView.Build(_root.L);
            _ov = Overlays.Build(_root.L, 15);
            _ov.SetFade(0f);
            _ov.Settings.OnChanged = s => _root.ApplySettings();

            _view.Continue.gameObject.SetActive(_root.HasProgress);
            _view.OnContinue = _root.Continue;
            _view.OnNewExpedition = () =>
            {
                if (_root.HasProgress) _ov.Confirm(_root.L("ui.confirm.new_expedition"), _root.NewExpedition);
                else _root.NewExpedition();
            };
            _view.OnSettings = () => _ov.Settings.Open(_root.Settings);
            _view.OnLevelChosen = _root.PlayFromSelect;
            _view.SetLevels(BuildLevelList());
        }

        private IEnumerable<(string, string, bool)> BuildLevelList()
        {
            for (int n = 1; n <= Ids.LevelCount; n++)
            {
                string id = Ids.Level(n);
                if (!_root.IsPlayable(id)) continue;   // only levels with built scenes
                bool unlocked = _root.Progression.IsUnlocked(id);
                string name = _root.L($"level.{id}.name");
                string done = _root.Progression.IsCompleted(id) ? "  (" + _root.L("ui.menu.done") + ")" : string.Empty;
                yield return (id, unlocked ? $"{n}. {name}{done}" : $"{n}. {_root.L("ui.menu.locked")}", unlocked);
            }
        }

        private void Update()
        {
            // Android back / Escape on the main menu closes an open dialog (exit confirmation comes with M2 menus).
            if (_root != null && _root.Input.Current.PausePressed && _ov.AnyModalOpen) _ov.CloseAll();
        }
    }
}
