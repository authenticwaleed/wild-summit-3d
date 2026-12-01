using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WildSummit.Core.Art;
using WildSummit.EditorTools.Build;

namespace WildSummit.Tests.EditMode
{
    /// <summary>D-75: the build-time static mesh combine must be lossless (same triangles per material, same shadows, gameplay untouched).</summary>
    public class RenderOptimisationTests
    {
        sealed class Census
        {
            public readonly Dictionary<string, long> TrisPerMaterial = new Dictionary<string, long>();   // key: material, or base colour for plain kit colours
            public long ShadowTris, Verts, UpTris; public int Draws, Renderers;
        }

        static string ColourKey(Material m, Mesh mesh, int sub, int triStart)
        {
            if (m.name == "Kit_Palette")
            {
                var tex = (Texture2D)m.GetTexture("_BaseMap");
                var idx = mesh.GetTriangles(sub);
                var uv = mesh.uv[idx[triStart]];
                Color32 c = tex.GetPixel((int)(uv.x * tex.width), (int)(uv.y * tex.height));
                return "col:" + c;
            }
            if (StaticMeshCombiner.PaletteSignature(m) != null) return "col:" + (Color32)m.GetColor("_BaseColor");
            return "mat:" + m.GetInstanceID();
        }

        static Census Take(Scene sc)
        {
            var c = new Census();
            foreach (var root in sc.GetRootGameObjects())
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null || mesh.subMeshCount == 0) continue;
                c.Renderers++; c.Verts += mesh.vertexCount;
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    int sub = Mathf.Min(i, mesh.subMeshCount - 1);
                    long tris = mesh.GetIndexCount(sub) / 3;
                    if (tris == 0) continue;
                    c.Draws++;
                    if (mr.shadowCastingMode != ShadowCastingMode.Off) c.ShadowTris += tris;
                    var idx = mesh.GetTriangles(sub); var pos = mesh.vertices; var l2w = mr.localToWorldMatrix;
                    bool palette = mats[i].name == "Kit_Palette";
                    string fixedKey = palette ? null : ColourKey(mats[i], mesh, sub, 0);
                    for (int t = 0; t < idx.Length; t += 3)
                    {
                        string key = palette ? ColourKey(mats[i], mesh, sub, t) : fixedKey;
                        c.TrisPerMaterial.TryGetValue(key, out long n);
                        c.TrisPerMaterial[key] = n + 1;
                        Vector3 a = l2w.MultiplyPoint3x4(pos[idx[t]]), b = l2w.MultiplyPoint3x4(pos[idx[t + 1]]), d = l2w.MultiplyPoint3x4(pos[idx[t + 2]]);
                        if (l2w.determinant < 0f) { var s = b; b = d; d = s; }
                        if (Vector3.Cross(b - a, d - a).normalized.y > -0.02f) c.UpTris++;
                    }
                }
            }
            return c;
        }

        static int Count<T>(Scene sc) where T : Component
        {
            int n = 0;
            foreach (var root in sc.GetRootGameObjects()) n += root.GetComponentsInChildren<T>(true).Length;
            return n;
        }

        [Test]
        public void StaticCombine_IsLossless_AndCutsDrawCalls([Values("WS001_WreckedShore", "WS003_MossSteps", "WS005_BrokenCrossing")] string level)
            => RunCombine(level);

        static void RunCombine(string level)
        {
            var sc = EditorSceneManager.OpenScene($"Assets/WildSummit/Scenes/Levels/{level}.unity", OpenSceneMode.Additive);
            var created = new List<Mesh>();
            try
            {
                var before = Take(sc);
                int colliders = Count<Collider>(sc), checkpoints = Count<WildSummit.Game.Level.CheckpointMarker>(sc), climb = Count<WildSummit.Climbing.ClimbSurface>(sc);
                int routeRenderers = 0;
                foreach (var rl in Object.FindObjectsByType<WildSummit.Game.Level.RouteLine>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (rl.gameObject.scene == sc) routeRenderers += rl.GetComponentsInChildren<Renderer>(true).Length;

                var r = StaticMeshCombiner.Combine(sc);
                foreach (var root in sc.GetRootGameObjects())
                    if (root.name == "__Combined") foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) created.Add(mf.sharedMesh);
                var after = Take(sc);
                TestContext.WriteLine($"{level}: {r}; draw units {before.Draws}->{after.Draws}, verts {before.Verts}->{after.Verts}");

                TestContext.WriteLine($"  tris {before.TrisPerMaterial.Values.Sum()}->{after.TrisPerMaterial.Values.Sum()}, up-facing {before.UpTris}->{after.UpTris}");
                Assert.AreEqual(before.UpTris, after.UpTris, "same facing of every triangle (winding kept, mirrored parts flipped)");
                foreach (var kv in before.TrisPerMaterial)
                {
                    after.TrisPerMaterial.TryGetValue(kv.Key, out long t);
                    Assert.AreEqual(kv.Value, t, "triangles of " + kv.Key + " must be identical (lossless colour merge)");
                }
                Assert.AreEqual(before.TrisPerMaterial.Count, after.TrisPerMaterial.Count, "no colour added or lost");
                Assert.AreEqual(before.ShadowTris, after.ShadowTris, "same shadow-casting geometry");
                Assert.Less(after.Draws, before.Draws * 0.25f, "draw calls cut by more than three quarters");
                Assert.LessOrEqual(after.Verts, before.Verts, "welding never adds vertices");
                Assert.AreEqual(colliders, Count<Collider>(sc), "collision untouched");
                Assert.AreEqual(checkpoints, Count<WildSummit.Game.Level.CheckpointMarker>(sc));
                Assert.AreEqual(climb, Count<WildSummit.Climbing.ClimbSurface>(sc), "climb data untouched");
                int routeAfter = 0;
                foreach (var rl in Object.FindObjectsByType<WildSummit.Game.Level.RouteLine>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (rl.gameObject.scene == sc) routeAfter += rl.GetComponentsInChildren<Renderer>(true).Length;
                Assert.AreEqual(routeRenderers, routeAfter, "the guide line (toggled at runtime) is never merged");
                foreach (var root in sc.GetRootGameObjects())
                foreach (var f in root.GetComponentsInChildren<FacetedBlockVisual>(true))
                    Assert.IsNotNull(f.GetComponent<MeshFilter>(), "a remaining faceted block keeps its mesh parts: " + f.name);
            }
            finally
            {
                EditorSceneManager.CloseScene(sc, true);
                foreach (var m in created) if (m != null) Object.DestroyImmediate(m);
            }
        }
    }
}
