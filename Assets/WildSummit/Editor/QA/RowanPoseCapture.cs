using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WildSummit.EditorTools.Characters;

namespace WildSummit.EditorTools.QA
{
    /// <summary>
    /// Visual QA for the third-person rig: places the body prefab on the WS001 beach, samples each clip and renders a
    /// picture per pose (Docs/QA/Captures/rowan). The scene is not saved. Menu: Wild Summit/QA/Capture Rowan Poses
    /// </summary>
    public static class RowanPoseCapture
    {
        public const string OutFolder = "Docs/QA/Captures/rowan";
        private static readonly string[] Poses = { "idle", "walk", "jog", "sprint", "crouch_idle", "crouch_walk", "jump", "fall", "land", "climb_up", "hang", "mantle" };

        [MenuItem("Wild Summit/QA/Capture Rowan Poses")]
        public static void CaptureMenu() => Debug.Log(Capture());

        public static string Capture()
        {
            Directory.CreateDirectory(OutFolder);
            EditorSceneManager.OpenScene("Assets/WildSummit/Scenes/Levels/WS001_WreckedShore.unity", OpenSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowanRigBuilder.BodyPrefabPath);
            if (prefab == null) return "[WS-POSE] body prefab missing";
            var body = (GameObject)Object.Instantiate(prefab);
            body.hideFlags = HideFlags.DontSave;
            body.transform.SetPositionAndRotation(new Vector3(0.5f, 0f, 6f), Quaternion.Euler(0f, 200f, 0f));   // facing the camera, three-quarter

            var camGo = new GameObject("__PoseCam") { hideFlags = HideFlags.DontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
            camGo.transform.position = new Vector3(-0.6f, 1.25f, 2.6f);
            camGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.5f, 0.85f, 6f) - camGo.transform.position);
            var rt = new RenderTexture(640, 760, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(640, 760, TextureFormat.RGB24, false);
            int n = 0;
            foreach (var pose in Poses)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{RowanRigBuilder.Folder}/Clips/{pose}.anim");
                if (clip == null) continue;
                // fresh instance per pose (sampling doesn't reset properties a clip doesn't animate, e.g. crouch hips)
                if (body != null) Object.DestroyImmediate(body);
                body = (GameObject)Object.Instantiate(prefab);
                body.hideFlags = HideFlags.DontSave;
                body.transform.SetPositionAndRotation(new Vector3(0.5f, 0f, 6f), Quaternion.Euler(0f, 200f, 0f));
                clip.SampleAnimation(body, clip.length * 0.3f);
                // outside play mode a SkinnedMeshRenderer re-skins on the next editor update; bake the pose so the
                // capture shows exactly the sampled frame
                var smr = body.GetComponentInChildren<SkinnedMeshRenderer>();
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                var proxy = new GameObject("__PoseProxy") { hideFlags = HideFlags.DontSave };
                proxy.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                proxy.AddComponent<MeshFilter>().sharedMesh = baked;
                proxy.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.enabled = false;
                cam.Render(); cam.Render();
                Object.DestroyImmediate(proxy); Object.DestroyImmediate(baked);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 640, 760), 0, 0); tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{OutFolder}/{pose}.png", tex.EncodeToPNG());
                n++;
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(body);
            return $"[WS-POSE] {n} poses → {OutFolder}";
        }
    }
}
