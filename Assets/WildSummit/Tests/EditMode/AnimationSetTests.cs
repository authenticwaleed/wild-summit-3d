using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using WildSummit.EditorTools.Characters;

namespace WildSummit.Tests.EditMode
{
    /// <summary>Phase 2 (D-58): the authored animation set and controller are complete and wired to the motor speeds.</summary>
    public class AnimationSetTests
    {
        [Test]
        public void AllAuthoredClips_Exist_WithLengthAndLoopFlags()
        {
            foreach (var spec in RowanAnimationAuthoring.Specs)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{RowanRigBuilder.Folder}/Clips/{spec.Name}.anim");
                Assert.IsNotNull(clip, spec.Name);
                Assert.AreEqual(spec.Length, clip.length, 0.02f, spec.Name + " length");
                Assert.AreEqual(spec.Loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime, spec.Name + " loop");
                Assert.Greater(AnimationUtility.GetCurveBindings(clip).Length, 100, spec.Name + " keys the whole body");
            }
        }

        [Test]
        public void Locomotion_BlendThresholds_MatchMotorSpeeds()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(RowanRigBuilder.ControllerPath);
            var loco = ctrl.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Locomotion");
            var tree = (BlendTree)loco.motion;
            CollectionAssert.AreEqual(new[] { 0f, 1.5f, 3.5f, 5f }, tree.children.Select(c => c.threshold).ToArray(), "idle / walk / jog (walkSpeed) / sprint (sprintSpeed)");
            CollectionAssert.AreEqual(new[] { "idle", "walk", "jog", "sprint" }, tree.children.Select(c => c.motion.name).ToArray());
            var states = ctrl.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "Locomotion", "Crouch", "Climb", "Jump", "Fall", "Land", "Mantle" }, states);
        }

        [Test]
        public void BodyPrefab_HasAnimatorThirdPersonDriverAndClimbIK()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowanRigBuilder.BodyPrefabPath);
            Assert.IsNotNull(prefab.GetComponent<Animator>());
            Assert.IsNotNull(prefab.GetComponent<WildSummit.Player.ThirdPersonAnimator>());
            Assert.IsNotNull(prefab.GetComponent<WildSummit.Player.ClimbIK>());
        }
    }
}
