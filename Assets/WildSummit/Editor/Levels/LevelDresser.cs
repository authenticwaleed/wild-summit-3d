using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WildSummit.Core.Art;
using WildSummit.EditorTools.Art;

namespace WildSummit.EditorTools.Levels
{
    /// <summary>
    /// Art pass for generated levels (D-48). Turns greybox layout blocks into stylized scenery WITHOUT touching gameplay:
    /// every collider, trigger and StableId keeps its exact position/size; visuals are children or separate decor.
    /// - blocks → runtime faceted rock/terrain (FacetedBlockVisual), fitted kit props, foliage clusters or nothing
    /// - environment → procedural sky, warm sun, trilight ambient, aerial fog
    /// - backdrop → ocean, beach slope, headlands, islands, summit mountains, clouds (theme-dependent)
    /// - decor → deterministic scatter (grass, ferns, flowers, rocks, palms/trees) that avoids gameplay objects
    /// - climb cues → hand-hold rocks on exposed climbable faces
    /// </summary>
    public static class LevelDresser
    {
        public const string SkyFolder = "Assets/WildSummit/Art/Materials/Sky";

        // ------------------------------------------------------------------ block styles
        private sealed class Style
        {
            public string[] Slots;   // 8 palette keys in LowPolyShapes.BlockSlots order
            public LowPolyShapes.BlockParams P;
            public bool Shadows = true;
        }

        private static LowPolyShapes.BlockParams P(float cell, float side, float top, float jitter, float band, float accent) =>
            new LowPolyShapes.BlockParams { cell = cell, sideDepth = side, topDepth = top, jitter = jitter, topBand = band, accentChance = accent, altTopFromZ = 1e6f, skipBottom = true };

        private static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>
        {
            { "sand",   new Style { Slots = new[] { "SandDark", "Sand", "SandDark", "Sand", "SandLight", "SandDark", "GrassA", "GrassB" }, P = P(2.2f, 0.12f, 0.03f, 0.6f, 0f, 0f), Shadows = false } },
            { "jungle", new Style { Slots = new[] { "Dirt", "DirtDark", "Dirt", "JungleA", "JungleB", "JungleC", "GrassA", "GrassB" }, P = P(2.4f, 0.15f, 0.03f, 0.6f, 0.3f, 0f), Shadows = false } },
            { "rock",   new Style { Slots = new[] { "RockGrey", "RockLight", "RockDark", "GrassA", "GrassB", "RockMoss", "GrassA", "GrassB" }, P = P(1.2f, 0.1f, 0.03f, 0.5f, 0.25f, 0.08f) } },
            { "moss",   new Style { Slots = new[] { "RockDark", "RockGrey", "RockMoss", "MossBright", "RockMoss", "MossBright", "MossBright", "RockMoss" }, P = P(1.1f, 0.1f, 0.03f, 0.5f, 0.35f, 0.45f) } },
            { "dry",    new Style { Slots = new[] { "RockPale", "RockLight", "RockPale", "RockLight", "RockPale", "RockGrey", "RockLight", "RockPale" }, P = P(1.0f, 0.08f, 0.03f, 0.5f, 0f, 0.1f) } },
            { "cliff",  new Style { Slots = new[] { "RockGrey", "RockLight", "RockDark", "JungleA", "JungleB", "RockMoss", "JungleA", "JungleB" }, P = P(1.8f, 0.55f, 0.2f, 0.7f, 1.0f, 0.12f) } },
            { "soil",   new Style { Slots = new[] { "Dirt", "DirtDark", "DirtDark", "JungleA", "JungleB", "RockGrey", "JungleA", "JungleB" }, P = P(1.4f, 0.12f, 0.03f, 0.5f, 0.3f, 0.1f) } },
        };

        private static readonly Dictionary<string, string> PropVisuals = new Dictionary<string, string>
        {
            { "tent", "Tent" }, { "boat", "Boat_Wreck" }, { "crate", "Crate" }, { "post", "Post" }, { "roof", "ThatchRoof" },
            { "stump", "Stump" }, { "barrel", "Barrel" }, { "log", "Log" },
        };

        /// <summary>Resolve a block's visual: explicit layout "visual", else inferred from id / surface / theme.</summary>
        public static string VisualFor(LayoutElement e, string theme)
        {
            if (!string.IsNullOrEmpty(e.visual)) return e.visual;
            string id = (e.id ?? "").ToLowerInvariant();
            foreach (var kv in PropVisuals) if (id.Contains(kv.Key)) return "prop:" + kv.Value;
            if (id.Contains("rail")) return "rail";
            if (id.StartsWith("fern_")) return "foliage";
            if (id.StartsWith("cliff_") || id.StartsWith("wall_") || id.EndsWith("_wall") || id.EndsWith("_cliff")) return "cliff";
            if (id == "ground") return theme == "beach" ? "sand" : "jungle";
            switch (e.surface)
            {
                case "surf.moss": return "moss";
                case "surf.wood": return "prop:Crate";
                case "surf.sand": return "sand";
                default: return "rock";
            }
        }

        // ------------------------------------------------------------------ environment
        public static void ApplyEnvironment(LayoutEnvironment env, Transform root)
        {
            string theme = string.IsNullOrEmpty(env.theme) ? "jungle" : env.theme;
            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.color = Hex("#FFF0DA");
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            var e = env.sunEuler != null && env.sunEuler.Length == 3 ? env.sunEuler : new float[] { 42, -35, 0 };
            sun.transform.rotation = Quaternion.Euler(e[0], e[1], e[2]);
            RenderSettings.sun = sun;
            RenderSettings.skybox = SkyMaterial(theme);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            bool beach = theme == "beach";
            RenderSettings.ambientSkyColor = beach ? Hex("#A8CCEB") : Hex("#9FC4D8");
            RenderSettings.ambientEquatorColor = beach ? Hex("#C9D3BF") : Hex("#9DB89A");
            RenderSettings.ambientGroundColor = beach ? Hex("#8C7F62") : Hex("#5E6A4A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex(env.fog, beach ? Hex("#CFE6F2") : Hex("#BBD6CC"));
            RenderSettings.fogDensity = env.fogDensity > 0f ? env.fogDensity : (beach ? 0.0042f : 0.0065f);
        }

        private static Material SkyMaterial(string theme)
        {
            Directory.CreateDirectory(SkyFolder);
            string path = $"{SkyFolder}/Sky_{theme}.mat";
            var shader = Shader.Find("Skybox/Procedural");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader);
            m.shader = shader;
            m.SetFloat("_SunDisk", 2f);
            m.DisableKeyword("_SUNDISK_NONE"); m.DisableKeyword("_SUNDISK_SIMPLE"); m.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", theme == "beach" ? 0.72f : 0.85f);
            m.SetColor("_SkyTint", theme == "beach" ? new Color(0.40f, 0.60f, 0.95f) : new Color(0.45f, 0.62f, 0.85f));
            m.SetColor("_GroundColor", theme == "beach" ? new Color(0.24f, 0.52f, 0.62f) : new Color(0.33f, 0.42f, 0.33f));
            m.SetFloat("_Exposure", 1.25f);
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ blocks
        /// <summary>Adds visuals for one block. The block GameObject (collider) is not moved, scaled or rotated here.</summary>
        public static void DressBlock(LayoutElement e, GameObject block, Vector3 size, string theme, Bounds levelBounds)
        {
            string visual = VisualFor(e, theme);
            int seed = StableSeed(e.id);
            if (visual == "invisible") return;
            if (visual.StartsWith("prop:")) { FitProp(visual.Substring(5), block.transform, size); return; }
            if (visual == "foliage") { FoliageCluster(block.transform, size, seed); return; }
            if (visual == "rail") { Rail(block.transform, size); return; }
            if (visual == "cliff") { CliffMass(block.transform, size, seed, theme, levelBounds); return; }
            if (!Styles.TryGetValue(visual, out var style)) { Debug.LogWarning($"[WS-DRESS] unknown visual '{visual}' on {e.id}; using rock"); style = Styles["rock"]; }
            var p = style.P;
            if (visual == "sand" && e.altTopFromZ != 0f) p.altTopFromZ = e.altTopFromZ;
            AddFaceted(block.transform, "Visual", Vector3.zero, size, seed, style, p);
        }

        /// <summary>A standalone styled faceted block (visual only) at a world position, e.g. menu scenery.</summary>
        public static FacetedBlockVisual AddStyled(Transform parent, string name, Vector3 worldPos, Vector3 size, int seed, string style, Quaternion? rotation = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.position = worldPos;
            holder.rotation = rotation ?? Quaternion.identity;
            var st = Styles.TryGetValue(style, out var s) ? s : Styles["rock"];
            return AddFaceted(holder, "Visual", Vector3.zero, size, seed, st, st.P);
        }

        private static FacetedBlockVisual AddFaceted(Transform parent, string name, Vector3 localPos, Vector3 size, int seed, Style style, LowPolyShapes.BlockParams p)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var v = go.AddComponent<FacetedBlockVisual>();
            v.size = size; v.seed = seed; v.parameters = p; v.castShadows = style.Shadows;
            v.slotMaterials = ProceduralKit.MaterialsFor(style.Slots);
            v.Rebuild();
            return v;
        }

        /// <summary>Boundary wall → irregular cliff masses extending OUTWARD from the inner face, with a varied skyline.</summary>
        private static void CliffMass(Transform wall, Vector3 size, int seed, string theme, Bounds level)
        {
            var rng = new System.Random(seed);
            bool alongZ = size.z >= size.x;                      // long axis
            Vector3 c = wall.position;
            float inwardSign = alongZ ? Mathf.Sign(level.center.x - c.x) : Mathf.Sign(level.center.z - c.z);
            if (inwardSign == 0f) inwardSign = 1f;
            float length = alongZ ? size.z : size.x;
            float thin = alongZ ? size.x : size.z;
            float innerOffset = inwardSign * thin * 0.5f;        // local coordinate of the inner face along the thin axis
            float pos = -length * 0.5f;
            int i = 0;
            var style = Styles["cliff"];
            while (pos < length * 0.5f - 0.01f)
            {
                float seg = Mathf.Min(5f + (float)rng.NextDouble() * 5f, length * 0.5f - pos);
                if (length * 0.5f - (pos + seg) < 2f) seg = length * 0.5f - pos;   // absorb a tiny remainder
                float extraH = (float)rng.NextDouble() * 5f + (i % 3 == 0 ? 2f : 0f);
                float depth = 7f + (float)rng.NextDouble() * 3f;
                float h = size.y + extraH;
                // inner face of the mass sits on the wall's inner face; the mass extends outward by `depth`
                float thinCenter = innerOffset - inwardSign * depth * 0.5f;
                float alongCenter = pos + seg * 0.5f;
                const float sink = 2.5f;                          // extend below ground/water so no gap shows at the shore
                float cy = (h - size.y) * 0.5f - sink * 0.5f;
                Vector3 local = alongZ ? new Vector3(thinCenter, cy, alongCenter) : new Vector3(alongCenter, cy, thinCenter);
                Vector3 vsize = alongZ ? new Vector3(depth, h + sink, seg + 0.8f) : new Vector3(seg + 0.8f, h + sink, depth);
                AddFaceted(wall, "Cliff_" + i, local, vsize, seed + i * 31, style, style.P);
                // a few trees/palms on the cliff top near the inner edge (unreachable: no colliders)
                int trees = 1 + rng.Next(2);
                for (int t = 0; t < trees; t++)
                {
                    float a = pos + (float)rng.NextDouble() * seg;
                    float inset = 0.8f + (float)rng.NextDouble() * 2.5f;
                    Vector3 top = alongZ
                        ? new Vector3(innerOffset - inwardSign * inset, h - size.y * 0.5f - 0.25f, a)
                        : new Vector3(a, h - size.y * 0.5f - 0.25f, innerOffset - inwardSign * inset);
                    string prefab = theme == "beach" ? (rng.NextDouble() < 0.7 ? "Palm_" + "ABC"[rng.Next(3)] : "Bush_A") : (rng.NextDouble() < 0.6 ? "JungleTree_" + (rng.NextDouble() < 0.5 ? "A" : "Tall") : "Bush_B");
                    float s = prefab.StartsWith("Bush") ? 2f + (float)rng.NextDouble() : 0.9f + (float)rng.NextDouble() * 0.5f;
                    Spawn(prefab, wall, wall.TransformPoint(top), Quaternion.Euler(0, rng.Next(360), 0), Vector3.one * s, false, true);
                }
                pos += seg; i++;
            }
        }

        private static void FitProp(string prefabName, Transform block, Vector3 size)
        {
            var src = ProceduralKit.LoadPrefab(prefabName);
            if (src == null) { Debug.LogWarning("[WS-DRESS] missing kit prefab " + prefabName); return; }
            var mesh = src.GetComponent<MeshFilter>().sharedMesh;
            Bounds b = mesh.bounds;
            bool uniform = prefabName == "Crate" || prefabName == "Barrel" || prefabName == "Stump";
            Vector3 scale = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
            if (uniform) { float u = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z)); scale = Vector3.one * u; }
            if (prefabName == "ThatchRoof") scale.y = 1f;   // thin roof slab collider: keep the ridge's real height
            var go = Spawn(prefabName, block, block.position, block.rotation, scale, false, true);
            // align the mesh bounds' bottom-centre to the block's bottom-centre
            Vector3 boundsBottom = new Vector3(b.center.x * scale.x, b.min.y * scale.y, b.center.z * scale.z);
            go.transform.localPosition = new Vector3(0, -size.y * 0.5f, 0) - boundsBottom;
        }

        private static void FoliageCluster(Transform block, Vector3 size, int seed)
        {
            var rng = new System.Random(seed);
            float step = 1.7f;
            int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / step)), nz = Mathf.Max(1, Mathf.RoundToInt(size.z / step));
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    float x = -size.x * 0.5f + (ix + 0.5f) * size.x / nx + ((float)rng.NextDouble() - 0.5f) * 0.6f;
                    float z = -size.z * 0.5f + (iz + 0.5f) * size.z / nz + ((float)rng.NextDouble() - 0.5f) * 0.6f;
                    bool edge = ix == 0 || iz == 0 || ix == nx - 1 || iz == nz - 1;
                    string prefab = edge && rng.NextDouble() < 0.45 ? (rng.NextDouble() < 0.5 ? "BigLeafPlant" : "Fern_A") : (rng.NextDouble() < 0.5 ? "Bush_A" : "Bush_B");
                    float s = prefab.StartsWith("Bush") ? 1.9f + (float)rng.NextDouble() * 0.8f : 1.8f + (float)rng.NextDouble() * 0.6f;
                    var p = block.TransformPoint(new Vector3(x, -size.y * 0.5f, z));
                    Spawn(prefab, block, p, Quaternion.Euler(0, rng.Next(360), 0), new Vector3(s, s * (size.y / 2.6f), s), false, true);
                }
            if (rng.NextDouble() < 0.6)
                Spawn("Flower_Red", block, block.TransformPoint(new Vector3(size.x * 0.5f + 0.2f, -size.y * 0.5f, 0)), Quaternion.identity, Vector3.one * 1.6f, false, true);
        }

        private static void Rail(Transform block, Vector3 size)
        {
            bool alongX = size.x >= size.z;
            float len = alongX ? size.x : size.z;
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 2.5f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float a = -len * 0.5f + i * len / (posts - 1);
                Vector3 lp = alongX ? new Vector3(a, -size.y * 0.5f, 0) : new Vector3(0, -size.y * 0.5f, a);
                Spawn("Post", block, block.TransformPoint(lp), block.rotation, new Vector3(1f, size.y * 1.1f, 1f), false, true);
            }
            foreach (float y in new[] { 0.35f, 0.85f })
            {
                Vector3 lp = new Vector3(0, -size.y * 0.5f + size.y * y - 0.25f * 0.4f, 0);
                var rot = block.rotation * (alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0));
                Spawn("Log", block, block.TransformPoint(lp), rot, new Vector3(len / 2.2f, 0.4f, 0.4f), false, true);
            }
        }

        // ------------------------------------------------------------------ gameplay object visuals
        public static GameObject AttachVisual(string prefabName, Transform parent, Vector3 localPos, float yaw, float scale, bool idle = false)
        {
            var go = Spawn(prefabName, parent, parent.TransformPoint(localPos), parent.rotation * Quaternion.Euler(0, yaw, 0), Vector3.one * scale, false, false);
            if (go != null && idle) go.AddComponent<PickupIdle>();
            return go;
        }

        // ------------------------------------------------------------------ backdrop
        public static void BuildBackdrop(LevelLayout layout, Transform root, Bounds level)
        {
            string theme = string.IsNullOrEmpty(layout.environment.theme) ? "jungle" : layout.environment.theme;
            var back = new GameObject("Backdrop").transform;
            back.SetParent(root, false);
            int seed = StableSeed(layout.levelId);
            var rng = new System.Random(seed);
            Vector3 c = level.center;

            // mountains inland (+z): the summit is the goal of the whole game, so it is always on the horizon
            Spawn("Mountain_Summit", back, new Vector3(c.x + 60f, -5f, level.max.z + 430f), Quaternion.Euler(0, 20, 0), new Vector3(520, 340, 520), false, false, isStatic: false);
            Spawn("Mountain_A", back, new Vector3(c.x - 230f, -5f, level.max.z + 380f), Quaternion.Euler(0, 75, 0), new Vector3(360, 190, 360), false, false, isStatic: false);
            Spawn("Mountain_A", back, new Vector3(c.x + 290f, -5f, level.max.z + 330f), Quaternion.Euler(0, 140, 0), new Vector3(300, 160, 300), false, false, isStatic: false);

            // clouds
            for (int i = 0; i < 12; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2);
                float r = 220f + (float)rng.NextDouble() * 260f;
                var p = c + new Vector3(Mathf.Cos(ang) * r, 85f + (float)rng.NextDouble() * 80f, Mathf.Sin(ang) * r);
                float s = 26f + (float)rng.NextDouble() * 34f;
                Spawn("Cloud_" + "ABC"[i % 3], back, p, Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), new Vector3(s, s * 0.8f, s), false, false, isStatic: false);
            }

            if (layout.environment.vista) BuildVista(back, level, rng);
            if (theme != "beach") return;

            // ---- sea to the south (-z)
            float seaEdge = level.min.z;                                   // ground's sea-side edge
            float waterY = -0.5f;
            Quad(back, "Ocean", new Vector3(c.x, waterY - 0.05f, seaEdge - 600f), new Vector2(1600f, 1300f), "WaterDeep");
            Quad(back, "Shallows", new Vector3(c.x, waterY, seaEdge - 15.5f), new Vector2(120f, 24f), "WaterShallow");
            // beach slope: a tilted sand slab running from the ground edge into the water
            float slopeLen = 12f, drop = 1.6f;
            float angle = Mathf.Atan2(drop, slopeLen) * Mathf.Rad2Deg;
            var slope = new GameObject("BeachSlope").transform;
            slope.SetParent(back, false);
            slope.position = new Vector3(c.x, -drop * 0.5f - 0.5f, seaEdge - slopeLen * 0.5f + 0.3f);
            slope.rotation = Quaternion.Euler(-angle, 0, 0);
            var sandStyle = Styles["sand"];
            AddFaceted(slope, "Visual", Vector3.zero, new Vector3(level.size.x + 30f, 1f, slopeLen + 1f), seed + 5, sandStyle, sandStyle.P);
            // foam line where the slope meets the water
            float t = (0f - waterY) / drop;   // fraction along the slope where its top surface crosses the waterline
            float foamZ = seaEdge - t * slopeLen + 0.2f;
            Quad(back, "Foam", new Vector3(c.x, waterY + 0.03f, foamZ), new Vector2(level.size.x + 28f, 0.7f), "Foam");
            // headland rocks continuing the side cliffs into the sea
            foreach (float sx in new[] { -1f, 1f })
                for (int k = 0; k < 4; k++)
                {
                    float x = (sx < 0 ? level.min.x - 1.5f : level.max.x + 1.5f) + sx * k * 2.2f;
                    float z = seaEdge - 2f - k * 5.5f - (float)rng.NextDouble() * 2f;
                    float s = 9f - k * 1.2f + (float)rng.NextDouble() * 2f;
                    Spawn(k % 2 == 0 ? "Boulder_A" : "Rock_Moss", back, new Vector3(x, waterY - 1f, z), Quaternion.Euler(0, rng.Next(360), 0), new Vector3(s, s * 1.1f, s), false, false);
                }
            // distant islands
            for (int i = 0; i < 6; i++)
            {
                float ang = Mathf.Lerp(200f, 340f, i / 5f) * Mathf.Deg2Rad + ((float)rng.NextDouble() - 0.5f) * 0.2f;
                float r = 170f + (float)rng.NextDouble() * 230f;
                var p = new Vector3(c.x + Mathf.Cos(ang) * r, waterY - 3f, seaEdge + Mathf.Sin(ang) * r);
                float w = 40f + (float)rng.NextDouble() * 70f;
                Spawn(i % 2 == 0 ? "Island_A" : "Island_B", back, p, Quaternion.Euler(0, rng.Next(360), 0), new Vector3(w, w * (0.35f + (float)rng.NextDouble() * 0.3f), w * 0.8f), false, false, isStatic: false);
            }
        }

        /// <summary>Panoramic valley beyond the level's north edge (D-63): forest floor, a winding river, forest and ridges.</summary>
        private static void BuildVista(Transform back, Bounds level, System.Random rng)
        {
            float z0 = level.max.z;
            Vector3 c = level.center;
            Quad(back, "ValleyFloor", new Vector3(c.x, -1.2f, z0 + 430f), new Vector2(1500f, 860f), "JungleB");
            for (int i = 0; i < 48; i++)   // overlapping short segments: a continuous meander seen from the lookout
            {
                float zz = z0 + 40f + i * 9f;
                float x = c.x - 30f + Mathf.Sin(i * 0.16f) * 70f;
                Quad(back, "River_" + i, new Vector3(x, -1.1f, zz), new Vector2(14f + i * 0.25f, 12f), "WaterDeep");
            }
            for (int i = 0; i < 110; i++)
            {
                float x = c.x + ((float)rng.NextDouble() - 0.5f) * 560f;
                float z = z0 + 18f + (float)rng.NextDouble() * 360f;
                double r = rng.NextDouble();
                string prefab = r < 0.45 ? "JungleTree_Tall" : r < 0.8 ? "JungleTree_A" : "JungleTree_B";
                float s = 1.4f + (float)rng.NextDouble() * 1.8f;
                Spawn(prefab, back, new Vector3(x, -1.2f, z), Quaternion.Euler(0, rng.Next(360), 0), Vector3.one * s, false, false);
            }
            foreach (float sx in new[] { -1f, 1f })
                Spawn("Mountain_A", back, new Vector3(c.x + sx * 170f, -6f, z0 + 190f), Quaternion.Euler(0, rng.Next(360), 0), new Vector3(160, 70, 160), false, false, isStatic: false);
        }

        public static void Quad(Transform parent, string name, Vector3 center, Vector2 size, string paletteKey)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ProceduralKit.MaterialFor(paletteKey);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ------------------------------------------------------------------ decor scatter + climb cues
        public struct Avoid { public Vector3 Pos; public float Radius; }

        public static void Scatter(LevelLayout layout, Transform root, List<(LayoutElement e, Vector3 pos, Vector3 size)> blocks, List<Avoid> avoid)
        {
            string theme = string.IsNullOrEmpty(layout.environment.theme) ? "jungle" : layout.environment.theme;
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            var rng = new System.Random(StableSeed(layout.levelId) + 77);
            int count = 0;

            bool InsideOther((LayoutElement e, Vector3 pos, Vector3 size) self, Vector3 p, float pad)
            {
                foreach (var b in blocks)
                {
                    if (ReferenceEquals(b.e, self.e)) continue;
                    var min = b.pos - b.size * 0.5f - Vector3.one * pad; var max = b.pos + b.size * 0.5f + Vector3.one * pad;
                    if (p.x > min.x && p.x < max.x && p.z > min.z && p.z < max.z && p.y > min.y - 0.05f && p.y < max.y + 0.5f) return true;
                }
                return false;
            }
            bool NearGameplay(Vector3 p) => avoid.Any(a => (new Vector2(a.Pos.x - p.x, a.Pos.z - p.z)).sqrMagnitude < a.Radius * a.Radius && Mathf.Abs(a.Pos.y - p.y) < 3f);

            foreach (var b in blocks)
            {
                string visual = VisualFor(b.e, theme);
                bool walkTop = visual == "sand" || visual == "jungle" || visual == "rock" || visual == "soil" || visual == "moss";
                if (!walkTop) continue;
                float area = b.size.x * b.size.z;
                float density = visual == "sand" ? 0.07f : visual == "jungle" ? 0.12f : 0.08f;
                int n = Mathf.Min(900, Mathf.RoundToInt(area * density));
                float topY = b.pos.y + b.size.y * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    var p = new Vector3(b.pos.x + ((float)rng.NextDouble() - 0.5f) * (b.size.x - 0.8f), topY - 0.02f, b.pos.z + ((float)rng.NextDouble() - 0.5f) * (b.size.z - 0.8f));
                    if (InsideOther(b, p, 0.2f) || NearGameplay(p)) continue;
                    double r = rng.NextDouble();
                    string prefab; float s;
                    bool altGrass = visual == "sand" && b.e.altTopFromZ != 0f && p.z - b.pos.z > b.e.altTopFromZ;
                    if (visual == "sand" && !altGrass)
                    {
                        if (r < 0.55) { prefab = "DuneGrass_A"; s = 1f + (float)rng.NextDouble() * 0.8f; }
                        else if (r < 0.8) { prefab = "Pebble"; s = 0.15f + (float)rng.NextDouble() * 0.25f; }
                        else if (r < 0.92) { prefab = "Rock_" + "ABCD"[rng.Next(4)]; s = 0.25f + (float)rng.NextDouble() * 0.3f; }
                        else { prefab = "Grass_A"; s = 1f; }
                    }
                    else if (visual == "moss")
                    {
                        prefab = r < 0.5 ? "Fern_B" : "Grass_A"; s = 0.8f + (float)rng.NextDouble() * 0.6f;
                    }
                    else
                    {
                        if (r < 0.45) { prefab = "Grass_A"; s = 1f + (float)rng.NextDouble() * 0.8f; }
                        else if (r < 0.7) { prefab = "Fern_B"; s = 0.8f + (float)rng.NextDouble() * 0.7f; }
                        else if (r < 0.8) { prefab = "Fern_A"; s = 0.8f + (float)rng.NextDouble() * 0.5f; }
                        else if (r < 0.88) { prefab = rng.NextDouble() < 0.7 ? "Flower_Red" : "Flower_Yellow"; s = 1f + (float)rng.NextDouble() * 0.5f; }
                        else if (r < 0.94) { prefab = "BigLeafPlant"; s = 0.8f + (float)rng.NextDouble() * 0.5f; }
                        else { prefab = "Pebble"; s = 0.2f + (float)rng.NextDouble() * 0.3f; }
                    }
                    Spawn(prefab, decor, p, Quaternion.Euler(0, rng.Next(360), 0), Vector3.one * s, false, true);
                    count++;
                }
            }

            // wall-base clusters along inner faces of boundary cliffs (soften the hard wall/ground seam)
            var bounds = LevelBounds(blocks, theme);
            foreach (var w in blocks.Where(x => VisualFor(x.e, theme) == "cliff"))
            {
                bool alongZ = w.size.z >= w.size.x;
                float inward = alongZ ? Mathf.Sign(bounds.center.x - w.pos.x) : Mathf.Sign(bounds.center.z - w.pos.z);
                float face = alongZ ? w.pos.x + inward * w.size.x * 0.5f : w.pos.z + inward * w.size.z * 0.5f;
                float len = alongZ ? w.size.z : w.size.x;
                for (float a = -len * 0.5f + 1f; a < len * 0.5f - 1f; a += 2.2f + (float)rng.NextDouble() * 1.5f)
                {
                    float off = 0.35f + (float)rng.NextDouble() * 0.8f;
                    float along = (alongZ ? w.pos.z : w.pos.x) + a;
                    var probe = alongZ ? new Vector3(face + inward * off, 0, along) : new Vector3(along, 0, face + inward * off);
                    float groundY = GroundTopAt(blocks, probe, theme, out bool found);
                    if (!found) continue;
                    probe.y = groundY - 0.02f;
                    if (NearGameplay(probe)) continue;
                    double r = rng.NextDouble();
                    string prefab; float s; bool col = false;
                    if (theme == "beach")
                    {
                        if (r < 0.35) { prefab = "Rock_" + "ABCD"[rng.Next(4)]; s = 0.8f + (float)rng.NextDouble() * 1.2f; col = true; }
                        else if (r < 0.6) { prefab = "DuneGrass_A"; s = 1.5f; }
                        else if (r < 0.75) { prefab = "Palm_" + "ABC"[rng.Next(3)]; s = 0.8f + (float)rng.NextDouble() * 0.4f; col = true; }
                        else { prefab = "Bush_A"; s = 0.9f + (float)rng.NextDouble() * 0.5f; }
                    }
                    else
                    {
                        if (r < 0.3) { prefab = "BigLeafPlant"; s = 1.2f + (float)rng.NextDouble() * 0.5f; }
                        else if (r < 0.55) { prefab = "Bush_" + (rng.NextDouble() < 0.5 ? "A" : "B"); s = 1f + (float)rng.NextDouble() * 0.6f; }
                        else if (r < 0.7) { prefab = "Rock_Moss"; s = 0.8f + (float)rng.NextDouble() * 1f; col = true; }
                        else if (r < 0.82) { prefab = "JungleTree_" + (rng.NextDouble() < 0.5 ? "A" : "B"); s = 0.8f + (float)rng.NextDouble() * 0.3f; col = true; }
                        else { prefab = "Fern_A"; s = 1.3f; }
                    }
                    // colliders only where clear of every gameplay object (never blocks routes or triggers)
                    if (col && avoid.Any(av => (new Vector2(av.Pos.x - probe.x, av.Pos.z - probe.z)).sqrMagnitude < 9f)) col = false;
                    Spawn(prefab, decor, probe, Quaternion.Euler(0, rng.Next(360), 0), Vector3.one * s, col, true);
                    count++;
                }
            }

            // climb cues: pale hand-hold rocks on exposed climbable faces (the faces approached from -z)
            foreach (var b in blocks.Where(x => x.e.climbable))
            {
                string visual = VisualFor(b.e, theme);
                string hold = visual == "moss" ? "Hold_Moss" : "Hold_A";
                float zFace = b.pos.z - b.size.z * 0.5f;
                for (float x = -b.size.x * 0.5f + 0.6f; x < b.size.x * 0.5f - 0.4f; x += 1.15f)
                    for (float y = 0.5f; y < b.size.y - 0.2f; y += 0.95f)
                    {
                        if (rng.NextDouble() > 0.38) continue;
                        var p = new Vector3(b.pos.x + x + ((float)rng.NextDouble() - 0.5f) * 0.4f, b.pos.y - b.size.y * 0.5f + y + ((float)rng.NextDouble() - 0.5f) * 0.3f, zFace - 0.04f);
                        if (InsideOther(b, p + Vector3.back * 0.3f, 0.0f)) continue;   // face covered by another block
                        float s = 0.2f + (float)rng.NextDouble() * 0.12f;
                        Spawn(hold, decor, p, Quaternion.Euler(-90f + (float)rng.NextDouble() * 30f, rng.Next(360), 0), new Vector3(s, s * 0.6f, s), false, true);
                        count++;
                    }
            }
            Debug.Log($"[WS-DRESS] {layout.levelId}: {count} decor objects");
        }

        public static void PlaceProps(LevelLayout layout, Transform root)
        {
            if (layout.props == null || layout.props.Length == 0) return;
            var parent = new GameObject("Props").transform;
            parent.SetParent(root, false);
            foreach (var p in layout.props)
            {
                var pos = p.pos != null && p.pos.Length == 3 ? new Vector3(p.pos[0], p.pos[1], p.pos[2]) : Vector3.zero;
                float s = p.scale > 0f ? p.scale : 1f;
                var go = Spawn(p.prefab, parent, pos, Quaternion.Euler(0, p.yaw, 0), Vector3.one * s, p.collider, true);
                if (go != null && !string.IsNullOrEmpty(p.id)) go.name = p.id;
            }
        }

        // ------------------------------------------------------------------ helpers
        public static Bounds LevelBounds(List<(LayoutElement e, Vector3 pos, Vector3 size)> blocks, string theme)
        {
            var ground = blocks.FirstOrDefault(b => b.e.id == "ground");
            if (ground.e != null) return new Bounds(ground.pos, ground.size);
            var bb = new Bounds(blocks[0].pos, blocks[0].size);
            foreach (var b in blocks) bb.Encapsulate(new Bounds(b.pos, b.size));
            return bb;
        }

        private static float GroundTopAt(List<(LayoutElement e, Vector3 pos, Vector3 size)> blocks, Vector3 p, string theme, out bool found)
        {
            float best = float.NegativeInfinity; found = false;
            foreach (var b in blocks)
            {
                string v = VisualFor(b.e, theme);
                if (v == "cliff" || v == "invisible" || v.StartsWith("prop:") || v == "foliage" || v == "rail") continue;
                var min = b.pos - b.size * 0.5f; var max = b.pos + b.size * 0.5f;
                if (p.x < min.x + 0.3f || p.x > max.x - 0.3f || p.z < min.z + 0.3f || p.z > max.z - 0.3f) continue;
                if (max.y > best) { best = max.y; found = true; }
            }
            return best;
        }

        /// <summary>Instantiates a kit prefab as a plain GameObject (mesh + materials), optionally with its collider.</summary>
        public static GameObject Spawn(string prefabName, Transform parent, Vector3 worldPos, Quaternion rot, Vector3 scale, bool collider, bool shadowsFromPrefab, bool isStatic = true)
        {
            var src = ProceduralKit.LoadPrefab(prefabName);
            if (src == null) { Debug.LogWarning("[WS-DRESS] missing kit prefab " + prefabName); return null; }
            var go = new GameObject(prefabName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var smr = src.GetComponent<MeshRenderer>();
            mr.sharedMaterials = smr.sharedMaterials;
            mr.shadowCastingMode = shadowsFromPrefab ? smr.shadowCastingMode : ShadowCastingMode.Off;
            if (collider)
            {
                var c = src.GetComponent<Collider>();
                switch (c)
                {
                    case BoxCollider bc: var nb = go.AddComponent<BoxCollider>(); nb.center = bc.center; nb.size = bc.size; break;
                    case CapsuleCollider cc: var nc = go.AddComponent<CapsuleCollider>(); nc.center = cc.center; nc.radius = cc.radius; nc.height = cc.height; break;
                    case MeshCollider mc: var nm = go.AddComponent<MeshCollider>(); nm.sharedMesh = mc.sharedMesh; nm.convex = true; break;
                }
            }
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static int StableSeed(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s ?? "") { h ^= ch; h *= 16777619; }
                return (int)(h & 0x7FFFFFFF);
            }
        }

        private static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
        private static Color Hex(string h, Color fallback) => !string.IsNullOrEmpty(h) && ColorUtility.TryParseHtmlString(h, out var c) ? c : fallback;
    }
}
