using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>
    /// Gameplay HUD + touch controls (master §5, §8; Guide §6.12). Red health / cyan stamina bars with numbers (never color only),
    /// gold objective, touch prompts, receiver signal arrow, quick slots, pause. Built at runtime; strings come from the caller.
    /// </summary>
    public sealed class HudView
    {
        public Canvas Canvas;
        public TouchInputSource Touch = new TouchInputSource();
        public UiKit.Bar Health, Stamina, Energy;
        public TextMeshProUGUI Objective, Prompt, Toast, StaminaWarning, SignalLabel;
        public RectTransform SignalRoot, SignalArrow, Controls, LeftCluster, RightCluster, LookRect, StickRect;
        public Button[] SlotButtons = new Button[4];
        public HoldButton SprintButton;
        private float _toastUntil;
        private readonly RectTransform[] _scalable = new RectTransform[16];
        private int _scalableCount;

        public static HudView Build(System.Func<string, string> L)
        {
            var v = new HudView();
            v.Canvas = UiKit.CreateCanvas("HUD", 10);
            var safe = UiKit.Stretch(UiKit.Rect(v.Canvas.transform, "SafeArea"));
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // --- touch layer (look area first so buttons sit above it)
            v.Controls = UiKit.Stretch(UiKit.Rect(safe, "Controls"));
            var look = UiKit.Image(v.Controls, "LookArea", new Color(0, 0, 0, 0), raycast: true);
            v.LookRect = look.rectTransform;
            v.Touch.Look = look.gameObject.AddComponent<LookArea>();

            var stickArea = UiKit.Image(v.Controls, "StickArea", new Color(0, 0, 0, 0), raycast: true);
            v.StickRect = stickArea.rectTransform;
            var stick = stickArea.gameObject.AddComponent<VirtualStick>();
            var baseImg = UiKit.Image(stickArea.transform, "Base", new Color(1, 1, 1, 0.12f));
            baseImg.rectTransform.sizeDelta = new Vector2(260, 260);
            var knob = UiKit.Image(stickArea.transform, "Knob", new Color(1, 1, 1, 0.35f));
            knob.rectTransform.sizeDelta = new Vector2(120, 120);
            stick.Base = baseImg.rectTransform; stick.Knob = knob.rectTransform;
            baseImg.gameObject.SetActive(false);
            v.Touch.Stick = stick;

            v.RightCluster = UiKit.Rect(v.Controls, "RightCluster");
            v.Touch.Grab = v.HoldBtn(v.RightCluster, "Grab", L("button.grab"), new Vector2(240, 240), new Vector2(-150, 230), 44);
            v.Touch.Jump = v.HoldBtn(v.RightCluster, "Jump", L("button.jump"), new Vector2(170, 170), new Vector2(-370, 120), 36);
            v.Touch.Use = v.HoldBtn(v.RightCluster, "Use", L("button.use"), new Vector2(170, 170), new Vector2(-150, 470), 36);
            v.SprintButton = v.HoldBtn(v.RightCluster, "Sprint", L("button.sprint"), new Vector2(150, 150), new Vector2(-380, 330), 32);
            v.Touch.Sprint = v.SprintButton;

            v.LeftCluster = UiKit.Rect(v.Controls, "LeftCluster");

            // pause (top right)
            v.Touch.Pause = v.HoldBtn(safe, "Pause", "II", new Vector2(110, 110), new Vector2(-70, -70), 44, anchor: new Vector2(1, 1));

            // quick slots (bottom center)
            var slots = UiKit.Rect(safe, "Slots");
            UiKit.Place(slots, new Vector2(0.5f, 0f), new Vector2(4 * 130, 120), new Vector2(0, 70));
            for (int i = 0; i < 4; i++)
            {
                var b = UiKit.Button(slots, "Slot" + i, "", null, new Vector2(118, 110), 24, UiPalette.NavyTranslucent);
                UiKit.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(118, 110), new Vector2(64 + i * 130, 0), new Vector2(0.5f, 0.5f));
                var slotLabel = b.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                slotLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;   // "Bandage" must not break mid-word
                slotLabel.enableAutoSizing = true; slotLabel.fontSizeMin = 14; slotLabel.fontSizeMax = 24;
                v.SlotButtons[i] = b;
                v.Touch.Slots[i] = b.gameObject.AddComponent<HoldButton>();
            }

            // --- info layer
            var bars = UiKit.Rect(safe, "Vitals");
            UiKit.Place(bars, new Vector2(0, 1), new Vector2(560, 170), new Vector2(30, -24), new Vector2(0, 1));
            v.Health = UiKit.MakeBar(bars, "Health", L("hud.health"), UiPalette.HealthRed, new Vector2(560, 48));
            UiKit.Place(v.Health.Root, new Vector2(0, 1), new Vector2(560, 48), new Vector2(0, 0), new Vector2(0, 1));
            v.Stamina = UiKit.MakeBar(bars, "Stamina", L("hud.stamina"), UiPalette.StaminaCyan, new Vector2(560, 48));
            UiKit.Place(v.Stamina.Root, new Vector2(0, 1), new Vector2(560, 48), new Vector2(0, -56), new Vector2(0, 1));
            v.Energy = UiKit.MakeBar(bars, "Energy", L("hud.energy"), UiPalette.EnergyOrange, new Vector2(560, 48));
            UiKit.Place(v.Energy.Root, new Vector2(0, 1), new Vector2(560, 48), new Vector2(0, -112), new Vector2(0, 1));
            v.StaminaWarning = UiKit.Text(bars, "StaminaWarning", "! " + L("hud.stamina_low"), 30, UiPalette.StaminaCyan, TextAlignmentOptions.MidlineLeft, true);
            UiKit.Place(v.StaminaWarning.rectTransform, new Vector2(0, 1), new Vector2(560, 40), new Vector2(0, -172), new Vector2(0, 1));
            v.StaminaWarning.gameObject.SetActive(false);

            var objBg = UiKit.Image(safe, "ObjectivePanel", UiPalette.NavyTranslucent);
            UiKit.Place(objBg.rectTransform, new Vector2(0.5f, 1), new Vector2(820, 70), new Vector2(0, -24), new Vector2(0.5f, 1));
            v.Objective = UiKit.Text(objBg.transform, "Objective", "", 32, UiPalette.Gold, TextAlignmentOptions.Center, true);
            UiKit.Stretch(v.Objective.rectTransform, 16, 16, 4, 4);

            v.Prompt = UiKit.Text(safe, "Prompt", "", 34, UiPalette.Cream);
            UiKit.Place(v.Prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000, 120), new Vector2(0, -170));
            v.Toast = UiKit.Text(safe, "Toast", "", 32, UiPalette.Cream);
            UiKit.Place(v.Toast.rectTransform, new Vector2(0.5f, 1), new Vector2(1100, 110), new Vector2(0, -190), new Vector2(0.5f, 1));

            // receiver signal widget (under objective)
            v.SignalRoot = UiKit.Rect(safe, "Signal");
            UiKit.Place(v.SignalRoot, new Vector2(0.5f, 1), new Vector2(240, 120), new Vector2(0, -100), new Vector2(0.5f, 1));
            v.SignalArrow = UiKit.Rect(v.SignalRoot, "Arrow");
            UiKit.Place(v.SignalArrow, new Vector2(0.5f, 0.62f), new Vector2(70, 70), Vector2.zero);
            var shaft = UiKit.Image(v.SignalArrow, "Shaft", UiPalette.StaminaCyan); UiKit.Place(shaft.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12, 46), new Vector2(0, -8));
            var tipL = UiKit.Image(v.SignalArrow, "TipL", UiPalette.StaminaCyan); UiKit.Place(tipL.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12, 34), new Vector2(-10, 14)); tipL.rectTransform.localRotation = Quaternion.Euler(0, 0, -40);
            var tipR = UiKit.Image(v.SignalArrow, "TipR", UiPalette.StaminaCyan); UiKit.Place(tipR.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12, 34), new Vector2(10, 14)); tipR.rectTransform.localRotation = Quaternion.Euler(0, 0, 40);
            v.SignalLabel = UiKit.Text(v.SignalRoot, "Label", L("hud.signal"), 24, UiPalette.StaminaCyan);
            UiKit.Place(v.SignalLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(240, 34), new Vector2(0, 4), new Vector2(0.5f, 0));
            v.SignalRoot.gameObject.SetActive(false);

            // crosshair
            var dot = UiKit.Image(safe, "Crosshair", new Color(1, 1, 1, 0.8f));
            UiKit.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(10, 10), Vector2.zero);

            v.ApplyLayout(false, 1f);
            return v;
        }

        private HoldButton HoldBtn(Transform parent, string name, string label, Vector2 size, Vector2 offset, float font, Vector2? anchor = null)
        {
            var img = UiKit.Image(parent, name, UiPalette.ButtonFill, raycast: true);
            var a = anchor ?? new Vector2(1, 0);
            UiKit.Place(img.rectTransform, a, size, offset, new Vector2(0.5f, 0.5f));
            var t = UiKit.Text(img.transform, "Label", label, font, UiPalette.Cream, TextAlignmentOptions.Center, true);
            UiKit.Stretch(t.rectTransform);
            if (_scalableCount < _scalable.Length) _scalable[_scalableCount++] = img.rectTransform;
            return img.gameObject.AddComponent<HoldButton>();
        }

        /// <summary>Left-handed mirrors stick/look/buttons (master §5). Button scale 0.75–1.5.</summary>
        public void ApplyLayout(bool leftHanded, float buttonScale)
        {
            // stick area: bottom 60% of the left (or right) 42% of the screen; look area: the rest
            if (!leftHanded)
            {
                Anchor(StickRect, new Vector2(0, 0), new Vector2(0.42f, 0.62f));
                Anchor(LookRect, new Vector2(0.42f, 0), new Vector2(1, 1));
                Anchor(RightCluster, new Vector2(0, 0), new Vector2(1, 1));
                RightCluster.localScale = Vector3.one;
            }
            else
            {
                Anchor(StickRect, new Vector2(0.58f, 0), new Vector2(1, 0.62f));
                Anchor(LookRect, new Vector2(0, 0), new Vector2(0.58f, 1));
                Anchor(RightCluster, new Vector2(0, 0), new Vector2(1, 1));
                RightCluster.localScale = new Vector3(-1, 1, 1);   // mirror positions…
            }
            for (int i = 0; i < _scalableCount; i++)
            {
                var rt = _scalable[i];
                if (!rt) continue;
                float sx = leftHanded && rt.parent == RightCluster ? -buttonScale : buttonScale; // …but keep labels readable
                rt.localScale = new Vector3(sx, buttonScale, 1);
            }
        }

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max) { rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        public void SetVitals(float h, float hMax, float s, float sMax, float e, float eMax, bool energyVisible, bool staminaLow)
        {
            Health.Set(h, hMax); Stamina.Set(s, sMax);
            Energy.Root.gameObject.SetActive(energyVisible);
            if (energyVisible) Energy.Set(e, eMax);
            bool blink = staminaLow && (Time.unscaledTime % 0.6f) < 0.4f;
            StaminaWarning.gameObject.SetActive(blink);
            if (StaminaWarning.rectTransform.anchoredPosition.y > -200f)
                StaminaWarning.rectTransform.anchoredPosition = new Vector2(0, energyVisible ? -172 : -116);
        }

        public void SetObjective(string text) => Objective.text = text ?? string.Empty;
        public void SetPrompt(string text) => Prompt.text = text ?? string.Empty;

        public void ShowToast(string text, float seconds = 3f) { Toast.text = text; _toastUntil = Time.unscaledTime + seconds; }

        public void Tick() { if (Toast.text.Length > 0 && Time.unscaledTime > _toastUntil) Toast.text = string.Empty; }

        /// <summary>Signal arrow: angle in degrees relative to view (0 = straight ahead, positive = right).</summary>
        public void SetSignal(bool active, float relativeYawDeg, string label)
        {
            SignalRoot.gameObject.SetActive(active);
            if (!active) return;
            SignalArrow.localRotation = Quaternion.Euler(0, 0, -relativeYawDeg);
            SignalLabel.text = label;
        }

        public void SetSlot(int i, string label, int count)
        {
            var b = SlotButtons[i];
            UiKit.SetLabel(b, count > 0 ? $"{label}\n×{count}" : "");
            b.image.color = count > 0 ? UiPalette.NavyPanel : UiPalette.NavyTranslucent;
        }

        public void SetSprintVisible(bool visible) => SprintButton.gameObject.SetActive(visible);
        public void SetControlsVisible(bool visible) => Controls.gameObject.SetActive(visible);
        public void SetVisible(bool visible) => Canvas.gameObject.SetActive(visible);
    }
}
