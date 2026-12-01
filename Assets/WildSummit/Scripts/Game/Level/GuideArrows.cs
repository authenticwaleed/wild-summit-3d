using UnityEngine;
using UnityEngine.Rendering;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Kids' 3D guide (owner request, D-76): a row of golden chevrons on the ground that ripple toward the next goal, plus a big bouncing
    /// arrow above the goal. Shown for a few seconds at the start of a level and again whenever the player seems stuck.
    /// Uses the level's focus-ring glow material and pointer mesh, so it matches the existing guide art (and the shader is in the build).
    /// The level runtime feeds it the target every frame; it animates itself and hides when the goal is near or guidance is off.
    /// </summary>
    public sealed class GuideArrows : MonoBehaviour
    {
        public const int Count = 4;
        public const float Spacing = 1.9f, FirstAhead = 2.2f, HideWithin = 2.6f, ChevronSize = 1.35f, BeaconSize = 4.2f;
        private Transform[] _chevrons;
        private Transform _beacon;
        private float _until, _t;
        private int _mask = ~0;
        private Vector3 _player; private Vector3? _target;

        public bool Showing { get; private set; }
        public float RemainingSeconds => Mathf.Max(0f, _until - Time.time);
        public Transform Beacon => _beacon;

        public static GuideArrows Create(Material glow, Mesh pointerMesh, int surfaceMask)
        {
            var go = new GameObject("GuideArrows");
            var g = go.AddComponent<GuideArrows>();
            g._mask = surfaceMask;
            var chevron = ChevronMesh();
            g._chevrons = new Transform[Count];
            var dark = new MaterialPropertyBlock();
            dark.SetColor("_BaseColor", new Color(0.32f, 0.17f, 0.04f, 0.95f));   // dark outline: readable on sand, grass and rock
            for (int i = 0; i < Count; i++)
            {
                g._chevrons[i] = Part(go.transform, "Chevron" + i, chevron, glow, Vector3.one * ChevronSize);
                var outline = Part(g._chevrons[i], "Outline", chevron, glow, new Vector3(1.28f, 1f, 1.28f));
                outline.localPosition = new Vector3(0f, -0.015f, -0.04f);
                var omr = outline.GetComponent<MeshRenderer>();
                omr.SetPropertyBlock(dark);
                omr.sortingOrder = 0; g._chevrons[i].GetComponent<MeshRenderer>().sortingOrder = 1;   // gold always drawn over its outline
            }
            g._beacon = Part(go.transform, "Beacon", pointerMesh != null ? pointerMesh : chevron, glow, Vector3.one * BeaconSize);
            var bo = Part(g._beacon, "Outline", pointerMesh != null ? pointerMesh : chevron, glow, Vector3.one * 1.22f);
            bo.localPosition = new Vector3(0f, -0.02f, 0f);
            bo.GetComponent<MeshRenderer>().SetPropertyBlock(dark);
            bo.GetComponent<MeshRenderer>().sortingOrder = 0; g._beacon.GetComponent<MeshRenderer>().sortingOrder = 1;
            g.SetVisible(false);
            return g;
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        /// <summary>Flat "^" chevron pointing along +Z, 1 m wide (the glow material is double-sided).</summary>
        public static Mesh ChevronMesh()
        {
            var m = new Mesh { name = "GuideChevron" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.12f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, 0.04f), new Vector3(-0.5f, 0f, -0.58f),   // left arm
                new Vector3(0f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.12f), new Vector3(0.5f, 0f, -0.58f), new Vector3(0f, 0f, 0.04f),    // right arm
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Keeps the arrows on screen for at least this many (game) seconds.</summary>
        public void ShowFor(float seconds) => _until = Mathf.Max(_until, Time.time + seconds);
        public void HideNow() { _until = 0f; SetVisible(false); }

        /// <summary>Called by the level runtime every simulated frame (null target = guidance not allowed right now).</summary>
        public void SetTarget(Vector3 player, Vector3? target) { _player = player; _target = target; }

        private void SetVisible(bool on)
        {
            Showing = on;
            foreach (var c in _chevrons) if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);   // outlines are children
            if (_beacon.gameObject.activeSelf != on) _beacon.gameObject.SetActive(on);
        }

        private void Update()
        {
            bool on = _target.HasValue && Time.time < _until;
            Vector3 flat = Vector3.zero; float dist = 0f;
            if (on)
            {
                flat = _target.Value - _player; flat.y = 0f;
                dist = flat.magnitude;
                if (dist < HideWithin && Mathf.Abs(_target.Value.y - _player.y) < 2.5f) on = false;   // arrived
            }
            if (!on) { if (Showing) SetVisible(false); return; }
            if (!Showing) { SetVisible(true); _t = 0f; }
            _t += Time.deltaTime;
            Vector3 dir = dist > 0.01f ? flat / dist : transform.forward;
            var rot = Quaternion.LookRotation(dir, Vector3.up);
            float pop = Mathf.Clamp01(_t / 0.35f);                         // grow in when they appear
            for (int i = 0; i < Count; i++)
            {
                float d = FirstAhead + i * Spacing;
                var c = _chevrons[i];
                bool use = d < dist - 0.8f || i == 0;
                if (c.gameObject.activeSelf != use) c.gameObject.SetActive(use);
                if (!use) continue;
                Vector3 p = _player + dir * Mathf.Min(d, Mathf.Max(0.8f, dist - 0.8f));
                if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out var hit, 6f, _mask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                float wave = Mathf.Sin(_t * 6f - i * 0.9f);                // ripple running toward the goal
                c.position = p + Vector3.up * (0.08f + Mathf.Max(0f, wave) * 0.12f);
                c.rotation = rot;
                c.localScale = Vector3.one * (ChevronSize * pop * (1f + 0.15f * wave));
            }
            _beacon.position = _target.Value + Vector3.up * (2.3f + Mathf.Sin(_t * 3f) * 0.3f);
            _beacon.rotation = Quaternion.Euler(0f, _t * 90f, 0f);
            _beacon.localScale = Vector3.one * (BeaconSize * pop);
        }
    }
}
