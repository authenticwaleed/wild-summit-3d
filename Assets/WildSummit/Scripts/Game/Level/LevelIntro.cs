using UnityEngine;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Intro camera fly-over for a level (owner request, D-59). Played when the level starts fresh at CP0 (not on
    /// continue, retry or respawn); skippable with any tap or key. Keyframes are camera position + look-at point at a
    /// time in seconds, interpolated with a smooth Catmull-Rom curve.
    /// </summary>
    public sealed class LevelIntro : MonoBehaviour
    {
        /// <summary>Tests and tools can switch intros off globally.</summary>
        public static bool Enabled = true;

        public Vector3[] positions = new Vector3[0];
        public Vector3[] lookAts = new Vector3[0];
        public float[] times = new float[0];
        public string titleKey;
        public string subtitleKey;
        /// <summary>True for an end-of-level panorama (played before the results screen) instead of an intro.</summary>
        public bool isOutro;

        public float Duration => times != null && times.Length > 0 ? times[times.Length - 1] : 0f;
        public bool Valid => positions != null && lookAts != null && times != null && positions.Length >= 2 && positions.Length == lookAts.Length && positions.Length == times.Length;

        /// <summary>Camera pose at time <paramref name="t"/> (seconds).</summary>
        public void Evaluate(float t, out Vector3 pos, out Vector3 look)
        {
            int n = positions.Length;
            float t0 = times[0], d = Mathf.Max(1e-4f, times[n - 1] - t0);
            t = t0 + d * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - t0) / d));   // ease in/out over the whole move, no stops between keys
            int i = 0;
            while (i < n - 2 && t > times[i + 1]) i++;
            float span = Mathf.Max(1e-4f, times[i + 1] - times[i]);
            float u = Mathf.Clamp01((t - times[i]) / span);
            pos = CatmullRom(positions, i, u);
            look = CatmullRom(lookAts, i, u);
        }

        private static Vector3 CatmullRom(Vector3[] p, int i, float u)
        {
            Vector3 p0 = p[Mathf.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(i + 2, p.Length - 1)];
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }
    }
}
