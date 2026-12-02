using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WildSummit.Core;
using WildSummit.Core.Data;

namespace WildSummit.UI
{
    /// <summary>
    /// Modal screens over gameplay/menus (master §8): pause, fail/retry, results, settings, confirm, note reader, fade/loading.
    /// Views only display data and raise callbacks; game code decides what happens. Styled after the owner's UI guide (D-51).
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
        public Action OnResume, OnRetry, OnPauseSettings, OnQuit, OnHowToPlay;
        // fail
        private GameObject _fail; private TextMeshProUGUI _failCause; private Button _failRevive;
        public Action OnFailRetry, OnFailQuit, OnFailRevive;
        // results
        private GameObject _results; private TextMeshProUGUI _resTime, _resFalls, _resToken, _resBest, _resNote; private Button _resNext;
        public Action OnNext, OnResultsMenu;
        private readonly Image[] _resStars = new Image[3];
        private readonly TextMeshProUGUI[] _resStarLabels = new TextMeshProUGUI[3];
        private StarReveal _starReveal;
        /// <summary>Called as each earned star pops in on the results screen (index 0-2): chime + vibration (D-67/D-68).</summary>
        public Action<int> OnStarRevealed;
        /// <summary>Stars shown on the last results screen; for tests.</summary>
        public LevelStars LastStars { get; private set; }
        public int StarsRevealed => _starReveal != null ? _starReveal.Revealed : 0;
        public Image ResultStar(int i) => _resStars[i];
        private static readonly string[] StarKeys = { "ui.results.star_finish", "ui.results.star_clean", "ui.results.star_discovery" };
        // confirm
        private GameObject _confirm; private TextMeshProUGUI _confirmText; private Action _confirmYes;
        // note
        private GameObject _note; private TextMeshProUGUI _noteTitle, _noteBody; public Action OnNoteClosed;
        // grown-up check before anything that leaves the app (children-only audience, D-74)
        private GameObject _gate; private TextMeshProUGUI _gateQuestion; private readonly Button[] _gateAnswers = new Button[3];
        private Action _gatePass; private int _gateCorrect;
        public bool GateOpen => _gate != null && _gate.activeSelf;
        /// <summary>For tests: the index (0-2) of the right answer on the open grown-up check.</summary>
        public int GateCorrectIndex => _gateCorrect;
        // settings
        public SettingsView Settings;
        // quick mute (pause card) + map
        private Button _pauseMute;
        public Action OnToggleMute;
        private GameObject _map; private RawImage _mapImage; private RectTransform _mapMarks; private TextMeshProUGUI _mapTitle;
        /// <summary>D-83: a piece of climbing gear still missing, pinned on the map.</summary>
        public struct MapGear { public Vector2 Uv; public Sprite Icon; }
        public static readonly Color GearPinRed = new Color(1f, 0.2f, 0.15f, 1f);
        /// <summary>For tests: gear pins on the open map, and its title.</summary>
        public int MapGearMarks { get; private set; }
        public string MapTitleText => _mapTitle != null ? _mapTitle.text : null;
        public Action OnMapClosed;

        public Overlays(Func<string, string> localize) { L = localize; }

        public static Overlays Build(Func<string, string> L, int sortOrder = 20)
        {
            var o = new Overlays(L);
            var th = UiKit.Theme;
            o.Canvas = UiKit.CreateCanvas("Overlays", sortOrder);
            var root = o.Canvas.transform;

            // pause
            var card = UiKit.Modal(root, "Pause", new Vector2(720, 798), out o._pause);
            var col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 18, 40);
            UiKit.Layout(UiKit.Title(col, "Title", L("ui.pause.title"), 60, UiPalette.Gold), 96);
            UiKit.Layout(UiKit.Button(col, "Resume", L("ui.pause.resume"), () => o.OnResume?.Invoke(), new Vector2(620, 100), 40, null, ButtonStyle.Primary, th?.glyphPlay), 100);
            UiKit.Layout(UiKit.Button(col, "Retry", L("ui.pause.retry"), () => o.OnRetry?.Invoke(), new Vector2(620, 100), 38, null, ButtonStyle.Secondary, th?.glyphFlag), 100);
            UiKit.Layout(UiKit.Button(col, "HowToPlay", L("ui.pause.how_to_play"), () => o.OnHowToPlay?.Invoke(), new Vector2(620, 100), 38, null, ButtonStyle.Secondary, th?.glyphStar), 100);
            UiKit.Layout(UiKit.Button(col, "Settings", L("ui.pause.settings"), () => o.OnPauseSettings?.Invoke(), new Vector2(620, 100), 38, null, ButtonStyle.Secondary, th?.glyphGear), 100);
            UiKit.Layout(UiKit.Button(col, "Quit", L("ui.pause.quit"), () => o.OnQuit?.Invoke(), new Vector2(620, 100), 38, null, ButtonStyle.Secondary, th?.glyphBack), 100);
            o._pauseMute = UiKit.IconButton(card, "Mute", th?.glyphSpeaker, 84, () => o.OnToggleMute?.Invoke(), "♪");
            UiKit.Place((RectTransform)o._pauseMute.transform, new Vector2(1f, 1f), new Vector2(84, 84), new Vector2(-58, -58), new Vector2(0.5f, 0.5f));
            o._pause.SetActive(false);

            // fail
            // 40+86+20+120+20+100+20+92+20+100+40 = 658: room for Retry, the optional Revive and Quit
            card = UiKit.Modal(root, "Fail", new Vector2(920, 690), out o._fail);
            o._failCard = card;
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 20, 40);
            UiKit.Layout(UiKit.Title(col, "Title", L("ui.fail.title"), 56, UiPalette.HealthRed), 86);
            o._failCause = UiKit.Text(col, "Cause", "", 36, UiPalette.Cream); UiKit.Layout(o._failCause, 120);
            UiKit.Layout(UiKit.Button(col, "Retry", L("ui.fail.retry"), () => o.OnFailRetry?.Invoke(), new Vector2(720, 100), 40, null, ButtonStyle.Primary, th?.glyphFlag), 100);
            o._failRevive = UiKit.Button(col, "Revive", L("ads.revive"), () => { o._failRevive.gameObject.SetActive(false); o.OnFailRevive?.Invoke(); }, new Vector2(720, 92), 34, null, ButtonStyle.Secondary, th?.glyphPlay);
            UiKit.Layout(o._failRevive, 92);
            o._failRevive.gameObject.SetActive(false);
            UiKit.Layout(UiKit.Button(col, "Quit", L("ui.fail.quit"), () => o.OnFailQuit?.Invoke(), new Vector2(720, 100), 38, null, ButtonStyle.Secondary, th?.glyphBack), 100);
            o._fail.SetActive(false);

            // results
            card = UiKit.Modal(root, "Results", new Vector2(940, 870), out o._results);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 12, 40);
            if (th != null && th.glyphStar != null)
            {
                // earned stars (D-67): finished / no setbacks / discovery, revealed one by one
                var stars = UiKit.Rect(col, "Stars"); UiKit.Layout(stars, 118);
                for (int i = 0; i < 3; i++)
                {
                    float s = i == 1 ? 80 : 64;
                    var st = UiKit.Icon(stars, "Star" + i, th.glyphStar, s, UiPalette.Gold);
                    UiKit.Place(st.rectTransform, new Vector2(0.5f, 1f), new Vector2(s, s), new Vector2((i - 1) * 200, i == 1 ? -2 : -12), new Vector2(0.5f, 1f));
                    UiKit.DropShadow(st, 3f, 0.5f);
                    o._resStars[i] = st;
                    var cap = UiKit.Text(stars, "Caption" + i, L(StarKeys[i]), 24, UiPalette.Cream, TextAlignmentOptions.Center);
                    UiKit.Place(cap.rectTransform, new Vector2(0.5f, 0f), new Vector2(196, 32), new Vector2((i - 1) * 200, 0), new Vector2(0.5f, 0f));
                    o._resStarLabels[i] = cap;
                }
                o._starReveal = stars.gameObject.AddComponent<StarReveal>();
                o._starReveal.Init(o._resStars, o._resStarLabels, i => o.OnStarRevealed?.Invoke(i));
            }
            UiKit.Layout(UiKit.Title(col, "Title", L("ui.results.title"), 58, UiPalette.Gold), 86);
            o._resTime = UiKit.Text(col, "Time", "", 40, UiPalette.Cream); UiKit.Layout(o._resTime, 56);
            o._resFalls = UiKit.Text(col, "Falls", "", 40, UiPalette.Cream); UiKit.Layout(o._resFalls, 56);
            o._resToken = UiKit.Text(col, "Token", "", 36, UiPalette.Cream); UiKit.Layout(o._resToken, 52);
            o._resBest = UiKit.Title(col, "Best", "", 34, UiPalette.StaminaCyan, 0.1f); UiKit.Layout(o._resBest, 48);
            o._resNote = UiKit.Text(col, "Note", "", 30, UiPalette.Cream); UiKit.Layout(o._resNote, 46);
            o._resNext = UiKit.Button(col, "Next", L("ui.results.next"), () => o.OnNext?.Invoke(), new Vector2(720, 100), 40, null, ButtonStyle.Primary, th?.glyphPlay); UiKit.Layout(o._resNext, 100);
            UiKit.Layout(UiKit.Button(col, "Menu", L("ui.results.menu"), () => o.OnResultsMenu?.Invoke(), new Vector2(720, 100), 38, null, ButtonStyle.Secondary, th?.glyphBack), 100);
            o._results.SetActive(false);

            // note reader
            card = UiKit.Modal(root, "Note", new Vector2(1120, 680), out o._note);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 18, 44);
            o._noteTitle = UiKit.Title(col, "Title", "", 46, UiPalette.Gold, 0.12f); UiKit.Layout(o._noteTitle, 70);
            var paper = UiKit.Panel(col, "Paper", new Color(0.96f, 0.92f, 0.84f, 1f), 18f); UiKit.Layout(paper, 360);
            o._noteBody = UiKit.Text(paper.transform, "Body", "", 32, new Color(0.18f, 0.14f, 0.1f), TextAlignmentOptions.TopLeft);
            UiKit.Stretch(o._noteBody.rectTransform, 30, 30, 24, 24);
            UiKit.Layout(UiKit.Button(col, "Close", L("ui.close"), () => { o._note.SetActive(false); o.OnNoteClosed?.Invoke(); }, new Vector2(500, 96), 38, null, ButtonStyle.Primary), 96);
            o._note.SetActive(false);

            // map (top-down render + markers + legend)
            card = UiKit.Modal(root, "Map", new Vector2(1240, 860), out o._map);
            var mt = UiKit.Title(card, "Title", L("ui.map.title"), 54, UiPalette.Gold);
            UiKit.Place(mt.rectTransform, new Vector2(0.5f, 1f), new Vector2(760, 80), new Vector2(0, -24), new Vector2(0.5f, 1f));
            o._mapTitle = mt;
            var frame = UiKit.Panel(card, "Frame", new Color(0.02f, 0.06f, 0.11f, 1f), 24f);
            UiKit.Place(frame.rectTransform, new Vector2(0f, 0f), new Vector2(700, 700), new Vector2(40, 40), new Vector2(0f, 0f));
            var clip = UiKit.Panel(frame.transform, "Clip", Color.white, 20f); UiKit.Stretch(clip.rectTransform, 8, 8, 8, 8);
            if (th != null) clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rawGo = new GameObject("Image", typeof(RectTransform), typeof(RawImage)); rawGo.transform.SetParent(clip.transform, false);
            o._mapImage = rawGo.GetComponent<RawImage>(); o._mapImage.raycastTarget = false; UiKit.Stretch(o._mapImage.rectTransform);
            o._mapMarks = UiKit.Stretch(UiKit.Rect(clip.transform, "Marks"));
            var legend = UiKit.Rect(card, "Legend");
            UiKit.Place(legend, new Vector2(1f, 1f), new Vector2(420, 400), new Vector2(-40, -140), new Vector2(1f, 1f));
            void LegendRow(int i, Sprite s, Color c, string text)
            {
                var ic = UiKit.Icon(legend, "Icon" + i, s, 46, c);
                UiKit.Place(ic.rectTransform, new Vector2(0f, 1f), new Vector2(46, 46), new Vector2(10, -10 - i * 76), new Vector2(0f, 1f));
                var tx = UiKit.Text(legend, "Text" + i, text, 34, UiPalette.Cream, TextAlignmentOptions.MidlineLeft);
                UiKit.Place(tx.rectTransform, new Vector2(0f, 1f), new Vector2(330, 56), new Vector2(76, -5 - i * 76), new Vector2(0f, 1f));
            }
            LegendRow(0, th?.glyphArrow, UiPalette.StaminaCyan, L("ui.map.you"));
            LegendRow(1, th?.glyphDiamond, UiPalette.Gold, L("ui.map.objective"));
            LegendRow(2, th?.glyphFlag, UiPalette.Cream, L("ui.map.checkpoint"));
            LegendRow(3, th?.glyphStar, UiPalette.Gold, L("ui.map.exit"));
            LegendRow(4, th?.ring, GearPinRed, L("ui.map.gear"));   // D-83
            var mclose = UiKit.Button(card, "Close", L("ui.close"), () => o.HideMap(), new Vector2(420, 96), 40, null, ButtonStyle.Primary);
            UiKit.Place((RectTransform)mclose.transform, new Vector2(1f, 0f), new Vector2(420, 96), new Vector2(-40, 40), new Vector2(1f, 0f));
            o._map.SetActive(false);

            // settings
            o.Settings = SettingsView.Build(root, L);

            // confirm (topmost of the modal set)
            // grown-up check (D-74): a multiplication question young children are unlikely to answer
            card = UiKit.Modal(root, "Gate", new Vector2(980, 560), out o._gate);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 16, 40);
            UiKit.Layout(UiKit.Title(col, "Title", L("ui.gate.title"), 52, UiPalette.Gold), 76);
            o._gateQuestion = UiKit.Text(col, "Question", "", 44, UiPalette.Cream); UiKit.Layout(o._gateQuestion, 80);
            var answers = UiKit.Rect(col, "Answers"); UiKit.Layout(answers, 110);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UiKit.Button(answers, "Answer" + i, "", () => o.GateAnswer(idx), new Vector2(240, 100), 44, null, ButtonStyle.Secondary);
                UiKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(240, 100), new Vector2((i - 1) * 270, 0));
                o._gateAnswers[i] = b;
            }
            UiKit.Layout(UiKit.Button(col, "Cancel", L("ui.back"), () => o._gate.SetActive(false), new Vector2(460, 90), 36, null, ButtonStyle.Secondary, th?.glyphBack), 90);
            o._gate.SetActive(false);

            card = UiKit.Modal(root, "Confirm", new Vector2(1000, 480), out o._confirm);
            col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 20, 44);
            o._confirmText = UiKit.Text(col, "Text", "", 36, UiPalette.Cream); UiKit.Layout(o._confirmText, 190);
            var row = UiKit.Rect(col, "Row"); UiKit.Layout(row, 100);
            var yes = UiKit.Button(row, "Yes", L("ui.yes"), () => { o._confirm.SetActive(false); o._confirmYes?.Invoke(); }, new Vector2(390, 100), 40, null, ButtonStyle.Primary);
            UiKit.Place((RectTransform)yes.transform, new Vector2(0.25f, 0.5f), new Vector2(390, 100), Vector2.zero);
            var no = UiKit.Button(row, "No", L("ui.no"), () => o._confirm.SetActive(false), new Vector2(390, 100), 40);
            UiKit.Place((RectTransform)no.transform, new Vector2(0.75f, 0.5f), new Vector2(390, 100), Vector2.zero);
            o._confirm.SetActive(false);

            // fade + loading (always on top)
            o._fadeCanvas = UiKit.CreateCanvas("Fade", sortOrder + 10);
            o._fade = UiKit.Image(o._fadeCanvas.transform, "Fade", new Color(0.02f, 0.05f, 0.09f, 0f), raycast: false);
            UiKit.Stretch(o._fade.rectTransform);
            o._loadingText = UiKit.Title(o._fade.transform, "Loading", "", 44, UiPalette.Gold, 0.15f);
            UiKit.Stretch(o._loadingText.rectTransform);
            return o;
        }

        public bool AnyModalOpen => _pause.activeSelf || _fail.activeSelf || _results.activeSelf || _confirm.activeSelf || _note.activeSelf || (_gate != null && _gate.activeSelf) || Settings.IsOpen || (_map != null && _map.activeSelf);
        public bool MapOpen => _map != null && _map.activeSelf;

        public void SetMuted(bool muted) => UiKit.SetIcon(_pauseMute, UiKit.Theme == null ? null : muted ? UiKit.Theme.glyphSpeakerOff : UiKit.Theme.glyphSpeaker);

        /// <summary>Shows the level map. UVs are 0..1 over the rendered area (x → right, z → up).</summary>
        public void ShowMap(Texture tex, Vector2 playerUv, float playerYawDeg, Vector2? targetUv, IList<Vector2> checkpointUvs, Vector2? exitUv,
                            IList<MapGear> gear = null, int gearGot = 0, int gearTotal = 0)
        {
            for (int i = _mapMarks.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_mapMarks.GetChild(i).gameObject);
            _mapImage.texture = tex;
            var th = UiKit.Theme;
            void Mark(Sprite s, Vector2 uv, float size, Color c, float rot = 0f)
            {
                var m = UiKit.Icon(_mapMarks, "Mark", s, size, c);
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
                m.rectTransform.anchoredPosition = Vector2.zero;
                m.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
                UiKit.DropShadow(m, 3f, 0.6f);
            }
            if (checkpointUvs != null) foreach (var cp in checkpointUvs) Mark(th?.glyphFlag, cp, 40, UiPalette.Cream);
            if (exitUv.HasValue) Mark(th?.glyphStar, exitUv.Value, 50, UiPalette.Gold);
            // D-83: missing gear: the piece's own picture on a cream disc inside a pulsing red ring
            MapGearMarks = 0;
            bool targetOnGear = false;
            if (gear != null)
                foreach (var g in gear)
                {
                    var pin = UiKit.Rect(_mapMarks, "Gear");
                    pin.anchorMin = pin.anchorMax = new Vector2(Mathf.Clamp01(g.Uv.x), Mathf.Clamp01(g.Uv.y));
                    pin.sizeDelta = new Vector2(64, 64); pin.anchoredPosition = Vector2.zero;
                    var ring = UiKit.Icon(pin, "Ring", th?.ring, 66, GearPinRed);
                    ring.gameObject.AddComponent<UiPulse>();
                    var disc = UiKit.Circle(pin, "Disc", UiPalette.Cream, 48);
                    UiKit.DropShadow(disc, 3f, 0.6f);
                    UiKit.Icon(pin, "Picture", g.Icon, 42);
                    MapGearMarks++;
                    if (targetUv.HasValue && (targetUv.Value - g.Uv).sqrMagnitude < 0.0004f) targetOnGear = true;
                }
            // the guide's next stop is usually a piece of gear: its pin already marks it
            if (targetUv.HasValue && !targetOnGear) Mark(th?.glyphDiamond, targetUv.Value, 46, UiPalette.Gold);
            if (_mapTitle != null) _mapTitle.text = gearTotal > 0 ? string.Format(L("ui.map.title_gear"), gearGot, gearTotal) : L("ui.map.title");
            Mark(th?.glyphArrow, playerUv, 50, UiPalette.StaminaCyan, -playerYawDeg);
            _map.SetActive(true);
            _map.transform.SetAsLastSibling();
        }

        public void HideMap()
        {
            if (_map == null || !_map.activeSelf) return;
            _map.SetActive(false);
            _mapImage.texture = null;
            OnMapClosed?.Invoke();
        }

        public void ShowPause(bool show) => _pause.SetActive(show);
        public void ShowFail(string cause) { _failCause.text = cause; _fail.SetActive(true); _fade.raycastTarget = false; }
        /// <summary>For tests: current alpha of the top fade layer.</summary>
        public float FadeAlpha => _fade.color.a;
        /// <summary>Optional rewarded revive on the fail card (only when an ad is loaded; hidden in daily runs).</summary>
        public void SetReviveAvailable(bool available)
        {
            if (_failRevive != null) _failRevive.gameObject.SetActive(available);
            if (_failCard != null) _failCard.sizeDelta = new Vector2(_failCard.sizeDelta.x, available ? 690f : 580f);   // no empty band without the revive
        }
        private RectTransform _failCard;
        public bool ReviveVisible => _failRevive != null && _failRevive.gameObject.activeSelf;
        public void HideFail() => _fail.SetActive(false);

        public void ShowResults(string time, string falls, string token, bool newBest, bool hasNext, string note, LevelStars stars = default, bool newBestStars = false)
        {
            _resTime.text = time; _resFalls.text = falls; _resToken.text = token;
            _resBest.text = newBest && newBestStars ? L("ui.results.best_records") : newBestStars ? L("ui.results.best_stars") : newBest ? L("ui.results.best") : string.Empty;
            LastStars = stars;
            _resNote.text = note ?? string.Empty;
            _resNext.gameObject.SetActive(hasNext);
            _results.SetActive(true);
            if (_starReveal != null) _starReveal.Play(stars);
        }
        public void HideResults() => _results.SetActive(false);

        /// <summary>Shows the grown-up check; <paramref name="onPass"/> runs only after the right answer.</summary>
        public void AskGrownUp(Action onPass)
        {
            var rng = new System.Random();
            int a = rng.Next(4, 10), b = rng.Next(3, 10), right = a * b;
            _gateQuestion.text = string.Format(L("ui.gate.question"), a, b);
            _gateCorrect = rng.Next(3);
            var used = new System.Collections.Generic.HashSet<int> { right };
            for (int i = 0; i < 3; i++)
            {
                int value = right;
                if (i != _gateCorrect) { do value = right + rng.Next(-9, 10); while (value < 1 || !used.Add(value)); }
                UiKit.SetLabel(_gateAnswers[i], value.ToString());
            }
            _gatePass = onPass;
            _gate.SetActive(true); _gate.transform.SetAsLastSibling();
        }

        private void GateAnswer(int index)
        {
            _gate.SetActive(false);
            if (index == _gateCorrect) { var pass = _gatePass; _gatePass = null; pass?.Invoke(); }
        }

        public bool ConfirmOpen => _confirm != null && _confirm.activeSelf;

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
            // the fade blocks taps during transitions, but never over an open setback/results card (that froze the fail card, KI-031)
            _fade.raycastTarget = alpha > 0.01f && !_fail.activeSelf && !_results.activeSelf;
            _loadingText.text = alpha > 0.5f ? caption ?? string.Empty : string.Empty;
        }

        public void CloseAll()
        {
            _pause.SetActive(false); _fail.SetActive(false); _results.SetActive(false); _confirm.SetActive(false); _note.SetActive(false); Settings.Close();
            if (_map != null && _map.activeSelf) HideMap();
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
        // ad privacy (UMP) and privacy policy link (D-71): rows show only when available
        public Func<bool> PrivacyOptionsAvailable;
        public Action OnPrivacyOptions;
        /// <summary>Main menu only (D-74): Credits and Rate live in Settings; hidden when not set (e.g. pause menu).</summary>
        public Action OnCredits, OnRate;
        private Button _creditsBtn, _rateBtn;
        private GameObject _privacyOptionsRow;
        public bool IsOpen => _root != null && _root.activeSelf;

        public static SettingsView Build(Transform canvas, Func<string, string> L)
        {
            var v = new SettingsView();
            var card = UiKit.Modal(canvas, "Settings", new Vector2(1560, 856), out v._root);
            var col = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(col, 12, 34);
            UiKit.Layout(UiKit.Title(col, "Title", L("ui.settings.title"), 56, UiPalette.Gold), 80);
            // two columns (fits short 20:9 screens without scrolling)
            var grid = UiKit.Rect(col, "Grid"); UiKit.Layout(grid, 6 * RowHeight + 5 * 10);
            var left = UiKit.Rect(grid, "Left"); left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(0.5f, 1); left.offsetMin = Vector2.zero; left.offsetMax = new Vector2(-10, 0);
            var right = UiKit.Rect(grid, "Right"); right.anchorMin = new Vector2(0.5f, 0); right.anchorMax = new Vector2(1, 1); right.offsetMin = new Vector2(10, 0); right.offsetMax = Vector2.zero;
            UiKit.VerticalLayout(left, 10, 0); UiKit.VerticalLayout(right, 10, 0);
            v.Stepper(left, L("ui.settings.sensitivity"), d => d.lookSensitivity, (d, x) => d.lookSensitivity = x, 0.3f, 3f, 0.1f);
            v.Toggle(left, L("ui.settings.invert_y"), d => d.invertY, (d, x) => d.invertY = x, L);
            v.Toggle(left, L("ui.settings.toggle_grab"), d => d.toggleGrab, (d, x) => d.toggleGrab = x, L);
            v.Toggle(left, L("ui.settings.left_handed"), d => d.leftHanded, (d, x) => d.leftHanded = x, L);
            v.Toggle(left, L("ui.settings.guide"), d => d.guideMarkers, (d, x) => d.guideMarkers = x, L);
            v.Toggle(left, L("ui.settings.vibration"), d => d.vibration, (d, x) => d.vibration = x, L);
            v.Stepper(right, L("ui.settings.button_scale"), d => d.buttonScale, (d, x) => d.buttonScale = x, 0.75f, 1.5f, 0.05f);
            v.Toggle(right, L("ui.settings.sprint_button"), d => d.showSprintButton, (d, x) => d.showSprintButton = x, L);
            v.ToggleStepper(right, L("ui.settings.music"), d => d.musicOn, (d, x) => d.musicOn = x, d => d.musicVolume, (d, x) => d.musicVolume = x, L);
            v.ToggleStepper(right, L("ui.settings.sound"), d => d.soundOn, (d, x) => d.soundOn = x, d => d.sfxVolume, (d, x) => d.sfxVolume = x, L);
            v.Toggle(right, L("ui.settings.third_person"), d => d.thirdPerson, (d, x) => d.thirdPerson = x, L);
            v._privacyOptionsRow = v.Action(right, L("ui.settings.ad_privacy"), L("ui.settings.open"), () => v.OnPrivacyOptions?.Invoke());
            var footer = UiKit.Rect(col, "Footer"); UiKit.Layout(footer, 96);
            v._creditsBtn = UiKit.Button(footer, "Credits", L("ui.menu.credits"), () => { v.Close(); v.OnCredits?.Invoke(); }, new Vector2(420, 90), 36, null, ButtonStyle.Secondary, UiKit.Theme?.glyphStar);
            UiKit.Place((RectTransform)v._creditsBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(420, 90), new Vector2(-470, 0));
            var close = UiKit.Button(footer, "Close", L("ui.close"), v.Close, new Vector2(460, 96), 40, null, ButtonStyle.Primary);
            UiKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0.5f), new Vector2(460, 96), Vector2.zero);
            v._rateBtn = UiKit.Button(footer, "Rate", L("ui.menu.rate"), () => v.OnRate?.Invoke(), new Vector2(420, 90), 36, null, ButtonStyle.Secondary, UiKit.Theme?.glyphStar);
            UiKit.Place((RectTransform)v._rateBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(420, 90), new Vector2(470, 0));
            v._root.SetActive(false);
            return v;
        }

        public void Open(SettingsData data)
        {
            _data = data; foreach (var r in _refresh) r();
            if (_privacyOptionsRow != null) _privacyOptionsRow.SetActive(PrivacyOptionsAvailable != null && PrivacyOptionsAvailable());
            if (_creditsBtn != null) _creditsBtn.gameObject.SetActive(OnCredits != null);
            if (_rateBtn != null) _rateBtn.gameObject.SetActive(OnRate != null);
            _root.SetActive(true); _root.transform.SetAsLastSibling();
        }

        /// <summary>A row with a single action button (e.g. ad privacy choices).</summary>
        private GameObject Action(RectTransform col, string label, string button, Action onClick)
        {
            var row = Row(col, label);
            var b = UiKit.Button(row, "Action", button, () => onClick?.Invoke(), new Vector2(240, 70), 32);
            UiKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(240, 70), new Vector2(-14, 0), new Vector2(1, 0.5f));
            return row.gameObject;
        }
        public void Close() { if (_root.activeSelf) { _root.SetActive(false); OnClosed?.Invoke(); } }

        private void Toggle(RectTransform col, string label, Func<SettingsData, bool> get, Action<SettingsData, bool> set, Func<string, string> L)
        {
            var row = Row(col, label);
            var b = UiKit.Button(row, "Toggle", "", null, new Vector2(240, 76), 34);
            UiKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(240, 76), new Vector2(-14, 0), new Vector2(1, 0.5f));
            void Refresh()
            {
                if (_data == null) return;
                bool on = get(_data);
                UiKit.SetLabel(b, on ? L("ui.yes") : L("ui.no"));
                UiKit.SetStyle(b, on ? ButtonStyle.Primary : ButtonStyle.Secondary);
            }
            b.onClick.AddListener(() => { if (_data == null) return; set(_data, !get(_data)); Refresh(); OnChanged?.Invoke(_data); });
            _refresh.Add(Refresh);
        }

        private void Stepper(RectTransform col, string label, Func<SettingsData, float> get, Action<SettingsData, float> set, float min, float max, float step)
        {
            var row = Row(col, label);
            var value = UiKit.Title(row, "Value", "", 36, UiPalette.Gold, 0.1f);
            UiKit.Place(value.rectTransform, new Vector2(1, 0.5f), new Vector2(130, 76), new Vector2(-114, 0), new Vector2(1, 0.5f));
            void Refresh() { if (_data != null) value.text = get(_data).ToString("0.00"); }
            void Change(float d) { if (_data == null) return; set(_data, Mathf.Clamp(Mathf.Round((get(_data) + d) / step) * step, min, max)); Refresh(); OnChanged?.Invoke(_data); }
            var minus = UiKit.Button(row, "Minus", "-", () => Change(-step), new Vector2(90, 76), 46);
            UiKit.Place((RectTransform)minus.transform, new Vector2(1, 0.5f), new Vector2(90, 76), new Vector2(-254, 0), new Vector2(1, 0.5f));
            var plus = UiKit.Button(row, "Plus", "+", () => Change(step), new Vector2(90, 76), 46);
            UiKit.Place((RectTransform)plus.transform, new Vector2(1, 0.5f), new Vector2(90, 76), new Vector2(-14, 0), new Vector2(1, 0.5f));
            _refresh.Add(Refresh);
        }

        /// <summary>On/Off switch + volume stepper in one row (Music / Sound effects).</summary>
        private void ToggleStepper(RectTransform col, string label, Func<SettingsData, bool> getOn, Action<SettingsData, bool> setOn,
                                   Func<SettingsData, float> get, Action<SettingsData, float> set, Func<string, string> L)
        {
            var row = Row(col, label);
            var lbl = row.Find("Label") as RectTransform;
            if (lbl != null) lbl.offsetMax = new Vector2(-500, -4);
            var tg = UiKit.Button(row, "Toggle", "", null, new Vector2(140, 76), 32);
            UiKit.Place((RectTransform)tg.transform, new Vector2(1, 0.5f), new Vector2(140, 76), new Vector2(-344, 0), new Vector2(1, 0.5f));
            var value = UiKit.Title(row, "Value", "", 34, UiPalette.Gold, 0.1f);
            UiKit.Place(value.rectTransform, new Vector2(1, 0.5f), new Vector2(110, 76), new Vector2(-114, 0), new Vector2(1, 0.5f));
            void Refresh()
            {
                if (_data == null) return;
                bool on = getOn(_data);
                UiKit.SetLabel(tg, on ? L("ui.on") : L("ui.off"));
                UiKit.SetStyle(tg, on ? ButtonStyle.Primary : ButtonStyle.Secondary);
                value.text = Mathf.RoundToInt(get(_data) * 100f) + "%";
                value.alpha = on ? 1f : 0.45f;
            }
            tg.onClick.AddListener(() => { if (_data == null) return; setOn(_data, !getOn(_data)); Refresh(); OnChanged?.Invoke(_data); });
            void Change(float d) { if (_data == null) return; set(_data, Mathf.Clamp01(Mathf.Round((get(_data) + d) * 10f) / 10f)); Refresh(); OnChanged?.Invoke(_data); }
            var minus = UiKit.Button(row, "Minus", "-", () => Change(-0.1f), new Vector2(90, 76), 46);
            UiKit.Place((RectTransform)minus.transform, new Vector2(1, 0.5f), new Vector2(90, 76), new Vector2(-234, 0), new Vector2(1, 0.5f));
            var plus = UiKit.Button(row, "Plus", "+", () => Change(0.1f), new Vector2(90, 76), 46);
            UiKit.Place((RectTransform)plus.transform, new Vector2(1, 0.5f), new Vector2(90, 76), new Vector2(-14, 0), new Vector2(1, 0.5f));
            _refresh.Add(Refresh);
        }

        private const float RowHeight = 86f;

        private static RectTransform Row(RectTransform col, string label)
        {
            var bg = UiKit.Panel(col, label, new Color(1f, 1f, 1f, 0.05f), 18f);
            var row = bg.rectTransform; UiKit.Layout(row, RowHeight);
            var t = UiKit.Text(row, "Label", label, 30, UiPalette.Cream, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 30;
            t.rectTransform.anchorMin = new Vector2(0, 0); t.rectTransform.anchorMax = new Vector2(1, 1);
            t.rectTransform.offsetMin = new Vector2(22, 4); t.rectTransform.offsetMax = new Vector2(-370, -4);
            return row;
        }
    }

    /// <summary>What the Daily Climb card shows (D-69); built by the menu controller.</summary>
    public struct DailyCardData
    {
        public string Date, Level, Twist, Description, Streak, Status, PlayLabel;
        public bool CanPlay;
    }

    /// <summary>One entry in the level picker.</summary>
    public struct LevelTile
    {
        public string Id; public int Number; public string Name; public bool Unlocked; public bool Completed; public string Chapter; public Color Accent; public Sprite ChapterCard;
        public int Stars;   // best earned stars 0-3 (D-67); a completed tile shows at least one
    }

    /// <summary>
    /// Main menu (master §8): Continue / New Expedition / Select Level / Settings / Credits, styled after the owner's UI guide:
    /// live 3D backdrop behind, logo + buttons on a left gradient, Rowan render on the right. Bottom strip reserved for banners (D-41).
    /// </summary>
    public sealed class MainMenuView
    {
        public Canvas Canvas;
        public Button Continue;
        private Button _new;
        private GameObject _levels; private RectTransform _levelList;
        private GameObject _credits;
        private Button _mute;
        private Func<string, string> L;
        public Action OnContinue, OnNewExpedition, OnSettings, OnToggleMute;
        // Daily Climb card (D-69)
        private GameObject _daily;
        private TextMeshProUGUI _dDate, _dLevel, _dTwist, _dDesc, _dStreak, _dStatus;
        private Button _dPlay;
        public Action OnDailyOpen, OnDailyPlay, OnPrivacyPolicy, OnExit;
        private GameObject _play;
        public bool PlayOpen => _play != null && _play.activeSelf;
        private RectTransform _content;
        /// <summary>Bottom space kept free for the banner, in canvas units (for tests).</summary>
        public float BottomReserve => _content != null ? _content.offsetMin.y : 0f;

        /// <summary>The menu's bottom strip grows to the real banner height (never below the designed 110).</summary>
        private void ApplyBottomReserve(float bannerPixels)
        {
            if (_content == null) return;
            float units = UiKit.BannerInsetUnits(Canvas);
            _content.offsetMin = new Vector2(_content.offsetMin.x, Mathf.Max(110f, units + 12f));
        }
        public bool DailyOpen => _daily != null && _daily.activeSelf;
        public DailyCardData LastDaily { get; private set; }
        public Action<string> OnLevelChosen;

        public static MainMenuView Build(Func<string, string> L)
        {
            var v = new MainMenuView { L = L };
            var th = UiKit.Theme;
            v.Canvas = UiKit.CreateCanvas("MainMenu", 5);
            if (th == null)
            {
                var bg = UiKit.Image(v.Canvas.transform, "Background", UiPalette.Navy); UiKit.Stretch(bg.rectTransform);
            }
            else
            {
                // light tint over the live 3D backdrop + a rounded side panel so the logo and buttons stay readable
                var tint = UiKit.Image(v.Canvas.transform, "Tint", new Color(0.03f, 0.10f, 0.19f, 0.2f)); UiKit.Stretch(tint.rectTransform);
                var panel = UiKit.Panel(v.Canvas.transform, "MenuPanel", new Color(0.03f, 0.10f, 0.19f, 0.62f), 40f);
                UiKit.Place(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(820, 1400), new Vector2(-60, 0), new Vector2(0f, 0.5f));
            }
            var safe = UiKit.Stretch(UiKit.Rect(v.Canvas.transform, "SafeArea")); safe.gameObject.AddComponent<SafeAreaFitter>();
            var content = UiKit.Stretch(UiKit.Rect(safe, "Content"), 0, 0, 0, 110);   // bottom 110 px reserved (ad banner area, D-41)
            v._content = content;
            v.ApplyBottomReserve(UiKit.BannerInsetPixels);
            System.Action<float> onInset = null;
            onInset = px => { if (v._content == null) { UiKit.BannerInsetChanged -= onInset; return; } v.ApplyBottomReserve(px); };
            UiKit.BannerInsetChanged += onInset;

            // Rowan (owner render) on the right
            if (th != null && th.rowanFull != null)
            {
                var rowan = UiKit.Icon(content, "Rowan", th.rowanFull, 860);
                UiKit.Place(rowan.rectTransform, new Vector2(1f, 0f), new Vector2(580, 860), new Vector2(-150, 0), new Vector2(1f, 0f));
                UiKit.DropShadow(rowan, 10f, 0.35f);
            }

            // logo (owner art pack) or text fallback; subtitle; buttons hang below (fits 20:9 screens where the canvas is shorter)
            float subY;
            if (th != null && th.logo != null)
            {
                var logo = UiKit.Icon(content, "Logo", th.logo, 600);
                UiKit.Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(600, 190), new Vector2(70, -18), new Vector2(0f, 1f));
                UiKit.DropShadow(logo, 6f, 0.35f);
                subY = -212f;
            }
            else
            {
                var title = UiKit.Title(content, "Title", L("game.title"), 92, UiPalette.Gold, 0.24f, TextAlignmentOptions.Left);
                UiKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(900, 120), new Vector2(80, -36), new Vector2(0f, 1f));
                subY = -150f;
            }
            var sub = UiKit.Title(content, "Subtitle", L("ui.menu.subtitle"), 32, UiPalette.Cream, 0.2f, TextAlignmentOptions.Left);
            sub.fontStyle = FontStyles.Bold | FontStyles.Italic;
            UiKit.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(900, 46), new Vector2(92, subY), new Vector2(0f, 1f));

            // four big buttons for young players (owner, D-74): Play (popup) / Settings / Privacy Policy / Exit
            var col = UiKit.Rect(content, "Buttons");
            const float bh = 96f;
            UiKit.Place(col, new Vector2(0f, 1f), new Vector2(600, 4 * bh + 3 * 16), new Vector2(80, subY - 64f), new Vector2(0f, 1f));
            UiKit.VerticalLayout(col, 16, 0);
            UiKit.Layout(UiKit.Button(col, "Play", L("ui.menu.play"), () => v.OpenPlay(), new Vector2(600, bh), 48, null, ButtonStyle.Primary, th?.glyphPlay), bh);
            UiKit.Layout(UiKit.Button(col, "Settings", L("ui.menu.settings"), () => v.OnSettings?.Invoke(), new Vector2(600, bh), 40, null, ButtonStyle.Secondary, th?.glyphGear), bh);
            UiKit.Layout(UiKit.Button(col, "Privacy", L("ui.menu.privacy_policy"), () => v.OnPrivacyPolicy?.Invoke(), new Vector2(600, bh), 40, null, ButtonStyle.Secondary, th?.glyphFlag), bh);
            UiKit.Layout(UiKit.Button(col, "Exit", L("ui.menu.exit"), () => v.OnExit?.Invoke(), new Vector2(600, bh), 40, null, ButtonStyle.Secondary, th?.glyphBack), bh);

            // quick mute (top right)
            v._mute = UiKit.IconButton(content, "Mute", th?.glyphSpeaker, 96, () => v.OnToggleMute?.Invoke(), "♪");
            UiKit.Place((RectTransform)v._mute.transform, new Vector2(1f, 1f), new Vector2(96, 96), new Vector2(-72, -60), new Vector2(0.5f, 0.5f));

            // level select (scrollable list of tiles)
            var card = UiKit.Modal(v.Canvas.transform, "LevelSelect", new Vector2(1200, 880), out v._levels);
            var lc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(lc, 14, 36);
            UiKit.Layout(UiKit.Title(lc, "Title", L("ui.menu.level_select"), 56, UiPalette.Gold), 84);
            var viewport = UiKit.Image(lc, "Viewport", new Color(0, 0, 0, 0.18f), raycast: true); UiKit.Layout(viewport, 560);
            UiKit.Round(viewport, 22f);
            viewport.gameObject.AddComponent<RectMask2D>();
            v._levelList = UiKit.Rect(viewport.transform, "List");
            v._levelList.anchorMin = new Vector2(0, 1); v._levelList.anchorMax = new Vector2(1, 1); v._levelList.pivot = new Vector2(0.5f, 1f);
            v._levelList.offsetMin = new Vector2(16, 0); v._levelList.offsetMax = new Vector2(-16, 0);
            UiKit.VerticalLayout(v._levelList, 12, 0).padding = new RectOffset(0, 0, 16, 16);
            v._levelList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = v._levelList; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.viewport = viewport.rectTransform;
            UiKit.Layout(UiKit.Button(lc, "Back", L("ui.back"), () => v._levels.SetActive(false), new Vector2(500, 96), 38, null, ButtonStyle.Secondary, th?.glyphBack), 96);
            v._levels.SetActive(false);

            // Play popup (D-74): Continue (when there is progress), New Expedition, Daily Climb, Select Level
            card = UiKit.Modal(v.Canvas.transform, "Play", new Vector2(860, 760), out v._play);
            var pc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(pc, 16, 40);
            UiKit.Layout(UiKit.Title(pc, "Title", L("ui.menu.play"), 60, UiPalette.Gold), 84);
            v.Continue = UiKit.Button(pc, "Continue", L("ui.menu.continue"), () => { v._play.SetActive(false); v.OnContinue?.Invoke(); }, new Vector2(680, 100), 42, null, ButtonStyle.Primary, th?.glyphPlay); UiKit.Layout(v.Continue, 100);
            v._new = UiKit.Button(pc, "New", L("ui.menu.new_expedition"), () => { v._play.SetActive(false); v.OnNewExpedition?.Invoke(); }, new Vector2(680, 100), 40, null, ButtonStyle.Secondary, th?.glyphPlay); UiKit.Layout(v._new, 100);
            UiKit.Layout(UiKit.Button(pc, "Daily", L("ui.menu.daily"), () => { v._play.SetActive(false); v.OnDailyOpen?.Invoke(); }, new Vector2(680, 100), 40, null, ButtonStyle.Secondary, th?.glyphFlag), 100);
            UiKit.Layout(UiKit.Button(pc, "Levels", L("ui.menu.level_select"), () => { v._play.SetActive(false); v.OpenLevels(); }, new Vector2(680, 100), 40, null, ButtonStyle.Secondary, th?.glyphMap ?? th?.glyphFlag), 100);
            UiKit.Layout(UiKit.Button(pc, "Back", L("ui.back"), () => v._play.SetActive(false), new Vector2(500, 90), 36, null, ButtonStyle.Secondary, th?.glyphBack), 90);
            v._play.SetActive(false);

            // Daily Climb card (D-69)
            card = UiKit.Modal(v.Canvas.transform, "Daily", new Vector2(1080, 820), out v._daily);
            var dc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(dc, 12, 40);
            UiKit.Layout(UiKit.Title(dc, "Title", L("daily.title"), 58, UiPalette.Gold), 80);
            v._dDate = UiKit.Text(dc, "Date", "", 30, UiPalette.Cream); UiKit.Layout(v._dDate, 42);
            v._dLevel = UiKit.Title(dc, "Level", "", 44, UiPalette.Cream, 0.12f); UiKit.Layout(v._dLevel, 62);
            v._dTwist = UiKit.Title(dc, "Twist", "", 40, UiPalette.StaminaCyan, 0.12f); UiKit.Layout(v._dTwist, 56);
            v._dDesc = UiKit.Text(dc, "Description", "", 32, UiPalette.Cream); UiKit.Layout(v._dDesc, 92);
            v._dStreak = UiKit.Title(dc, "Streak", "", 34, UiPalette.Gold, 0.1f); UiKit.Layout(v._dStreak, 50);
            v._dStatus = UiKit.Text(dc, "Status", "", 28, UiPalette.Cream); UiKit.Layout(v._dStatus, 40);
            v._dPlay = UiKit.Button(dc, "Play", L("daily.play"), () => { v._daily.SetActive(false); v.OnDailyPlay?.Invoke(); }, new Vector2(620, 96), 40, null, ButtonStyle.Primary, th?.glyphPlay);
            UiKit.Layout(v._dPlay, 96);
            UiKit.Layout(UiKit.Button(dc, "Back", L("ui.back"), () => v._daily.SetActive(false), new Vector2(500, 90), 36, null, ButtonStyle.Secondary, th?.glyphBack), 90);
            v._daily.SetActive(false);

            card = UiKit.Modal(v.Canvas.transform, "Credits", new Vector2(1000, 620), out v._credits);
            var cc = UiKit.Stretch(UiKit.Rect(card, "Col")); UiKit.VerticalLayout(cc, 16, 40);
            UiKit.Layout(UiKit.Title(cc, "Title", L("ui.menu.credits"), 52, UiPalette.Gold), 76);
            UiKit.Layout(UiKit.Text(cc, "Body", L("ui.credits.body"), 38, UiPalette.Cream), 300);
            UiKit.Layout(UiKit.Button(cc, "Back", L("ui.back"), () => v._credits.SetActive(false), new Vector2(500, 96), 38, null, ButtonStyle.Secondary, th?.glyphBack), 96);
            v._credits.SetActive(false);
            return v;
        }

        public bool AnyModalOpen => (_levels != null && _levels.activeSelf) || (_credits != null && _credits.activeSelf) || DailyOpen || PlayOpen;

        /// <summary>The Play popup (D-74).</summary>
        public void OpenPlay() { _play.SetActive(true); _play.transform.SetAsLastSibling(); }
        public void OpenCredits() { _credits.SetActive(true); _credits.transform.SetAsLastSibling(); }


        /// <summary>Fills and opens the Daily Climb card (D-69).</summary>
        public void ShowDaily(DailyCardData d)
        {
            LastDaily = d;
            _dDate.text = d.Date; _dLevel.text = d.Level; _dTwist.text = d.Twist; _dDesc.text = d.Description;
            _dStreak.text = d.Streak; _dStatus.text = d.Status ?? string.Empty;
            UiKit.SetLabel(_dPlay, d.PlayLabel);
            _dPlay.interactable = d.CanPlay;
            UiKit.SetStyle(_dPlay, d.CanPlay ? ButtonStyle.Primary : ButtonStyle.Secondary);
            _daily.SetActive(true); _daily.transform.SetAsLastSibling();
        }

        public void SetMuted(bool muted) => UiKit.SetIcon(_mute, UiKit.Theme == null ? null : muted ? UiKit.Theme.glyphSpeakerOff : UiKit.Theme.glyphSpeaker);

        /// <summary>Android Back / Escape: close the level picker or credits.</summary>
        public void CloseModals() { _levels.SetActive(false); _credits.SetActive(false); if (_daily != null) _daily.SetActive(false); if (_play != null) _play.SetActive(false); }
        public void OpenLevels() { _levels.SetActive(true); _levels.transform.SetAsLastSibling(); }

        /// <summary>Shows Continue (gold, primary) when there is progress; otherwise New Expedition becomes the gold button.</summary>
        public void SetContinueVisible(bool visible)
        {
            Continue.gameObject.SetActive(visible);
            UiKit.SetStyle(_new, visible ? ButtonStyle.Secondary : ButtonStyle.Primary);
        }

        /// <summary>Legacy text list: (levelId, label, unlocked).</summary>
        public void SetLevels(IEnumerable<(string id, string label, bool unlocked)> levels)
        {
            var tiles = new List<LevelTile>();
            int n = 0;
            foreach (var (id, label, unlocked) in levels) tiles.Add(new LevelTile { Id = id, Number = ++n, Name = label, Unlocked = unlocked, Accent = UiPalette.Gold });
            SetLevelTiles(tiles);
        }

        /// <summary>Rebuilds the level picker: chapter headers + tiles (number badge, name, lock/star state).</summary>
        public void SetLevelTiles(IEnumerable<LevelTile> tiles)
        {
            var th = UiKit.Theme;
            for (int i = _levelList.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_levelList.GetChild(i).gameObject);
            var list = new List<LevelTile>(tiles);
            var totals = new Dictionary<string, Vector2Int>();   // chapter -> (earned, possible) stars (D-67)
            foreach (var t0 in list)
            {
                if (string.IsNullOrEmpty(t0.Chapter)) continue;
                totals.TryGetValue(t0.Chapter, out var v0);
                totals[t0.Chapter] = new Vector2Int(v0.x + StarsShown(t0), v0.y + 3);
            }
            string chapter = null;
            foreach (var tile in list)
            {
                if (!string.IsNullOrEmpty(tile.Chapter) && tile.Chapter != chapter)
                {
                    chapter = tile.Chapter;
                    if (tile.ChapterCard != null && th != null)
                    {
                        // chapter banner: card thumbnail (owner art pack) + name in the chapter accent colour
                        var row = UiKit.Panel(_levelList, "Chapter", new Color(1f, 1f, 1f, 0.06f), 20f);
                        UiKit.Layout(row, 118);
                        var clip = UiKit.Panel(row.transform, "CardClip", Color.white, 14f);
                        UiKit.Place(clip.rectTransform, new Vector2(0f, 0.5f), new Vector2(78, 104), new Vector2(10, 0), new Vector2(0f, 0.5f));
                        clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                        var card = UiKit.Icon(clip.transform, "Card", tile.ChapterCard, 104); UiKit.Stretch(card.rectTransform);
                        var name = UiKit.Title(row.transform, "Name", chapter.ToUpperInvariant(), 34, tile.Accent, 0.18f, TextAlignmentOptions.MidlineLeft);
                        UiKit.Stretch(name.rectTransform, 110, 230, 0, 0);
                        ChapterStars(row.transform, totals[chapter]);
                    }
                    else
                    {
                        var head = UiKit.Title(_levelList, "Chapter", chapter.ToUpperInvariant(), 30, tile.Accent, 0.15f, TextAlignmentOptions.MidlineLeft);
                        UiKit.Layout(head, 48);
                        ChapterStars(head.transform, totals[chapter]);
                    }
                }
                var t = tile;
                var b = UiKit.Button(_levelList, t.Id, "", () => { if (t.Unlocked) { _levels.SetActive(false); OnLevelChosen?.Invoke(t.Id); } },
                                     new Vector2(1000, 100), 36, t.Unlocked ? UiPalette.ButtonSolid : UiPalette.Disabled);
                b.interactable = t.Unlocked;
                UiKit.Layout(b, 100);
                var stripe = UiKit.Panel(b.transform, "Accent", t.Unlocked ? t.Accent : UiPalette.Slate, 6f);
                UiKit.Place(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(10, 70), new Vector2(14, 0), new Vector2(0f, 0.5f));
                var badge = UiKit.Circle(b.transform, "Number", t.Unlocked ? UiPalette.Gold : UiPalette.Slate, 70);
                UiKit.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(70, 70), new Vector2(40, 0), new Vector2(0f, 0.5f));
                var num = UiKit.Text(badge.transform, "N", t.Number.ToString(), 34, UiPalette.Navy, TextAlignmentOptions.Center, true);
                UiKit.Stretch(num.rectTransform);
                UiKit.SetLabel(b, t.Unlocked ? t.Name : L("ui.menu.locked"));
                var lbl = b.GetComponentInChildren<TextMeshProUGUI>(true);
                lbl.alignment = TextAlignmentOptions.MidlineLeft; lbl.fontSize = 38;
                UiKit.Stretch(lbl.rectTransform, 136, 176, 6, 6);
                if (!t.Unlocked && th?.glyphLock != null)
                {
                    var ic = UiKit.Icon(b.transform, "State", th.glyphLock, 54, UiPalette.Cream);
                    UiKit.Place(ic.rectTransform, new Vector2(1f, 0.5f), new Vector2(54, 54), new Vector2(-34, 0), new Vector2(1f, 0.5f));
                }
                else if (t.Completed && th?.glyphStar != null)
                {
                    // three stars per level: gold = earned, dim = still to win (D-67)
                    var row = UiKit.Rect(b.transform, "Stars");
                    UiKit.Place(row, new Vector2(1f, 0.5f), new Vector2(132, 44), new Vector2(-24, 0), new Vector2(1f, 0.5f));
                    int got = StarsShown(t);
                    for (int i = 0; i < 3; i++)
                    {
                        var st = UiKit.Icon(row, "Star" + i, th.glyphStar, 38, i < got ? UiPalette.Gold : StarReveal.Dim);
                        UiKit.Place(st.rectTransform, new Vector2(0f, 0.5f), new Vector2(38, 38), new Vector2(4 + i * 44, 0), new Vector2(0f, 0.5f));
                    }
                }
            }
        }

        private static int StarsShown(LevelTile t) => t.Completed ? Mathf.Clamp(t.Stars, 1, 3) : 0;

        /// <summary>Chapter header star total, e.g. "★ 7 / 12" (D-67).</summary>
        private static void ChapterStars(Transform header, Vector2Int total)
        {
            var th = UiKit.Theme;
            if (th == null || th.glyphStar == null) return;
            var box = UiKit.Rect(header, "ChapterStars");
            UiKit.Place(box, new Vector2(1f, 0.5f), new Vector2(200, 44), new Vector2(-18, 0), new Vector2(1f, 0.5f));
            var ic = UiKit.Icon(box, "Star", th.glyphStar, 36, UiPalette.Gold);
            UiKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(36, 36), new Vector2(4, 0), new Vector2(0f, 0.5f));
            var txt = UiKit.Text(box, "Total", $"{total.x} / {total.y}", 30, UiPalette.Cream, TextAlignmentOptions.MidlineLeft);
            UiKit.Place(txt.rectTransform, new Vector2(0f, 0.5f), new Vector2(150, 44), new Vector2(48, 0), new Vector2(0f, 0.5f));
        }
    }
}
