using System.IO;
using UnityEditor;
using UnityEngine;

namespace WildSummit.EditorTools.Release
{
    /// <summary>
    /// Store and launcher art (D-71), composed from the owner's art (logo, Rowan render) and an in-game capture:
    /// - app icon 512x512 (Play listing) + Android launcher icons (legacy, round and adaptive layers);
    /// - feature graphic 1024x500.
    /// CPU compositing only (no third-party tools). Outputs: Assets/WildSummit/Art/Icons/ and Docs/release/art/.
    /// Menu: Wild Summit/Release/Build Store Art.
    /// </summary>
    public static class StoreArtBuilder
    {
        const string IconFolder = "Assets/WildSummit/Art/Icons";
        const string DocsFolder = "Docs/release/art";
        const string Logo = "Assets/WildSummit/Art/UI/Owner/logo.png";
        const string RowanFull = "Assets/WildSummit/Art/UI/Owner/rowan_full.png";

        static readonly Color SkyTop = new Color(0.33f, 0.62f, 0.86f), SkyBottom = new Color(0.98f, 0.80f, 0.52f);
        static readonly Color MountainLit = new Color(0.36f, 0.46f, 0.58f), MountainShade = new Color(0.24f, 0.31f, 0.42f);
        static readonly Color Snow = new Color(0.95f, 0.97f, 1f), Jungle = new Color(0.20f, 0.52f, 0.30f), JungleDark = new Color(0.13f, 0.38f, 0.22f);

        [MenuItem("Wild Summit/Release/Build Store Art")]
        public static void BuildMenu() => Debug.Log(Build(null));

        /// <param name="featureBackground">optional in-game capture (PNG path) for the feature graphic</param>
        public static string Build(string featureBackground)
        {
            Directory.CreateDirectory(IconFolder); Directory.CreateDirectory(DocsFolder);
            var rowan = Readable(AssetDatabase.LoadAssetAtPath<Texture2D>(RowanFull));
            var logo = Readable(AssetDatabase.LoadAssetAtPath<Texture2D>(Logo));

            // --- icon: sky, faceted summit, jungle ridge, Rowan head and shoulders (full bleed; Play applies the mask)
            var bg = Landscape(512, 512, 0.40f);
            var icon = Copy(bg);
            // Rowan: crop head + upper body (top ~58 % of the render), scale to fill the lower centre
            var bust = Crop(rowan, 0.1f, 0.5f, 0.9f, 1f);   // head and chest, side margins trimmed
            Blit(icon, bust, new RectInt(36, -70, 440, 440 * bust.height / bust.width));
            Save(icon, IconFolder + "/AppIcon_512.png"); Save(icon, DocsFolder + "/icon_512.png");
            // adaptive layers (108 dp canvas; content inside the central 66 % safe zone)
            Save(bg, IconFolder + "/AppIcon_Background.png");
            var fg = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            Fill(fg, new Color(0, 0, 0, 0));
            Blit(fg, bust, new RectInt(116, 60, 280, 280 * bust.height / bust.width));
            Save(fg, IconFolder + "/AppIcon_Foreground.png");

            // --- feature graphic 1024x500: in-game shot (or the painted landscape), darkened left, logo left, Rowan right
            Texture2D feat;
            if (!string.IsNullOrEmpty(featureBackground) && File.Exists(featureBackground))
            {
                var shot = new Texture2D(2, 2); shot.LoadImage(File.ReadAllBytes(featureBackground)); shot.wrapMode = TextureWrapMode.Clamp;
                feat = Cover(shot, 1024, 500);
            }
            else feat = Landscape(1024, 500, 0.55f);
            for (int y = 0; y < 500; y++)
                for (int x = 0; x < 1024; x++)
                {
                    float k = Mathf.Clamp01(1f - x / 620f) * 0.55f;   // readable left side for the logo
                    feat.SetPixel(x, y, Color.Lerp(feat.GetPixel(x, y), new Color(0.03f, 0.09f, 0.17f), k));
                }
            Blit(feat, logo, new RectInt(40, 250, 560, 560 * logo.height / logo.width));
            Blit(feat, rowan, new RectInt(700, -20, 330, 330 * rowan.height / rowan.width));
            Save(feat, DocsFolder + "/feature_1024x500.png");

            AssetDatabase.Refresh();
            foreach (var p in new[] { "AppIcon_512.png", "AppIcon_Background.png", "AppIcon_Foreground.png" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(IconFolder + "/" + p);
                ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            return "[WS-STOREART] icon + feature graphic written; launcher icons: " + ApplyLauncherIcons();
        }

        /// <summary>Sets every Android icon kind Unity supports (legacy, round, adaptive background/foreground).</summary>
        public static string ApplyLauncherIcons()
        {
            var nt = UnityEditor.Build.NamedBuildTarget.Android;
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/AppIcon_512.png");
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/AppIcon_Background.png");
            var front = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/AppIcon_Foreground.png");
            string log = "";
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(nt))
            {
                var icons = PlayerSettings.GetPlatformIcons(nt, kind);
                foreach (var ic in icons)
                {
                    if (ic.maxLayerCount >= 2) ic.SetTextures(back, front);
                    else ic.SetTexture(full);
                }
                PlayerSettings.SetPlatformIcons(nt, kind, icons);
                log += kind + "x" + icons.Length + " ";
            }
            AssetDatabase.SaveAssets();
            return log.Trim();
        }

        // ------------------------------------------------------------------ painting helpers
        static Texture2D Landscape(int w, int h, float ridge)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float s = Mathf.Min(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)h;
                    Color c = Color.Lerp(SkyBottom, SkyTop, Mathf.SmoothStep(0f, 1f, v));
                    float px = (x - w * 0.5f) / s, py = v * h / s;
                    // faceted summit: two flat-shaded halves, snow cap
                    float peak = 0.92f * h / s, slope = 1.25f;
                    float mtn = peak - Mathf.Abs(px) * slope;
                    if (py < mtn)
                    {
                        c = px < 0f ? MountainLit : MountainShade;
                        if (py > peak - 0.24f + 0.025f * Mathf.Sin(px * 31f)) c = px < 0f ? Snow : Color.Lerp(Snow, MountainShade, 0.25f);   // snow cap
                    }
                    // jungle ridge in front (gentle waves)
                    float r = ridge * h / s + 0.035f * Mathf.Sin(px * 9f) + 0.02f * Mathf.Sin(px * 23f + 1f);
                    if (py < r) c = py < r - 0.05f ? JungleDark : Jungle;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        static Texture2D Readable(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply(); t.wrapMode = TextureWrapMode.Clamp;
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        static Texture2D Crop(Texture2D src, float u0, float v0, float u1, float v1)
        {
            int x0 = Mathf.RoundToInt(u0 * src.width), y0 = Mathf.RoundToInt(v0 * src.height);
            int w = Mathf.RoundToInt((u1 - u0) * src.width), h = Mathf.RoundToInt((v1 - v0) * src.height);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels(src.GetPixels(x0, y0, w, h)); t.Apply(); t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary>Scale to cover the target size (centre crop).</summary>
        static Texture2D Cover(Texture2D src, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float scale = Mathf.Max(w / (float)src.width, h / (float)src.height);
            float ox = (src.width * scale - w) * 0.5f, oy = (src.height * scale - h) * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, y, src.GetPixelBilinear((x + ox) / (src.width * scale), (y + oy) / (src.height * scale)));
            t.Apply();
            return t;
        }

        /// <summary>Alpha-blends <paramref name="src"/> scaled into <paramref name="dst"/> at the rect (pixels, bottom-left origin).</summary>
        static void Blit(Texture2D dst, Texture2D src, RectInt r)
        {
            for (int y = Mathf.Max(0, r.y); y < Mathf.Min(dst.height, r.y + r.height); y++)
                for (int x = Mathf.Max(0, r.x); x < Mathf.Min(dst.width, r.x + r.width); x++)
                {
                    var c = src.GetPixelBilinear((x - r.x + 0.5f) / r.width, (y - r.y + 0.5f) / r.height);
                    if (c.a <= 0.002f) continue;
                    var d = dst.GetPixel(x, y);
                    float a = c.a + d.a * (1f - c.a);
                    var o = a > 0f ? (c * c.a + d * d.a * (1f - c.a)) / a : Color.clear;
                    o.a = a;
                    dst.SetPixel(x, y, o);
                }
            dst.Apply();
        }

        static Texture2D Copy(Texture2D t) { var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); c.SetPixels(t.GetPixels()); c.Apply(); return c; }
        static void Fill(Texture2D t, Color c) { var px = new Color[t.width * t.height]; for (int i = 0; i < px.Length; i++) px[i] = c; t.SetPixels(px); t.Apply(); }
        static void Save(Texture2D t, string path) => File.WriteAllBytes(path, t.EncodeToPNG());
    }
}
