using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WildSummit.Core.Art;

namespace WildSummit.EditorTools.Levels
{
    /// <summary>
    /// Live 3D background for the main menu (UI polish, D-51): the damaged beach camp with the summit on the horizon and
    /// the sea on the right, built from the procedural kit, viewed by a slowly drifting camera. Rebuilds only the
    /// "__Backdrop" root of MainMenu.unity (idempotent). Re-run after SceneSetup.CreateShellScenes.
    /// Menu: Wild Summit/Levels/Build Menu Backdrop
    /// </summary>
    public static class MenuBackdrop
    {
        public const string ScenePath = "Assets/WildSummit/Scenes/MainMenu.unity";
        private const string RootName = "__Backdrop";

        [MenuItem("Wild Summit/Levels/Build Menu Backdrop")]
        public static void BuildMenu() => Debug.Log(Build());

        public static void BuildBatch() => BatchUtil.Run("BuildMenuBackdrop", () => Debug.Log(Build()));

        public static string Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Object.DestroyImmediate(go);
            var root = new GameObject(RootName).transform;

            var layout = new LevelLayout
            {
                levelId = "MENU",
                environment = new LayoutEnvironment { theme = "beach", fog = "#CFE6F2", fogDensity = 0.0038f, sunEuler = new float[] { 34, 58, 0 } },
            };
            LevelDresser.ApplyEnvironment(layout.environment, root);

            // sand ground (beach turning to grass toward the treeline)
            var groundEl = new LayoutElement { id = "ground", type = "block", pos = new[] { -12f, -0.5f, 10f }, size = new[] { 56f, 1f, 50f }, altTopFromZ = 16f };
            var groundPos = new Vector3(-12f, -0.5f, 10f); var groundSize = new Vector3(56f, 1f, 50f);
            var ground = new GameObject("ground").transform; ground.SetParent(root, false); ground.position = groundPos;
            LevelDresser.DressBlock(groundEl, ground.gameObject, groundSize, "beach", new Bounds(groundPos, groundSize));
            var blocks = new List<(LayoutElement e, Vector3 pos, Vector3 size)> { (groundEl, groundPos, groundSize) };

            // sea: south (shared backdrop) + east shoreline so the water shows on the right of the frame
            LevelDresser.BuildBackdrop(layout, root, new Bounds(groundPos, groundSize));
            LevelDresser.Quad(root, "OceanEast", new Vector3(420f, -0.55f, 120f), new Vector2(800f, 900f), "WaterDeep");
            LevelDresser.Quad(root, "ShallowsEast", new Vector3(30f, -0.5f, 10f), new Vector2(24f, 140f), "WaterShallow");
            LevelDresser.AddStyled(root, "BeachSlopeEast", new Vector3(21f, -1.3f, 10f), new Vector3(12f, 1f, 80f), 991, "sand", Quaternion.Euler(0f, 0f, -7.6f));
            LevelDresser.Quad(root, "FoamEast", new Vector3(18.8f, -0.47f, 10f), new Vector2(0.7f, 80f), "Foam");
            LevelDresser.Spawn("Island_A", root, new Vector3(190f, -3f, 170f), Quaternion.Euler(0, 40, 0), new Vector3(90f, 34f, 70f), false, false, isStatic: false);
            LevelDresser.Spawn("Island_B", root, new Vector3(300f, -3f, 80f), Quaternion.Euler(0, 110, 0), new Vector3(70f, 26f, 60f), false, false, isStatic: false);

            // the camp (centre of frame) + framing palms, rocks and a treeline in front of the summit
            var props = new (string prefab, Vector3 pos, float yaw, float scale)[]
            {
                ("Tent", new Vector3(2.2f, 0f, 9f), 205f, 1f), ("Campfire", new Vector3(5.3f, 0f, 6.6f), 0f, 1f),
                ("Log", new Vector3(5.5f, 0f, 8.2f), 10f, 0.8f), ("Log", new Vector3(7.1f, 0f, 6.3f), 80f, 0.8f),
                ("Crate", new Vector3(-0.6f, 0f, 10.5f), 20f, 0.6f), ("Barrel", new Vector3(0.2f, 0f, 11.6f), 0f, 0.8f), ("Sack", new Vector3(-0.2f, 0f, 9.2f), 0f, 0.7f),
                ("CheckpointFlag", new Vector3(3.8f, 0f, 11.8f), 160f, 1.2f), ("Boat_Wreck", new Vector3(13.5f, 0f, 4f), 60f, 1f),
                ("Palm_C", new Vector3(-1.5f, 0f, 14f), 30f, 1.1f), ("Palm_A", new Vector3(9.5f, 0f, 15f), 200f, 1f), ("Palm_B", new Vector3(12f, 0f, 9.5f), 120f, 1f),
                ("Palm_A", new Vector3(16f, 0f, 22f), 80f, 1.1f), ("Palm_C", new Vector3(-6f, 0f, 20f), 300f, 1f),
                ("Rock_Moss", new Vector3(-9f, -0.6f, 16f), 0f, 4.5f), ("Boulder_A", new Vector3(-16f, -1f, 26f), 40f, 9f), ("Rock_Moss", new Vector3(-24f, -2f, 40f), 120f, 16f),
                ("Rock_B", new Vector3(8f, -0.2f, 3f), 0f, 1.2f), ("Rock_A", new Vector3(15f, -0.3f, 12f), 50f, 1.6f),
                ("BigLeafPlant", new Vector3(-3.2f, 0f, 8f), 0f, 1.3f), ("Flower_Red", new Vector3(-2.4f, 0f, 9.5f), 0f, 1.5f),
            };
            var propRoot = new GameObject("Props").transform; propRoot.SetParent(root, false);
            var avoid = new List<LevelDresser.Avoid>();
            foreach (var (prefab, pos, yaw, scale) in props)
            {
                LevelDresser.Spawn(prefab, propRoot, pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale, false, true);
                avoid.Add(new LevelDresser.Avoid { Pos = pos, Radius = 1.4f * scale });
            }
            var rng = new System.Random(4242);
            for (int i = 0; i < 18; i++)
            {
                float x = -30f + i * 3.6f + (float)rng.NextDouble() * 2f, z = 33f + (float)rng.NextDouble() * 6f;
                string prefab = i % 3 == 0 ? "Palm_C" : (i % 3 == 1 ? "JungleTree_Tall" : "JungleTree_A");
                LevelDresser.Spawn(prefab, propRoot, new Vector3(x, 0f, z), Quaternion.Euler(0, rng.Next(360), 0), Vector3.one * (1.1f + (float)rng.NextDouble() * 0.5f), false, true);
            }
            LevelDresser.Scatter(layout, root, blocks, avoid);

            // camera: reuse the scene's menu camera; skybox, gentle drift
            var cam = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(c => c.gameObject.scene == scene);
            if (cam == null) cam = new GameObject("MenuCamera", typeof(Camera)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 700f;
            cam.transform.position = new Vector3(-1.5f, 2.1f, -5.5f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(9f, 5.5f, 40f) - cam.transform.position);
            if (cam.GetComponent<MenuCameraDrift>() == null) cam.gameObject.AddComponent<MenuCameraDrift>();
            var stray = cam.GetComponent<AudioListener>(); if (stray != null) Object.DestroyImmediate(stray);   // AudioDirector owns the only listener
            cam.tag = "MainCamera";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"[WS-MENU] backdrop built in {ScenePath} ({propRoot.childCount} props)";
        }
    }
}
