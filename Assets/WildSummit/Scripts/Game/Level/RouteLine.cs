using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Route guide line (owner request, D-62): glowing chevrons drawn along the level route, yellow where you walk,
    /// orange arcs where you jump, cyan up the rock where you climb. Built by the generator as ribbon chunks; at runtime
    /// only the stretch just behind and ahead of the player is shown, the chevrons scroll forward, and progress
    /// restarts from the checkpoint after a respawn.
    /// </summary>
    public sealed class RouteLine : MonoBehaviour
    {
        public Vector3[] samples = new Vector3[0];
        public float[] distances = new float[0];
        public GameObject[] chunks = new GameObject[0];
        public float[] chunkStart = new float[0];
        public float[] chunkEnd = new float[0];
        public float ahead = 45f, behind = 3f;
        public float scrollSpeed = 1.2f, tileMeters = 1.0f;

        private int _index;
        private bool _visible = true, _initialised;
        private readonly List<Material> _instances = new List<Material>();
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private float _offset;

        public float ProgressDistance => distances.Length > 0 ? distances[Mathf.Clamp(_index, 0, distances.Length - 1)] : 0f;
        public float TotalLength => distances.Length > 0 ? distances[distances.Length - 1] : 0f;
        public int VisibleChunkCount { get { int n = 0; foreach (var c in chunks) if (c && c.activeSelf) n++; return n; } }

        private void Awake()
        {
            // per-run material copies so scrolling never edits the shared assets
            var map = new Dictionary<Material, Material>();
            foreach (var c in chunks)
            {
                if (!c) continue;
                var r = c.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial == null) continue;
                if (!map.TryGetValue(r.sharedMaterial, out var inst)) { inst = new Material(r.sharedMaterial); map[r.sharedMaterial] = inst; _instances.Add(inst); }
                r.sharedMaterial = inst;
            }
        }

        /// <summary>Re-derive progress from scratch (respawn / teleport to a checkpoint).</summary>
        public void ResetProgress(Vector3 player)
        {
            _index = Nearest(player, 0, samples.Length - 1);
            _initialised = true;
        }

        /// <summary>Advance progress (forward-biased window) and show the chunks around it.</summary>
        public void Tick(Vector3 player, bool visible)
        {
            if (samples.Length == 0) return;
            if (!_initialised) ResetProgress(player);
            else _index = Nearest(player, Mathf.Max(0, _index - 12), Mathf.Min(samples.Length - 1, _index + 240));
            float p = ProgressDistance;
            for (int i = 0; i < chunks.Length; i++)
            {
                if (!chunks[i]) continue;
                bool on = visible && chunkEnd[i] >= p - behind && chunkStart[i] <= p + ahead;
                if (chunks[i].activeSelf != on) chunks[i].SetActive(on);
            }
            _visible = visible;
        }

        private int Nearest(Vector3 p, int from, int to)
        {
            int best = from; float bestD = float.MaxValue;
            for (int i = from; i <= to; i++)
            {
                Vector3 d = samples[i] - p;
                float dist = d.x * d.x + d.z * d.z + d.y * d.y * 0.5f;   // vertical counts a little less (climb sections)
                if (dist < bestD) { bestD = dist; best = i; }
            }
            return best;
        }

        private void Update()
        {
            if (!_visible || _instances.Count == 0) return;
            _offset = Mathf.Repeat(_offset - scrollSpeed / tileMeters * Time.deltaTime, 1f);
            foreach (var m in _instances) if (m) m.SetTextureOffset(BaseMap, new Vector2(_offset, 0f));
        }

        private void OnDestroy() { foreach (var m in _instances) if (m) Destroy(m); }
    }
}
