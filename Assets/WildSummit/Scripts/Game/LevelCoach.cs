using System;
using System.Collections.Generic;
using UnityEngine;
using WildSummit.UI;

namespace WildSummit.Game
{
    /// <summary>
    /// "How to play" cards for each level (owner request, D-76: the players are under 13). One idea per card, short words, and the
    /// on-screen control it is about. Shown the first time a level is played (remembered in settings) and from the pause menu.
    /// </summary>
    public static class LevelCoach
    {
        /// <summary>Tests and robot runs switch the cards off (they pause the game).</summary>
        public static bool Enabled = true;

        public enum Control { None, Stick, Look, Jump, Grab, Use, Sprint }

        struct Step { public string Key; public Control Target; public Func<WildSummit.Core.Definitions.UiTheme, Sprite> Icon; }

        static readonly Dictionary<string, Step[]> Steps = new Dictionary<string, Step[]>
        {
            ["WS001"] = new[]
            {
                new Step { Key = "coach.walk", Target = Control.Stick, Icon = t => t.glyphRun },
                new Step { Key = "coach.look", Target = Control.Look, Icon = t => t.glyphView },
                new Step { Key = "coach.jump", Target = Control.Jump, Icon = t => t.glyphJump },
                new Step { Key = "coach.gear", Target = Control.None, Icon = t => t.glyphInventory },   // D-81: collect all 10 pieces
                new Step { Key = "coach.arrows", Target = Control.None, Icon = t => t.glyphArrow },
            },
            ["WS002"] = new[]
            {
                new Step { Key = "coach.gear2", Target = Control.None, Icon = t => t.glyphInventory },   // D-81: 10 pieces in every level
                new Step { Key = "coach.climb", Target = Control.Grab, Icon = t => t.glyphGrab },
                new Step { Key = "coach.use", Target = Control.Use, Icon = t => t.glyphUse },
                new Step { Key = "coach.bridge", Target = Control.Sprint, Icon = t => t.hazardBridge },
            },
            ["WS003"] = new[]
            {
                new Step { Key = "coach.gear2", Target = Control.None, Icon = t => t.glyphInventory },   // D-81: 10 pieces in every level
                new Step { Key = "coach.waterfall", Target = Control.None, Icon = t => t.glyphDiamond },
                new Step { Key = "coach.stamina", Target = Control.Grab, Icon = t => t.glyphBolt },
            },
            ["WS004"] = new[]
            {
                new Step { Key = "coach.gear2", Target = Control.None, Icon = t => t.glyphInventory },   // D-81: 10 pieces in every level
                new Step { Key = "coach.rocks", Target = Control.None, Icon = t => t.hazardRockfall },
                new Step { Key = "coach.run", Target = Control.Sprint, Icon = t => t.glyphRun },
            },
            ["WS005"] = new[]
            {
                new Step { Key = "coach.gear2", Target = Control.None, Icon = t => t.glyphInventory },   // D-81: 10 pieces in every level
                new Step { Key = "coach.ownway", Target = Control.None, Icon = t => t.glyphFlag },
                new Step { Key = "coach.planks", Target = Control.Jump, Icon = t => t.hazardBridge },
            },
        };

        public static bool Has(string levelId) => levelId != null && Steps.ContainsKey(levelId);
        public static int CardCount(string levelId) => Has(levelId) ? Steps[levelId].Length : 0;

        public static List<CoachCard> Cards(string levelId, Func<string, string> L, HudView hud)
        {
            var list = new List<CoachCard>();
            if (!Has(levelId)) return list;
            var th = UiKit.Theme;
            foreach (var s in Steps[levelId])
                list.Add(new CoachCard
                {
                    Title = L(s.Key + ".title"), Body = L(s.Key + ".body"),
                    Icon = th != null && s.Icon != null ? s.Icon(th) : null,
                    Target = Resolve(hud, s.Target),
                });
            return list;
        }

        public static RectTransform Resolve(HudView hud, Control c)
        {
            if (hud == null) return null;
            switch (c)
            {
                case Control.Stick: return hud.StickRect;
                case Control.Look: return hud.LookRect;
                case Control.Jump: return hud.Touch.Jump != null ? (RectTransform)hud.Touch.Jump.transform : null;
                case Control.Grab: return hud.Touch.Grab != null ? (RectTransform)hud.Touch.Grab.transform : null;
                case Control.Use: return hud.Touch.Use != null ? (RectTransform)hud.Touch.Use.transform : null;
                case Control.Sprint: return hud.Touch.Sprint != null ? (RectTransform)hud.Touch.Sprint.transform : null;
                default: return null;
            }
        }
    }
}
