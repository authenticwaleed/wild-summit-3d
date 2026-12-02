using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.Tests.EditMode
{
    /// <summary>D-81: collectable climbing gear in every level (owner's 10 pictures, all required).</summary>
    public class GearTests
    {
        [Test]
        public void EveryLevel_HasTenPieces_EachWithBadgeIconAndName([Values("WS001", "WS002", "WS003", "WS004", "WS005")] string level)
        {
            var set = LevelGearSet.Load(level);
            Assert.IsNotNull(set, "Resources/Gear/" + level);
            Assert.AreEqual(10, set.items.Count);
            CollectionAssert.AllItemsAreUnique(set.items.Select(i => i.id));
            CollectionAssert.AreEquivalent(new[] { "rope", "helmet", "gloves", "carabiner", "chalkbag", "boots", "crampons", "harness", "anchor", "iceaxe" }, set.items.Select(i => i.id));
            foreach (var e in set.items)
            {
                Assert.IsNotNull(e.card, e.id + " badge material");
                Assert.IsNotNull(e.card.GetTexture("_BaseMap"), e.id + " badge picture");
                Assert.IsTrue(e.card.IsKeywordEnabled("_ALPHATEST_ON"), e.id + ": alpha-clipped (rounded corners, no sorting issues)");
                Assert.AreEqual(0f, e.card.GetFloat("_Cull"), e.id + ": double-sided (the badge turns)");
                Assert.IsNotNull(e.icon, e.id + " icon");
                StringAssert.StartsWith("gear.", e.nameKey);
                Assert.GreaterOrEqual(e.section, 0, e.id + ": route section (guide order)");
            }
        }

        [Test]
        public void EveryPiece_RestsOnSolidGround_NotBuried([Values("WS001", "WS002", "WS003", "WS004", "WS005")] string level)
        {
            var set = LevelGearSet.Load(level);
            var path = System.IO.Directory.GetFiles("Assets/WildSummit/Scenes/Levels", level + "_*.unity")[0].Replace('\\', '/');
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                var ps = sc.GetPhysicsScene();
                foreach (var e in set.items)
                {
                    bool hit = ps.Raycast(e.position + Vector3.up * 0.6f, Vector3.down, out var h, 2f, ~0, QueryTriggerInteraction.Ignore);
                    Assert.IsTrue(hit, e.id + ": ground under the piece");
                    Assert.Less(Mathf.Abs(h.point.y - e.position.y), 0.25f, $"{e.id}: placed on the surface (ground {h.point.y:0.00}, piece {e.position.y:0.00})");
                    // nothing solid inside the badge (it must be reachable)
                    Vector3 c = e.position + Vector3.up * e.height;
                    Assert.IsFalse(ps.OverlapSphere(c, 0.2f, new Collider[1], ~0, QueryTriggerInteraction.Ignore) > 0, e.id + ": badge not buried in a block");
                }
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }

        /// <summary>D-83: the red beam over forgotten gear: material in Resources, its own fog-free shader compiles.</summary>
        [Test]
        public void RedBeam_MaterialAndShader_AreReady()
        {
            var m = Resources.Load<Material>("Gear/GearBeam");
            Assert.IsNotNull(m, "Resources/Gear/GearBeam.mat");
            Assert.AreEqual("WildSummit/GearBeam", m.shader.name);
            Assert.IsTrue(m.shader.isSupported, "beam shader supported");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(m.shader), "beam shader compiles");
            var c = m.GetColor("_BaseColor");
            Assert.Greater(c.r, 0.9f); Assert.Less(c.g, 0.3f); Assert.Less(c.b, 0.3f);   // red
            Assert.GreaterOrEqual(m.renderQueue, 3000, "drawn after the opaque world (transparent)");
            Assert.Greater(WildSummit.Game.Level.GearPickup.BeamHeight, 50f, "rises above cliffs and trees");
        }
    }
}
