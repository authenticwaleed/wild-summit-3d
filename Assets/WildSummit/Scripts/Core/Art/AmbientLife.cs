using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Art
{
    /// <summary>
    /// Ambient wildlife (D-61, owner request): butterflies fluttering near flowers and small bird flocks circling high
    /// above. Purely visual: tiny procedural meshes, no colliders, no physics. Built once at start; cheap per frame.
    /// </summary>
    public sealed class AmbientLife : MonoBehaviour
    {
        public Vector3[] butterflyAnchors = new Vector3[0];
        public Material[] butterflyMaterials = new Material[0];
        /// <summary>xyz = flock centre, w = circle radius.</summary>
        public Vector4[] birdFlocks = new Vector4[0];
        public int birdsPerFlock = 6;
        public Material birdMaterial;

        private sealed class Critter { public Transform Root, WingL, WingR; public Vector3 Anchor; public float Seed, Radius, Speed, Height; public bool Bird; public int Index; }
        private readonly List<Critter> _critters = new List<Critter>();
        private Mesh _bWing, _birdWing;

        private void Start()
        {
            _bWing = Wing(0.13f, 0.11f);
            _birdWing = Wing(0.48f, 0.16f);
            for (int i = 0; i < butterflyAnchors.Length; i++)
            {
                var mat = butterflyMaterials.Length > 0 ? butterflyMaterials[i % butterflyMaterials.Length] : null;
                _critters.Add(Make("Butterfly", _bWing, mat, butterflyAnchors[i], false, i));
            }
            for (int f = 0; f < birdFlocks.Length; f++)
                for (int b = 0; b < birdsPerFlock; b++)
                {
                    var c = Make("Bird", _birdWing, birdMaterial, birdFlocks[f], true, b);
                    c.Radius = birdFlocks[f].w * (0.75f + 0.08f * b);
                    c.Speed = 0.22f + 0.015f * b;
                    c.Height = 1.2f * (b % 3);
                    _critters.Add(c);
                }
        }

        private Critter Make(string name, Mesh wing, Material mat, Vector3 anchor, bool bird, int index)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            root.position = anchor;
            Transform W(string n, float side)
            {
                var go = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.transform.localScale = new Vector3(side, 1f, 1f);
                go.GetComponent<MeshFilter>().sharedMesh = wing;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                return go.transform;
            }
            return new Critter { Root = root, WingL = W("WingL", -1f), WingR = W("WingR", 1f), Anchor = anchor, Seed = index * 7.31f + anchor.x * 0.37f + anchor.z * 0.11f, Bird = bird, Index = index };
        }

        /// <summary>Double-sided wing: a quad from the body (x = 0) out to +x.</summary>
        private static Mesh Wing(float span, float chord)
        {
            var m = new Mesh { name = "Wing" };
            var v = new[] { new Vector3(0, 0, chord * 0.5f), new Vector3(span, 0, chord * 0.35f), new Vector3(span * 0.85f, 0, -chord * 0.55f), new Vector3(0, 0, -chord * 0.5f) };
            m.vertices = new[] { v[0], v[1], v[2], v[3], v[0], v[1], v[2], v[3] };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down, Vector3.down };
            m.RecalculateBounds();
            return m;
        }

        private void Update()
        {
            float t = Time.time;
            foreach (var c in _critters)
            {
                if (c.Root == null) continue;
                Vector3 prev = c.Root.position, pos;
                float flap;
                if (!c.Bird)
                {
                    float s = c.Seed;
                    pos = c.Anchor + new Vector3((Mathf.PerlinNoise(s, t * 0.35f) - 0.5f) * 5f, 0.5f + Mathf.PerlinNoise(t * 0.4f, s) * 1.3f, (Mathf.PerlinNoise(s + 3.1f, t * 0.35f) - 0.5f) * 5f);
                    flap = Mathf.Sin(t * 18f + s) * 65f;
                }
                else
                {
                    float a = c.Seed + t * c.Speed;
                    pos = c.Anchor + new Vector3(Mathf.Cos(a) * c.Radius, c.Height + Mathf.Sin(t * 0.7f + c.Index) * 0.8f, Mathf.Sin(a) * c.Radius);
                    float cycle = Mathf.Repeat(t * 0.4f + c.Index * 0.17f, 1f);   // flap, then glide
                    flap = cycle < 0.55f ? Mathf.Sin(t * 9f + c.Index) * 35f : 8f;
                }
                c.Root.position = pos;
                Vector3 d = pos - prev; d.y = 0f;
                if (d.sqrMagnitude > 1e-6f) c.Root.rotation = Quaternion.Slerp(c.Root.rotation, Quaternion.LookRotation(d.normalized, Vector3.up), 0.2f);
                c.WingL.localRotation = Quaternion.Euler(0f, 0f, flap);
                c.WingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
        }

        private void OnDestroy()
        {
            if (_bWing != null) Destroy(_bWing);
            if (_birdWing != null) Destroy(_birdWing);
        }
    }
}
