using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.Tests.EditMode
{
    /// <summary>D-81: Level 1 collectable climbing gear (owner's 10 pictures, all required).</summary>
    public class GearTests
    {
        [Test]
        public void WS001_HasTenPieces_EachWithBadgeIconAndName()
        {
            var set = LevelGearSet.Load("WS001");
            Assert.IsNotNull(set, "Resources/Gear/WS001");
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
                Assert.Greater(e.section, 0);
            }
        }

        [Test]
        public void WS001_EveryPiece_RestsOnSolidGround_AndNoneIsUnderWater()
        {
            var set = LevelGearSet.Load("WS001");
            var sc = EditorSceneManager.OpenScene("Assets/WildSummit/Scenes/Levels/WS001_WreckedShore.unity", OpenSceneMode.Additive);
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
    }
}
