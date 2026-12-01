using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WildSummit.Core.Definitions;
using WildSummit.UI;

namespace WildSummit.Tests.PlayMode
{
    /// <summary>UI polish regressions (D-51) found on the Android emulator.</summary>
    public class UiTests
    {
        private UiTheme _prevTheme;

        [SetUp]
        public void SetUp()
        {
            _prevTheme = UiKit.Theme;
#if UNITY_EDITOR
            UiKit.Theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/WildSummit/Data/UiTheme.asset");
#endif
        }

        [TearDown]
        public void TearDown() { UiKit.Theme = _prevTheme; UiKit.ApplyBannerInset(0f); }

        [UnityTest]
        public IEnumerator LevelPicker_BuiltWhileHidden_CreatesHeadersAndTiles()
        {
            Assert.IsNotNull(UiKit.Theme, "UiTheme asset exists (Wild Summit/Art/Build UI Art)");
            var view = MainMenuView.Build(k => k);
            // the picker modal is inactive at this point, exactly like on device
            view.SetLevelTiles(new[]
            {
                new LevelTile { Id = "WS001", Number = 1, Name = "Wrecked Shore", Unlocked = true, Completed = true, Chapter = "Beach Camp", Accent = Color.yellow },
                new LevelTile { Id = "WS002", Number = 2, Name = "Fern Trail", Unlocked = true, Chapter = "Lost Jungle", Accent = Color.green },
                new LevelTile { Id = "WS003", Number = 3, Name = "Moss Steps", Unlocked = false, Chapter = "Lost Jungle", Accent = Color.green },
            });
            yield return null;
            var list = view.Canvas.transform.Find("LevelSelect/Card/Col/Viewport/List");
            Assert.IsNotNull(list, "level list exists");
            Assert.AreEqual(5, list.childCount, "2 chapter headers + 3 tiles");
            // opening the picker applies the deferred title outlines without errors
            view.Canvas.transform.Find("LevelSelect").gameObject.SetActive(true);
            yield return null;
            var header = list.GetChild(0).GetComponent<TMPro.TextMeshProUGUI>();
            Assert.Greater(header.outlineWidth, 0f, "deferred outline applied once visible");
            Object.Destroy(view.Canvas.gameObject);
        }

        /// <summary>D-67: completed levels show three stars (gold = earned) and chapter headers show the star total.</summary>
        [UnityTest]
        public IEnumerator LevelPicker_ShowsEarnedStarsPerLevel_AndChapterTotals()
        {
            var view = MainMenuView.Build(k => k);
            view.SetLevelTiles(new[]
            {
                new LevelTile { Id = "WS002", Number = 2, Name = "Fern Trail", Unlocked = true, Completed = true, Stars = 2, Chapter = "Lost Jungle", Accent = Color.green },
                new LevelTile { Id = "WS003", Number = 3, Name = "Moss Steps", Unlocked = true, Completed = true, Stars = 3, Chapter = "Lost Jungle", Accent = Color.green },
                new LevelTile { Id = "WS004", Number = 4, Name = "River Bend", Unlocked = true, Chapter = "Lost Jungle", Accent = Color.green },
            });
            view.Canvas.transform.Find("LevelSelect").gameObject.SetActive(true);
            yield return null;
            var list = view.Canvas.transform.Find("LevelSelect/Card/Col/Viewport/List");
            var total = list.GetChild(0).Find("ChapterStars/Total").GetComponent<TMPro.TextMeshProUGUI>();
            Assert.AreEqual("5 / 9", total.text, "chapter star total (2 + 3 of 3 levels)");
            var ws2 = list.Find("WS002/Stars");
            Assert.IsNotNull(ws2, "completed level shows its stars");
            Assert.AreEqual(3, ws2.childCount);
            Assert.AreEqual(UiPalette.Gold, ws2.GetChild(1).GetComponent<UnityEngine.UI.Image>().color, "second star earned");
            Assert.AreEqual(StarReveal.Dim, ws2.GetChild(2).GetComponent<UnityEngine.UI.Image>().color, "third star still to win");
            Assert.IsNull(list.Find("WS004/Stars"), "an unfinished level shows no stars");
            Object.Destroy(view.Canvas.gameObject);
        }

        /// <summary>D-69: the Daily Climb card shows the day's level, twist and streak; locked = no Play.</summary>
        [UnityTest]
        public IEnumerator DailyCard_ShowsLevelTwistStreak_LockedDisablesPlay()
        {
            var view = MainMenuView.Build(k => k);
            Assert.IsNotNull(view.Canvas.transform.Find("Play/Card/Col/Daily"), "Daily Climb button in the Play popup (D-74)");
            view.ShowDaily(new DailyCardData { Date = "Tuesday 1 December", Level = "4. River Bend", Twist = "Time trial", Description = "Finish in 1:05 or faster.", Streak = "Streak: 3 days", PlayLabel = "Play", CanPlay = true });
            yield return null;
            Assert.IsTrue(view.DailyOpen);
            var card = view.Canvas.transform.Find("Daily/Card/Col");
            Assert.AreEqual("4. River Bend", card.Find("Level").GetComponent<TMPro.TextMeshProUGUI>().text);
            Assert.AreEqual("Time trial", card.Find("Twist").GetComponent<TMPro.TextMeshProUGUI>().text);
            Assert.IsTrue(card.Find("Play").GetComponent<UnityEngine.UI.Button>().interactable);
            view.ShowDaily(new DailyCardData { Date = "Tuesday 1 December", Twist = "Locked", Description = "Finish Level 2", Streak = "Streak: 0 days", PlayLabel = "Play", CanPlay = false });
            yield return null;
            Assert.IsFalse(card.Find("Play").GetComponent<UnityEngine.UI.Button>().interactable, "locked: no Play");
            view.CloseModals();
            Assert.IsFalse(view.DailyOpen, "Back closes the card");
            Object.Destroy(view.Canvas.gameObject);
        }

        /// <summary>ENG-6: our own rating link in Credits; the one-time ask comes only after three finished levels.</summary>
        [UnityTest]
        public IEnumerator Credits_HasRateButton_AskOnlyAfterThreeLevels_Once()
        {
            var view = MainMenuView.Build(k => k);
            var ov = Overlays.Build(k => k);
            ov.Settings.OnRate = () => { }; ov.Settings.OnCredits = () => { };
            ov.Settings.Open(new WildSummit.Core.Data.SettingsData());
            yield return null;
            var rate = FindByName(ov.Canvas.transform, "Rate");
            Assert.IsNotNull(rate, "Rate button in Settings (D-74)");
            Assert.IsTrue(rate.gameObject.activeInHierarchy);
            Assert.IsTrue(FindByName(ov.Canvas.transform, "Credits").gameObject.activeInHierarchy, "Credits button in Settings");
            Assert.IsFalse(WildSummit.Game.MainMenuController.ShouldAskForRating(2, false), "not before three levels");
            Assert.IsTrue(WildSummit.Game.MainMenuController.ShouldAskForRating(3, false), "after three levels");
            Assert.IsFalse(WildSummit.Game.MainMenuController.ShouldAskForRating(5, true), "only once");
            StringAssert.Contains("details?id=", WildSummit.Game.MainMenuController.StoreUrl);
            Object.Destroy(view.Canvas.gameObject); Object.Destroy(ov.Canvas.gameObject);
        }

        /// <summary>
        /// Owner report (D-72): the banner must never cover UI. With a simulated 160 px banner every modal card and every
        /// main-menu button stays above the banner line; with the banner gone the cards return to the centre.
        /// </summary>
        [UnityTest]
        public IEnumerator Banner_NeverCoversCardsOrMenuButtons()
        {
            var view = MainMenuView.Build(k => k);
            var ov = Overlays.Build(k => k);
            yield return null;
            const float banner = 160f;
            UiKit.ApplyBannerInset(banner);
            view.Canvas.transform.Find("LevelSelect").gameObject.SetActive(true);
            view.ShowDaily(new DailyCardData { Date = "d", Level = "l", Twist = "t", Description = "x", Streak = "s", PlayLabel = "Play", CanPlay = true });
            ov.ShowResults("Time 1:00", "Falls 0", "Discovery found", true, true, "note");
            ov.Settings.Open(new WildSummit.Core.Data.SettingsData());
            yield return null;
            var corners = new Vector3[4];
            foreach (var card in new[] { view.Canvas.transform.Find("LevelSelect/Card"), view.Canvas.transform.Find("Daily/Card"), ov.Canvas.transform.Find("Results/Card"), ov.Settings != null ? FindCard(ov) : null })
            {
                if (card == null) continue;
                ((RectTransform)card).GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].y, banner - 1f, card.parent.name + " card bottom stays above the banner");
                Assert.LessOrEqual(corners[1].y, Screen.height + 1f, card.parent.name + " card top stays on screen");
            }
            foreach (var name in new[] { "Play", "Settings", "Privacy", "Exit" })
            {
                var b = view.Canvas.transform.Find("SafeArea/Content/Buttons/" + name) as RectTransform;
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                b.GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].y, banner - 1f, name + " button above the banner");
            }
            Assert.GreaterOrEqual(view.BottomReserve, 110f, "menu keeps at least the designed strip");
            UiKit.ApplyBannerInset(0f);
            yield return null;
            Assert.AreEqual(0f, ((RectTransform)ov.Canvas.transform.Find("Results/Card")).anchoredPosition.y, 0.01f, "no banner: cards centred again");
            Object.Destroy(view.Canvas.gameObject); Object.Destroy(ov.Canvas.gameObject);
        }

        private static Transform FindByName(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>D-74: main menu = Play / Settings / Privacy Policy / Exit; Play opens a popup with the game modes.</summary>
        [UnityTest]
        public IEnumerator MainMenu_FourButtons_PlayPopupHasModes_ContinueOnlyWithProgress()
        {
            var view = MainMenuView.Build(k => k);
            yield return null;
            var buttons = view.Canvas.transform.Find("SafeArea/Content/Buttons");
            Assert.AreEqual(4, buttons.childCount, "Play, Settings, Privacy Policy, Exit");
            foreach (var n in new[] { "Play", "Settings", "Privacy", "Exit" }) Assert.IsNotNull(buttons.Find(n), n);
            Assert.IsFalse(view.PlayOpen);
            buttons.Find("Play").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(view.PlayOpen, "Play opens the popup");
            var popup = view.Canvas.transform.Find("Play/Card/Col");
            foreach (var n in new[] { "Continue", "New", "Daily", "Levels", "Back" }) Assert.IsNotNull(popup.Find(n), n);
            view.SetContinueVisible(false);
            Assert.IsFalse(popup.Find("Continue").gameObject.activeSelf, "no Continue without progress");
            view.SetContinueVisible(true);
            Assert.IsTrue(popup.Find("Continue").gameObject.activeSelf);
            bool exit = false; view.OnExit = () => exit = true;
            buttons.Find("Exit").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(exit, "Exit asks to leave");
            view.CloseModals();
            Assert.IsFalse(view.PlayOpen);
            Object.Destroy(view.Canvas.gameObject);
        }

        /// <summary>D-74: links that leave the app sit behind a grown-up check; a wrong answer does nothing.</summary>
        [UnityTest]
        public IEnumerator GrownUpCheck_RightAnswerPasses_WrongAnswerBlocks()
        {
            var ov = Overlays.Build(k => k);
            yield return null;
            int passed = 0;
            ov.AskGrownUp(() => passed++);
            Assert.IsTrue(ov.GateOpen);
            var answers = FindByName(ov.Canvas.transform, "Answers");
            answers.GetChild((ov.GateCorrectIndex + 1) % 3).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreEqual(0, passed, "wrong answer: nothing opens");
            Assert.IsFalse(ov.GateOpen);
            ov.AskGrownUp(() => passed++);
            answers.GetChild(ov.GateCorrectIndex).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreEqual(1, passed, "right answer: the link opens");
            Object.Destroy(ov.Canvas.gameObject);
        }

        private static Transform FindCard(Overlays ov)
        {
            foreach (var t in ov.Canvas.GetComponentsInChildren<Transform>(true)) if (t.name == "Card" && t.parent.name == "Settings") return t;
            return null;
        }

        [UnityTest]
        public IEnumerator Hud_SlotWithIcon_ShowsIconAndCount_EmptySlotHidesBoth()
        {
            var hud = HudView.Build(k => k);
            var icon = UiKit.Theme != null ? UiKit.Theme.glyphStar : null;
            hud.SetSlot(0, "Food", 2, icon);
            hud.SetSlot(1, "Bandage", 1, null);
            hud.SetSlot(2, "", 0, null);
            yield return null;
            var s0 = hud.SlotButtons[0].transform;
            Assert.IsTrue(s0.Find("IconClip/Icon").GetComponent<UnityEngine.UI.Image>().enabled, "icon shown");
            Assert.IsTrue(s0.Find("Count").gameObject.activeSelf, "count badge shown");
            StringAssert.Contains("Bandage", hud.SlotButtons[1].GetComponentInChildren<TMPro.TextMeshProUGUI>(true).text, "text fallback without icon");
            Assert.IsFalse(hud.SlotButtons[2].transform.Find("Count").gameObject.activeSelf, "empty slot has no badge");
            Object.Destroy(hud.Canvas.gameObject);
        }
    }
}
