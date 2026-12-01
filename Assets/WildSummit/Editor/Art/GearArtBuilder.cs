using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.EditorTools.Art
{
    /// <summary>
    /// Builds the collectable climbing-gear badges (D-81) from the owner's item pictures (1254² PNG renders on a blue gradient):
    /// 1. removes the background (flood fill from the border over the smooth blue gradient, soft edge),
    /// 2. composes a 512² badge: rounded navy card, gold frame, soft light, the item centred (alpha outside the card),
    /// 3. saves a 256² cut-out icon for the UI, an unlit alpha-clipped double-sided material,
    /// 4. writes the level's gear set (positions, route sections) to Resources/Gear/{level}.asset.
    /// CPU only, no third-party tools. Re-run with the same pictures to rebuild (idempotent).
    /// </summary>
    public static class GearArtBuilder
    {
        public const string Root = "Assets/WildSummit/Art/Gear";
        public const string ResourcesDir = "Assets/WildSummit/Resources/Gear";

        /// <summary>WS001 placement (D-81): 8 pieces on the guided path, the rope behind the start (look around) and the helmet by the tent.</summary>
        public static readonly (string id, Vector3 pos, int section, float height, float size)[] WS001 =
        {
            ("rope",      new Vector3(2.5f, 0f, -3.4f),       1, 1.15f, 0.85f),   // behind the start, by the boat: turn around
            ("helmet",    new Vector3(-6.6f, 0f, 3.0f),       1, 1.15f, 0.85f),   // beside the wrecked tent
            ("gloves",    new Vector3(-1.6f, 0f, 19.5f),      1, 1.15f, 0.85f),
            ("carabiner", new Vector3(-0.3f, 0f, 27.0f),      2, 1.15f, 0.85f),
            ("chalkbag",  new Vector3(1.0f, 0f, 36.0f),       3, 0.62f, 0.55f),   // under the fallen palm: crouch
            ("boots",     new Vector3(4.3f, 0f, 49.6f),       3, 1.15f, 0.85f),   // just over the trunk: jump
            ("crampons",  new Vector3(-14.0f, 0.45f, 61.5f),  5, 1.15f, 0.85f),   // on the third stepping stone
            ("harness",   new Vector3(-24.2f, 2.1f, 77.0f),   6, 1.15f, 0.85f),   // on the low ledge: grab and climb
            ("anchor",    new Vector3(-22.3f, 5.1f, 91.0f),   7, 1.15f, 0.85f),   // on top of the practice wall
            ("iceaxe",    new Vector3(-4.6f, 12.2f, 95.5f),  10, 1.15f, 0.85f),   // on the summit plateau
        };

        /// <param name="sources">gear id → source picture path</param>
        public static string Build(IDictionary<string, string> sources, string levelId = "WS001")
        {
            Directory.CreateDirectory(Root + "/Cards"); Directory.CreateDirectory(Root + "/Icons"); Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(ResourcesDir);
            var log = new List<string>();
            foreach (var kv in sources)
            {
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                src.LoadImage(File.ReadAllBytes(kv.Value));
                var cut = CutOut(src, out int removedPct);
                var crop = CropToContent(cut);
                File.WriteAllBytes($"{Root}/Icons/gear_{kv.Key}.png", Fit(crop, 256, 0.92f).EncodeToPNG());
                File.WriteAllBytes($"{Root}/Cards/gear_{kv.Key}.png", Card(crop).EncodeToPNG());
                log.Add($"{kv.Key}: background {removedPct}%");
            }
            AssetDatabase.Refresh();

            var set = AssetDatabase.LoadAssetAtPath<LevelGearSet>($"{ResourcesDir}/{levelId}.asset");
            if (set == null) { set = ScriptableObject.CreateInstance<LevelGearSet>(); AssetDatabase.CreateAsset(set, $"{ResourcesDir}/{levelId}.asset"); }
            set.items.Clear();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            foreach (var p in WS001)
            {
                string card = $"{Root}/Cards/gear_{p.id}.png", icon = $"{Root}/Icons/gear_{p.id}.png";
                if (!File.Exists(card)) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(card);
                ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512; ti.SaveAndReimport();
                var ii = (TextureImporter)AssetImporter.GetAtPath(icon);
                ii.textureType = TextureImporterType.Sprite; ii.alphaIsTransparency = true; ii.mipmapEnabled = false; ii.maxTextureSize = 256; ii.SaveAndReimport();

                string matPath = $"{Root}/Materials/gear_{p.id}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
                mat.shader = shader;
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(card));
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Surface", 0f); mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cull", 0f);                               // double-sided: the badge turns
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                EditorUtility.SetDirty(mat);

                set.items.Add(new LevelGearSet.Entry
                {
                    id = p.id, nameKey = "gear." + p.id, card = mat, icon = AssetDatabase.LoadAssetAtPath<Sprite>(icon),
                    position = p.pos, section = p.section, height = p.height, size = p.size,
                });
            }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return $"[WS-GEAR] {set.items.Count} pieces → {ResourcesDir}/{levelId}.asset ({string.Join(", ", log)})";
        }

        // ------------------------------------------------------------------ background removal
        static Texture2D CutOut(Texture2D src, out int removedPct)
        {
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            var bg = new bool[w * h];
            var q = new Queue<int>();
            void Seed(int x, int y) { int i = y * w + x; if (!bg[i] && Bluish(px[i])) { bg[i] = true; q.Enqueue(i); } }
            for (int x = 0; x < w; x++) { Seed(x, 0); Seed(x, h - 1); }
            for (int y = 0; y < h; y++) { Seed(0, y); Seed(w - 1, y); }
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % w, y = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx;
                    if (bg[j]) continue;
                    // smooth gradient step and still a blue background colour
                    if (Dist(px[i], px[j]) <= 14 && Bluish(px[j])) { bg[j] = true; q.Enqueue(j); }
                }
            }
            // pockets of background enclosed by the item (inside a carabiner, between straps): same smooth blue as the
            // background in those rows, so they go too. Row averages come from the border-connected background.
            var rowSum = new Vector3[h]; var rowN = new int[h]; Vector3 all = Vector3.zero; int allN = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (bg[y * w + x]) { var c = px[y * w + x]; var v = new Vector3(c.r, c.g, c.b); rowSum[y] += v; rowN[y]++; all += v; allN++; }
            Vector3 RowBg(int y) { for (int d = 0; d < h; d++) { foreach (int yy in new[] { y - d, y + d }) if (yy >= 0 && yy < h && rowN[yy] > 20) return rowSum[yy] / rowN[yy]; } return allN > 0 ? all / allN : Vector3.zero; }
            var seen = new bool[w * h];
            var comp = new List<int>();
            for (int s = 0; s < w * h; s++)
            {
                if (bg[s] || seen[s] || !Bluish(px[s])) continue;
                comp.Clear(); seen[s] = true; q.Enqueue(s);
                Vector3 sum = Vector3.zero; Vector3 expect = Vector3.zero;
                while (q.Count > 0)
                {
                    int i = q.Dequeue(), x = i % w, y = i / w;
                    comp.Add(i); var c = px[i]; sum += new Vector3(c.r, c.g, c.b);
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (bg[j] || seen[j] || !Bluish(px[j]) || Dist(px[i], px[j]) > 14) continue;
                        seen[j] = true; q.Enqueue(j);
                    }
                }
                if (comp.Count < 250) continue;
                foreach (int i in comp) expect += RowBg(i / w);
                Vector3 mean = sum / comp.Count, exp = expect / comp.Count;
                if (Mathf.Abs(mean.x - exp.x) + Mathf.Abs(mean.y - exp.y) + Mathf.Abs(mean.z - exp.z) <= 95f && mean.z > mean.x + 25f)   // smooth and clearly blue
                    foreach (int i in comp) bg[i] = true;
            }

            // soft edge: alpha = share of foreground in a 3×3 window
            var outPx = new Color32[w * h]; int removed = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (bg[i]) { removed++; outPx[i] = new Color32(px[i].r, px[i].g, px[i].b, 0); continue; }
                    int fg = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                            n++; if (!bg[yy * w + xx]) fg++;
                        }
                    var c = px[i]; c.a = (byte)(255 * fg / n);
                    outPx[i] = c;
                }
            removedPct = 100 * removed / (w * h);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(outPx); t.Apply();
            return t;
        }

        static bool Bluish(Color32 c) => c.b > c.r + 12 && c.b >= c.g - 4;
        static int Dist(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        static Texture2D CropToContent(Texture2D t)
        {
            int w = t.width, h = t.height, x0 = w, y0 = h, x1 = 0, y1 = 0;
            var px = t.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 <= x0 || y1 <= y0) return t;
            int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
            var c = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            c.SetPixels(t.GetPixels(x0, y0, cw, ch)); c.Apply(); c.wrapMode = TextureWrapMode.Clamp;
            return c;
        }

        /// <summary>The item scaled to fit a size² transparent square (bilinear), keeping its aspect ratio.</summary>
        static Texture2D Fit(Texture2D item, int size, float fill)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color[size * size]; t.SetPixels(clear);
            float s = fill * size / Mathf.Max(item.width, item.height);
            int w = Mathf.RoundToInt(item.width * s), h = Mathf.RoundToInt(item.height * s);
            int ox = (size - w) / 2, oy = (size - h) / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    t.SetPixel(ox + x, oy + y, item.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h));
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ badge
        static readonly Color Gold = new Color(0.95f, 0.70f, 0.24f), GoldDark = new Color(0.62f, 0.40f, 0.08f);
        static readonly Color NavyIn = new Color(0.17f, 0.37f, 0.57f), NavyOut = new Color(0.05f, 0.16f, 0.29f);

        static Texture2D Card(Texture2D item)
        {
            const int S = 512; const float R = 70f, frame = 20f;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color[S * S];
            var it = Fit(item, S, 0.74f);
            var ip = it.GetPixels();
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f, y + 0.5f, S, R);   // < 0 inside
                    if (d > 1f) { px[y * S + x] = new Color(0, 0, 0, 0); continue; }
                    Color c;
                    if (d > -frame)
                    {
                        float k = Mathf.InverseLerp(-frame, 0f, d);          // gold frame with a darker outer line and a bevel
                        c = Color.Lerp(Gold, GoldDark, k > 0.7f ? 1f : k * 0.5f);
                        if (k < 0.18f) c = Color.Lerp(c, Color.white, 0.25f);
                    }
                    else
                    {
                        float r = Vector2.Distance(new Vector2(x, y), new Vector2(S * 0.5f, S * 0.55f)) / (S * 0.55f);
                        c = Color.Lerp(NavyIn, NavyOut, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(r)));
                        c = Color.Lerp(c, new Color(1f, 0.95f, 0.8f), Mathf.Clamp01(0.55f - r) * 0.35f);   // soft light behind the item
                        var ic = ip[y * S + x];
                        // a dark outline under the item keeps it readable on the navy
                        float shadow = 0f;
                        for (int k2 = 3; k2 <= 6; k2 += 3) { int sx = x + k2, sy = y + k2; if (sx < S && sy < S) shadow = Mathf.Max(shadow, ip[sy * S + sx].a); }
                        c = Color.Lerp(c, new Color(0, 0, 0), shadow * 0.25f);
                        c = Color.Lerp(c, ic, ic.a);
                    }
                    c.a = Mathf.Clamp01(1f - d);
                    px[y * S + x] = c;
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static float RoundedBoxDistance(float x, float y, int S, float r)
        {
            float hx = S * 0.5f - 2f, hy = S * 0.5f - 2f;
            float qx = Mathf.Abs(x - S * 0.5f) - (hx - r), qy = Mathf.Abs(y - S * 0.5f) - (hy - r);
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
