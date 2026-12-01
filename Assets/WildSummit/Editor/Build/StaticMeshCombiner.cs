using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WildSummit.Core.Art;

namespace WildSummit.EditorTools.Build
{
    /// <summary>
    /// Mobile rendering optimisation (D-75), applied to the scenes of a PLAYER BUILD only, with no visible change:
    /// 1. Merge: every static, script-free mesh (decor, backdrop, cliffs, faceted terrain) is merged per 16 m cell
    ///    (big shadow casters stay one piece each so culling is as tight as before).
    /// 2. Palette: the kit's plain-colour materials differ only in base colour, so they become ONE material whose base map is a small
    ///    point-filtered palette (each vertex samples its exact original colour). Draw calls then drop to about two per cell.
    /// 3. Weld: duplicate vertices (same position, normal, uv, colour) are shared.
    /// Triangles are never removed: the picture is identical (a conservative hidden-face cull was measured and saved only ~0.04 %).
    ///
    /// Safety rules: only BatchingStatic objects or faceted terrain blocks (the generator marks anything that moves or toggles as
    /// non-static and gives it a script); the object may carry only a mesh, colliders and data components; no ancestor may run gameplay
    /// scripts other than <see cref="SafeAncestors"/>; nothing a script references (or anything below it) is touched.
    /// Colliders, ids and the object hierarchy stay in place, only the drawing moves into the combined meshes.
    /// Editor Play Mode and tests keep the authored scene.
    /// </summary>
    public sealed class StaticMeshCombiner : IProcessSceneWithReport
    {
        public const float CellSize = 16f, CasterCellSize = 8f, BigCellSize = 192f, BigObjectSize = 30f;
        /// <summary>Ancestor scripts that never move, hide or recolour their children.</summary>
        public static readonly HashSet<string> SafeAncestors = new HashSet<string> { "StableId", "ClimbSurface" };
        static readonly HashSet<string> SafeOwn = new HashSet<string> { "Transform", "MeshFilter", "MeshRenderer", "FacetedBlockVisual", "StableId", "ClimbSurface" };
        public static bool Enabled = true;

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !Enabled) return;   // player builds only
            if (!scene.path.Contains("/Scenes/Levels/") && !scene.path.EndsWith("/MainMenu.unity")) return;
            var r = Combine(scene);
            Debug.Log($"[WS-BUILD] combine {scene.name}: {r}");
        }

        public struct Result
        {
            public int SourceRenderers, SourceDraws, CombinedRenderers, Skipped, PaletteColours;
            public long VertsIn, VertsOut, TrisIn, TrisOut;
            public override string ToString() =>
                $"renderers {SourceRenderers}->{CombinedRenderers}, draws {SourceDraws}->{CombinedRenderers}, tris {TrisIn}->{TrisOut}, " +
                $"verts {VertsIn}->{VertsOut}, palette colours {PaletteColours} (kept as-is: {Skipped})";
        }

        struct Key : IEquatable<Key>
        {
            public int Mat, Layer, Cx, Cz, Attr; public uint RenderLayers; public ShadowCastingMode Shadows; public bool Receive;
            public bool Equals(Key o) => Mat == o.Mat && Layer == o.Layer && Cx == o.Cx && Cz == o.Cz && Attr == o.Attr && RenderLayers == o.RenderLayers && Shadows == o.Shadows && Receive == o.Receive;
            public override bool Equals(object obj) => obj is Key k && Equals(k);
            public override int GetHashCode() { unchecked { int h = Mat; h = h * 31 + Layer; h = h * 31 + Cx; h = h * 31 + Cz; h = h * 31 + Attr; h = h * 31 + (int)RenderLayers; h = h * 31 + (int)Shadows; return h * 2 + (Receive ? 1 : 0); } }
        }

        struct Part { public Mesh Mesh; public int Sub; public Matrix4x4 M; public bool Palette; public Vector2 Uv; }

        /// <summary>Plain-colour opaque Simple Lit materials share everything except the base colour: same signature = same palette material.</summary>
        public static string PaletteSignature(Material m)
        {
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Simple Lit") return null;
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return null;
            if (m.GetFloat("_Surface") != 0f || m.GetFloat("_AlphaClip") != 0f || m.GetFloat("_Cull") != 2f || m.renderQueue != 2000) return null;
            if (m.IsKeywordEnabled("_EMISSION") || m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) return null;
            if (m.GetColor("_BaseColor").a < 0.999f) return null;
            var kw = new List<string>(m.shaderKeywords); kw.Sort();
            return $"{m.GetFloat("_Smoothness"):F3}|{m.GetFloat("_SpecularHighlights")}|{m.GetColor("_SpecColor")}|{(m.HasProperty("_SmoothnessSource") ? m.GetFloat("_SmoothnessSource") : 0f)}|{string.Join(",", kw)}";
        }

        /// <summary>Every object a gameplay script points at (bridges, hazards, guide line...): never merged, nor anything below it.</summary>
        public static HashSet<GameObject> ReferencedByScripts(Scene scene)
        {
            var set = new HashSet<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string tn = mb.GetType().Name;
                if (tn == "StableId" || tn == "FacetedBlockVisual" || tn == "ClimbSurface") continue;
                var it = new SerializedObject(mb).GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    var o = it.objectReferenceValue;
                    var g = o as GameObject ?? (o as Component)?.gameObject;
                    if (g != null && g.scene == scene) set.Add(g);
                }
            }
            return set;
        }

        public static bool Eligible(MeshRenderer mr, HashSet<GameObject> referenced = null)
        {
            if (!mr.enabled || !mr.gameObject.activeInHierarchy) return false;
            // static decor, or a faceted terrain block (built at runtime, so never static-flagged; it never moves unless a script owns it)
            bool faceted = mr.GetComponent<FacetedBlockVisual>() != null;
            if (!faceted && (GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) == 0) return false;
            if (referenced != null)
                for (var t = mr.transform; t != null; t = t.parent) if (referenced.Contains(t.gameObject)) return false;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null) return false;
            if (mf.sharedMesh == null && !faceted) return false;
            if (mr.GetComponentInParent<LODGroup>(true) != null) return false;
            foreach (var c in mr.GetComponents<Component>())
                if (c != null && !(c is Collider) && !SafeOwn.Contains(c.GetType().Name)) return false;
            for (var t = mr.transform.parent; t != null; t = t.parent)
                foreach (var b in t.GetComponents<MonoBehaviour>())
                    if (b != null && !SafeAncestors.Contains(b.GetType().Name)) return false;
            foreach (var m in mr.sharedMaterials) if (m == null) return false;
            return true;
        }

        public static Result Combine(Scene scene)
        {
            var res = new Result();
            var groups = new Dictionary<Key, List<Part>>();
            var first = new Dictionary<Key, MeshRenderer>();
            var groupMat = new Dictionary<Key, Material>();
            var sources = new List<MeshRenderer>();
            var referenced = ReferencedByScripts(scene);
            var sigIds = new Dictionary<string, int>();
            var sigTemplate = new Dictionary<int, Material>();
            var paletteIndex = new Dictionary<int, Dictionary<Color32, int>>();   // signature id -> colour -> index
            foreach (var root in scene.GetRootGameObjects())
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!Eligible(mr, referenced)) { if (mr.enabled && mr.gameObject.activeInHierarchy) res.Skipped++; continue; }
                var fbv = mr.GetComponent<FacetedBlockVisual>();
                var mf = mr.GetComponent<MeshFilter>();
                if (fbv != null && mf.sharedMesh == null) fbv.Rebuild();
                var mesh = mf.sharedMesh;
                if (mesh == null || mesh.subMeshCount == 0) { res.Skipped++; continue; }
                sources.Add(mr);
                res.SourceRenderers++;
                var bb = mr.bounds;
                bool big = Mathf.Max(bb.size.x, bb.size.z) > BigObjectSize;
                // big shadow casters (gorge walls, long cliffs) stay one chunk each, so they are culled exactly as before (camera and shadow map);
                // big non-casters are far backdrop (always in view anyway); everything else shares 16 m cells
                bool own = big && mr.shadowCastingMode != ShadowCastingMode.Off;
                // small shadow casters (trees, bushes) use finer cells: the shadow map then draws little beyond the shadow distance
                float cell = big ? BigCellSize : mr.shadowCastingMode != ShadowCastingMode.Off ? CasterCellSize : CellSize;
                bool hasN = mesh.HasVertexAttribute(VertexAttribute.Normal), hasC = mesh.HasVertexAttribute(VertexAttribute.Color);
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    int sub = Mathf.Min(i, mesh.subMeshCount - 1);
                    if (mesh.GetIndexCount(sub) == 0) continue;
                    res.SourceDraws++;
                    res.TrisIn += mesh.GetIndexCount(sub) / 3;
                    var part = new Part { Mesh = mesh, Sub = sub, M = mr.localToWorldMatrix };
                    int matKey; Material mat;
                    string sig = PaletteSignature(mats[i]);
                    if (sig != null)
                    {
                        if (!sigIds.TryGetValue(sig, out int sid)) { sid = -(sigIds.Count + 1); sigIds[sig] = sid; sigTemplate[sid] = mats[i]; paletteIndex[sid] = new Dictionary<Color32, int>(); }
                        var pal = paletteIndex[sid];
                        Color32 col = mats[i].GetColor("_BaseColor");
                        if (!pal.TryGetValue(col, out int ci)) { ci = pal.Count; pal[col] = ci; }
                        part.Palette = true; part.Uv = PaletteUv(ci);
                        matKey = sid; mat = null;
                    }
                    else { matKey = mats[i].GetInstanceID(); mat = mats[i]; }
                    int attr = sig != null ? (hasN ? 1 : 0) | 2 | (hasC ? 4 : 0) | 32
                        : (hasN ? 1 : 0) | (mesh.HasVertexAttribute(VertexAttribute.TexCoord0) ? 2 : 0) | (hasC ? 4 : 0) | (mesh.HasVertexAttribute(VertexAttribute.Tangent) ? 8 : 0);
                    var key = new Key
                    {
                        Mat = matKey, Layer = mr.gameObject.layer, Attr = attr | (own ? 64 : cell > CellSize ? 16 : cell < CellSize ? 128 : 0), RenderLayers = mr.renderingLayerMask,
                        Shadows = mr.shadowCastingMode, Receive = mr.receiveShadows,
                        Cx = own ? mr.GetInstanceID() : Mathf.FloorToInt(bb.center.x / cell), Cz = own ? 0 : Mathf.FloorToInt(bb.center.z / cell),
                    };
                    if (!groups.TryGetValue(key, out var list)) { groups[key] = list = new List<Part>(); first[key] = mr; groupMat[key] = mat; }
                    list.Add(part);
                }
            }
            if (groups.Count == 0) return res;

            // one palette material per signature (point-filtered, no mipmaps: every texel is an exact original colour)
            var paletteMats = new Dictionary<int, Material>();
            foreach (var kv in paletteIndex)
            {
                var tex = new Texture2D(PaletteSize, PaletteSize, TextureFormat.RGBA32, false, false)
                { name = "KitPalette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0 };
                var px = new Color32[PaletteSize * PaletteSize];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 0, 255, 255);
                foreach (var c in kv.Value) px[c.Value] = c.Key;
                tex.SetPixels32(px); tex.Apply(false, false);
                var pm = new Material(sigTemplate[kv.Key]) { name = "Kit_Palette" };
                pm.SetTexture("_BaseMap", tex); pm.SetColor("_BaseColor", Color.white);
                if (pm.HasProperty("_MainTex")) pm.SetTexture("_MainTex", tex);
                paletteMats[kv.Key] = pm;
                res.PaletteColours += kv.Value.Count;
            }

            var rootGo = new GameObject("__Combined");
            SceneManager.MoveGameObjectToScene(rootGo, scene);
            var cache = new Dictionary<Mesh, MeshArrays>();
            foreach (var kv in groups)
            {
                var src = first[kv.Key];
                var mat = kv.Key.Mat < 0 ? paletteMats[kv.Key.Mat] : groupMat[kv.Key];
                var mesh = Build(kv.Value, cache, out long vin);
                mesh.name = "Combined_" + mat.name + "_" + kv.Key.Cx + "_" + kv.Key.Cz;
                res.VertsIn += vin; res.VertsOut += mesh.vertexCount; res.TrisOut += mesh.GetIndexCount(0) / 3;
                var go = new GameObject(mesh.name);
                go.transform.SetParent(rootGo.transform, false);
                go.layer = kv.Key.Layer;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = kv.Key.Shadows;
                mr.receiveShadows = kv.Key.Receive;
                mr.renderingLayerMask = kv.Key.RenderLayers;
                mr.lightProbeUsage = src.lightProbeUsage;
                mr.reflectionProbeUsage = src.reflectionProbeUsage;
                res.CombinedRenderers++;
            }
            // the sources keep their objects (colliders, ids, climb data); only the drawing moves into the combined meshes
            foreach (var mr in sources)
            {
                var go = mr.gameObject;
                var fbv = go.GetComponent<FacetedBlockVisual>();
                if (fbv != null) UnityEngine.Object.DestroyImmediate(fbv);
                UnityEngine.Object.DestroyImmediate(mr);
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null) UnityEngine.Object.DestroyImmediate(mf);
            }
            return res;
        }

        public const int PaletteSize = 16;   // up to 256 colours per signature
        public static Vector2 PaletteUv(int index) => new Vector2((index % PaletteSize + 0.5f) / PaletteSize, (index / PaletteSize + 0.5f) / PaletteSize);

        sealed class MeshArrays
        {
            public Vector3[] P, N; public Vector4[] T; public Vector2[] Uv; public Color32[] C; public int[][] Idx;
            public MeshArrays(Mesh m)
            {
                P = m.vertices; N = m.normals; T = m.tangents; Uv = m.uv; C = m.colors32;
                Idx = new int[m.subMeshCount][];
                for (int s = 0; s < m.subMeshCount; s++) Idx[s] = m.GetTriangles(s);
            }
        }

        struct V : IEquatable<V>
        {
            public Vector3 P, N; public Vector4 T; public Vector2 Uv; public Color32 C;
            public bool Equals(V o) => P == o.P && N == o.N && T == o.T && Uv == o.Uv && C.r == o.C.r && C.g == o.C.g && C.b == o.C.b && C.a == o.C.a;
            public override bool Equals(object obj) => obj is V v && Equals(v);
            public override int GetHashCode() { unchecked { return ((P.GetHashCode() * 397) ^ N.GetHashCode()) * 397 ^ Uv.GetHashCode(); } }
        }

        /// <summary>World-space merge (mirrored instances get their winding flipped) and vertex weld.</summary>
        static Mesh Build(List<Part> parts, Dictionary<Mesh, MeshArrays> cache, out long vertsIn)
        {
            vertsIn = 0;
            var map = new Dictionary<V, int>();
            var verts = new List<V>();
            var idx = new List<int>();
            bool hasN = false, hasT = false, hasUv = false, hasC = false;
            var tri3 = new int[3];
            foreach (var part in parts)
            {
                if (!cache.TryGetValue(part.Mesh, out var a)) cache[part.Mesh] = a = new MeshArrays(part.Mesh);
                hasN |= a.N.Length > 0; hasC |= a.C.Length > 0;
                hasT |= !part.Palette && a.T.Length > 0;              // palette materials have no normal map: tangents unused
                hasUv |= part.Palette || a.Uv.Length > 0;
                var m = part.M;
                var nm = m.inverse.transpose;
                bool flip = m.determinant < 0f;
                var tri = a.Idx[part.Sub];
                var local = new Dictionary<int, int>();
                for (int t = 0; t < tri.Length; t += 3)
                {
                    for (int k = 0; k < 3; k++) tri3[k] = tri[t + (flip ? 2 - k : k)];
                    for (int k = 0; k < 3; k++)
                    {
                        int src = tri3[k];
                        if (!local.TryGetValue(src, out int dst))
                        {
                            vertsIn++;
                            var v = new V { P = m.MultiplyPoint3x4(a.P[src]) };
                            if (a.N.Length > 0) v.N = nm.MultiplyVector(a.N[src]).normalized;
                            if (!part.Palette && a.T.Length > 0) { var td = m.MultiplyVector(a.T[src]).normalized; v.T = new Vector4(td.x, td.y, td.z, a.T[src].w * (flip ? -1f : 1f)); }
                            v.Uv = part.Palette ? part.Uv : a.Uv.Length > 0 ? a.Uv[src] : Vector2.zero;
                            v.C = a.C.Length > 0 ? a.C[src] : new Color32(255, 255, 255, 255);
                            if (!map.TryGetValue(v, out dst)) { dst = verts.Count; map[v] = dst; verts.Add(v); }
                            local[src] = dst;
                        }
                        idx.Add(dst);
                    }
                }
            }
            var mesh = new Mesh { indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var P = new Vector3[verts.Count];
            for (int i = 0; i < P.Length; i++) P[i] = verts[i].P;
            mesh.vertices = P;
            if (hasN) { var N = new Vector3[verts.Count]; for (int i = 0; i < N.Length; i++) N[i] = verts[i].N; mesh.normals = N; }
            if (hasT) { var T = new Vector4[verts.Count]; for (int i = 0; i < T.Length; i++) T[i] = verts[i].T; mesh.tangents = T; }
            if (hasUv) { var U = new Vector2[verts.Count]; for (int i = 0; i < U.Length; i++) U[i] = verts[i].Uv; mesh.uv = U; }
            if (hasC) { var C = new Color32[verts.Count]; for (int i = 0; i < C.Length; i++) C[i] = verts[i].C; mesh.colors32 = C; }
            mesh.SetTriangles(idx, 0, true);
            return mesh;
        }
    }
}
