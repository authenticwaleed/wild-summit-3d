using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WildSummit.Core.Data;

namespace WildSummit.UI
{
    /// <summary>
    /// Modal screens over gameplay/menus (master §8): pause, fail/retry, results, settings, confirm, note reader, fade/loading.
    /// Views only display data and raise callbacks; game code decides what happens.
    /// </summary>
    public sealed class Overlays
    {
        public Canvas Canvas;
        private Canvas _fadeCanvas;
        private Image _fade;
        private TextMeshProUGUI _loadingText;
        private readonly Func<string, string> L;

        // pause
        private GameObject _pause;
        public Action OnResume, OnRetry, OnPauseSettings, OnQuit;
        // fail
        private GameObject _fail; private TextMeshProUGUI _failCause;
        public Action OnFailRetry, OnFailQuit;
        // results
        private GameObject _results; private TextMeshProUGUI _resTime, _resFalls, _resToken, _resBest, _resNote; private Button _resNext;
        public Action OnNext, OnResultsMenu;
        // confirm
        private GameObject _confirm; private TextMeshProUGUI _confirmText; private Action _confirmYes;
        // note
        private GameObject _note; private TextMeshProUGUI _noteTitle, _noteBody; public Action OnNoteClosed;
        // settings
        public SettingsView Settings;

        public Overlays(Func<string, string> localize) { L = localize; }

        public static Overlays Build(Func<string, string> L, int sortOrder = 20)
        {
            var o = new Overlays(L);
            o.Canvas = UiKit.CreateCanvas("Overlays", sortOrder);
            var root = o.Canvas.transform;

            // pause
            var card = UiKit.Modal(root, "Pause", new Vector2(700, 640), out o._pause);
            var col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 18, 40);
            UiKit.Layout(UiKit.Text(col, "Title", L("ui.pause.title"), 56, UiPalette.Cream, TextAlignmentOptions.Center, true), 90);
            UiKit.Layout(UiKit.Button(col, "Resume", L("ui.pause.resume"), () => o.OnResume?.Invoke(), new Vector2(600, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Retry", L("ui.pause.retry"), () => o.OnRetry?.Invoke(), new Vector2(600, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Settings", L("ui.pause.settings"), () => o.OnPauseSettings?.Invoke(), new Vector2(600, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Quit", L("ui.pause.quit"), () => o.OnQuit?.Invoke(), new Vector2(600, 100)), 100);
            o._pause.SetActive(false);

            // fail
            card = UiKit.Modal(root, "Fail", new Vector2(900, 560), out o._fail);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 20, 40);
            UiKit.Layout(UiKit.Text(col, "Title", L("ui.fail.title"), 52, UiPalette.Cream, TextAlignmentOptions.Center, true), 80);
            o._failCause = UiKit.Text(col, "Cause", "", 36, UiPalette.Gold); UiKit.Layout(o._failCause, 130);
            UiKit.Layout(UiKit.Button(col, "Retry", L("ui.fail.retry"), () => o.OnFailRetry?.Invoke(), new Vector2(700, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Quit", L("ui.fail.quit"), () => o.OnFailQuit?.Invoke(), new Vector2(700, 100)), 100);
            o._fail.SetActive(false);

            // results
            card = UiKit.Modal(root, "Results", new Vector2(900, 760), out o._results);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 14, 40);
            UiKit.Layout(UiKit.Text(col, "Title", L("ui.results.title"), 56, UiPalette.Gold, TextAlignmentOptions.Center, true), 90);
            o._resTime = UiKit.Text(col, "Time", "", 40, UiPalette.Cream); UiKit.Layout(o._resTime, 60);
            o._resFalls = UiKit.Text(col, "Falls", "", 40, UiPalette.Cream); UiKit.Layout(o._resFalls, 60);
            o._resToken = UiKit.Text(col, "Token", "", 36, UiPalette.Cream); UiKit.Layout(o._resToken, 56);
            o._resBest = UiKit.Text(col, "Best", "", 34, UiPalette.StaminaCyan); UiKit.Layout(o._resBest, 50);
            o._resNote = UiKit.Text(col, "Note", "", 30, UiPalette.Cream); UiKit.Layout(o._resNote, 50);
            o._resNext = UiKit.Button(col, "Next", L("ui.results.next"), () => o.OnNext?.Invoke(), new Vector2(700, 100)); UiKit.Layout(o._resNext, 100);
            UiKit.Layout(UiKit.Button(col, "Menu", L("ui.results.menu"), () => o.OnResultsMenu?.Invoke(), new Vector2(700, 100)), 100);
            o._results.SetActive(false);

            // note reader
            card = UiKit.Modal(root, "Note", new Vector2(1100, 640), out o._note);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 18, 44);
            o._noteTitle = UiKit.Text(col, "Title", "", 46, UiPalette.Gold, TextAlignmentOptions.Center, true); UiKit.Layout(o._noteTitle, 70);
            o._noteBody = UiKit.Text(col, "Body", "", 34, UiPalette.Cream, TextAlignmentOptions.TopLeft); UiKit.Layout(o._noteBody, 330);
            UiKit.Layout(UiKit.Button(col, "Close", L("ui.close"), () => { o._note.SetActive(false); o.OnNoteClosed?.Invoke(); }, new Vector2(500, 100)), 100);
            o._note.SetActive(false);

            // settings
            o.Settings = SettingsView.Build(root, L);

            // confirm (topmost of the modal set)
            card = UiKit.Modal(root, "Confirm", new Vector2(980, 460), out o._confirm);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 20, 44);
            o._confirmText = UiKit.Text(col, "Text", "", 38, UiPalette.Cream); UiKit.Layout(o._confirmText, 180);
            var row = UiKit.Rect(col, "Row"); UiKit.Layout(row, 100);
            var yes = UiKit.Button(row, "Yes", L("ui.yes"), () => { o._confirm.SetActive(false); o._confirmYes?.Invoke(); }, new Vector2(380, 100));
            UiKit.Place((RectTransform)yes.transform, new Vector2(0.25f, 0.5f), new Vector2(380, 100), Vector2.zero);
            var no = UiKit.Button(row, "No", L("ui.no"), () => o._confirm.SetActive(false), new Vector2(380, 100));
            UiKit.Place((RectTransform)no.transform, new Vector2(0.75f, 0.5f), new Vector2(380, 100), Vector2.zero);
            o._confirm.SetActive(false);

            // fade + loading (always on top)
            o._fadeCanvas = UiKit.CreateCanvas("Fade", sortOrder + 10);
            o._fade = UiKit.Image(o._fadeCanvas.transform, "Fade", new Color(0.02f, 0.05f, 0.09f, 0f), raycast: false);
            UiKit.Stretch(o._fade.rectTransform);
            o._loadingText = UiKit.Text(o._fade.transform, "Loading", "", 40, UiPalette.Cream);
            UiKit.Stretch(o._loadingText.rectTransform);
            return o;
        }

        public bool AnyModalOpen => _pause.activeSelf || _fail.activeSelf || _results.activeSelf || _confirm.activeSelf || _note.activeSelf || Settings.IsOpen;

        public void ShowPause(bool show) => _pause.SetActive(show);
        public void ShowFail(string cause) { _failCause.text = cause; _fail.SetActive(true); }
        public void HideFail() => _fail.SetActive(false);

        public void ShowResults(string time, string falls, string token, bool newBest, bool hasNext, string note)
        {
            _resTime.text = time; _resFalls.text = falls; _resToken.text = token;
            _resBest.text = newBest ? L("ui.results.best") : string.Empty;
            _resNote.text = note ?? string.Empty;
            _resNext.gameObject.SetActive(hasNext);
            _results.SetActive(true);
        }
        public void HideResults() => _results.SetActive(false);

        public void Confirm(string message, Action onYes) { _confirmText.text = message; _confirmYes = onYes; _confirm.SetActive(true); _confirm.transform.SetAsLastSibling(); }
        public void ShowNote(string title, string body) { _noteTitle.text = title; _noteBody.text = body; _note.SetActive(true); }
        public void CloseNote() { if (_note.activeSelf) { _note.SetActive(false); OnNoteClosed?.Invoke(); } }
        public bool NoteOpen => _note.activeSelf;
        public bool ResultsOpen => _results.activeSelf;
        public bool FailOpen => _fail.activeSelf;
        public bool PauseOpen => _pause.activeSelf;

        /// <summary>Non-graphic fade (master §3): alpha 0..1, optional caption (e.g. loading).</summary>
        public void SetFade(float alpha, string caption = null)
        {
            var c = _fade.color; c.a = Mathf.Clamp01(alpha); _fade.color = c;
            _fade.raycastTarget = alpha > 0.01f;
            _loadingText.text = alpha > 0.5f ? caption ?? string.Empty : string.Empty;
        }

        public void CloseAll()
        {
            _pause.SetActive(false); _fail.SetActive(false); _results.SetActive(false); _confirm.SetActive(false); _note.SetActive(false); Settings.Close();
        }
    }

    /// <summary>Settings v0 (master §5): sensitivity, invert Y, hold/toggle grab, left-handed, button size, sprint button.</summary>
    public sealed class SettingsView
    {
        private GameObject _root;
        private SettingsData _data;
        private readonly List<Action> _refresh = new List<Action>();
        public Action<SettingsData> OnChanged;
        public Action OnClosed;
        public bool IsOpen => _root != null && _root.activeSelf;

        public static SettingsView Build(Transform canvas, Func<string, string> L)
        {
            var v = new SettingsView();
            var card = UiKit.Modal(canvas, "Settings", new Vector2(1200, 860), out v._root);
            var col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 12, 36);
            UiKit.Layout(UiKit.Text(col, "Title", L("ui.settings.title"), 52, UiPalette.Cream, TextAlignmentOptions.Center, true), 80);
            v.Stepper(col, L("ui.settings.sensitivity"), d => d.lookSensitivity, (d, x) => d.lookSensitivity = x, 0.3f, 3f, 0.1f);
            v.Toggle(col, L("ui.settings.invert_y"), d => d.invertY, (d, x) => d.invertY = x, L);
            v.Toggle(col, L("ui.settings.toggle_grab"), d => d.toggleGrab, (d, x) => d.toggleGrab = x, L);
            v.Toggle(col, L("ui.settings.left_handed"), d => d.leftHanded, (d, x) => d.leftHanded = x, L);
            v.Stepper(col, L("ui.settings.button_scale"), d => d.buttonScale, (d, x) => d.buttonScale = x, 0.75f, 1.5f, 0.05f);
            v.Toggle(col, L("ui.settings.sprint_button"), d => d.showSprintButton, (d, x) => d.showSprintButton = x, L);
            UiKit.Layout(UiKit.Button(col, "Close", L("ui.close"), v.Close, new Vector2(500, 96)), 96);
            v._root.SetActive(false);
            return v;
        }

        public void Open(SettingsData data) { _data = data; foreach (var r in _refresh) r(); _root.SetActive(true); _root.transform.SetAsLastSibling(); }
        public void Close() { if (_root.activeSelf) { _root.SetActive(false); OnClosed?.Invoke(); } }

        private void Toggle(RectTransform col, string label, Func<SettingsData, bool> get, Action<SettingsData, bool> set, Func<string, string> L)
        {
            var row = Row(col, label);
            var b = UiKit.Button(row, "Toggle", "", null, new Vector2(260, 80), 36);
            UiKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(260, 80), new Vector2(-10, 0), new Vector2(1, 0.5f));
            void Refresh() { if (_data != null) UiKit.SetLabel(b, get(_data) ? L("ui.yes") : L("ui.no")); }
            b.onClick.AddListener(() => { if (_data == null) return; set(_data, !get(_data)); Refresh(); OnChanged?.Invoke(_data); });
            _refresh.Add(Refresh);
        }

        private void Stepper(RectTransform col, string label, Func<SettingsData, float> get, Action<SettingsData, float> set, float min, float max, float step)
        {
            var row = Row(col, label);
            var value = UiKit.Text(row, "Value", "", 36, UiPalette.Gold);
            UiKit.Place(value.rectTransform, new Vector2(1, 0.5f), new Vector2(130, 80), new Vector2(-110, 0), new Vector2(1, 0.5f));
            void Refresh() { if (_data != null) value.text = get(_data).ToString("0.00"); }
            void Change(float d) { if (_data == null) return; set(_data, Mathf.Clamp(Mathf.Round((get(_data) + d) / step) * step, min, max)); Refresh(); OnChanged?.Invoke(_data); }
            var minus = UiKit.Button(row, "Minus", "-", () => Change(-step), new Vector2(90, 80), 44);
            UiKit.Place((RectTransform)minus.transform, new Vector2(1, 0.5f), new Vector2(90, 80), new Vector2(-250, 0), new Vector2(1, 0.5f));
            var plus = UiKit.Button(row, "Plus", "+", () => Change(step), new Vector2(90, 80), 44);
            UiKit.Place((RectTransform)plus.transform, new Vector2(1, 0.5f), new Vector2(90, 80), new Vector2(-10, 0), new Vector2(1, 0.5f));
            _refresh.Add(Refresh);
        }

        private static RectTransform Row(RectTransform col, string label)
        {
            var row = UiKit.Rect(col, label); UiKit.Layout(row, 84);
            var t = UiKit.Text(row, "Label", label, 34, UiPalette.Cream, TextAlignmentOptions.MidlineLeft);
            UiKit.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(760, 80), new Vector2(10, 0), new Vector2(0, 0.5f));
            return row;
        }
    }

    /// <summary>Main menu (master §8): Continue / New Expedition / Select Level / Settings / Credits. Bottom strip reserved for banners (D-41).</summary>
    public sealed class MainMenuView
    {
        public Canvas Canvas;
        public Button Continue;
        private GameObject _levels; private RectTransform _levelList;
        private GameObject _credits;
        public Action OnContinue, OnNewExpedition, OnSettings;
        public Action<string> OnLevelChosen;

        public static MainMenuView Build(Func<string, string> L)
        {
            var v = new MainMenuView();
            v.Canvas = UiKit.CreateCanvas("MainMenu", 5);
            var bg = UiKit.Image(v.Canvas.transform, "Background", UiPalette.Navy); UiKit.Stretch(bg.rectTransform);
            var safe = UiKit.Stretch(UiKit.Rect(v.Canvas.transform, "SafeArea")); safe.gameObject.AddComponent<SafeAreaFitter>();
            var content = UiKit.Stretch(UiKit.Rect(safe, "Content"), 0, 0, 0, 110);   // bottom 110 px reserved (ad banner area, D-41)
            var title = UiKit.Text(content, "Title", L("game.title"), 88, UiPalette.Gold, TextAlignmentOptions.Center, true);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(1400, 130), new Vector2(0, -40), new Vector2(0.5f, 1f));
            // buttons hang directly under the title (fixes overlap on wide 20:9 screens where the canvas is shorter)
            var col = UiKit.Rect(content, "Buttons");
            UiKit.Place(col, new Vector2(0.5f, 1f), new Vector2(700, 580), new Vector2(0, -190), new Vector2(0.5f, 1f));
            UiKit.VerticalLayout(col, 18, 0);
            v.Continue = UiKit.Button(col, "Continue", L("ui.menu.continue"), () => v.OnContinue?.Invoke(), new Vector2(700, 100)); UiKit.Layout(v.Continue, 100);
            UiKit.Layout(UiKit.Button(col, "New", L("ui.menu.new_expedition"), () => v.OnNewExpedition?.Invoke(), new Vector2(700, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Levels", L("ui.menu.level_select"), () => v._levels.SetActive(true), new Vector2(700, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Settings", L("ui.menu.settings"), () => v.OnSettings?.Invoke(), new Vector2(700, 100)), 100);
            UiKit.Layout(UiKit.Button(col, "Credits", L("ui.menu.credits"), () => v._credits.SetActive(true), new Vector2(700, 100)), 100);

            var card = UiKit.Modal(v.Canvas.transform, "LevelSelect", new Vector2(1100, 860), out v._levels);
            var lc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(lc, 12, 36);
            UiKit.Layout(UiKit.Text(lc, "Title", L("ui.menu.level_select"), 52, UiPalette.Cream, TextAlignmentOptions.Center, true), 80);
            v._levelList = UiKit.Rect(lc, "List"); UiKit.Layout(v._levelList, 560); UiKit.VerticalLayout(v._levelList, 12, 0);
            UiKit.Layout(UiKit.Button(lc, "Back", L("ui.back"), () => v._levels.SetActive(false), new Vector2(500, 96)), 96);
            v._levels.SetActive(false);

            card = UiKit.Modal(v.Canvas.transform, "Credits", new Vector2(1000, 600), out v._credits);
            var cc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(cc, 16, 40);
            UiKit.Layout(UiKit.Text(cc, "Body", L("ui.credits.body"), 40, UiPalette.Cream), 360);
            UiKit.Layout(UiKit.Button(cc, "Back", L("ui.back"), () => v._credits.SetActive(false), new Vector2(500, 96)), 96);
            v._credits.SetActive(false);
            return v;
        }

        /// <summary>Rebuilds the level list: (levelId, label, unlocked).</summary>
        public void SetLevels(IEnumerable<(string id, string label, bool unlocked)> levels)
        {
            for (int i = _levelList.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_levelList.GetChild(i).gameObject);
            foreach (var (id, label, unlocked) in levels)
            {
                string captured = id;
                var b = UiKit.Button(_levelList, id, label, () => { if (unlocked) { _levels.SetActive(false); OnLevelChosen?.Invoke(captured); } },
                                     new Vector2(900, 90), 36, unlocked ? UiPalette.ButtonSolid : UiPalette.Disabled);
                b.interactable = unlocked;
                UiKit.Layout(b, 90);
            }
        }
    }
}
