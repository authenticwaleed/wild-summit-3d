using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WildSummit.Core.Art;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;
using WildSummit.Player;

namespace WildSummit.EditorTools.Art
{
    /// <summary>
    /// Original stylized low-poly art kit built in code (D-48): rocks, palms, jungle plants, camp props, gameplay
    /// markers, item models, backdrop mountains/islands/clouds and Rowan's first-person arms. Flat-shaded meshes with
    /// palette materials (URP Simple Lit: cheap on mobile). Deterministic seeds, so rebuilds are stable. Fully original.
    /// Menu: Wild Summit/Art/Build Procedural Kit
    /// </summary>
    public static class ProceduralKit
    {
        public const string Root = "Assets/WildSummit/Art/Kit";
        public const string PrefabFolder = Root + "/Prefabs";
        private const string MeshFolder = Root + "/Meshes";
        private const string MatFolder = Root + "/Materials";

        // ------------------------------------------------------------------ palette (stylized; orange Rowan canonical)
        public static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            // terrain
            { "Sand", Hex("#EBD39C") }, { "SandLight", Hex("#F4E2B4") }, { "SandDark", Hex("#D4B77E") },
            { "GrassA", Hex("#6DBE45") }, { "GrassB", Hex("#5AAE3B") },
            { "JungleA", Hex("#4E9C3A") }, { "JungleB", Hex("#3F8C33") }, { "JungleC", Hex("#66B046") },
            { "Dirt", Hex("#8A6442") }, { "DirtDark", Hex("#6C4C31") },
            { "RockGrey", Hex("#8E877C") }, { "RockLight", Hex("#ABA396") }, { "RockDark", Hex("#6C665E") }, { "RockPale", Hex("#C9C0AE") },
            { "RockMoss", Hex("#5E8C42") }, { "MossBright", Hex("#79AE47") },
            { "WaterDeep", Hex("#1F96C2") }, { "WaterShallow", Hex("#47C9D6") }, { "Foam", Hex("#F2FCFF") },
            // vegetation
            { "PalmTrunk", Hex("#9A7449") }, { "PalmLeaf", Hex("#3FAE52") }, { "PalmLeafDark", Hex("#2E8A40") },
            { "TreeTrunk", Hex("#6E4A2C") }, { "LeafDark", Hex("#2F7F3B") }, { "LeafLight", Hex("#4DB85B") },
            { "Fern", Hex("#3FA34B") }, { "Grass", Hex("#79BF4E") }, { "DuneGrass", Hex("#B9C46A") },
            { "FlowerRed", Hex("#E2453A") }, { "FlowerYellow", Hex("#F2C230") }, { "Coconut", Hex("#6B4B2A") },
            // props
            { "TentOrange", Hex("#E07A2E") }, { "TentDark", Hex("#7C3D17") }, { "Wood", Hex("#A2713F") }, { "WoodDark", Hex("#5F3E22") },
            { "Thatch", Hex("#B89A5A") }, { "Cream", Hex("#F4EBD6") }, { "FlagOrange", Hex("#E8742E") }, { "Stone", Hex("#9A938A") },
            { "Metal", Hex("#9AA3A8") }, { "MetalDark", Hex("#4B5257") }, { "Paper", Hex("#F3EEDF") }, { "RedCross", Hex("#D23C32") },
            { "CyanCloth", Hex("#3FB8F0") }, { "Rope", Hex("#D9B98A") },
            // backdrop
            { "Snow", Hex("#F4F7FA") }, { "Cloud", Hex("#FFFFFF") },
            // first-person arms (Rowan: orange jacket, beige scarf/cuffs, dark gloves)
            { "Jacket", Hex("#E2742B") }, { "JacketDark", Hex("#B85A1E") }, { "Cuff", Hex("#E9DCC0") }, { "Glove", Hex("#4A3F38") }, { "GloveTrim", Hex("#6B4B33") },
            // emissive
            { "GlowCyan", Hex("#5BC8FF") }, { "GlowFlame", Hex("#FF8A24") }, { "GlowFlameCore", Hex("#FFD65A") }, { "ScreenCyan", Hex("#7FE3FF") },
            // signal markers 1-5 (D-61): distinct colour + shape + pole bands (never colour alone)
            { "Mk1", Hex("#F28C28") }, { "Mk2", Hex("#F5D034") }, { "Mk3", Hex("#27C3B0") }, { "Mk4", Hex("#A06CE0") }, { "Mk5", Hex("#E5484D") },
            { "Mk1Glow", Hex("#FFA040") }, { "Mk2Glow", Hex("#FFE45C") }, { "Mk3Glow", Hex("#4FF0DA") }, { "Mk4Glow", Hex("#C49BFF") }, { "Mk5Glow", Hex("#FF6B70") },
            { "WaterStream", Hex("#3FB9CC") }, { "WaterFall", Hex("#B6EBF5") },
            // route guide line + selection ring (D-62)
            // route colours: light pastel (owner: lighter guide line)
            { "RouteWalk", Hex("#FFF0A0") }, { "RouteClimb", Hex("#B4F2FF") }, { "RouteJump", Hex("#FFC89A") }, { "FocusRing", Hex("#FFD24A") },
        };

        private static readonly Dictionary<string, float> Emission = new Dictionary<string, float>
        {
            { "GlowCyan", 1.6f }, { "GlowFlame", 2.2f }, { "GlowFlameCore", 2.6f }, { "ScreenCyan", 1.4f }, { "Cloud", 0.45f }, { "Snow", 0.15f },
            { "Mk1Glow", 1.8f }, { "Mk2Glow", 1.8f }, { "Mk3Glow", 1.8f }, { "Mk4Glow", 1.8f }, { "Mk5Glow", 1.8f },
        };

        private static readonly HashSet<string> Glossy = new HashSet<string> { "WaterDeep", "WaterShallow", "WaterStream", "Metal", "MetalDark" };

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [MenuItem("Wild Summit/Art/Build Procedural Kit")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabFolder); Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(MatFolder);
            Mats.Clear();
            foreach (var key in Palette.Keys) MaterialFor(key);   // refresh every palette material (shader/colour changes propagate)
            int n = 0;
            void S(string name, LowPolyBuilder mb, Col col, bool shadows = true) { Save(name, mb, col, shadows); n++; }

            // rocks
            for (int i = 0; i < 4; i++) S($"Rock_{(char)('A' + i)}", RockTinted(100 + i, 0.35f, i % 2 == 0 ? "RockGrey" : "RockLight"), Col.Mesh);
            S("Rock_Moss", LowPolyShapes.Rock(140, 0.3f, "RockGrey", (nrm, c) => nrm.y > 0.5f ? "RockMoss" : "RockGrey"), Col.Mesh);
            S("Boulder_A", RockTinted(150, 0.45f, "RockDark"), Col.Mesh);
            S("Pebble", RockTinted(155, 0.3f, "Stone"), Col.None, false);
            S("Hold_A", LowPolyShapes.Rock(160, 0.25f, "RockPale"), Col.None, false);
            S("Hold_Moss", LowPolyShapes.Rock(161, 0.25f, "RockMoss"), Col.None, false);
            // vegetation
            S("Palm_A", Palm(200, 5.5f, 0.35f), Col.Trunk);
            S("Palm_B", Palm(201, 4.2f, -0.45f), Col.Trunk);
            S("Palm_C", Palm(202, 6.8f, 0.6f), Col.Trunk);
            S("JungleTree_A", JungleTree(300, 6f, 3), Col.Trunk);
            S("JungleTree_B", JungleTree(301, 4.5f, 2), Col.Trunk);
            S("JungleTree_Tall", JungleTree(302, 9f, 4), Col.Trunk);
            S("Fern_A", Fern(400, 9, 0.9f), Col.None, false);
            S("Fern_B", Fern(401, 7, 0.6f), Col.None, false);
            S("Bush_A", Bush(500, "LeafDark", "LeafLight"), Col.None);
            S("Bush_B", Bush(501, "LeafLight", "JungleC"), Col.None);
            S("Grass_A", Grass(600, "Grass"), Col.None, false);
            S("DuneGrass_A", Grass(601, "DuneGrass"), Col.None, false);
            S("BigLeafPlant", BigLeafPlant(650), Col.None, false);
            S("Flower_Red", Flower(660, "FlowerRed"), Col.None, false);
            S("Flower_Yellow", Flower(661, "FlowerYellow"), Col.None, false);
            S("Stump", Stump(670), Col.Box);
            // camp / props
            S("Tent", Tent(), Col.Box);
            S("Crate", Crate(), Col.Box);
            S("Barrel", Barrel(), Col.Box);
            S("Sack", LowPolyShapes.Rock(710, 0.15f, "Thatch"), Col.None);
            S("Boat_Wreck", Boat(), Col.Box);
            S("Log", Log(), Col.Box);
            S("Campfire", Campfire(), Col.Box);
            S("Post", Post(), Col.Box);
            S("ThatchRoof", ThatchRoof(), Col.Box);
            // gameplay markers + items (no colliders: triggers live on the level objects)
            S("CheckpointFlag", CheckpointFlag(), Col.None);
            S("SignalBeacon", SignalBeacon(), Col.None);
            S("ExitGate", ExitGate(), Col.None);
            S("Item_Food", ItemFood(), Col.None);
            S("Item_Bandage", ItemBandage(), Col.None);
            S("Item_Receiver", ItemReceiver(), Col.None);
            S("Note_Paper", NotePaper(), Col.None);
            // backdrop (huge, far away: no shadows)
            S("Mountain_Summit", Mountain(800, 0.72f), Col.None, false);
            S("Mountain_A", Mountain(801, 0.85f), Col.None, false);
            S("Island_A", Island(810), Col.None, false);
            S("Island_B", Island(811), Col.None, false);
            S("Cloud_A", Cloud(820, 5), Col.None, false);
            S("Cloud_B", Cloud(821, 4), Col.None, false);
            S("Cloud_C", Cloud(822, 6), Col.None, false);

            BuildLevel2Additions(); n += 6;
            BuildLevel5Additions(); n += 4;
            BuildGuideAssets(); n++;
            BuildArmsPrefab(); n++;
            AssetDatabase.SaveAssets();
            Debug.Log($"[WS-KIT] built {n} original low-poly prefabs in {PrefabFolder}");
        }

        public static void BuildAllBatch() => BatchUtil.Run("BuildProceduralKit", BuildAll);

        // ------------------------------------------------------------------ Level 2 additions (D-61)
        public const string TextureFolder = Root + "/Textures";

        /// <summary>Five distinct signal markers, the marker light beam mesh and the flowing-water material.</summary>
        /// <summary>Level 5 kit (D-70): sound and cracked bridge planks, a hanging rope, the anchor item.</summary>
        public static void BuildLevel5Additions()
        {
            Directory.CreateDirectory(PrefabFolder); Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(MatFolder);
            Save("Plank", Planks(false), Col.Box, true);
            Save("PlankCracked", Planks(true), Col.Box, true);
            Save("Rope", RopeSegment(), Col.None, true);
            Save("Item_Anchor", ItemAnchor(), Col.None, true);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Unit bridge decking (x = width, z = length; fitted to the bridge block). Cracked: darker split boards, one board
        /// already gone and orange hazard marks along both edges, so the danger reads from shape and marks, not colour alone.
        /// </summary>
        private static LowPolyBuilder Planks(bool cracked)
        {
            var mb = new LowPolyBuilder();
            const int n = 6; const float w = 1f, len = 1f, h = 0.12f;
            float pitch = len / n;
            for (int i = 0; i < n; i++)
            {
                float z = -len * 0.5f + pitch * (i + 0.5f);
                if (!cracked) { LowPolyShapes.Box(mb, i % 3 == 1 ? "WoodDark" : "Wood", new Vector3(0f, h * 0.5f, z), new Vector3(w, h, pitch * 0.86f)); continue; }
                if (i == 3) continue;   // a board already fell out
                float split = i % 2 == 0 ? 0.12f : -0.16f;
                float leftW = w * 0.5f + split - 0.05f, rightW = w * 0.5f - split - 0.05f;
                LowPolyShapes.Box(mb, "WoodDark", new Vector3(-w * 0.5f + leftW * 0.5f, h * 0.45f, z), new Vector3(leftW, h * 0.9f, pitch * 0.78f));
                LowPolyShapes.Box(mb, i % 2 == 0 ? "WoodDark" : "Stone", new Vector3(w * 0.5f - rightW * 0.5f, h * 0.4f, z), new Vector3(rightW, h * 0.8f, pitch * 0.72f));
            }
            string beam = cracked ? "WoodDark" : "Wood";
            LowPolyShapes.Box(mb, beam, new Vector3(-w * 0.5f + 0.05f, h * 0.3f, 0f), new Vector3(0.1f, h * 0.6f, len));
            LowPolyShapes.Box(mb, beam, new Vector3(w * 0.5f - 0.05f, h * 0.3f, 0f), new Vector3(0.1f, h * 0.6f, len));
            if (cracked)
                foreach (float side in new[] { -1f, 1f })
                    for (int k = 0; k < 3; k++)
                        LowPolyShapes.Box(mb, "FlagOrange", new Vector3(side * (w * 0.5f - 0.11f), h + 0.006f, -0.33f + k * 0.33f), new Vector3(0.12f, 0.012f, 0.16f));
            return mb;
        }

        private static LowPolyBuilder RopeSegment()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "Thatch", new[] { Vector3.zero, new Vector3(0.02f, 0.5f, 0f), new Vector3(0f, 1f, 0f) }, 0.03f, 0.03f, 5, true, true);
            return mb;
        }

        /// <summary>Climbing anchor (bolt, hanger plate, ring and an orange sling) for the L5 pickup.</summary>
        private static LowPolyBuilder ItemAnchor()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "Metal", new[] { new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.3f, 0f) }, 0.025f, 0.018f, 6, true, true);
            LowPolyShapes.Box(mb, "MetalDark", new Vector3(0f, 0.3f, 0f), new Vector3(0.1f, 0.03f, 0.05f));
            var ring = new List<Vector3>();
            for (int i = 0; i <= 12; i++) { float a = i / 12f * Mathf.PI * 2f; ring.Add(new Vector3(Mathf.Cos(a) * 0.07f, 0.39f + Mathf.Sin(a) * 0.07f, 0f)); }
            LowPolyShapes.Tube(mb, "Metal", ring.ToArray(), 0.013f, 0.013f, 5, false, false);
            LowPolyShapes.Tube(mb, "FlagOrange", new[] { new Vector3(-0.05f, 0.45f, 0f), new Vector3(0f, 0.56f, 0.01f), new Vector3(0.05f, 0.45f, 0f) }, 0.015f, 0.015f, 5, true, true);
            return mb;
        }

        public static void BuildLevel2Additions()
        {
            Directory.CreateDirectory(PrefabFolder); Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(MatFolder);
            for (int i = 1; i <= 5; i++) { MaterialFor("Mk" + i); MaterialFor("Mk" + i + "Glow"); Save("SignalMarker_" + i, SignalMarkerN(i), Col.None, true); }
            var beam = new LowPolyBuilder();
            LowPolyShapes.Tube(beam, "Mk1", new[] { Vector3.zero, Vector3.up * 22f }, 0.32f, 0.22f, 10, false, false);
            Save("MarkerBeam", beam, Col.None, false);
            for (int i = 1; i <= 5; i++) BeamMaterial(i);
            WaterFlowMaterial();
            AssetDatabase.SaveAssets();
        }

        private static LowPolyBuilder SignalMarkerN(int i)
        {
            var mb = new LowPolyBuilder();
            string flag = "Mk" + i, glow = "Mk" + i + "Glow";
            mb.Merge(LowPolyShapes.Rock(960 + i, 0.3f, "Stone"), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.7f, 0.4f, 0.7f)));
            LowPolyShapes.Tube(mb, "WoodDark", new[] { Vector3.zero, Vector3.up * 3.2f }, 0.075f, 0.065f, 6, false, true);
            for (int b = 0; b < i; b++)   // i cream bands on the pole: count = marker number
            {
                float y = 1.0f + b * 0.2f;
                LowPolyShapes.Tube(mb, "Cream", new[] { Vector3.up * y, Vector3.up * (y + 0.09f) }, 0.09f, 0.09f, 8, false, false);
            }
            float top = 3.05f, bottom = 2.35f, x0 = 0.07f, mid = (top + bottom) * 0.5f;
            Vector3 P(float x, float y) => new Vector3(x, y, 0f);
            switch (i)
            {
                case 1: mb.Tri(flag, P(x0, top), P(0.95f, mid), P(x0, bottom), true); break;                                    // pennant
                case 2: mb.Quad(flag, P(x0, top), P(0.85f, top), P(0.85f, bottom), P(x0, bottom), true); break;                  // square banner
                case 3:                                                                                                          // swallowtail
                    mb.Quad(flag, P(x0, top), P(0.92f, top), P(0.6f, mid), P(x0, mid), true);
                    mb.Quad(flag, P(x0, mid), P(0.6f, mid), P(0.92f, bottom), P(x0, bottom), true);
                    break;
                case 4: mb.Quad(flag, P(x0, mid), P(0.5f, top + 0.12f), P(0.93f, mid), P(0.5f, bottom - 0.12f), true); break;    // diamond
                default:                                                                                                         // disc
                    for (int s = 0; s < 10; s++)
                    {
                        float a0 = s / 10f * Mathf.PI * 2f, a1 = (s + 1) / 10f * Mathf.PI * 2f;
                        Vector3 c = P(0.5f, mid);
                        mb.Tri(flag, c, c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * 0.4f, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * 0.4f, true);
                    }
                    break;
            }
            mb.Merge(LowPolyShapes.Rock(970 + i, 0.05f, glow), Matrix4x4.TRS(Vector3.up * 3.35f, Quaternion.identity, new Vector3(0.36f, 0.42f, 0.36f)));
            return mb;
        }

        // ------------------------------------------------------------------ route line + selection ring (D-62)
        /// <summary>Chevron texture + walk/climb/jump route materials and the focus-ring prefab.</summary>
        public static void BuildGuideAssets()
        {
            Directory.CreateDirectory(PrefabFolder); Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(MatFolder);
            foreach (var k in new[] { "Walk", "Climb", "Jump" }) RouteMaterial(k);
            var ring = new LowPolyBuilder();
            const int seg = 40; float r0 = 0.5f, r1 = 0.66f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0), i1 = new Vector3(Mathf.Cos(a1) * r0, 0, Mathf.Sin(a1) * r0);
                Vector3 o0 = new Vector3(Mathf.Cos(a0) * r1, 0, Mathf.Sin(a0) * r1), o1 = new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1);
                ring.Quad("FocusRing", i0, i1, o1, o0, true);
            }
            Save("FocusRing", ring, Col.None, false);
            // floating pointer above the item (visible over Rowan's shoulder when the item is in front of him)
            var ptr = new LowPolyBuilder();
            Vector3 tipP = Vector3.zero; float hb = 0.15f, top = 0.34f;
            Vector3[] b = { new Vector3(-hb, top, -hb), new Vector3(hb, top, -hb), new Vector3(hb, top, hb), new Vector3(-hb, top, hb) };
            for (int i = 0; i < 4; i++) ptr.Tri("FocusRing", tipP, b[i], b[(i + 1) % 4], true);
            ptr.Quad("FocusRing", b[0], b[1], b[2], b[3], true);
            Save("FocusPointer", ptr, Col.None, false);
            var glow = TransparentUnlit("Kit_FocusRingGlow", Palette["FocusRing"], 0.92f, null);
            foreach (var name in new[] { "FocusRing", "FocusPointer" })
            {
                var prefab = LoadPrefab(name);
                prefab.GetComponent<MeshRenderer>().sharedMaterial = glow;
                EditorUtility.SetDirty(prefab);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Alpha-blended unlit material for route ribbons (kind: Walk, Climb, Jump) with the chevron texture.</summary>
        public static Material RouteMaterial(string kind)
        {
            return TransparentUnlit("Kit_Route" + kind, Palette["Route" + kind], 0.9f, ChevronTexture());
        }

        private static Material TransparentUnlit(string name, Color c, float alpha, Texture2D tex)
        {
            string path = $"{MatFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            if (m.shader != shader) m.shader = shader;
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Tileable chevron (pointing +U): bright core, dark rim for contrast on sand and grass, transparent elsewhere.</summary>
        /// <summary>Classic smoothstep edge (0 below e0, 1 above e1). Note: Unity's Mathf.SmoothStep(a, b, t) interpolates a..b instead.</summary>
        private static float Edge(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

        private static Texture2D ChevronTexture()
        {
            Directory.CreateDirectory(TextureFolder);
            string texPath = TextureFolder + "/RouteChevron.png";
            if (!File.Exists(texPath))   // delete the PNG (keep its .meta) to regenerate
            {
                const int W = 128, H = 64;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W, v = (y + 0.5f) / H;   // v: across the ribbon
                        float across = Mathf.Abs(v - 0.5f) * 2f;          // 0 centre .. 1 edge
                        float tip = 0.66f - across * 0.36f;                // chevron centreline position along u
                        float d = Mathf.Abs(u - tip);                      // distance to the chevron stroke
                        float core = 1f - Edge(0.11f, 0.14f, d);
                        float rim = 1f - Edge(0.14f, 0.19f, d);
                        float edgeFade = 1f - Edge(0.8f, 1f, across);
                        float border = Edge(0.62f, 0.8f, across) * edgeFade;   // brighter strip edges
                        // solid glowing strip (never fades out at a distance) + bold chevron with a dark outline
                        // light version (owner request): soft translucent strip, bright chevrons with a gentle mid-tone outline
                        float lum = core > 0.5f ? 1f : rim > 0.5f ? 0.48f : 1f;
                        float a = (core > 0.5f ? 0.95f : rim > 0.5f ? 0.82f : Mathf.Lerp(0.3f, 0.65f, border)) * edgeFade;
                        tex.SetPixel(x, y, new Color(lum, lum, lum, a));
                    }
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
                ti.alphaIsTransparency = true; ti.sRGBTexture = true; ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        // ------------------------------------------------------------------ rockfall (D-60)
        /// <summary>Soft rounded-rectangle spot (white, alpha fades to the rim): rockfall ground shadow and dust puffs.</summary>
        private static Texture2D SoftDotTexture()
        {
            Directory.CreateDirectory(TextureFolder);
            string texPath = TextureFolder + "/SoftDot.png";
            if (!File.Exists(texPath))   // delete the PNG (keep its .meta) to regenerate
            {
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), v = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                        float d = Mathf.Pow(Mathf.Pow(u, 4f) + Mathf.Pow(v, 4f), 0.25f);   // superellipse: covers the corners of the zone
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 1f - Edge(0.55f, 1f, d)));
                    }
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Bilinear;
                ti.alphaIsTransparency = true; ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        /// <summary>Dark soft shadow laid over a rockfall landing zone (alpha driven at runtime).</summary>
        public static Material RockShadowMaterial() => TransparentUnlit("Kit_RockShadow", new Color(0.06f, 0.05f, 0.04f), 0.5f, SoftDotTexture());

        /// <summary>Alpha-blended particle material (vertex colour tinted soft spot) for pebbles and dust.</summary>
        public static Material DustMaterial()
        {
            string path = $"{MatFolder}/Kit_Dust.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            if (m.shader != shader) m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", SoftDotTexture());
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Additive, unlit, transparent beam material for marker <paramref name="i"/>.</summary>
        public static Material BeamMaterial(int i)
        {
            string path = $"{MatFolder}/Kit_Beam{i}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            if (m.shader != shader) m.shader = shader;
            Color c = Palette["Mk" + i + "Glow"]; c.a = 0.32f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Bright, double-sided falling-water material (same streak texture, scrolled fast by WaterFlow).</summary>
        public static Material WaterFallMaterial()
        {
            var flow = WaterFlowMaterial();
            string path = $"{MatFolder}/Kit_WaterFall.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(flow);
            m.shader = flow.shader;
            m.SetTexture("_BaseMap", flow.GetTexture("_BaseMap"));
            m.SetColor("_BaseColor", Palette["WaterFall"]);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.18f, 0.24f, 0.26f));
            m.SetFloat("_Smoothness", 0.9f);
            m.enableInstancing = true;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Glossy water with a tileable streak texture; WaterFlow scrolls it at runtime.</summary>
        public static Material WaterFlowMaterial()
        {
            Directory.CreateDirectory(TextureFolder);
            string texPath = TextureFolder + "/WaterRipple.png";
            if (!File.Exists(texPath))
            {
                const int N = 128;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = x / (float)N, v = y / (float)N, tau = Mathf.PI * 2f;
                        float f = 0.5f + 0.5f * Mathf.Sin(tau * (6f * v + 0.45f * Mathf.Sin(tau * (u + 2f * v))));
                        float g = 0.5f + 0.5f * Mathf.Sin(tau * (3f * v - 0.3f * Mathf.Sin(tau * (2f * u - v)) + 0.25f));
                        float val = 0.8f + 0.2f * Mathf.Pow(f, 8f) + 0.1f * Mathf.Pow(g, 10f) + 0.03f * Mathf.Sin(tau * (3f * u + 5f * v));
                        val = Mathf.Clamp01(val);
                        tex.SetPixel(x, y, new Color(val, val, val, 1f));
                    }
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Bilinear; ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
            string path = $"{MatFolder}/Kit_WaterFlow.mat";
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetColor("_BaseColor", Palette["WaterStream"]);
            m.EnableKeyword("_SPECULAR_COLOR"); m.SetFloat("_SpecularHighlights", 1f);
            m.SetColor("_SpecColor", new Color(0.6f, 0.6f, 0.6f, 1f)); m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_ReceiveShadows", 1f);
            m.enableInstancing = true;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        public static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");

        public static Material MaterialFor(string key)
        {
            if (Mats.TryGetValue(key, out var m) && m) return m;
            string path = $"{MatFolder}/Kit_{key}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            if (m.shader != shader) m.shader = shader;
            Color c = Palette.TryGetValue(key, out var pc) ? pc : Color.magenta;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_ReceiveShadows", 1f);
            if (Glossy.Contains(key))
            {
                m.EnableKeyword("_SPECULAR_COLOR"); m.SetFloat("_SpecularHighlights", 1f);
                m.SetColor("_SpecColor", new Color(0.55f, 0.55f, 0.55f, 1f)); m.SetFloat("_Smoothness", 0.82f);
            }
            else
            {
                m.DisableKeyword("_SPECULAR_COLOR"); m.SetFloat("_SpecularHighlights", 0f);
                m.SetColor("_SpecColor", Color.black); m.SetFloat("_Smoothness", 0.1f);
            }
            if (Emission.TryGetValue(key, out float e))
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * e);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            m.enableInstancing = true;
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            Mats[key] = m;
            return m;
        }

        public static Material[] MaterialsFor(IList<string> keys)
        {
            var arr = new Material[keys.Count];
            for (int i = 0; i < keys.Count; i++) arr[i] = MaterialFor(keys[i]);
            return arr;
        }

        // ------------------------------------------------------------------ saving
        private enum Col { None, Box, Mesh, Trunk }

        private static Mesh SaveMesh(string name, LowPolyBuilder mb, out string[] keys)
        {
            var mesh = mb.Build(name);
            keys = new string[mb.Slots.Count];
            for (int i = 0; i < keys.Length; i++) keys[i] = mb.Slots[i];
            string meshPath = $"{MeshFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static void Save(string name, LowPolyBuilder mb, Col col, bool shadows)
        {
            var mesh = SaveMesh(name, mb, out var keys);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = MaterialsFor(keys);
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            switch (col)
            {
                case Col.Box: var bc = go.AddComponent<BoxCollider>(); bc.center = mesh.bounds.center; bc.size = mesh.bounds.size; break;
                case Col.Mesh: var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true; break;
                case Col.Trunk:
                    var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.22f; cc.height = mesh.bounds.size.y * 0.8f; cc.center = new Vector3(0, mesh.bounds.size.y * 0.4f, 0);
                    break;
            }
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabFolder}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ shapes
        private static LowPolyBuilder RockTinted(int seed, float rough, string baseKey)
        {
            string light = baseKey == "RockDark" ? "RockGrey" : "RockLight";
            return LowPolyShapes.Rock(seed, rough, baseKey, (nrm, c) =>
                nrm.y > 0.75f && LowPolyShapes.Hash(c, seed) < 0.35f ? "RockMoss" : LowPolyShapes.Hash(c, seed + 1) < 0.4f ? light : baseKey);
        }

        private static LowPolyBuilder Palm(int seed, float height, float lean)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            var path = new List<Vector3>();
            for (int i = 0; i <= 7; i++) { float t = i / 7f; path.Add(new Vector3(lean * t * t * height * 0.35f, t * height, 0)); }
            LowPolyShapes.Tube(mb, "PalmTrunk", path, 0.2f, 0.12f, 6);
            for (int i = 1; i < 7; i += 2) LowPolyShapes.Tube(mb, "Coconut", new[] { path[i] - Vector3.up * 0.04f, path[i] + Vector3.up * 0.04f }, 0.2f - i * 0.011f, 0.2f - i * 0.011f, 6, true, true);
            Vector3 top = path[path.Count - 1];
            int fronds = 9;
            for (int f = 0; f < fronds; f++)
            {
                float ang = f / (float)fronds * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                Vector3 outDir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                Vector3 side = Vector3.Cross(Vector3.up, outDir).normalized;
                float len = 2.3f + (float)rng.NextDouble() * 0.9f;
                float lift = 0.5f + (float)rng.NextDouble() * 0.5f;
                string mat = f % 2 == 0 ? "PalmLeaf" : "PalmLeafDark";
                Vector3 prevL = top, prevR = top, prevC = top;
                for (int s = 1; s <= 6; s++)
                {
                    float t = s / 6f;
                    Vector3 c = top + outDir * (len * t) + Vector3.up * (lift * t - 1.7f * t * t);
                    float width = 0.48f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.08f));
                    Vector3 l = c + side * width + Vector3.down * width * 0.35f, r = c - side * width + Vector3.down * width * 0.35f;
                    mb.Quad(mat, prevL, l, c, prevC, true);
                    mb.Quad(mat, prevC, c, r, prevR, true);
                    prevL = l; prevR = r; prevC = c;
                }
            }
            var coco = LowPolyShapes.Rock(seed + 50, 0.1f, "Coconut");
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f;
                mb.Merge(coco, Matrix4x4.TRS(top + new Vector3(Mathf.Cos(a) * 0.18f, -0.3f, Mathf.Sin(a) * 0.18f), Quaternion.identity, Vector3.one * 0.26f));
            }
            return mb;
        }

        private static LowPolyBuilder JungleTree(int seed, float height, int canopyLayers)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            LowPolyShapes.Tube(mb, "TreeTrunk", new[] { Vector3.zero, new Vector3(0.12f, height * 0.5f, 0), new Vector3(0, height * 0.85f, 0.12f) }, 0.34f, 0.16f, 7);
            for (int r = 0; r < 4; r++)
            {
                float a = r * Mathf.PI * 0.5f + 0.4f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                LowPolyShapes.Tube(mb, "TreeTrunk", new[] { d * 0.7f + Vector3.down * 0.05f, d * 0.2f + Vector3.up * 0.9f }, 0.12f, 0.06f, 5);
            }
            for (int i = 0; i < canopyLayers + 2; i++)
            {
                var blob = LowPolyShapes.Rock(seed + i * 7, 0.25f, i % 2 == 0 ? "LeafDark" : "LeafLight");
                float r = 1.6f + (float)rng.NextDouble() * 0.9f;
                Vector3 c = new Vector3(((float)rng.NextDouble() - 0.5f) * 1.8f, height * 0.72f + i * 0.45f, ((float)rng.NextDouble() - 0.5f) * 1.8f);
                mb.Merge(blob, Matrix4x4.TRS(c, Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), new Vector3(r * 1.8f, r * 1.25f, r * 1.8f)));
            }
            return mb;
        }

        private static LowPolyBuilder Fern(int seed, int blades, float size)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            for (int b = 0; b < blades; b++)
            {
                float ang = b / (float)blades * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                Vector3 outDir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                Vector3 side = Vector3.Cross(Vector3.up, outDir).normalized;
                float len = size * (0.8f + (float)rng.NextDouble() * 0.5f);
                Vector3 prevC = Vector3.zero, prevL = Vector3.zero, prevR = Vector3.zero;
                for (int s = 1; s <= 4; s++)
                {
                    float t = s / 4f;
                    Vector3 c = outDir * (len * t) + Vector3.up * (len * (0.9f * t - 0.75f * t * t));
                    float w = 0.13f * size * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.05f)) / Mathf.Max(0.3f, size);
                    Vector3 l = c + side * w, r = c - side * w;
                    string k = b % 3 == 0 ? "JungleC" : "Fern";
                    mb.Quad(k, prevL, l, c, prevC, true);
                    mb.Quad(k, prevC, c, r, prevR, true);
                    prevC = c; prevL = l; prevR = r;
                }
            }
            return mb;
        }

        private static LowPolyBuilder Bush(int seed, string a, string b)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                var blob = LowPolyShapes.Rock(seed + i * 11, 0.22f, i % 2 == 0 ? a : b);
                Vector3 c = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.9f, 0.05f + i * 0.1f, ((float)rng.NextDouble() - 0.5f) * 0.9f);
                mb.Merge(blob, Matrix4x4.TRS(c, Quaternion.identity, Vector3.one * (1.1f + (float)rng.NextDouble() * 0.5f)));
            }
            return mb;
        }

        private static LowPolyBuilder Grass(int seed, string mat)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, d).normalized * 0.04f;
                Vector3 baseP = d * (float)rng.NextDouble() * 0.15f;
                Vector3 tip = baseP + d * 0.14f + Vector3.up * (0.3f + (float)rng.NextDouble() * 0.25f);
                mb.Tri(mat, baseP - side, baseP + side, tip, true);
            }
            return mb;
        }

        private static LowPolyBuilder BigLeafPlant(int seed)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            int leaves = 6;
            for (int i = 0; i < leaves; i++)
            {
                float ang = i / (float)leaves * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                float len = 1.0f + (float)rng.NextDouble() * 0.4f;
                Vector3 stemTop = dir * 0.25f + Vector3.up * (0.55f + (float)rng.NextDouble() * 0.25f);
                LowPolyShapes.Tube(mb, "JungleB", new[] { Vector3.zero, stemTop }, 0.025f, 0.018f, 4);
                Vector3 prevC = stemTop, prevL = stemTop, prevR = stemTop;
                string k = i % 2 == 0 ? "LeafLight" : "JungleA";
                for (int s = 1; s <= 4; s++)
                {
                    float t = s / 4f;
                    Vector3 c = stemTop + dir * (len * t) + Vector3.up * (0.25f * t - 0.55f * t * t);
                    float w = 0.32f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.02f));
                    Vector3 l = c + side * w + Vector3.down * w * 0.25f, r = c - side * w + Vector3.down * w * 0.25f;
                    mb.Quad(k, prevL, l, c, prevC, true);
                    mb.Quad(k, prevC, c, r, prevR, true);
                    prevC = c; prevL = l; prevR = r;
                }
            }
            return mb;
        }

        private static LowPolyBuilder Flower(int seed, string petal)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + (float)rng.NextDouble();
                Vector3 top = new Vector3(Mathf.Cos(a) * 0.12f, 0.45f + (float)rng.NextDouble() * 0.25f, Mathf.Sin(a) * 0.12f);
                LowPolyShapes.Tube(mb, "JungleB", new[] { Vector3.zero, top }, 0.015f, 0.012f, 4);
                for (int b = 0; b < 3; b++)
                {
                    Vector3 p = top + Vector3.down * b * 0.07f;
                    float s = b % 2 == 0 ? 1f : -1f;
                    LowPolyShapes.Tube(mb, petal, new[] { p, p + new Vector3(0.11f * s, 0.06f, 0.02f) }, 0.035f, 0.004f, 4);
                }
            }
            LowPolyShapes.Tube(mb, "JungleA", new[] { Vector3.zero, new Vector3(0.25f, 0.35f, 0.05f) }, 0.05f, 0.005f, 4);
            LowPolyShapes.Tube(mb, "JungleA", new[] { Vector3.zero, new Vector3(-0.2f, 0.3f, -0.1f) }, 0.05f, 0.005f, 4);
            return mb;
        }

        private static LowPolyBuilder Stump(int seed)
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "TreeTrunk", new[] { Vector3.zero, new Vector3(0, 0.8f, 0) }, 0.42f, 0.36f, 8, false, false);
            Vector3 c = new Vector3(0, 0.8f, 0);
            for (int s = 0; s < 8; s++)
            {
                float a0 = s / 8f * Mathf.PI * 2f, a1 = (s + 1) / 8f * Mathf.PI * 2f;
                Vector3 p0 = c + (Vector3.right * Mathf.Cos(a0) + Vector3.forward * Mathf.Sin(a0)) * 0.36f;
                Vector3 p1 = c + (Vector3.right * Mathf.Cos(a1) + Vector3.forward * Mathf.Sin(a1)) * 0.36f;
                mb.Tri("Wood", c, p1, p0, true);
            }
            mb.Merge(LowPolyShapes.Rock(seed, 0.2f, "RockMoss"), Matrix4x4.TRS(new Vector3(0.25f, 0f, 0.1f), Quaternion.identity, new Vector3(0.45f, 0.35f, 0.45f)));
            return mb;
        }

        private static LowPolyBuilder Tent()
        {
            var mb = new LowPolyBuilder();
            float w = 1.4f, d = 1.6f, h = 1.4f;
            Vector3 fl = new Vector3(-w, 0, -d), fr = new Vector3(w, 0, -d), bl = new Vector3(-w, 0, d), br = new Vector3(w, 0, d);
            Vector3 rf = new Vector3(0, h, -d), rb = new Vector3(0.0f, h * 0.82f, d);   // sagging, damaged ridge
            Vector3 mid = new Vector3(-w * 0.45f, h * 0.45f, 0.2f);                    // collapsed dent on the left side
            mb.Tri("TentOrange", bl, rb, mid, true); mb.Tri("TentOrange", rb, rf, mid, true);
            mb.Tri("TentOrange", rf, fl, mid, true); mb.Tri("TentOrange", fl, bl, mid, true);
            mb.Quad("TentOrange", fr, rf, rb, br, true);
            mb.Tri("TentDark", fl, rf, fr, true);
            mb.Tri("TentOrange", br, rb, bl, true);
            mb.Tri("TentOrange", rf, new Vector3(0.5f, 0.2f, -d - 0.45f), new Vector3(0.9f, 0.7f, -d - 0.1f), true);   // torn flap
            LowPolyShapes.Box(mb, "WoodDark", new Vector3(0, h * 0.5f, -d - 0.02f), new Vector3(0.06f, h, 0.06f));
            LowPolyShapes.Tube(mb, "Rope", new[] { rf, new Vector3(0, 0, -d - 1.0f) }, 0.012f, 0.012f, 4);
            return mb;
        }

        private static LowPolyBuilder Crate()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Box(mb, "Wood", Vector3.up * 0.5f, Vector3.one);
            foreach (float y in new[] { 0.08f, 0.92f })
            {
                LowPolyShapes.Box(mb, "WoodDark", new Vector3(0, y, 0.505f), new Vector3(1.02f, 0.12f, 0.02f));
                LowPolyShapes.Box(mb, "WoodDark", new Vector3(0, y, -0.505f), new Vector3(1.02f, 0.12f, 0.02f));
                LowPolyShapes.Box(mb, "WoodDark", new Vector3(0.505f, y, 0), new Vector3(0.02f, 0.12f, 1.02f));
                LowPolyShapes.Box(mb, "WoodDark", new Vector3(-0.505f, y, 0), new Vector3(0.02f, 0.12f, 1.02f));
            }
            LowPolyShapes.Box(mb, "WoodDark", new Vector3(0, 0.5f, 0.51f), new Vector3(1.2f, 0.1f, 0.02f), Quaternion.Euler(0, 0, 42f));
            return mb;
        }

        private static LowPolyBuilder Barrel()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "Wood", new[] { Vector3.zero, new Vector3(0, 0.45f, 0), new Vector3(0, 0.9f, 0) }, 0.33f, 0.33f, 9, true, true);
            LowPolyShapes.Tube(mb, "Wood", new[] { new Vector3(0, 0.3f, 0), new Vector3(0, 0.6f, 0) }, 0.36f, 0.36f, 9, false, false);
            foreach (float y in new[] { 0.12f, 0.78f }) LowPolyShapes.Tube(mb, "MetalDark", new[] { new Vector3(0, y - 0.03f, 0), new Vector3(0, y + 0.03f, 0) }, 0.345f, 0.345f, 9, false, false);
            return mb;
        }

        private static LowPolyBuilder Boat()
        {
            var mb = new LowPolyBuilder();
            int seg = 7; float len = 4.6f, beam = 1.5f, depth = 0.8f;
            Vector3 Rib(int i, float side, float down)
            {
                float t = i / (float)seg; float z = (t - 0.5f) * len;
                float wid = beam * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp(t * 1.05f, 0.02f, 1f));
                return new Vector3(side * wid * (1f - down * 0.6f), depth - down * depth * Mathf.Sin(Mathf.PI * t * 0.95f + 0.1f), z);
            }
            for (int i = 0; i < seg; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    if (s > 0 && i == 3) continue;   // hole in the hull (wrecked)
                    Vector3 a = Rib(i, s, 0), b = Rib(i + 1, s, 0), c = Rib(i + 1, s, 1), d = Rib(i, s, 1);
                    mb.Quad(i % 2 == 0 ? "Wood" : "WoodDark", a, b, c, d, true);
                }
            for (int i = 0; i < seg; i++) mb.Quad("WoodDark", Rib(i, -1, 1), Rib(i + 1, -1, 1), Rib(i + 1, 1, 1), Rib(i, 1, 1), true);
            LowPolyShapes.Box(mb, "Wood", new Vector3(0, depth - 0.12f, 0.3f), new Vector3(beam * 0.8f, 0.06f, 0.25f));
            LowPolyShapes.Box(mb, "Wood", new Vector3(0, depth - 0.12f, -0.9f), new Vector3(beam * 0.7f, 0.06f, 0.25f));
            LowPolyShapes.Tube(mb, "WoodDark", new[] { new Vector3(0, 0.2f, 0.6f), new Vector3(0.15f, 1.6f, 0.75f) }, 0.07f, 0.05f, 6);   // broken mast
            return mb;
        }

        private static LowPolyBuilder Log()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "Wood", new[] { new Vector3(-1.1f, 0.25f, 0), new Vector3(0, 0.27f, 0.05f), new Vector3(1.1f, 0.25f, 0) }, 0.25f, 0.22f, 7, true, true);
            return mb;
        }

        private static LowPolyBuilder Campfire()
        {
            var mb = new LowPolyBuilder();
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                var stone = LowPolyShapes.Rock(900 + i, 0.3f, i % 2 == 0 ? "Stone" : "RockGrey");
                mb.Merge(stone, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.5f, -0.03f, Mathf.Sin(a) * 0.5f), Quaternion.Euler(0, i * 40f, 0), Vector3.one * 0.26f));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                LowPolyShapes.Tube(mb, "WoodDark", new[] { d * 0.38f + Vector3.up * 0.05f, -d * 0.05f + Vector3.up * 0.32f }, 0.05f, 0.04f, 5, true, true);
            }
            LowPolyShapes.Tube(mb, "GlowFlame", new[] { Vector3.up * 0.05f, Vector3.up * 0.75f }, 0.2f, 0.01f, 6, true, false);
            LowPolyShapes.Tube(mb, "GlowFlame", new[] { new Vector3(0.1f, 0.05f, 0.05f), new Vector3(0.15f, 0.5f, 0.05f) }, 0.12f, 0.01f, 5, true, false);
            LowPolyShapes.Tube(mb, "GlowFlameCore", new[] { Vector3.up * 0.05f, Vector3.up * 0.5f }, 0.11f, 0.01f, 5, true, false);
            return mb;
        }

        private static LowPolyBuilder Post()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "WoodDark", new[] { Vector3.zero, Vector3.up * 1f }, 0.1f, 0.09f, 6, true, true);
            LowPolyShapes.Tube(mb, "Rope", new[] { new Vector3(0, 0.82f, 0), new Vector3(0, 0.9f, 0) }, 0.105f, 0.105f, 6, false, false);
            return mb;
        }

        private static LowPolyBuilder ThatchRoof()
        {
            var mb = new LowPolyBuilder();
            float w = 2.3f, d = 2.3f;
            for (int layer = 0; layer < 3; layer++)
            {
                float y = 0.06f * layer, inset = 0.25f * layer;
                string k = layer % 2 == 0 ? "Thatch" : "PalmLeafDark";
                Vector3 ridgeA = new Vector3(0, 0.45f + y, -d + inset * 0.2f), ridgeB = new Vector3(0, 0.45f + y, d - inset * 0.2f);
                Vector3 la = new Vector3(-w + inset, y, -d + inset * 0.2f), lb = new Vector3(-w + inset, y, d - inset * 0.2f);
                Vector3 ra = new Vector3(w - inset, y, -d + inset * 0.2f), rb = new Vector3(w - inset, y, d - inset * 0.2f);
                mb.Quad(k, la, ridgeA, ridgeB, lb, true);
                mb.Quad(k, rb, ridgeB, ridgeA, ra, true);
            }
            LowPolyShapes.Tube(mb, "WoodDark", new[] { new Vector3(0, 0.6f, -d - 0.1f), new Vector3(0, 0.6f, d + 0.1f) }, 0.06f, 0.06f, 5, true, true);
            return mb;
        }

        private static LowPolyBuilder CheckpointFlag()
        {
            var mb = new LowPolyBuilder();
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                mb.Merge(LowPolyShapes.Rock(950 + i, 0.3f, "Stone"), Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.18f, -0.02f, Mathf.Sin(a) * 0.18f), Quaternion.identity, Vector3.one * 0.22f));
            }
            LowPolyShapes.Tube(mb, "Cream", new[] { Vector3.zero, Vector3.up * 1.9f }, 0.035f, 0.03f, 6, false, true);
            Vector3 p0 = new Vector3(0.03f, 1.85f, 0), q0 = new Vector3(0.03f, 1.45f, 0);
            for (int s = 1; s <= 3; s++)
            {
                float x = 0.03f + s * 0.22f, z = Mathf.Sin(s * 1.6f) * 0.06f, droop = s * 0.03f;
                Vector3 p1 = new Vector3(x, 1.85f - droop, z), q1 = new Vector3(x, 1.45f - droop * 0.6f, z);
                mb.Quad("FlagOrange", p0, p1, q1, q0, true);
                p0 = p1; q0 = q1;
            }
            return mb;
        }

        private static LowPolyBuilder SignalBeacon()
        {
            var mb = new LowPolyBuilder();
            mb.Merge(LowPolyShapes.Rock(960, 0.3f, "Stone"), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.6f, 0.35f, 0.6f)));
            LowPolyShapes.Tube(mb, "WoodDark", new[] { Vector3.zero, Vector3.up * 2.4f }, 0.07f, 0.06f, 6, false, true);
            Vector3 a = new Vector3(0.05f, 2.15f, 0), b = new Vector3(0.05f, 1.85f, 0);
            mb.Quad("CyanCloth", a, new Vector3(0.45f, 2.05f, 0.08f), new Vector3(0.42f, 1.8f, 0.1f), b, true);
            mb.Quad("CyanCloth", a + new Vector3(-0.1f, 0, 0), new Vector3(-0.4f, 2.0f, -0.12f), new Vector3(-0.38f, 1.78f, -0.1f), b + new Vector3(-0.1f, 0, 0), true);
            mb.Merge(LowPolyShapes.Rock(961, 0.05f, "GlowCyan"), Matrix4x4.TRS(Vector3.up * 2.35f, Quaternion.identity, new Vector3(0.32f, 0.5f, 0.32f)));
            return mb;
        }

        private static LowPolyBuilder ExitGate()
        {
            var mb = new LowPolyBuilder();
            float half = 2f, h = 3.3f;
            foreach (float x in new[] { -half, half })
            {
                LowPolyShapes.Tube(mb, "Wood", new[] { new Vector3(x, 0, 0), new Vector3(x * 0.98f, h, 0) }, 0.16f, 0.13f, 7, false, true);
                mb.Merge(LowPolyShapes.Rock(970 + (int)(x * 10), 0.3f, "Stone"), Matrix4x4.TRS(new Vector3(x, 0, 0), Quaternion.identity, new Vector3(0.7f, 0.45f, 0.7f)));
            }
            LowPolyShapes.Tube(mb, "Wood", new[] { new Vector3(-half - 0.35f, h - 0.15f, 0), new Vector3(half + 0.35f, h - 0.05f, 0) }, 0.14f, 0.13f, 7, true, true);
            foreach (float x in new[] { -half, half })
                LowPolyShapes.Tube(mb, "Rope", new[] { new Vector3(x, h - 0.3f, 0), new Vector3(x, h + 0.05f, 0) }, 0.17f, 0.17f, 7, false, false);
            mb.Quad("FlagOrange", new Vector3(-0.9f, h - 0.2f, 0.12f), new Vector3(0.9f, h - 0.15f, 0.12f), new Vector3(0.75f, h - 1.1f, 0.16f), new Vector3(-0.75f, h - 1.15f, 0.16f), true);
            mb.Tri("FlagOrange", new Vector3(-0.75f, h - 1.15f, 0.16f), new Vector3(0.75f, h - 1.1f, 0.16f), new Vector3(0f, h - 1.45f, 0.18f), true);
            mb.Tri("Cream", new Vector3(-0.25f, h - 0.55f, 0.165f), new Vector3(0.25f, h - 0.54f, 0.165f), new Vector3(0.0f, h - 0.95f, 0.175f), true);
            return mb;
        }

        private static LowPolyBuilder ItemFood()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Tube(mb, "Metal", new[] { Vector3.zero, Vector3.up * 0.03f }, 0.085f, 0.085f, 10, true, false);
            LowPolyShapes.Tube(mb, "FlagOrange", new[] { Vector3.up * 0.03f, Vector3.up * 0.15f }, 0.085f, 0.085f, 10, false, false);
            LowPolyShapes.Tube(mb, "Metal", new[] { Vector3.up * 0.15f, Vector3.up * 0.18f }, 0.085f, 0.08f, 10, false, true);
            LowPolyShapes.Box(mb, "Cream", new Vector3(0, 0.09f, 0.083f), new Vector3(0.07f, 0.06f, 0.01f));
            LowPolyShapes.Box(mb, "Cream", new Vector3(0.13f, 0.05f, 0), new Vector3(0.05f, 0.1f, 0.14f), Quaternion.Euler(0, 20f, -18f));
            return mb;
        }

        private static LowPolyBuilder ItemBandage()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Box(mb, "Paper", new Vector3(0, 0.07f, 0), new Vector3(0.24f, 0.14f, 0.17f));
            LowPolyShapes.Box(mb, "RedCross", new Vector3(0, 0.142f, 0), new Vector3(0.12f, 0.006f, 0.035f));
            LowPolyShapes.Box(mb, "RedCross", new Vector3(0, 0.142f, 0), new Vector3(0.035f, 0.006f, 0.12f));
            LowPolyShapes.Box(mb, "RedCross", new Vector3(0, 0.07f, 0.087f), new Vector3(0.08f, 0.025f, 0.006f));
            LowPolyShapes.Box(mb, "RedCross", new Vector3(0, 0.07f, 0.087f), new Vector3(0.025f, 0.08f, 0.006f));
            LowPolyShapes.Tube(mb, "Cream", new[] { new Vector3(0.17f, 0.045f, -0.03f), new Vector3(0.17f, 0.045f, 0.06f) }, 0.045f, 0.045f, 8, true, true);
            return mb;
        }

        private static LowPolyBuilder ItemReceiver()
        {
            var mb = new LowPolyBuilder();
            LowPolyShapes.Box(mb, "MetalDark", new Vector3(0, 0.11f, 0), new Vector3(0.13f, 0.22f, 0.065f));
            LowPolyShapes.Box(mb, "FlagOrange", new Vector3(0.069f, 0.11f, 0), new Vector3(0.012f, 0.2f, 0.07f));
            LowPolyShapes.Box(mb, "FlagOrange", new Vector3(-0.069f, 0.11f, 0), new Vector3(0.012f, 0.2f, 0.07f));
            LowPolyShapes.Box(mb, "ScreenCyan", new Vector3(0, 0.16f, 0.034f), new Vector3(0.085f, 0.05f, 0.006f));
            for (int i = 0; i < 3; i++) LowPolyShapes.Box(mb, "Metal", new Vector3(-0.03f + i * 0.03f, 0.08f, 0.034f), new Vector3(0.018f, 0.018f, 0.008f));
            LowPolyShapes.Tube(mb, "Metal", new[] { new Vector3(0.04f, 0.22f, 0), new Vector3(0.05f, 0.42f, 0) }, 0.008f, 0.005f, 5, false, true);
            LowPolyShapes.Tube(mb, "MetalDark", new[] { new Vector3(-0.035f, 0.22f, 0), new Vector3(-0.035f, 0.245f, 0) }, 0.014f, 0.014f, 6, false, true);
            return mb;
        }

        private static LowPolyBuilder NotePaper()
        {
            var mb = new LowPolyBuilder();
            mb.Quad("Paper", new Vector3(-0.15f, 0.005f, -0.21f), new Vector3(-0.15f, 0.02f, 0.21f), new Vector3(0.0f, 0.012f, 0.22f), new Vector3(0.0f, 0.004f, -0.2f), true);
            mb.Quad("Paper", new Vector3(0.0f, 0.004f, -0.2f), new Vector3(0.0f, 0.012f, 0.22f), new Vector3(0.16f, 0.03f, 0.2f), new Vector3(0.16f, 0.01f, -0.22f), true);
            mb.Merge(LowPolyShapes.Rock(980, 0.3f, "Stone"), Matrix4x4.TRS(new Vector3(0.05f, 0f, 0.12f), Quaternion.identity, Vector3.one * 0.12f));
            return mb;
        }

        private static LowPolyBuilder Mountain(int seed, float snowLine)
        {
            var mb = new LowPolyBuilder();
            var (verts, faces) = LowPolyShapes.Icosphere(2);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                float h = (v.y + 1f) * 0.5f;
                Vector3 xz = new Vector3(v.x, 0, v.z);
                float rs = Mathf.Pow(1f - h, 1.1f) * 0.5f * (1f + (LowPolyShapes.Hash(v, seed) - 0.5f) * 0.4f);
                verts[i] = (xz.sqrMagnitude > 1e-6f ? xz.normalized * rs : Vector3.zero) + Vector3.up * Mathf.Clamp01(h + (LowPolyShapes.Hash(v, seed + 1) - 0.5f) * 0.06f);
            }
            foreach (var f in faces)
            {
                Vector3 a = verts[f.x], b = verts[f.y], c = verts[f.z];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                float y = (a.y + b.y + c.y) / 3f;
                float r = LowPolyShapes.Hash((a + b + c) / 3f, seed + 2);
                string k = y > snowLine && n.y > 0.2f ? "Snow"
                    : y < 0.3f && n.y > 0.25f ? (r < 0.5f ? "JungleA" : "JungleB")
                    : r < 0.4f ? "RockLight" : r < 0.75f ? "RockGrey" : "RockDark";
                mb.Tri(k, a, b, c);
            }
            return mb;
        }

        private static LowPolyBuilder Island(int seed)
        {
            return LowPolyShapes.Rock(seed, 0.35f, "RockGrey", (n, c) =>
                n.y > 0.45f ? (LowPolyShapes.Hash(c, seed) < 0.5f ? "JungleA" : "JungleB") : c.y < 0.16f ? "Sand" : "RockGrey", 2);
        }

        private static LowPolyBuilder Cloud(int seed, int puffs)
        {
            var mb = new LowPolyBuilder();
            var rng = new System.Random(seed);
            for (int i = 0; i < puffs; i++)
            {
                var blob = LowPolyShapes.Rock(seed + i * 5, 0.18f, "Cloud");
                float x = (i - puffs * 0.5f) * 0.55f + (float)rng.NextDouble() * 0.3f;
                float s = 0.8f + (float)rng.NextDouble() * 0.7f * (1f - Mathf.Abs(x) / puffs);
                mb.Merge(blob, Matrix4x4.TRS(new Vector3(x, (float)rng.NextDouble() * 0.15f, ((float)rng.NextDouble() - 0.5f) * 0.4f), Quaternion.identity, new Vector3(s * 1.2f, s * 0.7f, s)));
            }
            return mb;
        }

        // ------------------------------------------------------------------ first-person arms
        private static LowPolyBuilder Arm(float side)
        {
            var mb = new LowPolyBuilder();
            // forearm sleeve runs back from the wrist (z = 0) past the camera; rolled fold near the wrist
            LowPolyShapes.Tube(mb, "Jacket", new[] { new Vector3(0, -0.02f, -0.45f), new Vector3(0, 0, -0.06f) }, 0.068f, 0.056f, 8, false, false);
            LowPolyShapes.Tube(mb, "JacketDark", new[] { new Vector3(0, 0, -0.07f), new Vector3(0, 0, -0.02f) }, 0.062f, 0.06f, 8, false, false);
            LowPolyShapes.Tube(mb, "Cuff", new[] { new Vector3(0, 0, -0.02f), new Vector3(0, 0, 0.02f) }, 0.054f, 0.05f, 8, false, true);
            // glove: palm, knuckle trim, four fingers curled slightly, thumb on the inner side
            LowPolyShapes.Box(mb, "Glove", new Vector3(0, 0, 0.07f), new Vector3(0.088f, 0.034f, 0.1f));
            for (int f = 0; f < 4; f++)
            {
                float x = (-0.03f + f * 0.02f) * side;
                float len = f == 0 || f == 3 ? 0.05f : 0.06f;
                LowPolyShapes.Box(mb, "Glove", new Vector3(x, -0.006f, 0.12f + len * 0.45f), new Vector3(0.018f, 0.022f, len), Quaternion.Euler(18f, 0, 0));
            }
            LowPolyShapes.Box(mb, "Glove", new Vector3(-0.05f * side, -0.008f, 0.075f), new Vector3(0.02f, 0.022f, 0.06f), Quaternion.Euler(10f, 35f * side, 0));
            return mb;
        }

        private static void BuildArmsPrefab()
        {
            var root = new GameObject("FP_Arms");
            var arms = root.AddComponent<FirstPersonArms>();
            Transform Make(string name, float side)
            {
                var mesh = SaveMesh("FP_" + name, Arm(side), out var keys);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterials = MaterialsFor(keys);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                return go.transform;
            }
            arms.armLeft = Make("ArmLeft", -1f);
            arms.armRight = Make("ArmRight", 1f);
            arms.armLeft.localPosition = arms.restLeft; arms.armLeft.localRotation = Quaternion.Euler(arms.restEulerLeft);
            arms.armRight.localPosition = arms.restRight; arms.armRight.localRotation = Quaternion.Euler(arms.restEulerRight);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/FP_Arms.prefab");
            UnityEngine.Object.DestroyImmediate(root);

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            if (db != null && db.firstPersonArms != prefab) { db.firstPersonArms = prefab; EditorUtility.SetDirty(db); }
        }

        private static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }
}
