using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>
    /// UI art set (UI polish, D-51): generated shape/glyph sprites plus owner-provided art (Rowan renders, hazard icons).
    /// Built by WildSummit.EditorTools.Art.UiArtBuilder and referenced from <see cref="GameDatabase.uiTheme"/>.
    /// The UI falls back to flat shapes when a sprite is missing, so a partial theme never breaks screens.
    /// </summary>
    [CreateAssetMenu(menuName = "Wild Summit/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        [Header("Shapes (generated)")]
        public Sprite roundedRect;      // 9-slice, corner radius 32 px, border 34 px
        public Sprite circle;
        public Sprite ring;
        public Sprite softShadow;       // 9-slice soft drop shadow
        public Sprite sheen;            // vertical highlight gradient for buttons
        public Sprite sheenRounded;     // 9-slice rounded highlight that fades to transparent (button gloss)

        [Header("Glyphs (generated, white on transparent)")]
        public Sprite glyphGrab;
        public Sprite glyphJump;
        public Sprite glyphRun;
        public Sprite glyphUse;
        public Sprite glyphPause;
        public Sprite glyphPlay;
        public Sprite glyphHeart;
        public Sprite glyphBolt;
        public Sprite glyphEnergy;
        public Sprite glyphSignal;
        public Sprite glyphFlag;
        public Sprite glyphLock;
        public Sprite glyphGear;
        public Sprite glyphStar;
        public Sprite glyphBack;
        public Sprite glyphDiamond;
        public Sprite glyphMap;
        public Sprite glyphInventory;
        public Sprite glyphCold;
        public Sprite glyphHeat;
        public Sprite glyphSpeaker;
        public Sprite glyphSpeakerOff;
        public Sprite glyphArrow;       // navigation pointer (points up)
        public Sprite glyphCrouch;
        public Sprite glyphView;        // eye: camera view switch

        [Header("Owner art (from the provided references)")]
        public Sprite logo;             // owner art pack 2026-11-30 (DejaVu Sans Bold lettering)
        public Sprite rowanFull;        // canonical orange Rowan, transparent
        public Sprite rowanPortrait;    // head crop for the HUD badge
        public Sprite hazardRockfall;
        public Sprite hazardLava;
        public Sprite hazardWind;
        public Sprite hazardIce;
        public Sprite hazardBridge;
    }
}
