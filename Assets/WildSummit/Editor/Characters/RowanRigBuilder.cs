using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;
using WildSummit.Player;

namespace WildSummit.EditorTools.Characters
{
    /// <summary>
    /// Third-person Rowan setup (D-57), configured as real Unity assets:
    /// - authors the full animation set on the rig's bone paths (RowanAnimationAuthoring, phase 2 / D-58),
    /// - builds an Animator Controller (locomotion blend idle→walk→run→sprint, crouch blend, jump→fall→land,
    ///   2D directional climbing, mantle) with short smooth transitions,
    /// - saves the body prefab (Animator + ThirdPersonAnimator, Player layer) and links it in the GameDatabase.
    /// The GLB is the owner's temporary prototype (KI-020); rebuilding against the production model only needs a new
    /// source path with the same humanoid bone names. Menu: Wild Summit/Characters/Build Rowan Third-Person Rig
    /// </summary>
    public static class RowanRigBuilder
    {
        public const string SourceGlb = "Assets/WildSummit/Art/Staging/RowanPrototype/Rowan_FullBody.glb";
        public const string Folder = "Assets/WildSummit/Art/Characters/RowanPrototype";
        public const string ControllerPath = Folder + "/RowanPrototype.controller";
        public const string BodyPrefabPath = Folder + "/RowanBody.prefab";


        [MenuItem("Wild Summit/Characters/Build Rowan Third-Person Rig")]
        public static void BuildMenu() => Debug.Log(Build());

        public static void BuildBatch() => BatchUtil.Run("BuildRowanRig", () => Debug.Log(Build()));

        public static string Build()
        {
            Directory.CreateDirectory(Folder + "/Clips");
            var src = new Dictionary<string, AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(SourceGlb))
                if (a is AnimationClip c && !src.ContainsKey(c.name)) src[c.name] = c;
            if (src.Count == 0) return "[WS-ROWAN] no clips in " + SourceGlb + " (is glTFast installed?)";

            // phase 2 (D-58): authored animation set on the rig's bone paths (prototype clips no longer used)
            var model = AssetDatabase.LoadMainAssetAtPath(SourceGlb) as GameObject;
            var paths = new Dictionary<string, string>();
            foreach (var tr in model.GetComponentsInChildren<Transform>(true))
                if (tr != model.transform && !paths.ContainsKey(tr.name)) paths[tr.name] = AnimationUtility.CalculateTransformPath(tr, model.transform);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var spec in RowanAnimationAuthoring.Specs)
                clips[spec.Name] = SaveClip(RowanAnimationAuthoring.Build(spec, paths), spec.Name, spec.Loop);

            var ctrl = BuildController(clips);
            var prefab = BuildBodyPrefab(ctrl);

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            if (db != null && db.playerBody != prefab) { db.playerBody = prefab; EditorUtility.SetDirty(db); }
            AssetDatabase.SaveAssets();
            return $"[WS-ROWAN] {clips.Count} clips, controller {ControllerPath}, body {BodyPrefabPath}";
        }

        // ------------------------------------------------------------------ clips
        private static AnimationClip SaveClip(AnimationClip clip, string name, bool loop)
        {
            clip.name = name;
            var s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            string path = $"{Folder}/Clips/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) { EditorUtility.CopySerialized(clip, existing); Object.DestroyImmediate(clip); return existing; }
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // ------------------------------------------------------------------ animator
        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Climbing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("ClimbX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("ClimbY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Mantle", AnimatorControllerParameterType.Trigger);
            var ps = ctrl.parameters;
            foreach (var p in ps) if (p.name == "Grounded") p.defaultBool = true;
            ctrl.parameters = ps;

            var sm = ctrl.layers[0].stateMachine;

            var loco = ctrl.CreateBlendTreeInController("Locomotion", out var locoTree, 0);
            locoTree.blendType = BlendTreeType.Simple1D; locoTree.blendParameter = "Speed"; locoTree.useAutomaticThresholds = false;
            locoTree.AddChild(clip["idle"], 0f);
            locoTree.AddChild(clip["walk"], 1.5f);     // partial stick
            locoTree.AddChild(clip["jog"], 3.5f);      // walkSpeed
            locoTree.AddChild(clip["sprint"], 5.0f);   // sprintSpeed
            sm.defaultState = loco;

            var crouch = ctrl.CreateBlendTreeInController("Crouch", out var crouchTree, 0);
            crouchTree.blendType = BlendTreeType.Simple1D; crouchTree.blendParameter = "Speed"; crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(clip["crouch_idle"], 0f);
            crouchTree.AddChild(clip["crouch_walk"], 1.75f);

            var climb = ctrl.CreateBlendTreeInController("Climb", out var climbTree, 0);
            climbTree.blendType = BlendTreeType.SimpleDirectional2D; climbTree.blendParameter = "ClimbX"; climbTree.blendParameterY = "ClimbY";
            climbTree.AddChild(clip["hang"], Vector2.zero);
            climbTree.AddChild(clip["climb_up"], new Vector2(0f, 1f));
            climbTree.AddChild(clip["climb_down"], new Vector2(0f, -1f));
            climbTree.AddChild(clip["climb_left"], new Vector2(-1f, 0f));
            climbTree.AddChild(clip["climb_right"], new Vector2(1f, 0f));

            var jump = sm.AddState("Jump"); jump.motion = clip["jump"];
            var fall = sm.AddState("Fall"); fall.motion = clip["fall"];
            var land = sm.AddState("Land"); land.motion = clip["land"];
            var mantle = sm.AddState("Mantle"); mantle.motion = clip["mantle"];   // 0.6 s = mantleDuration

            T(loco, crouch, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            T(crouch, loco, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            foreach (var ground in new[] { loco, crouch })
            {
                T(ground, jump, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Jump");
                T(ground, fall, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            }
            T(jump, loco, 0.12f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(jump, fall, 0.2f, exit: true, exitTime: 0.9f);
            T(fall, land, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(land, loco, 0.15f, exit: true, exitTime: 0.75f);

            var toClimb = sm.AddAnyStateTransition(climb);
            toClimb.AddCondition(AnimatorConditionMode.If, 0, "Climbing");
            toClimb.duration = 0.12f; toClimb.hasFixedDuration = true; toClimb.canTransitionToSelf = false;
            var cl = T(climb, loco, 0.15f); cl.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing"); cl.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var cf = T(climb, fall, 0.15f); cf.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing"); cf.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");

            var toMantle = sm.AddAnyStateTransition(mantle);
            toMantle.AddCondition(AnimatorConditionMode.If, 0, "Mantle");
            toMantle.duration = 0.08f; toMantle.hasFixedDuration = true; toMantle.canTransitionToSelf = false;
            T(mantle, loco, 0.12f, exit: true, exitTime: 0.92f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorStateTransition T(AnimatorState from, AnimatorState to, float duration, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = exit; t.exitTime = exitTime;
            t.duration = duration; t.hasFixedDuration = true;
            return t;
        }

        // ------------------------------------------------------------------ prefab
        private static GameObject BuildBodyPrefab(AnimatorController ctrl)
        {
            var model = AssetDatabase.LoadMainAssetAtPath(SourceGlb) as GameObject;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = "RowanBody";
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var tpa = inst.GetComponent<ThirdPersonAnimator>();
            if (tpa == null) tpa = inst.AddComponent<ThirdPersonAnimator>();
            tpa.animator = anim;
            if (inst.GetComponent<ClimbIK>() == null) inst.AddComponent<ClimbIK>();   // phase 2: planted hands/feet while climbing
            int player = LayerMask.NameToLayer(Ids.Layers.Player);
            if (player >= 0) foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = player;
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, BodyPrefabPath);
            Object.DestroyImmediate(inst);
            return prefab;
        }
    }
}
