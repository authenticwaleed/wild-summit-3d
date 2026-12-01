using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>
    /// Gameplay HUD + touch controls (master §5, §8; Guide §6.12; styled after the owner's UI guide, D-51).
    /// Red health / cyan stamina / orange energy bars with icons AND numbers (never colour only), gold objective,
    /// touch prompts, receiver signal badge, quick slots with item icons, round touch buttons with glyphs and labels.
    /// Built at runtime; strings come from the caller.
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
        public System.Action OnMap, OnToggleView;
        private RectTransform _guide, _guideArrow;
        private TextMeshProUGUI _guideLabel;
        private Image _promptBg, _toastBg;
        private readonly Image[] _slotIcons = new Image[4];
        private RectTransform _slotsRect;
        private readonly GameObject[] _slotBadges = new GameObject[4];
        private readonly TextMeshProUGUI[] _slotCounts = new TextMeshProUGUI[4];
        private float _toastUntil;
        private readonly RectTransform[] _scalable = new RectTransform[16];
        private int _scalableCount;

        private static readonly Color ButtonBg = new Color(0.02f, 0.07f, 0.13f, 0.42f);
        private static readonly Color ButtonBgPressed = new Color(0.95f, 0.70f, 0.24f, 0.75f);

        public static HudView Build(System.Func<string, string> L)
        {
            var v = new HudView();
            var th = UiKit.Theme;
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
            var baseImg = UiKit.Circle(stickArea.transform, "Base", new Color(0.02f, 0.07f, 0.13f, 0.38f), 280);
            var group = baseImg.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0.6f; group.blocksRaycasts = false;
            if (th != null && th.ring != null)
            {
                var ring = UiKit.Icon(baseImg.transform, "Ring", th.ring, 280, new Color(1f, 1f, 1f, 0.55f));
                UiKit.Stretch(ring.rectTransform);
            }
            var knob = UiKit.Circle(stickArea.transform, "Knob", new Color(0.96f, 0.93f, 0.86f, 0.85f), 124);
            if (th != null) UiKit.DropShadow(knob, 5f, 0.35f);
            stick.Base = baseImg.rectTransform; stick.Knob = knob.rectTransform; stick.BaseGroup = group;
            v.Touch.Stick = stick;

            v.RightCluster = UiKit.Rect(v.Controls, "RightCluster");
            v.Touch.Grab = v.RoundBtn(v.RightCluster, "Grab", L("button.grab"), th?.glyphGrab, 236, new Vector2(-175, 235));
            v.Touch.Jump = v.RoundBtn(v.RightCluster, "Jump", L("button.jump"), th?.glyphJump, 164, new Vector2(-410, 130));
            v.Touch.Use = v.RoundBtn(v.RightCluster, "Use", L("button.use"), th?.glyphUse, 164, new Vector2(-175, 480));
            v.SprintButton = v.RoundBtn(v.RightCluster, "Sprint", L("button.sprint"), th?.glyphRun, 140, new Vector2(-405, 345));
            v.Touch.Sprint = v.SprintButton;
            v.Touch.Crouch = v.RoundBtn(v.RightCluster, "Crouch", L("button.crouch"), th?.glyphCrouch, 140, new Vector2(-625, 120));

            v.LeftCluster = UiKit.Rect(v.Controls, "LeftCluster");

            // pause (top right)
            v.Touch.Pause = v.RoundBtn(safe, "Pause", th != null && th.glyphPause != null ? "" : "II", th?.glyphPause, 100, new Vector2(-72, -72), anchor: new Vector2(1, 1));

            // map (top right, left of pause; hidden with the controls while a modal is open)
            var map = UiKit.IconButton(v.Controls, "Map", th?.glyphMap, 92, () => v.OnMap?.Invoke(), "M");
            UiKit.Place((RectTransform)map.transform, new Vector2(1, 1), new Vector2(92, 92), new Vector2(-188, -72), new Vector2(0.5f, 0.5f));
            // camera view switch (third ↔ first person)
            var view = UiKit.IconButton(v.Controls, "View", th?.glyphView, 92, () => v.OnToggleView?.Invoke(), "V");
            UiKit.Place((RectTransform)view.transform, new Vector2(1, 1), new Vector2(92, 92), new Vector2(-298, -72), new Vector2(0.5f, 0.5f));

            // quick slots: 2x2 grid on the left edge above the stick (KI-024: a bottom-centre bar covered Rowan's legs
            // in third person); mirrored to the right edge in the left-handed layout (ApplyLayout)
            var slots = UiKit.Rect(safe, "Slots");
            UiKit.Place(slots, new Vector2(0f, 0f), new Vector2(2 * 124 + 8, 2 * 124 + 8), new Vector2(36f, 440f), new Vector2(0f, 0f));
            v._slotsRect = slots;
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, row = i / 2;
                var b = UiKit.Button(slots, "Slot" + i, "", null, new Vector2(112, 112), 24, new Color(0.02f, 0.07f, 0.13f, 0.45f));
                UiKit.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(112, 112), new Vector2(60 + col * 124, -(60 + row * 124)), new Vector2(0.5f, 0.5f));
                var slotLabel = b.GetComponentInChildren<TextMeshProUGUI>();
                slotLabel.textWrappingMode = TextWrappingModes.NoWrap;   // "Bandage" must not break mid-word
                slotLabel.enableAutoSizing = true; slotLabel.fontSizeMin = 14; slotLabel.fontSizeMax = 24;
                // icon area (masked to the rounded tile so the art's square background gets rounded corners)
                var clip = UiKit.Panel(b.transform, "IconClip", th != null ? Color.white : new Color(1, 1, 1, 0), 18f);
                UiKit.Stretch(clip.rectTransform, 8, 8, 8, 8);
                if (th != null) clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var icon = UiKit.Image(clip.transform, "Icon", Color.white);
                UiKit.Stretch(icon.rectTransform);
                icon.preserveAspect = true; icon.enabled = false;
                v._slotIcons[i] = icon;
                var badge = UiKit.Circle(b.transform, "Count", UiPalette.Gold, 44);
                UiKit.Place(badge.rectTransform, new Vector2(1, 0), new Vector2(44, 44), new Vector2(8, -8), new Vector2(1, 0));
                if (th != null) UiKit.DropShadow(badge, 3f, 0.4f);
                var count = UiKit.Text(badge.transform, "N", "", 26, UiPalette.Navy, TextAlignmentOptions.Center, true);
                UiKit.Stretch(count.rectTransform);
                badge.gameObject.SetActive(false);
                v._slotBadges[i] = badge.gameObject; v._slotCounts[i] = count;
                v.SlotButtons[i] = b;
                v.Touch.Slots[i] = b.gameObject.AddComponent<HoldButton>();
            }

            // --- info layer: portrait + vitals (top left)
            float barsLeft = 30f;
            if (th != null && th.rowanPortrait != null)
            {
                var ringBg = UiKit.Circle(safe, "Portrait", UiPalette.Gold, 122);
                UiKit.Place(ringBg.rectTransform, new Vector2(0, 1), new Vector2(122, 122), new Vector2(26, -20), new Vector2(0, 1));
                UiKit.DropShadow(ringBg, 4f, 0.4f);
                var inner = UiKit.Circle(ringBg.transform, "Clip", UiPalette.NavyLight, 110);
                UiKit.Place(inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(110, 110), Vector2.zero);
                inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var face = UiKit.Icon(inner.transform, "Rowan", th.rowanPortrait, 110);
                UiKit.Stretch(face.rectTransform);
                barsLeft = 162f;
            }
            var bars = UiKit.Rect(safe, "Vitals");
            UiKit.Place(bars, new Vector2(0, 1), new Vector2(470, 180), new Vector2(barsLeft, -22), new Vector2(0, 1));
            v.Health = UiKit.MakeBar(bars, "Health", L("hud.health"), UiPalette.HealthRed, new Vector2(470, 44), th?.glyphHeart);
            UiKit.Place(v.Health.Root, new Vector2(0, 1), new Vector2(470, 44), new Vector2(0, 0), new Vector2(0, 1));
            v.Stamina = UiKit.MakeBar(bars, "Stamina", L("hud.stamina"), UiPalette.StaminaCyan, new Vector2(470, 44), th?.glyphBolt);
            UiKit.Place(v.Stamina.Root, new Vector2(0, 1), new Vector2(470, 44), new Vector2(0, -52), new Vector2(0, 1));
            v.Energy = UiKit.MakeBar(bars, "Energy", L("hud.energy"), UiPalette.EnergyOrange, new Vector2(470, 44), th?.glyphEnergy);
            UiKit.Place(v.Energy.Root, new Vector2(0, 1), new Vector2(470, 44), new Vector2(0, -104), new Vector2(0, 1));
            v.StaminaWarning = UiKit.Title(bars, "StaminaWarning", "! " + L("hud.stamina_low"), 30, UiPalette.StaminaCyan, 0.2f, TextAlignmentOptions.MidlineLeft);
            UiKit.Place(v.StaminaWarning.rectTransform, new Vector2(0, 1), new Vector2(470, 40), new Vector2(0, -164), new Vector2(0, 1));
            v.StaminaWarning.gameObject.SetActive(false);

            // objective banner (top center)
            var objBg = UiKit.Panel(safe, "ObjectivePanel", new Color(0.03f, 0.10f, 0.19f, 0.78f), 22f);
            UiKit.Place(objBg.rectTransform, new Vector2(0.5f, 1), new Vector2(860, 74), new Vector2(0, -22), new Vector2(0.5f, 1));
            if (th != null)
            {
                var o = objBg.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.95f, 0.70f, 0.24f, 0.45f); o.effectDistance = new Vector2(2, -2);
            }
            float objLeft = 18f;
            if (th != null && th.glyphDiamond != null)
            {
                var dia = UiKit.Icon(objBg.transform, "Diamond", th.glyphDiamond, 34, UiPalette.Gold);
                UiKit.Place(dia.rectTransform, new Vector2(0, 0.5f), new Vector2(34, 34), new Vector2(22, 0), new Vector2(0, 0.5f));
                objLeft = 66f;
            }
            v.Objective = UiKit.Title(objBg.transform, "Objective", "", 30, UiPalette.Gold, 0.12f);
            UiKit.Stretch(v.Objective.rectTransform, objLeft, 18, 4, 4);

            // contextual prompt + toast on rounded pills (hidden when empty)
            v._promptBg = UiKit.Panel(safe, "PromptPill", new Color(0.02f, 0.06f, 0.11f, 0.62f), 30f);
            UiKit.Place(v._promptBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(880, 66), new Vector2(0, -175));
            v.Prompt = UiKit.Title(v._promptBg.transform, "Prompt", "", 32, UiPalette.Cream, 0.1f);
            UiKit.Stretch(v.Prompt.rectTransform, 20, 20, 2, 2);
            v._promptBg.gameObject.SetActive(false);
            v._toastBg = UiKit.Panel(safe, "ToastPill", new Color(0.02f, 0.06f, 0.11f, 0.7f), 30f);
            UiKit.Place(v._toastBg.rectTransform, new Vector2(0.5f, 1), new Vector2(1000, 80), new Vector2(0, -200), new Vector2(0.5f, 1));
            v.Toast = UiKit.Title(v._toastBg.transform, "Toast", "", 30, UiPalette.Cream, 0.1f);
            UiKit.Stretch(v.Toast.rectTransform, 20, 20, 2, 2);
            v._toastBg.gameObject.SetActive(false);

            // receiver signal badge (under objective)
            v.SignalRoot = UiKit.Rect(safe, "Signal");
            UiKit.Place(v.SignalRoot, new Vector2(0.5f, 1), new Vector2(260, 130), new Vector2(0, -104), new Vector2(0.5f, 1));
            var sigBadge = UiKit.Circle(v.SignalRoot, "Badge", new Color(0.02f, 0.06f, 0.11f, 0.6f), 78);
            UiKit.Place(sigBadge.rectTransform, new Vector2(0.5f, 1f), new Vector2(78, 78), Vector2.zero, new Vector2(0.5f, 1f));
            if (th != null && th.ring != null) { var r = UiKit.Icon(sigBadge.transform, "Ring", th.ring, 78, new Color(0.35f, 0.78f, 1f, 0.8f)); UiKit.Stretch(r.rectTransform); }
            v.SignalArrow = UiKit.Rect(sigBadge.transform, "Arrow");
            UiKit.Place(v.SignalArrow, new Vector2(0.5f, 0.5f), new Vector2(60, 60), Vector2.zero);
            var shaft = UiKit.Image(v.SignalArrow, "Shaft", UiPalette.StaminaCyan); UiKit.Place(shaft.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(10, 36), new Vector2(0, -7));
            var tipL = UiKit.Image(v.SignalArrow, "TipL", UiPalette.StaminaCyan); UiKit.Place(tipL.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(10, 28), new Vector2(-8, 11)); tipL.rectTransform.localRotation = Quaternion.Euler(0, 0, -40);
            var tipR = UiKit.Image(v.SignalArrow, "TipR", UiPalette.StaminaCyan); UiKit.Place(tipR.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(10, 28), new Vector2(8, 11)); tipR.rectTransform.localRotation = Quaternion.Euler(0, 0, 40);
            v.SignalLabel = UiKit.Title(v.SignalRoot, "Label", L("hud.signal"), 24, UiPalette.StaminaCyan, 0.18f);
            UiKit.Place(v.SignalLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(260, 34), new Vector2(0, 4), new Vector2(0.5f, 0));
            v.SignalRoot.gameObject.SetActive(false);

            // crosshair: small ring + dot
            if (th != null && th.ring != null)
            {
                var ch = UiKit.Icon(safe, "CrosshairRing", th.ring, 26, new Color(1, 1, 1, 0.55f));
                UiKit.Place(ch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(26, 26), Vector2.zero);
            }
            var dot = UiKit.Circle(safe, "Crosshair", new Color(1, 1, 1, 0.85f), 8);
            UiKit.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(8, 8), Vector2.zero);

            // objective guide: gold marker over the next objective with distance; slides to the screen edge with a
            // pointing arrow when the target is off-screen (owner request 2026-11-30). Full-screen space (not safe area).
            v._guide = UiKit.Rect(v.Canvas.transform, "Guide");
            v._guide.anchorMin = v._guide.anchorMax = Vector2.zero; v._guide.pivot = new Vector2(0.5f, 0.5f); v._guide.sizeDelta = new Vector2(120, 120);
            if (th != null && th.ring != null)
            {
                var gr = UiKit.Icon(v._guide, "Ring", th.ring, 72, new Color(0.95f, 0.70f, 0.24f, 0.95f));
                UiKit.Place(gr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(72, 72), Vector2.zero);
                var gbg = UiKit.Circle(v._guide, "Disc", new Color(0.02f, 0.07f, 0.13f, 0.5f), 66);
                UiKit.Place(gbg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(66, 66), Vector2.zero);
                gbg.transform.SetAsFirstSibling();
            }
            var gd = UiKit.Icon(v._guide, "Diamond", th?.glyphDiamond, 34, UiPalette.Gold);
            UiKit.Place(gd.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(34, 34), Vector2.zero);
            v._guideArrow = UiKit.Rect(v._guide, "ArrowPivot");
            UiKit.Place(v._guideArrow, new Vector2(0.5f, 0.5f), new Vector2(10, 10), Vector2.zero);
            var ga = UiKit.Icon(v._guideArrow, "Arrow", th?.glyphArrow, 40, UiPalette.Gold);
            UiKit.Place(ga.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40, 40), new Vector2(0, 58));
            v._guideLabel = UiKit.Title(v._guide, "Distance", "", 26, UiPalette.Cream, 0.22f);
            UiKit.Place(v._guideLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(180, 34), new Vector2(0, -56));
            v._guide.gameObject.SetActive(false);

            v.ApplyLayout(false, 1f);
            return v;
        }

        /// <summary>Round touch button: dark glass circle + ring + white glyph, label underneath (UI guide).</summary>
        private HoldButton RoundBtn(Transform parent, string name, string label, Sprite glyph, float size, Vector2 offset, Vector2? anchor = null)
        {
            var th = UiKit.Theme;
            var a = anchor ?? new Vector2(1, 0);
            var holder = UiKit.Rect(parent, name);
            UiKit.Place(holder, a, new Vector2(size, size), offset, new Vector2(0.5f, 0.5f));
            var img = UiKit.Circle(holder, "Disc", th != null ? ButtonBg : UiPalette.ButtonFill, size, raycast: true);
            UiKit.Stretch(img.rectTransform);
            if (th != null && th.ring != null)
            {
                var ring = UiKit.Icon(img.transform, "Ring", th.ring, size, new Color(1f, 1f, 1f, 0.6f));
                UiKit.Stretch(ring.rectTransform);
            }
            bool hasGlyph = glyph != null;
            if (hasGlyph)
            {
                var g = UiKit.Icon(img.transform, "Glyph", glyph, size * 0.5f, UiPalette.Cream);
                UiKit.Place(g.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.5f, size * 0.5f), Vector2.zero);
            }
            if (!string.IsNullOrEmpty(label))
            {
                if (hasGlyph)
                {
                    var t = UiKit.Title(holder, "Label", label, 24, UiPalette.Cream, 0.22f);
                    UiKit.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(size + 60, 34), new Vector2(0, -6), new Vector2(0.5f, 1f));
                }
                else
                {
                    var t = UiKit.Title(img.transform, "Label", label, size * 0.2f, UiPalette.Cream, 0.15f);
                    UiKit.Stretch(t.rectTransform);
                }
            }
            if (_scalableCount < _scalable.Length) _scalable[_scalableCount++] = holder;
            var hb = img.gameObject.AddComponent<HoldButton>();
            hb.SetFeedback(img, img.color, th != null ? ButtonBgPressed : new Color(1, 1, 1, 0.4f));
            return hb;
        }

        /// <summary>Left-handed mirrors stick/look/buttons (master §5). Button scale 0.75–1.5.</summary>
        public void ApplyLayout(bool leftHanded, float buttonScale)
        {
            // stick area: bottom 62% of the left (or right) 42% of the screen; look area: the rest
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
            if (Touch.Stick) Touch.Stick.Mirrored = leftHanded;
            if (_slotsRect != null)   // slots sit above the stick, on whichever side the stick is
            {
                var a = leftHanded ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _slotsRect.anchorMin = _slotsRect.anchorMax = a; _slotsRect.pivot = a;
                _slotsRect.anchoredPosition = new Vector2(leftHanded ? -36f : 36f, 440f);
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
            StaminaWarning.rectTransform.anchoredPosition = new Vector2(0, energyVisible ? -164 : -112);
        }

        public void SetObjective(string text) => Objective.text = text ?? string.Empty;

        public void SetPrompt(string text)
        {
            Prompt.text = text ?? string.Empty;
            bool show = Prompt.text.Length > 0;
            if (_promptBg && _promptBg.gameObject.activeSelf != show) _promptBg.gameObject.SetActive(show);
        }

        public void ShowToast(string text, float seconds = 3f)
        {
            Toast.text = text; _toastUntil = Time.unscaledTime + seconds;
            if (_toastBg) _toastBg.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Tick()
        {
            if (Toast.text.Length > 0 && Time.unscaledTime > _toastUntil)
            {
                Toast.text = string.Empty;
                if (_toastBg) _toastBg.gameObject.SetActive(false);
            }
        }

        /// <summary>Signal arrow: angle in degrees relative to view (0 = straight ahead, positive = right).</summary>
        public void SetSignal(bool active, float relativeYawDeg, string label)
        {
            SignalRoot.gameObject.SetActive(active);
            if (!active) return;
            SignalArrow.localRotation = Quaternion.Euler(0, 0, -relativeYawDeg);
            SignalLabel.text = label;
        }

        /// <summary>Quick slot: item icon + count badge when the item has art, otherwise a text label.</summary>
        public void SetSlot(int i, string label, int count, Sprite icon = null)
        {
            var b = SlotButtons[i];
            bool has = count > 0;
            bool useIcon = has && icon != null;
            _slotIcons[i].sprite = icon;
            _slotIcons[i].enabled = useIcon;
            _slotBadges[i].SetActive(useIcon);
            _slotCounts[i].text = useIcon ? count.ToString() : string.Empty;
            UiKit.SetLabel(b, has && !useIcon ? $"{label}\n×{count}" : "");
            b.image.color = has ? new Color(0.05f, 0.17f, 0.29f, 0.85f) : new Color(0.02f, 0.07f, 0.13f, 0.38f);
        }

        /// <summary>
        /// Objective guide. <paramref name="viewport"/> is the target's viewport position (already mirrored when behind the
        /// camera); off-screen targets clamp to an inset rectangle and show an arrow pointing toward them.
        /// </summary>
        public void SetGuide(bool visible, Vector2 viewport, bool onScreen, string label)
        {
            if (_guide == null) return;
            if (!visible) { if (_guide.gameObject.activeSelf) _guide.gameObject.SetActive(false); return; }
            if (!_guide.gameObject.activeSelf) _guide.gameObject.SetActive(true);
            Vector2 size = ((RectTransform)Canvas.transform).rect.size;
            Vector2 c = size * 0.5f, p = Vector2.Scale(viewport, size);
            float l = 120f, r = size.x - 120f, b = 260f, t = size.y - 210f;   // keep clear of the HUD bars, slots and buttons
            if (onScreen)
            {
                p = new Vector2(Mathf.Clamp(p.x, l, r), Mathf.Clamp(p.y, b, t));
                _guideArrow.gameObject.SetActive(false);
            }
            else
            {
                Vector2 d = p - c;
                if (d.sqrMagnitude < 1e-3f) d = Vector2.down;
                float sx = d.x > 0 ? (r - c.x) / d.x : d.x < 0 ? (l - c.x) / d.x : float.MaxValue;
                float sy = d.y > 0 ? (t - c.y) / d.y : d.y < 0 ? (b - c.y) / d.y : float.MaxValue;
                p = c + d * Mathf.Min(sx, sy);
                _guideArrow.gameObject.SetActive(true);
                _guideArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            }
            _guide.anchoredPosition = p;
            _guideLabel.text = label;
        }

        public bool GuideVisible => _guide != null && _guide.gameObject.activeSelf;

        public void SetSprintVisible(bool visible) => SprintButton.transform.parent.gameObject.SetActive(visible);
        public void SetControlsVisible(bool visible) => Controls.gameObject.SetActive(visible);
        public void SetVisible(bool visible) => Canvas.gameObject.SetActive(visible);
    }
}
