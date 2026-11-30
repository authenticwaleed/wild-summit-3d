using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WildSummit.Core.Art
{
    /// <summary>
    /// Flat-shaded, multi-material mesh builder shared by the editor prop kit and runtime visuals (D-48).
    /// Triangles are grouped by a string "slot" key; each slot becomes one submesh / material.
    /// </summary>
    public sealed class LowPolyBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<string> _keys = new List<string>();
        private readonly Dictionary<string, List<int>> _sub = new Dictionary<string, List<int>>();

        public int TriangleCount => _v.Count / 3;
        public IReadOnlyList<string> Slots => _keys;

        public void Tri(string slot, Vector3 a, Vector3 b, Vector3 c, bool doubleSided = false)
        {
            Add(slot, a, b, c);
            if (doubleSided) Add(slot, a, c, b);
        }

        public void Quad(string slot, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool doubleSided = false)
        {
            Tri(slot, a, b, c, doubleSided);
            Tri(slot, a, c, d, doubleSided);
        }

        private void Add(string slot, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 nrm = Vector3.Cross(b - a, c - a);
            if (nrm.sqrMagnitude < 1e-12f) return;   // degenerate
            nrm.Normalize();
            if (!_sub.TryGetValue(slot, out var list)) { list = new List<int>(); _sub[slot] = list; _keys.Add(slot); }
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(nrm); _n.Add(nrm); _n.Add(nrm);
            list.Add(i); list.Add(i + 1); list.Add(i + 2);
        }

        /// <summary>Builds the mesh. Submesh order follows <paramref name="slotOrder"/> when given (missing slots are empty).</summary>
        public Mesh Build(string name, IList<string> slotOrder = null)
        {
            var order = slotOrder ?? _keys;
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.subMeshCount = order.Count;
            for (int s = 0; s < order.Count; s++)
                m.SetTriangles(_sub.TryGetValue(order[s], out var idx) ? idx : new List<int>(), s, false);
            m.RecalculateBounds();
            return m;
        }

        public void Merge(LowPolyBuilder other, Matrix4x4 xf, Func<string, string> remap = null)
        {
            foreach (var key in other._keys)
            {
                var idx = other._sub[key];
                string k = remap != null ? remap(key) : key;
                for (int t = 0; t < idx.Count; t += 3)
                    Tri(k, xf.MultiplyPoint3x4(other._v[idx[t]]), xf.MultiplyPoint3x4(other._v[idx[t + 1]]), xf.MultiplyPoint3x4(other._v[idx[t + 2]]));
            }
        }
    }

    /// <summary>Deterministic low-poly shape generators (rocks, tubes, boxes, faceted blocks).</summary>
    public static class LowPolyShapes
    {
        /// <summary>Deterministic 0..1 hash of a position (millimetre-quantised) and seed.</summary>
        public static float Hash(Vector3 p, int seed)
        {
            unchecked
            {
                int h = seed * 73856093 ^ Mathf.RoundToInt(p.x * 1000f) * 19349663 ^ Mathf.RoundToInt(p.y * 1000f) * 83492791 ^ Mathf.RoundToInt(p.z * 1000f) * 2654435;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        public static Vector3 Hash3(Vector3 p, int seed) =>
            new Vector3(Hash(p, seed) * 2f - 1f, Hash(p, seed + 101) * 2f - 1f, Hash(p, seed + 202) * 2f - 1f);

        public static (List<Vector3> verts, List<Vector3Int> faces) Icosphere(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<Vector3Int>
            {
                new Vector3Int(0, 11, 5), new Vector3Int(0, 5, 1), new Vector3Int(0, 1, 7), new Vector3Int(0, 7, 10), new Vector3Int(0, 10, 11),
                new Vector3Int(1, 5, 9), new Vector3Int(5, 11, 4), new Vector3Int(11, 10, 2), new Vector3Int(10, 7, 6), new Vector3Int(7, 1, 8),
                new Vector3Int(3, 9, 4), new Vector3Int(3, 4, 2), new Vector3Int(3, 2, 6), new Vector3Int(3, 6, 8), new Vector3Int(3, 8, 9),
                new Vector3Int(4, 9, 5), new Vector3Int(2, 4, 11), new Vector3Int(6, 2, 10), new Vector3Int(8, 6, 7), new Vector3Int(9, 8, 1),
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int m)) return m;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    cache[key] = v.Count - 1;
                    return v.Count - 1;
                }
                var nf = new List<Vector3Int>(f.Count * 4);
                foreach (var tri in f)
                {
                    int a = Mid(tri.x, tri.y), b = Mid(tri.y, tri.z), c = Mid(tri.z, tri.x);
                    nf.Add(new Vector3Int(tri.x, a, c)); nf.Add(new Vector3Int(tri.y, b, a)); nf.Add(new Vector3Int(tri.z, c, b)); nf.Add(new Vector3Int(a, b, c));
                }
                f = nf;
            }
            return (v, f);
        }

        /// <summary>Faceted rock blob ≈ 1 m wide resting on y = 0. <paramref name="slotFor"/> may recolour faces by normal.</summary>
        public static LowPolyBuilder Rock(int seed, float roughness, string slot, Func<Vector3, Vector3, string> slotFor = null, int subdivisions = 1)
        {
            var mb = new LowPolyBuilder();
            var (verts, faces) = Icosphere(subdivisions);
            var rng = new System.Random(seed);
            var squash = new Vector3(0.9f + (float)rng.NextDouble() * 0.4f, 0.55f + (float)rng.NextDouble() * 0.3f, 0.85f + (float)rng.NextDouble() * 0.4f);
            for (int i = 0; i < verts.Count; i++)
            {
                float r = 1f + (Hash(verts[i], seed) - 0.5f) * 2f * roughness;
                var v = verts[i] * r * 0.5f;
                verts[i] = new Vector3(v.x * squash.x, Mathf.Max(v.y * squash.y, -0.12f), v.z * squash.z) + Vector3.up * 0.12f;
            }
            foreach (var f in faces)
            {
                Vector3 a = verts[f.x], b = verts[f.y], c = verts[f.z];
                string s = slotFor != null ? slotFor(Vector3.Cross(b - a, c - a).normalized, (a + b + c) / 3f) : slot;
                mb.Tri(s, a, b, c);
            }
            return mb;
        }

        /// <summary>Tapered faceted tube along a polyline (trunks, logs, sleeves). Optional caps.</summary>
        public static void Tube(LowPolyBuilder mb, string slot, IList<Vector3> path, float r0, float r1, int sides, bool capStart = false, bool capEnd = true)
        {
            Vector3[] prev = null, first = null;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 dir = (i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, dir).normalized;
                float r = Mathf.Lerp(r0, r1, path.Count > 1 ? i / (float)(path.Count - 1) : 0f);
                var ring = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    ring[s] = path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
                }
                if (prev != null)
                    for (int s = 0; s < sides; s++)
                    {
                        int n = (s + 1) % sides;
                        mb.Quad(slot, prev[s], ring[s], ring[n], prev[n]);
                    }
                if (first == null) first = ring;
                prev = ring;
            }
            if (capEnd) for (int s = 0; s < sides; s++) mb.Tri(slot, path[path.Count - 1], prev[(s + 1) % sides], prev[s]);
            if (capStart) for (int s = 0; s < sides; s++) mb.Tri(slot, path[0], first[s], first[(s + 1) % sides]);
        }

        public static void Box(LowPolyBuilder mb, string slot, Vector3 c, Vector3 s, Quaternion? rot = null)
        {
            Vector3 h = s * 0.5f;
            Quaternion q = rot ?? Quaternion.identity;
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x * h.x, y * h.y, z * h.z);
            mb.Quad(slot, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            mb.Quad(slot, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
            mb.Quad(slot, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            mb.Quad(slot, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
            mb.Quad(slot, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));
            mb.Quad(slot, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
        }

        /// <summary>Parameters for <see cref="FacetedBlock"/>.</summary>
        [Serializable]
        public struct BlockParams
        {
            public float cell;            // target facet size (m)
            public float sideDepth;       // max inward displacement on side faces (m)
            public float topDepth;        // max inward displacement on the top face (m)
            public float jitter;          // tangential jitter as a fraction of the cell
            public float topBand;         // metres below the top edge that use top colours on sides (overhang)
            public float accentChance;    // 0..1 chance a side facet uses the accent slot (moss streaks)
            public float altTopFromZ;     // local z beyond which top facets use the alt-top slots (beach → grass)
            public bool skipBottom;
        }

        public static readonly string[] BlockSlots = { "sideA", "sideB", "sideC", "topA", "topB", "accent", "altA", "altB" };

        /// <summary>
        /// A box of <paramref name="size"/> centred on the origin, subdivided into facets and displaced only INWARD
        /// (so visuals never protrude past the collider). Displacement is a function of position only, so shared
        /// edges stay watertight. Facets are coloured into <see cref="BlockSlots"/> by orientation and a hash.
        /// </summary>
        public static LowPolyBuilder FacetedBlock(Vector3 size, int seed, BlockParams p)
        {
            var mb = new LowPolyBuilder();
            Vector3 h = size * 0.5f;
            float cell = Mathf.Max(0.3f, p.cell);
            const float eps = 1e-4f;

            Vector3 Displace(Vector3 v)
            {
                Vector3 d = Hash3(v, seed) * (p.jitter * cell * 0.5f);
                Vector3 inward = Vector3.zero;
                bool onTop = false;
                for (int ax = 0; ax < 3; ax++)
                {
                    if (Mathf.Abs(Mathf.Abs(v[ax]) - h[ax]) < eps)
                    {
                        Vector3 n = Vector3.zero; n[ax] = Mathf.Sign(v[ax]);
                        d -= Vector3.Dot(d, n) * n;           // keep the vertex on this plane
                        if (ax == 1 && v.y > 0) onTop = true;
                        inward -= n;
                    }
                }
                float depth = Hash(v, seed + 7) * (onTop ? p.topDepth : p.sideDepth);
                // top edge vertices: limit to the top depth so walkable rims stay flush
                if (onTop) depth = Mathf.Min(depth, p.topDepth);
                return v + d + inward.normalized * depth;
            }

            void Face(Vector3 origin, Vector3 u, Vector3 w, int nu, int nw)
            {
                var grid = new Vector3[nu + 1, nw + 1];
                for (int i = 0; i <= nu; i++)
                    for (int j = 0; j <= nw; j++)
                        grid[i, j] = Displace(origin + u * (i / (float)nu) + w * (j / (float)nw));
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nw; j++)
                    {
                        Vector3 a = grid[i, j], b = grid[i + 1, j], c = grid[i + 1, j + 1], d = grid[i, j + 1];
                        // normal = Cross(u, w) for every face below (verified per face); vary the diagonal for a less regular look
                        bool flip = Hash(a + c, seed + 3) > 0.5f;
                        if (flip) { Emit(a, b, d); Emit(b, c, d); }
                        else { Emit(a, b, c); Emit(a, c, d); }
                    }
            }

            void Emit(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Vector3 centroid = (a + b + c) / 3f;
                float r = Hash(centroid, seed + 11);
                string slot;
                if (n.y > 0.55f)
                {
                    bool alt = centroid.z > p.altTopFromZ;
                    slot = alt ? (r < 0.5f ? "altA" : "altB") : (r < 0.55f ? "topA" : "topB");
                }
                else if (n.y < -0.6f) slot = "sideC";
                else if (p.topBand > 0f && centroid.y > h.y - p.topBand) slot = r < 0.5f ? "topA" : "topB";
                else if (r < p.accentChance) slot = "accent";
                else
                {
                    float r2 = Hash(centroid, seed + 13);
                    slot = r2 < 0.45f ? "sideA" : r2 < 0.8f ? "sideB" : "sideC";
                }
                mb.Tri(slot, a, b, c);
            }

            int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / cell));
            int ny = Mathf.Max(1, Mathf.RoundToInt(size.y / cell));
            int nz = Mathf.Max(1, Mathf.RoundToInt(size.z / cell));
            // winding: outward normals (Unity clockwise front faces)
            Face(new Vector3(-h.x, h.y, -h.z), new Vector3(0, 0, size.z), new Vector3(size.x, 0, 0), nz, nx);    // +Y top
            if (!p.skipBottom) Face(new Vector3(-h.x, -h.y, -h.z), new Vector3(size.x, 0, 0), new Vector3(0, 0, size.z), nx, nz); // -Y
            Face(new Vector3(-h.x, -h.y, h.z), new Vector3(size.x, 0, 0), new Vector3(0, size.y, 0), nx, ny);    // +Z
            Face(new Vector3(h.x, -h.y, -h.z), new Vector3(-size.x, 0, 0), new Vector3(0, size.y, 0), nx, ny);   // -Z
            Face(new Vector3(h.x, -h.y, h.z), new Vector3(0, 0, -size.z), new Vector3(0, size.y, 0), nz, ny);    // +X
            Face(new Vector3(-h.x, -h.y, -h.z), new Vector3(0, 0, size.z), new Vector3(0, size.y, 0), nz, ny);   // -X
            return mb;
        }
    }
}
