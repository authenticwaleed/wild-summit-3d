using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;

namespace WildSummit.EditorTools.Art
{
    /// <summary>
    /// UI art pass (D-51). Generates UI shapes and white glyph icons with anti-aliased signed-distance drawing (original,
    /// no third-party art), imports the owner's provided references (item icons, hazard icons, Rowan renders) downscaled
    /// for mobile, builds the UiTheme asset and links item icons. Idempotent.
    /// Menu: Wild Summit/Art/Build UI Art · Batch: -executeMethod WildSummit.EditorTools.Art.UiArtBuilder.BuildBatch
    /// </summary>
    public static class UiArtBuilder
    {
        public const string GenFolder = "Assets/WildSummit/Art/UI/Generated";
        public const string OwnerFolder = "Assets/WildSummit/Art/UI/Owner";
        public const string ThemePath = "Assets/WildSummit/Data/UiTheme.asset";
        private const string RefRoot = "Docs/WildSummit/references/HD";   // project-relative (tracked in git LFS)

        [MenuItem("Wild Summit/Art/Build UI Art")]
        public static void BuildMenu() => Debug.Log(Build());

        public static void BuildBatch() => BatchUtil.Run("BuildUiArt", () => Debug.Log(Build()));

        public static string Build()
        {
            Directory.CreateDirectory(GenFolder); Directory.CreateDirectory(OwnerFolder);
            var log = new List<string>();

            // ---- shapes
            WritePng($"{GenFolder}/ui_rounded_rect.png", 128, 128, (x, y) => Fill(Sdf.RoundBox(new Vector2(x, y), new Vector2(64, 64), new Vector2(64, 64), 32f)));
            WritePng($"{GenFolder}/ui_circle.png", 256, 256, (x, y) => Fill(Sdf.Circle(new Vector2(x, y), new Vector2(128, 128), 126f)));
            WritePng($"{GenFolder}/ui_ring.png", 256, 256, (x, y) => Fill(Sdf.Ring(new Vector2(x, y), new Vector2(128, 128), 119f, 12f)));
            WritePng($"{GenFolder}/ui_soft_shadow.png", 128, 128, (x, y) =>
            {
                float d = Sdf.RoundBox(new Vector2(x, y), new Vector2(64, 64), new Vector2(40, 40), 24f);
                return new Color(0, 0, 0, 0.6f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 24f))));
            });
            WritePng($"{GenFolder}/ui_sheen.png", 32, 128, (x, y) => new Color(1, 1, 1, Mathf.Pow(y / 127f, 1.6f)));
            WritePng($"{GenFolder}/ui_sheen_rounded.png", 128, 128, (x, y) =>
            {
                float cover = Mathf.Clamp01(0.5f - Sdf.RoundBox(new Vector2(x, y), new Vector2(64, 64), new Vector2(64, 64), 32f));
                float fade = Mathf.Pow(Mathf.Clamp01((y / 127f - 0.3f) / 0.7f), 1.3f);   // opaque at the top, clear by 30 % height
                return new Color(1, 1, 1, cover * fade);
            });
            log.Add("6 shapes");

            // ---- glyphs (normalised 0..1 coordinates, y up)
            var glyphs = new Dictionary<string, Func<Vector2, float>>
            {
                { "pause", p => Mathf.Min(Sdf.RoundBox(p, V(0.36f, 0.5f), V(0.085f, 0.29f), 0.035f), Sdf.RoundBox(p, V(0.64f, 0.5f), V(0.085f, 0.29f), 0.035f)) },
                { "play", p => Sdf.Polygon(p, V(0.34f, 0.22f), V(0.34f, 0.78f), V(0.8f, 0.5f)) - 0.03f },
                { "jump", p => Min(Sdf.Polygon(p, V(0.5f, 0.88f), V(0.24f, 0.6f), V(0.76f, 0.6f)) - 0.025f,
                                   Sdf.RoundBox(p, V(0.5f, 0.45f), V(0.085f, 0.17f), 0.03f),
                                   Sdf.RoundBox(p, V(0.5f, 0.13f), V(0.32f, 0.045f), 0.045f)) },
                { "run", p => Mathf.Min(Sdf.Polyline(p, 0.065f, V(0.22f, 0.78f), V(0.46f, 0.5f), V(0.22f, 0.22f)),
                                        Sdf.Polyline(p, 0.065f, V(0.52f, 0.78f), V(0.76f, 0.5f), V(0.52f, 0.22f))) },
                { "use", p => Min(Sdf.Capsule(p, V(0.5f, 0.86f), V(0.5f, 0.5f), 0.065f),
                                  Sdf.Polygon(p, V(0.28f, 0.56f), V(0.72f, 0.56f), V(0.5f, 0.31f)) - 0.02f,
                                  Sdf.Polyline(p, 0.055f, V(0.16f, 0.36f), V(0.16f, 0.13f), V(0.84f, 0.13f), V(0.84f, 0.36f))) },
                { "grab", p => Min(Sdf.RoundBox(p, V(0.51f, 0.33f), V(0.21f, 0.18f), 0.08f),
                                   Sdf.Capsule(p, V(0.345f, 0.44f), V(0.33f, 0.74f), 0.048f),
                                   Sdf.Capsule(p, V(0.45f, 0.46f), V(0.45f, 0.84f), 0.05f),
                                   Sdf.Capsule(p, V(0.56f, 0.46f), V(0.565f, 0.82f), 0.05f),
                                   Sdf.Capsule(p, V(0.67f, 0.44f), V(0.69f, 0.71f), 0.046f),
                                   Sdf.Capsule(p, V(0.34f, 0.3f), V(0.14f, 0.5f), 0.055f)) },
                { "heart", p => Min(Sdf.Circle(p, V(0.355f, 0.6f), 0.19f), Sdf.Circle(p, V(0.645f, 0.6f), 0.19f),
                                    Sdf.Polygon(p, V(0.185f, 0.55f), V(0.815f, 0.55f), V(0.5f, 0.16f)) - 0.02f) },
                { "bolt", p => Sdf.Polygon(p, V(0.6f, 0.94f), V(0.22f, 0.46f), V(0.46f, 0.46f), V(0.38f, 0.06f), V(0.78f, 0.56f), V(0.54f, 0.56f)) - 0.015f },
                { "energy", p => Min(Sdf.Circle(p, V(0.39f, 0.42f), 0.25f), Sdf.Circle(p, V(0.61f, 0.42f), 0.25f),
                                     Sdf.Capsule(p, V(0.5f, 0.62f), V(0.54f, 0.82f), 0.035f),
                                     Sdf.RoundBox(p, V(0.67f, 0.79f), V(0.1f, 0.045f), 0.045f, 30f)) },
                { "signal", p => Mathf.Min(Sdf.Circle(p, V(0.5f, 0.18f), 0.075f),
                                           Mathf.Max(Min(Sdf.Ring(p, V(0.5f, 0.18f), 0.3f, 0.085f), Sdf.Ring(p, V(0.5f, 0.18f), 0.52f, 0.085f), Sdf.Ring(p, V(0.5f, 0.18f), 0.74f, 0.085f)),
                                                     Sdf.Polygon(p, V(0.5f, 0.18f), V(-0.4f, 1.1f), V(1.4f, 1.1f)))) },
                { "flag", p => Mathf.Min(Sdf.Capsule(p, V(0.27f, 0.08f), V(0.27f, 0.92f), 0.045f),
                                         Sdf.Polygon(p, V(0.3f, 0.9f), V(0.82f, 0.74f), V(0.3f, 0.56f)) - 0.015f) },
                { "lock", p => Min(Mathf.Max(Sdf.Ring(p, V(0.5f, 0.6f), 0.19f, 0.075f), 0.6f - p.y),
                                   Sdf.Capsule(p, V(0.31f, 0.46f), V(0.31f, 0.6f), 0.0375f),
                                   Sdf.Capsule(p, V(0.69f, 0.46f), V(0.69f, 0.6f), 0.0375f),
                                   Mathf.Max(Sdf.RoundBox(p, V(0.5f, 0.32f), V(0.26f, 0.2f), 0.05f),
                                             -Mathf.Min(Sdf.Circle(p, V(0.5f, 0.36f), 0.05f), Sdf.RoundBox(p, V(0.5f, 0.27f), V(0.022f, 0.07f), 0.02f)))) },
                { "gear", p => Mathf.Max(Gear(p), -Sdf.Circle(p, V(0.5f, 0.5f), 0.1f)) },
                { "star", p => Sdf.Polygon(p, StarPoints(0.44f, 0.19f)) - 0.01f },
                { "back", p => Sdf.Polyline(p, 0.075f, V(0.64f, 0.8f), V(0.34f, 0.5f), V(0.64f, 0.2f)) },
                { "diamond", p => Sdf.Polygon(p, V(0.5f, 0.92f), V(0.86f, 0.5f), V(0.5f, 0.08f), V(0.14f, 0.5f)) - 0.01f },
                { "speaker", p => Mathf.Min(Speaker(p), Mathf.Max(Min(Sdf.Ring(p, V(0.5f, 0.5f), 0.17f, 0.065f), Sdf.Ring(p, V(0.5f, 0.5f), 0.3f, 0.065f)), 0.57f - p.x)) },
                { "speaker_off", p => Min(Speaker(p), Sdf.Capsule(p, V(0.62f, 0.37f), V(0.86f, 0.63f), 0.05f), Sdf.Capsule(p, V(0.62f, 0.63f), V(0.86f, 0.37f), 0.05f)) },
                { "arrow", p => Sdf.Polygon(p, V(0.5f, 0.94f), V(0.84f, 0.16f), V(0.5f, 0.36f), V(0.16f, 0.16f)) - 0.015f },
                // crouching figure (side view): head, bent back, arm, thigh, shin, foot
                { "crouch", p => Min(Sdf.Circle(p, V(0.56f, 0.8f), 0.1f),
                                     Sdf.Capsule(p, V(0.52f, 0.64f), V(0.4f, 0.42f), 0.075f),
                                     Sdf.Capsule(p, V(0.5f, 0.58f), V(0.7f, 0.5f), 0.055f),
                                     Sdf.Capsule(p, V(0.4f, 0.42f), V(0.66f, 0.36f), 0.07f),
                                     Sdf.Capsule(p, V(0.66f, 0.36f), V(0.6f, 0.12f), 0.065f),
                                     Sdf.Capsule(p, V(0.6f, 0.1f), V(0.74f, 0.1f), 0.05f)) },
                // eye: almond outline with pupil
                { "view", p => Mathf.Min(Mathf.Max(Mathf.Max(Sdf.Circle(p, V(0.5f, 0.02f), 0.62f), Sdf.Circle(p, V(0.5f, 0.98f), 0.62f)),
                                                   -Mathf.Max(Mathf.Max(Sdf.Circle(p, V(0.5f, -0.03f), 0.58f), Sdf.Circle(p, V(0.5f, 1.03f), 0.58f)), 0f)),
                                         Sdf.Circle(p, V(0.5f, 0.5f), 0.13f)) },
            };
            const int G = 128;
            foreach (var kv in glyphs)
            {
                var f = kv.Value;
                WritePng($"{GenFolder}/glyph_{kv.Key}.png", G, G, (x, y) => Fill(f(new Vector2((x + 0.5f) / G, (y + 0.5f) / G)) * G));
            }
            log.Add(glyphs.Count + " glyphs");

            // ---- owner art (downscaled copies; originals stay in Docs/)
            var owner = new (string src, string dst, int w, int h)[]
            {
                ("Inventory/food.png", "icon_food.png", 256, 256), ("Inventory/medkit.png", "icon_bandage.png", 256, 256),
                ("Inventory/battery.png", "icon_battery.png", 256, 256), ("Inventory/lantern.png", "icon_headlamp.png", 256, 256),
                ("Inventory/rope.png", "icon_rope.png", 256, 256), ("Inventory/gloves.png", "icon_gloves.png", 256, 256),
                ("Hazards/rockfall.png", "hazard_rockfall.png", 256, 256), ("Hazards/lava.png", "hazard_lava.png", 256, 256),
                ("Hazards/wind.png", "hazard_wind.png", 256, 256), ("Hazards/ice.png", "hazard_ice.png", 256, 256),
                ("Hazards/bridge.png", "hazard_bridge.png", 256, 256), ("Character/three-quarter.png", "rowan_full.png", 512, 768),
            };
            int copied = 0;
            foreach (var (src, dst, w, h) in owner)
            {
                string from = $"{RefRoot}/{src}";
                if (!File.Exists(from)) { log.Add("MISSING " + from); continue; }
                var tex = Load(from);
                var outTex = Downscale(tex, w, h);
                File.WriteAllBytes($"{OwnerFolder}/{dst}", outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(outTex);
                copied++;
            }
            // HUD portrait: square head crop from the front render (1024×1536, head in the top quarter)
            if (File.Exists($"{RefRoot}/Character/front.png"))
            {
                var tex = Load($"{RefRoot}/Character/front.png");
                int size = Mathf.RoundToInt(tex.width * 0.36f);
                int cx = Mathf.RoundToInt(tex.width * 0.49f), top = Mathf.RoundToInt(tex.height * 0.005f);
                var crop = new Texture2D(size, size, TextureFormat.RGBA32, false);
                crop.SetPixels(tex.GetPixels(Mathf.Clamp(cx - size / 2, 0, tex.width - size), tex.height - top - size, size, size));
                crop.Apply();
                var outTex = Downscale(crop, 256, 256);
                File.WriteAllBytes($"{OwnerFolder}/rowan_portrait.png", outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(crop); UnityEngine.Object.DestroyImmediate(outTex);
                copied++;
            }
            log.Add(copied + " owner images");

            // ---- owner art pack 2026-11-30 (procedural flat-style prototypes; see Docs/Art/IncomingPack_2026-11-30)
            string pack = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "Assets_Incoming", "UI"));
            int packed = 0;
            if (Directory.Exists(pack))
            {
                var packFiles = new (string src, string dst, int w, int h)[]
                {
                    ("Items/receiver.png", "icon_receiver.png", 256, 256), ("Items/anchor.png", "icon_anchor.png", 256, 256),
                    ("Items/thermal_pack.png", "icon_thermal_pack.png", 256, 256), ("Items/access_module.png", "icon_access_module.png", 256, 256),
                    ("Items/power_cell.png", "icon_power_cell.png", 256, 256), ("Items/relay_battery.png", "icon_relay_battery.png", 256, 256),
                    ("Items/relay_fuse.png", "icon_relay_fuse.png", 256, 256),
                    ("HUD/run.png", "glyph_pack_run.png", 128, 128), ("HUD/map.png", "glyph_pack_map.png", 128, 128),
                    ("HUD/inventory.png", "glyph_pack_inventory.png", 128, 128), ("HUD/cold.png", "glyph_pack_cold.png", 128, 128),
                    ("HUD/heat.png", "glyph_pack_heat.png", 128, 128),
                    ("logo.png", "logo.png", 1024, 325),
                    ("Chapters/beach_camp.png", "chapter_beach_camp.png", 300, 400), ("Chapters/lost_jungle.png", "chapter_lost_jungle.png", 300, 400),
                    ("Chapters/crystal_caves.png", "chapter_crystal_caves.png", 300, 400), ("Chapters/frozen_heights.png", "chapter_frozen_heights.png", 300, 400),
                    ("Chapters/ancient_ruins.png", "chapter_ancient_ruins.png", 300, 400), ("Chapters/burning_mountain.png", "chapter_burning_mountain.png", 300, 400),
                    ("Chapters/sky_fortress.png", "chapter_sky_fortress.png", 300, 400),
                };
                foreach (var (src, dst, w, h) in packFiles)
                {
                    string from = Path.Combine(pack, src);
                    if (!File.Exists(from)) { log.Add("MISSING pack " + src); continue; }
                    var tex = Load(from);
                    var outTex = Downscale(tex, w, h);
                    File.WriteAllBytes($"{OwnerFolder}/{dst}", outTex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(outTex);
                    packed++;
                }
            }
            log.Add(packed + " art-pack images");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Directory.GetFiles(GenFolder, "*.png")) ConfigureSprite(path.Replace('\\', '/'), true);
            foreach (var path in Directory.GetFiles(OwnerFolder, "*.png")) ConfigureSprite(path.Replace('\\', '/'), false);

            // ---- theme asset
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null) { theme = ScriptableObject.CreateInstance<UiTheme>(); AssetDatabase.CreateAsset(theme, ThemePath); }
            theme.roundedRect = S(GenFolder, "ui_rounded_rect"); theme.circle = S(GenFolder, "ui_circle"); theme.ring = S(GenFolder, "ui_ring");
            theme.softShadow = S(GenFolder, "ui_soft_shadow"); theme.sheen = S(GenFolder, "ui_sheen"); theme.sheenRounded = S(GenFolder, "ui_sheen_rounded");
            theme.glyphGrab = S(GenFolder, "glyph_grab"); theme.glyphJump = S(GenFolder, "glyph_jump"); theme.glyphRun = S(GenFolder, "glyph_run");
            theme.glyphUse = S(GenFolder, "glyph_use"); theme.glyphPause = S(GenFolder, "glyph_pause"); theme.glyphPlay = S(GenFolder, "glyph_play");
            theme.glyphHeart = S(GenFolder, "glyph_heart"); theme.glyphBolt = S(GenFolder, "glyph_bolt"); theme.glyphEnergy = S(GenFolder, "glyph_energy");
            theme.glyphSignal = S(GenFolder, "glyph_signal"); theme.glyphFlag = S(GenFolder, "glyph_flag"); theme.glyphLock = S(GenFolder, "glyph_lock");
            theme.glyphGear = S(GenFolder, "glyph_gear"); theme.glyphStar = S(GenFolder, "glyph_star"); theme.glyphBack = S(GenFolder, "glyph_back");
            theme.glyphDiamond = S(GenFolder, "glyph_diamond");
            theme.glyphSpeaker = S(GenFolder, "glyph_speaker"); theme.glyphSpeakerOff = S(GenFolder, "glyph_speaker_off"); theme.glyphArrow = S(GenFolder, "glyph_arrow");
            theme.glyphCrouch = S(GenFolder, "glyph_crouch"); theme.glyphView = S(GenFolder, "glyph_view");
            // art-pack glyphs: the running figure reads better than the generated chevrons; new map/inventory/cold/heat
            theme.glyphRun = S(OwnerFolder, "glyph_pack_run") ?? theme.glyphRun;
            theme.glyphMap = S(OwnerFolder, "glyph_pack_map"); theme.glyphInventory = S(OwnerFolder, "glyph_pack_inventory");
            theme.glyphCold = S(OwnerFolder, "glyph_pack_cold"); theme.glyphHeat = S(OwnerFolder, "glyph_pack_heat");
            theme.logo = S(OwnerFolder, "logo");
            theme.rowanFull = S(OwnerFolder, "rowan_full"); theme.rowanPortrait = S(OwnerFolder, "rowan_portrait");
            theme.hazardRockfall = S(OwnerFolder, "hazard_rockfall"); theme.hazardLava = S(OwnerFolder, "hazard_lava"); theme.hazardWind = S(OwnerFolder, "hazard_wind");
            theme.hazardIce = S(OwnerFolder, "hazard_ice"); theme.hazardBridge = S(OwnerFolder, "hazard_bridge");
            EditorUtility.SetDirty(theme);

            // ---- link item icons + theme into the database
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            int linked = 0;
            if (db != null)
            {
                // HD renders (provided references) for food/bandage/battery/headlamp; art-pack flat icons fill the other 7 items
                var map = new Dictionary<string, string>
                {
                    { "item.food", "icon_food" }, { "item.bandage", "icon_bandage" }, { "item.battery", "icon_battery" }, { "tool.headlamp", "icon_headlamp" },
                    { "tool.receiver", "icon_receiver" }, { "item.anchor", "icon_anchor" }, { "item.thermal_pack", "icon_thermal_pack" },
                    { "quest.access_module", "icon_access_module" }, { "quest.power_cell", "icon_power_cell" },
                    { "quest.relay_battery", "icon_relay_battery" }, { "quest.relay_fuse", "icon_relay_fuse" },
                };
                foreach (var item in db.items)
                {
                    if (item == null || !map.TryGetValue(item.id, out var icon)) continue;
                    var sp = S(OwnerFolder, icon);
                    if (item.icon != sp) { item.icon = sp; EditorUtility.SetDirty(item); }
                    linked++;
                }
                if (db.uiTheme != theme) { db.uiTheme = theme; EditorUtility.SetDirty(db); }
                var cards = new Dictionary<string, string>
                {
                    { "tutorial.beach_camp", "chapter_beach_camp" }, { "ch1.lost_jungle", "chapter_lost_jungle" }, { "ch2.crystal_caves", "chapter_crystal_caves" },
                    { "ch3.frozen_heights", "chapter_frozen_heights" }, { "ch4.ancient_ruins", "chapter_ancient_ruins" },
                    { "ch5.burning_mountain", "chapter_burning_mountain" }, { "ch6.sky_fortress", "chapter_sky_fortress" },
                };
                foreach (var ch in db.chapters)
                {
                    if (ch == null || !cards.TryGetValue(ch.id, out var card)) continue;
                    var sp = S(OwnerFolder, card);
                    if (ch.card != sp) { ch.card = sp; EditorUtility.SetDirty(ch); }
                }
            }
            AssetDatabase.SaveAssets();
            log.Add(linked + " item icons linked");
            return "[WS-UIART] " + string.Join(", ", log);
        }

        // ------------------------------------------------------------------ helpers
        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static float Min(params float[] d) { float m = float.MaxValue; foreach (var x in d) m = Mathf.Min(m, x); return m; }

        /// <summary>Coverage from a signed distance in pixels (1 px anti-aliasing), white.</summary>
        private static Color Fill(float distPx) => new Color(1, 1, 1, Mathf.Clamp01(0.5f - distPx));

        private static float Speaker(Vector2 p) =>
            Sdf.Polygon(p, V(0.12f, 0.38f), V(0.28f, 0.38f), V(0.48f, 0.2f), V(0.48f, 0.8f), V(0.28f, 0.62f), V(0.12f, 0.62f)) - 0.02f;

        private static float Gear(Vector2 p)
        {
            float d = Sdf.Circle(p, V(0.5f, 0.5f), 0.27f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f;
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                d = Mathf.Min(d, Sdf.RoundBox(p, V(0.5f, 0.5f) + dir * 0.33f, V(0.075f, 0.065f), 0.02f, a));
            }
            return d;
        }

        private static Vector2[] StarPoints(float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad, r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.52f + Mathf.Sin(a) * r);
            }
            return pts;
        }

        private static void WritePng(string path, int w, int h, Func<int, int, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pixel(x, y);
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Texture2D Load(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            return tex;
        }

        /// <summary>Box-filter halving until close, then bilinear to the exact size (avoids aliasing on big downsizes).</summary>
        private static Texture2D Downscale(Texture2D src, int w, int h)
        {
            var cur = src; bool own = false;
            while (cur.width / 2 >= w && cur.height / 2 >= h)
            {
                int nw = cur.width / 2, nh = cur.height / 2;
                var a = cur.GetPixels();
                var b = new Color[nw * nh];
                for (int y = 0; y < nh; y++)
                    for (int x = 0; x < nw; x++)
                    {
                        int i = (y * 2) * cur.width + x * 2;
                        Color c = a[i] + a[i + 1] + a[i + cur.width] + a[i + cur.width + 1];
                        b[y * nw + x] = c * 0.25f;
                    }
                var next = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
                next.SetPixels(b); next.Apply();
                if (own) UnityEngine.Object.DestroyImmediate(cur);
                cur = next; own = true;
            }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var o = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y * w + x] = cur.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
            outTex.SetPixels(o); outTex.Apply();
            if (own) UnityEngine.Object.DestroyImmediate(cur);
            return outTex;
        }

        private static void ConfigureSprite(string path, bool generated)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.spritePixelsPerUnit = 100;
            ti.spriteBorder = path.EndsWith("ui_rounded_rect.png") || path.EndsWith("ui_sheen_rounded.png") ? new Vector4(34, 34, 34, 34)
                            : path.EndsWith("ui_soft_shadow.png") ? new Vector4(56, 56, 56, 56) : Vector4.zero;
            ti.textureCompression = generated ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            ti.maxTextureSize = path.Contains("rowan_full") || path.EndsWith("logo.png") ? 1024 : path.Contains("chapter_") ? 512 : 256;
            ti.SaveAndReimport();
        }

        private static Sprite S(string folder, string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{name}.png");

        /// <summary>2D signed distance functions (Inigo Quilez formulations). Negative inside.</summary>
        private static class Sdf
        {
            public static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
            public static float Ring(Vector2 p, Vector2 c, float r, float thickness) => Mathf.Abs((p - c).magnitude - r) - thickness * 0.5f;

            public static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r, float rotDeg = 0f)
            {
                Vector2 d = p - c;
                if (rotDeg != 0f) { float a = -rotDeg * Mathf.Deg2Rad; d = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a)); }
                Vector2 q = new Vector2(Mathf.Abs(d.x), Mathf.Abs(d.y)) - half + new Vector2(r, r);
                return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
            }

            public static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
                return (pa - ba * h).magnitude - r;
            }

            public static float Polyline(Vector2 p, float r, params Vector2[] pts)
            {
                float d = float.MaxValue;
                for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, Capsule(p, pts[i], pts[i + 1], r));
                return d;
            }

            public static float Polygon(Vector2 p, params Vector2[] v)
            {
                float d = Vector2.Dot(p - v[0], p - v[0]);
                float s = 1f;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
                {
                    Vector2 e = v[j] - v[i], w = p - v[i];
                    Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                    d = Mathf.Min(d, Vector2.Dot(b, b));
                    bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            }
        }
    }
}
