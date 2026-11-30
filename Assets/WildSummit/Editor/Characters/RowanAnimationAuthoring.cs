using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.EditorTools.Characters
{
    /// <summary>
    /// Phase-2 animation set for Rowan, authored as keyframed clips (D-58). The rig has identity rest rotations,
    /// faces +Z, left = −X (verified). Axis rules used throughout:
    ///   legs   – thigh pitch Rx(−a) swings forward, knee Rx(+b) bends back, foot cancels both to stay level;
    ///   arms   – Rz(±lower) brings the T-pose arm down, then Rx(−swing) in parent space swings it forward/up,
    ///            elbow Ry(±bend) folds the forearm forward, fingers Rz(±curl) close toward the palm;
    ///   spine  – Rx(+lean) leans forward, Ry twists.
    /// Every clip keys every major bone so blends and transitions are clean. Timing matches the motor:
    /// walk 1.5 m/s, jog 3.5 (walkSpeed), sprint 5.0 (sprintSpeed), climb 1.8, mantle 0.6 s.
    /// </summary>
    public static class RowanAnimationAuthoring
    {
        private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Little" };

        private sealed class Pose
        {
            public readonly Dictionary<string, Quaternion> R = new Dictionary<string, Quaternion>();
            public Vector3 Hips = new Vector3(0f, 0.82f, 0f);
        }

        private static Quaternion X(float a) => Quaternion.AngleAxis(a, Vector3.right);
        private static Quaternion Y(float a) => Quaternion.AngleAxis(a, Vector3.up);
        private static Quaternion Z(float a) => Quaternion.AngleAxis(a, Vector3.forward);
        private static float L(float a, float b, float t) => Mathf.Lerp(a, b, t);
        private static float S(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        private const float Tau = Mathf.PI * 2f;

        // ------------------------------------------------------------------ limb helpers
        private static void Leg(Pose p, string side, float thigh, float knee, float footExtra = 0f, float spread = 3f)
        {
            float s = side == "Left" ? 1f : -1f;
            p.R[side + "UpperLeg"] = Z(-s * spread) * X(-thigh);
            p.R[side + "LowerLeg"] = X(knee);
            p.R[side + "Foot"] = X(thigh - knee + footExtra);
        }

        private static void Arm(Pose p, string side, float lower, float swing, float elbow, float curl = 28f, float hand = 0f)
        {
            float s = side == "Left" ? 1f : -1f;
            p.R[side + "UpperArm"] = X(-swing) * Z(s * lower);
            p.R[side + "LowerArm"] = Y(s * elbow);
            p.R[side + "Hand"] = Z(s * hand);
            foreach (var f in Fingers)
                for (int i = 1; i <= 3; i++) p.R[side + f + i] = Z(s * curl * (i == 1 ? 0.7f : 1f));
            p.R[side + "Thumb1"] = Y(s * 15f); p.R[side + "Thumb2"] = Z(s * curl * 0.4f); p.R[side + "Thumb3"] = Z(s * curl * 0.4f);
        }

        private static void Torso(Pose p, float spineLean, float chestLean, float headNod, float twist = 0f, float roll = 0f, float headTurn = 0f)
        {
            p.R["Spine"] = X(spineLean) * Y(twist) * Z(roll);
            p.R["Chest"] = X(chestLean) * Y(twist * 0.6f);
            p.R["Neck"] = X(headNod * 0.4f);
            p.R["Head"] = X(headNod * 0.6f) * Y(headTurn - twist * 1.2f);
            p.R["LeftShoulder"] = Quaternion.identity; p.R["RightShoulder"] = Quaternion.identity;
        }

        private static Pose Base()
        {
            var p = new Pose();
            p.R["HipsRot"] = Quaternion.identity;
            Torso(p, 0f, 0f, 0f);
            Arm(p, "Left", 80f, 4f, 14f); Arm(p, "Right", 80f, 4f, 14f);
            Leg(p, "Left", 0f, 2f); Leg(p, "Right", 0f, 2f);
            return p;
        }

        // ------------------------------------------------------------------ clip definitions (t normalised 0..1)
        private static Pose Idle(float t)
        {
            var p = Base(); float b = Mathf.Sin(Tau * t);
            p.Hips = new Vector3(0.006f * b, 0.818f + 0.003f * Mathf.Cos(Tau * t), 0f);
            Torso(p, 1f + 0.6f * b, 1.5f + 1.2f * b, -2f - 0.8f * b, 0f, 0f, 5f * Mathf.Sin(Tau * t));
            Arm(p, "Left", 80f - 1.5f * b, 4f + 1.5f * b, 14f + 3f * b); Arm(p, "Right", 80f - 1.5f * b, 4f + 1.5f * b, 14f + 3f * b);
            Leg(p, "Left", 2f, 3f, 0f, 4f); Leg(p, "Right", 0f, 1f + b, 0f, 4f);
            return p;
        }

        private static Pose Gait(float t, float thighAmp, float kneeBase, float kneeSwing, float bob, float lean, float armAmp, float elbow, float curl, float footToe, float hipsY)
        {
            var p = Base(); float ph = Tau * t;
            foreach (var side in new[] { "Left", "Right" })
            {
                float phi = side == "Left" ? ph : ph + Mathf.PI;
                float thigh = thighAmp * Mathf.Sin(phi);
                float knee = kneeBase + kneeSwing * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(phi)), 1.4f);
                Leg(p, side, thigh, knee, footToe * Mathf.Max(0f, -Mathf.Sin(phi)), 3f);
            }
            p.Hips = new Vector3(0.01f * Mathf.Sin(ph), hipsY + bob * Mathf.Cos(2f * ph), 0f);
            p.R["HipsRot"] = Y(6f * Mathf.Sin(ph)) * Z(-2f * Mathf.Sin(ph));
            Torso(p, lean, lean * 0.3f, -lean * 0.7f - 2f, -6f * Mathf.Sin(ph));
            float swing = armAmp * Mathf.Sin(ph);
            Arm(p, "Left", 80f, -swing, elbow + 0.25f * Mathf.Max(0f, -swing), curl);
            Arm(p, "Right", 80f, swing, elbow + 0.25f * Mathf.Max(0f, swing), curl);
            return p;
        }

        private static Pose Walk(float t) => Gait(t, 24f, 6f, 42f, 0.018f, 3f, 20f, 16f, 30f, 10f, 0.80f);
        private static Pose Jog(float t) => Gait(t, 40f, 14f, 76f, 0.035f, 9f, 32f, 80f, 70f, 20f, 0.79f);
        private static Pose Sprint(float t) => Gait(t, 52f, 20f, 95f, 0.04f, 15f, 45f, 92f, 80f, 25f, 0.78f);

        private static Pose Jump(float t)
        {
            var p = Base();
            if (t < 0.2f)
            {
                float k = t / 0.2f;   // push-off: legs extend, arms drive up
                Leg(p, "Left", -8f * k, 30f * (1f - k)); Leg(p, "Right", -8f * k, 30f * (1f - k));
                Arm(p, "Left", 78f, L(-20f, 120f, k), 40f); Arm(p, "Right", 78f, L(-20f, 120f, k), 40f);
                Torso(p, 10f - 10f * k, 2f, -4f);
            }
            else
            {
                float k = S((t - 0.2f) / 0.8f);   // airborne tuck
                Leg(p, "Left", L(-8f, 55f, k), L(0f, 85f, k)); Leg(p, "Right", L(-8f, 35f, k), L(0f, 75f, k));
                Arm(p, "Left", L(78f, 60f, k), L(120f, 70f, k), L(40f, 30f, k)); Arm(p, "Right", L(78f, 60f, k), L(120f, 70f, k), L(40f, 30f, k));
                Torso(p, L(0f, 8f, k), 2f, -5f);
            }
            return p;
        }

        private static Pose Fall(float t)
        {
            var p = Base(); float s = Mathf.Sin(Tau * t);
            Arm(p, "Left", 45f + 5f * s, 35f + 10f * s, 35f, 20f); Arm(p, "Right", 45f - 5f * s, 35f - 10f * s, 35f, 20f);
            Leg(p, "Left", 30f + 8f * s, 45f + 10f * s); Leg(p, "Right", 20f - 8f * s, 35f - 10f * s);
            Torso(p, -3f, 0f, 5f);
            return p;
        }

        private static Pose Land(float t)
        {
            var p = Base(); float d = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.3f));
            p.Hips = new Vector3(0f, 0.82f - 0.2f * d, -0.04f * d);
            Leg(p, "Left", 45f * d, 90f * d); Leg(p, "Right", 45f * d, 90f * d);
            Arm(p, "Left", 78f - 10f * d, 25f * d, 20f + 30f * d); Arm(p, "Right", 78f - 10f * d, 25f * d, 20f + 30f * d);
            Torso(p, 18f * d, 4f * d, -10f * d);
            return p;
        }

        private static Pose CrouchIdle(float t)
        {
            var p = Base(); float s = Mathf.Sin(Tau * t);
            p.Hips = new Vector3(0f, 0.5f + 0.004f * s, -0.1f);
            Leg(p, "Left", 60f, 100f, 0f, 7f); Leg(p, "Right", 60f, 100f, 0f, 7f);
            Torso(p, 18f + s, 6f, -14f);
            Arm(p, "Left", 80f, 25f, 45f, 40f); Arm(p, "Right", 80f, 25f, 45f, 40f);
            return p;
        }

        private static Pose CrouchWalk(float t)
        {
            var p = Base(); float ph = Tau * t;
            p.Hips = new Vector3(0.01f * Mathf.Sin(ph), 0.5f + 0.012f * Mathf.Abs(Mathf.Sin(ph)), -0.1f);
            foreach (var side in new[] { "Left", "Right" })
            {
                float phi = side == "Left" ? ph : ph + Mathf.PI;
                Leg(p, side, 60f + 20f * Mathf.Sin(phi), 100f + 12f * Mathf.Cos(phi), 0f, 7f);
            }
            Torso(p, 18f, 6f, -14f, -4f * Mathf.Sin(ph));
            Arm(p, "Left", 80f, 25f - 12f * Mathf.Sin(ph), 45f, 40f); Arm(p, "Right", 80f, 25f + 12f * Mathf.Sin(ph), 45f, 40f);
            return p;
        }

        /// <summary>Wall-facing climb cycle; <paramref name="dir"/>: (0,1) up, (0,-1) down, (±1,0) sideways.</summary>
        private static Pose Climb(float t, Vector2 dir)
        {
            var p = Base();
            float ph = Tau * t * (dir.y < 0f || dir.x < 0f ? -1f : 1f);
            float s = Mathf.Sin(ph);
            bool side = Mathf.Abs(dir.x) > 0.5f;
            float reachL = side ? 0f : 18f * s, reachR = side ? 0f : -18f * s;
            float outL = side ? 14f * s : 0f, outR = side ? -14f * s : 0f;
            Arm(p, "Left", 90f - outL, 155f + reachL, 35f - 0.8f * reachL, 60f);
            Arm(p, "Right", 90f + outR, 155f + reachR, 35f - 0.8f * reachR, 60f);
            Leg(p, "Left", 45f - 15f * s, 85f - 15f * s, -20f, 12f); Leg(p, "Right", 45f + 15f * s, 85f + 15f * s, -20f, 12f);
            p.Hips = new Vector3(0.02f * s, 0.82f, 0f);
            Torso(p, 16f, 6f, -26f, 0f, side ? 6f * Mathf.Sign(dir.x) : 3f * s);   // chest into the wall, eyes up
            return p;
        }

        private static Pose Hang(float t)
        {
            var p = Base(); float s = Mathf.Sin(Tau * t);
            Arm(p, "Left", 88f, 160f, 22f, 65f); Arm(p, "Right", 88f, 160f, 22f, 65f);
            Leg(p, "Left", 30f + 4f * s, 55f + 6f * s, -15f, 10f); Leg(p, "Right", 30f - 4f * s, 55f - 6f * s, -15f, 10f);
            p.R["HipsRot"] = Z(2f * s);
            Torso(p, 13f, 5f, -20f);
            return p;
        }

        private static Pose Mantle(float t)
        {
            var p = Base();
            if (t < 0.45f)
            {
                float k = S(t / 0.45f);   // hands press down on the ledge, knee comes up
                Arm(p, "Left", 85f, L(150f, 35f, k), L(70f, 10f, k), 55f); Arm(p, "Right", 85f, L(150f, 35f, k), L(70f, 10f, k), 55f);
                Leg(p, "Left", L(20f, 10f, k), L(40f, 20f, k)); Leg(p, "Right", L(30f, 85f, k), L(60f, 110f, k));
                Torso(p, L(10f, 35f, k), 4f, L(-10f, 10f, k));
            }
            else
            {
                float k = S((t - 0.45f) / 0.55f);   // stand up on top
                Arm(p, "Left", L(85f, 80f, k), L(35f, 4f, k), L(10f, 14f, k), L(55f, 28f, k)); Arm(p, "Right", L(85f, 80f, k), L(35f, 4f, k), L(10f, 14f, k), L(55f, 28f, k));
                Leg(p, "Left", L(10f, 0f, k), L(20f, 2f, k)); Leg(p, "Right", L(85f, 0f, k), L(110f, 2f, k));
                Torso(p, L(35f, 1f, k), L(4f, 1f, k), L(10f, -2f, k));
            }
            return p;
        }

        // ------------------------------------------------------------------ build
        public struct ClipSpec { public string Name; public float Length; public bool Loop; }

        public static readonly ClipSpec[] Specs =
        {
            new ClipSpec { Name = "idle", Length = 2.4f, Loop = true }, new ClipSpec { Name = "walk", Length = 1.1f, Loop = true },
            new ClipSpec { Name = "jog", Length = 0.7f, Loop = true }, new ClipSpec { Name = "sprint", Length = 0.58f, Loop = true },
            new ClipSpec { Name = "jump", Length = 0.6f, Loop = false }, new ClipSpec { Name = "fall", Length = 0.9f, Loop = true },
            new ClipSpec { Name = "land", Length = 0.45f, Loop = false }, new ClipSpec { Name = "crouch_idle", Length = 2.0f, Loop = true },
            new ClipSpec { Name = "crouch_walk", Length = 1.1f, Loop = true }, new ClipSpec { Name = "climb_up", Length = 1.0f, Loop = true },
            new ClipSpec { Name = "climb_down", Length = 1.0f, Loop = true }, new ClipSpec { Name = "climb_left", Length = 1.0f, Loop = true },
            new ClipSpec { Name = "climb_right", Length = 1.0f, Loop = true }, new ClipSpec { Name = "hang", Length = 1.8f, Loop = true },
            new ClipSpec { Name = "mantle", Length = 0.6f, Loop = false },
        };

        private static Func<float, Pose> PoseFor(string name)
        {
            switch (name)
            {
                case "idle": return Idle; case "walk": return Walk; case "jog": return Jog; case "sprint": return Sprint;
                case "jump": return Jump; case "fall": return Fall; case "land": return Land;
                case "crouch_idle": return CrouchIdle; case "crouch_walk": return CrouchWalk;
                case "climb_up": return t => Climb(t, Vector2.up); case "climb_down": return t => Climb(t, Vector2.down);
                case "climb_left": return t => Climb(t, Vector2.left); case "climb_right": return t => Climb(t, Vector2.right);
                case "hang": return Hang; case "mantle": return Mantle;
                default: throw new ArgumentException(name);
            }
        }

        /// <summary>Builds one clip. <paramref name="paths"/> maps bone name → transform path relative to the Animator root.</summary>
        public static AnimationClip Build(ClipSpec spec, IReadOnlyDictionary<string, string> paths)
        {
            var poseAt = PoseFor(spec.Name);
            int keys = spec.Loop ? 16 : 13;
            var times = new float[keys + 1];
            var poses = new Pose[keys + 1];
            for (int i = 0; i <= keys; i++)
            {
                float u = i / (float)keys;
                times[i] = u * spec.Length;
                poses[i] = spec.Loop && i == keys ? poses[0] : poseAt(Mathf.Min(u, 0.9999f));
            }
            var clip = new AnimationClip { name = spec.Name, frameRate = 30f };
            var bones = new HashSet<string>();
            foreach (var p in poses) foreach (var k in p.R.Keys) bones.Add(k);
            foreach (var bone in bones)
            {
                string boneName = bone == "HipsRot" ? "Hips" : bone;
                if (!paths.TryGetValue(boneName, out var path)) continue;
                var cx = new Keyframe[keys + 1]; var cy = new Keyframe[keys + 1]; var cz = new Keyframe[keys + 1]; var cw = new Keyframe[keys + 1];
                Quaternion prev = Quaternion.identity;
                for (int i = 0; i <= keys; i++)
                {
                    Quaternion q = poses[i].R.TryGetValue(bone, out var r) ? r : Quaternion.identity;
                    if (i > 0 && Quaternion.Dot(prev, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);   // hemisphere continuity
                    prev = q;
                    cx[i] = new Keyframe(times[i], q.x); cy[i] = new Keyframe(times[i], q.y); cz[i] = new Keyframe(times[i], q.z); cw[i] = new Keyframe(times[i], q.w);
                }
                Set(clip, path, "m_LocalRotation.x", cx); Set(clip, path, "m_LocalRotation.y", cy);
                Set(clip, path, "m_LocalRotation.z", cz); Set(clip, path, "m_LocalRotation.w", cw);
            }
            if (paths.TryGetValue("Hips", out var hips))
            {
                var px = new Keyframe[keys + 1]; var py = new Keyframe[keys + 1]; var pz = new Keyframe[keys + 1];
                for (int i = 0; i <= keys; i++) { var h = poses[i].Hips; px[i] = new Keyframe(times[i], h.x); py[i] = new Keyframe(times[i], h.y); pz[i] = new Keyframe(times[i], h.z); }
                Set(clip, hips, "m_LocalPosition.x", px); Set(clip, hips, "m_LocalPosition.y", py); Set(clip, hips, "m_LocalPosition.z", pz);
            }
            return clip;
        }

        private static void Set(AnimationClip clip, string path, string prop, Keyframe[] keys)
        {
            var c = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) c.SmoothTangents(i, 0f);
            clip.SetCurve(path, typeof(Transform), prop, c);
        }
    }
}
