using UnityEngine;
using UnityEngine.SceneManagement;

namespace WildSummit.Game
{
    /// <summary>
    /// Top-down level map (owner request 2026-11-30): renders the level scene once, from above, with an orthographic camera
    /// into a RenderTexture when the map is opened. No per-frame cost. World +X is right and +Z is up on the image.
    /// </summary>
    public static class LevelMap
    {
        /// <summary>Renders the playable area (bounds of the level's solid colliders). Caller owns and releases the texture.</summary>
        public static RenderTexture Render(Scene scene, int pixels, out Bounds area, out float half)
        {
            area = PlayArea(scene);
            half = Mathf.Max(area.extents.x, area.extents.z) + 4f;
            // single-sample like the mobile pipeline (MSAA off): a 2x target made URP log attachment/render-pass errors on Android
            var rt = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32) { name = "LevelMap", antiAliasing = 1 };
            var go = new GameObject("__MapCamera");
            var cam = go.AddComponent<Camera>();
            cam.allowMSAA = false;
            cam.orthographic = true;
            cam.orthographicSize = half;
            cam.aspect = 1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.36f, 0.48f);   // reads as sea/void around the level
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = area.size.y + 260f;
            go.transform.position = new Vector3(area.center.x, area.max.y + 120f, area.center.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;                              // no haze from 120 m up
            try { cam.Render(); }
            finally
            {
                RenderSettings.fog = fog;
                cam.targetTexture = null;
                Object.Destroy(go);
            }
            return rt;
        }

        public static Vector2 ToUv(Vector3 world, Vector3 center, float half) =>
            new Vector2((world.x - center.x) / (2f * half) + 0.5f, (world.z - center.z) / (2f * half) + 0.5f);

        /// <summary>Union of the level's non-trigger colliders (ground, walls, ledges, props); falls back to renderers.</summary>
        public static Bounds PlayArea(Scene scene)
        {
            bool any = false; var b = new Bounds();
            if (scene.IsValid())
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var c in root.GetComponentsInChildren<Collider>())
                    {
                        if (c.isTrigger) continue;
                        if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
                    }
            if (!any) b = new Bounds(Vector3.zero, new Vector3(40f, 10f, 40f));
            return b;
        }
    }
}
