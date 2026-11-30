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
    /// - copies the prototype GLB's Mecanim clips into standalone .anim files (loop flags set per clip),
    /// - authors crouch idle / crouch walk clips on the same rig (identity-rest humanoid: thighs forward, knees bent,
    ///   feet kept flat, hips lowered, spine leaning), reusing the idle/walk arm motion,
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

        private static readonly string[] Looping = { "idle", "walk", "run", "fall", "hang", "climb_up", "climb_down", "climb_left", "climb_right" };
        private static readonly string[] OneShot = { "jump", "land", "mantle" };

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

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var n in Looping) clips[n] = SaveClip(Object.Instantiate(src[n]), n, true);
            foreach (var n in OneShot) clips[n] = SaveClip(Object.Instantiate(src[n]), n, false);
            clips["crouch_idle"] = SaveClip(Crouch(src["idle"], false), "crouch_idle", true);
            clips["crouch_walk"] = SaveClip(Crouch(src["walk"], true), "crouch_walk", true);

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

        /// <summary>Crouch built on the idle/walk clip (keeps its arm motion), overriding hips, spine and legs.</summary>
        private static AnimationClip Crouch(AnimationClip baseClip, bool walk)
        {
            var c = Object.Instantiate(baseClip);
            float len = baseClip.length > 0.1f ? baseClip.length : 1.2f;
            int n = 9;
            var times = new float[n];
            for (int i = 0; i < n; i++) times[i] = len * i / (n - 1);

            // hips lowered and slightly back so the feet stay under the body; small bob when walking
            SetConst(c, "Hips", "m_LocalPosition.x", 0f);
            SetCurve(c, "Hips", "m_LocalPosition.y", times, t => 0.5f + (walk ? 0.015f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * t / len)) : 0.005f * Mathf.Sin(2f * Mathf.PI * t / len)));
            SetConst(c, "Hips", "m_LocalPosition.z", -0.1f);
            SetXRotation(c, "Hips/Spine", times, t => 18f);

            foreach (var side in new[] { "Left", "Right" })
            {
                float sign = side == "Left" ? 1f : -1f;
                System.Func<float, float> upper = t => -60f + (walk ? 22f * sign * Mathf.Sin(2f * Mathf.PI * t / len) : 0f);
                System.Func<float, float> lower = t => 100f + (walk ? 10f * sign * Mathf.Cos(2f * Mathf.PI * t / len) : 0f);
                string thigh = $"Hips/{side}UpperLeg", shin = thigh + $"/{side}LowerLeg", foot = shin + $"/{side}Foot";
                SetXRotation(c, thigh, times, upper);
                SetXRotation(c, shin, times, lower);
                SetXRotation(c, foot, times, t => -(upper(t) + lower(t)));   // keep the sole flat on the ground
            }
            return c;
        }

        private static void SetConst(AnimationClip c, string path, string prop, float v) =>
            c.SetCurve(path, typeof(Transform), prop, AnimationCurve.Constant(0f, c.length > 0f ? c.length : 1f, v));

        private static void SetCurve(AnimationClip c, string path, string prop, float[] times, System.Func<float, float> f)
        {
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < times.Length; i++) keys[i] = new Keyframe(times[i], f(times[i]));
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            c.SetCurve(path, typeof(Transform), prop, curve);
        }

        /// <summary>Rotation about the bone's local X axis (rest rotations are identity on this rig).</summary>
        private static void SetXRotation(AnimationClip c, string path, float[] times, System.Func<float, float> degrees)
        {
            SetCurve(c, path, "m_LocalRotation.x", times, t => Mathf.Sin(degrees(t) * Mathf.Deg2Rad * 0.5f));
            SetCurve(c, path, "m_LocalRotation.y", times, t => 0f);
            SetCurve(c, path, "m_LocalRotation.z", times, t => 0f);
            SetCurve(c, path, "m_LocalRotation.w", times, t => Mathf.Cos(degrees(t) * Mathf.Deg2Rad * 0.5f));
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
            locoTree.AddChild(clip["walk"], 1.2f);
            locoTree.AddChild(clip["run"], 3.5f);
            locoTree.AddChild(clip["run"], 5.0f);
            var lc = locoTree.children; lc[3].timeScale = 1.35f; locoTree.children = lc;   // sprint = faster run cycle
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
            var land = sm.AddState("Land"); land.motion = clip["land"]; land.speed = 1.6f;
            var mantle = sm.AddState("Mantle"); mantle.motion = clip["mantle"]; mantle.speed = 2f;

            T(loco, crouch, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            T(crouch, loco, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            foreach (var ground in new[] { loco, crouch })
            {
                T(ground, jump, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Jump");
                T(ground, fall, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            }
            T(jump, loco, 0.12f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(jump, fall, 0.2f, exit: true, exitTime: 0.55f);
            T(fall, land, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            T(land, loco, 0.15f, exit: true, exitTime: 0.35f);

            var toClimb = sm.AddAnyStateTransition(climb);
            toClimb.AddCondition(AnimatorConditionMode.If, 0, "Climbing");
            toClimb.duration = 0.12f; toClimb.hasFixedDuration = true; toClimb.canTransitionToSelf = false;
            var cl = T(climb, loco, 0.15f); cl.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing"); cl.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var cf = T(climb, fall, 0.15f); cf.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing"); cf.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");

            var toMantle = sm.AddAnyStateTransition(mantle);
            toMantle.AddCondition(AnimatorConditionMode.If, 0, "Mantle");
            toMantle.duration = 0.08f; toMantle.hasFixedDuration = true; toMantle.canTransitionToSelf = false;
            T(mantle, loco, 0.15f, exit: true, exitTime: 0.85f).AddCondition(AnimatorConditionMode.If, 0, "Grounded");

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
            int player = LayerMask.NameToLayer(Ids.Layers.Player);
            if (player >= 0) foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = player;
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, BodyPrefabPath);
            Object.DestroyImmediate(inst);
            return prefab;
        }
    }
}
