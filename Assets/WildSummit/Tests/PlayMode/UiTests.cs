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
        public void TearDown() => UiKit.Theme = _prevTheme;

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
            Assert.IsNotNull(view.Canvas.transform.Find("SafeArea/Content/Buttons/Daily"), "Daily Climb button on the menu");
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
