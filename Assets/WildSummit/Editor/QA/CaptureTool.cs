using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WildSummit.EditorTools.Art;

namespace WildSummit.EditorTools.QA
{
    /// <summary>
    /// Renders fixed QA camera shots of level scenes to PNG (art-pass evidence, Docs/QA/Captures/art). Opens each scene
    /// in Single mode without saving it, renders a temporary camera (optionally with Rowan's first-person arms at rest
    /// pose) into a RenderTexture and writes the PNG. Menu: Wild Summit/QA/Capture Art Pass Shots
    /// </summary>
    public static class CaptureTool
    {
        public const string OutFolder = "Docs/QA/Captures/art";

        public struct Shot
        {
            public string Scene, Name; public Vector3 Pos, LookAt; public bool Arms;
            public Shot(string scene, string name, Vector3 pos, Vector3 lookAt, bool arms = false) { Scene = scene; Name = name; Pos = pos; LookAt = lookAt; Arms = arms; }
        }

        private const string L = "Assets/WildSummit/Scenes/Levels/";

        public static readonly Shot[] ArtShots =
        {
            new Shot(L + "WS001_WreckedShore.unity", "WS001_a_beach_camp", new Vector3(1.5f, 1.7f, 6.5f), new Vector3(0f, 0.6f, -8f)),
            new Shot(L + "WS001_WreckedShore.unity", "WS001_b_inland", new Vector3(0.5f, 1.7f, -3f), new Vector3(0f, 3.5f, 40f), true),
            new Shot(L + "WS001_WreckedShore.unity", "WS001_c_ledge_climb", new Vector3(-24f, 2.6f, 66f), new Vector3(-24f, 2.2f, 74f), true),
            new Shot(L + "WS001_WreckedShore.unity", "WS001_d_plateau_exit", new Vector3(-2f, 14f, 92f), new Vector3(9f, 12.8f, 82f)),
            new Shot(L + "WS002_FernTrail.unity", "WS002_a_trail_start", new Vector3(0f, 1.7f, 1f), new Vector3(8f, 1.2f, 20f), true),
            new Shot(L + "WS002_FernTrail.unity", "WS002_b_terraces", new Vector3(10f, 2.9f, 34f), new Vector3(-4f, 2.5f, 68f)),
            new Shot(L + "WS003_MossSteps.unity", "WS003_a_moss_ledges", new Vector3(1f, 1.7f, 7f), new Vector3(1f, 5f, 20f), true),
            new Shot(L + "WS003_MossSteps.unity", "WS003_b_dry_route", new Vector3(4f, 5.7f, 15f), new Vector3(7f, 7.5f, 25f)),
        };

        [MenuItem("Wild Summit/QA/Capture Art Pass Shots")]
        public static void CaptureArtShotsMenu() => Debug.Log(CaptureAll(ArtShots, 1600, 720));

        /// <summary>Renders the camera shots listed in a level's layout ("captures") to Docs/QA/Captures/levels.</summary>
        public static string CaptureLayout(string levelId, int w = 1600, int h = 720)
        {
            var layout = JsonUtility.FromJson<WildSummit.EditorTools.Levels.LevelLayout>(File.ReadAllText($"Assets/WildSummit/Data/Authored/Layouts/{levelId}.layout.json"));
            string scene = Directory.GetFiles("Assets/WildSummit/Scenes/Levels", levelId + "_*.unity")[0].Replace('\\', '/');
            var shots = new List<Shot>();
            foreach (var c in layout.captures)
                shots.Add(new Shot(scene, levelId + "_" + c.name, new Vector3(c.pos[0], c.pos[1], c.pos[2]), new Vector3(c.lookAt[0], c.lookAt[1], c.lookAt[2])));
            return CaptureAll(shots, w, h, "Docs/QA/Captures/levels");
        }

        public static string CaptureAll(IEnumerable<Shot> shots, int w, int h, string folder = OutFolder)
        {
            Directory.CreateDirectory(folder);
            var log = new List<string>();
            string open = null;
            foreach (var s in shots)
            {
                if (open != s.Scene) { EditorSceneManager.OpenScene(s.Scene, OpenSceneMode.Single); open = s.Scene; }
                string path = $"{folder}/{s.Name}.png";
                Render(s, w, h, path);
                log.Add(path);
            }
            return "[WS-CAPTURE] " + string.Join(", ", log);
        }

        private static void Render(Shot s, int w, int h, string path)
        {
            var camGo = new GameObject("__CaptureCam");
            camGo.hideFlags = HideFlags.DontSave;
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 650f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = s.Pos;
            cam.transform.rotation = Quaternion.LookRotation(s.LookAt - s.Pos);
            if (s.Arms)
            {
                var prefab = ProceduralKit.LoadPrefab("FP_Arms");
                if (prefab != null) { var a = (GameObject)Object.Instantiate(prefab, cam.transform, false); a.hideFlags = HideFlags.DontSave; }
            }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();   // warm-up: the first editor render after a scene switch can use stale lighting state
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
        }
    }
}
