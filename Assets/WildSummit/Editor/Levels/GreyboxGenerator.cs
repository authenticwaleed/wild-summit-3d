using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WildSummit.Climbing;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;
using WildSummit.Game.Level;

namespace WildSummit.EditorTools.Levels
{
    /// <summary>Greybox layout format (Guide §8): one JSON per level in Data/Authored/Layouts.</summary>
    [Serializable] public sealed class LayoutEnvironment { public string sky = "#9CC7E8"; public string ambient = "#9FB0C2"; public string fog = "#CFE0EA"; public float fogDensity = 0.006f; public float[] sunEuler = { 50, -40, 0 }; }
    [Serializable] public sealed class LayoutObjective { public string id; public string kind = "Reach"; public string target; public string item; public string text; }
    [Serializable] public sealed class LayoutCapture { public string name; public float[] pos; public float[] lookAt; }
    [Serializable] public sealed class LayoutElement
    {
        public string id; public string type;
        public float[] pos; public float[] size; public float yaw;
        public string surface; public bool climbable;
        public string cp; public bool assistOnly;
        public string item; public int count = 1; public string objective; public string token;
        public string title; public string body; public string toast; public string cause; public string text; public bool receiver;
        public int order; public string color;
    }
    [Serializable] public sealed class LevelLayout
    {
        public string levelId; public int layoutVersion = 1;
        public LayoutEnvironment environment = new LayoutEnvironment();
        public LayoutObjective[] objectives = new LayoutObjective[0];
        public LayoutElement[] elements = new LayoutElement[0];
        public LayoutCapture[] captures = new LayoutCapture[0];
    }

    /// <summary>
    /// Builds/refreshes level scenes from layout JSON (M1-14). Idempotent: rebuilds only the "__Generated" root and never
    /// touches the "Authored" root. Registers scenes in Build Settings and syncs the manifest (objectives, stage).
    /// Batch: -executeMethod WildSummit.EditorTools.Levels.GreyboxGenerator.GenerateBatch
    /// </summary>
    public static class GreyboxGenerator
    {
        public const string LayoutFolder = "Assets/WildSummit/Data/Authored/Layouts";
        public const string SceneFolder = "Assets/WildSummit/Scenes/Levels";
        public const string MaterialFolder = "Assets/WildSummit/Art/Materials/Greybox";
        private const string GeneratedRoot = "__Generated";
        private const string AuthoredRoot = "Authored";

        [MenuItem("Wild Summit/Levels/Generate Greybox Levels")]
        public static void GenerateAllMenu() => Debug.Log(GenerateAll());

        public static void GenerateBatch() => BatchUtil.Run("GenerateGreybox", () => Debug.Log(GenerateAll()));

        public static string GenerateAll()
        {
            AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath)?.InvalidateCaches();
            MatCache.Clear();
            var layouts = Directory.Exists(LayoutFolder) ? Directory.GetFiles(LayoutFolder, "WS*.layout.json").OrderBy(p => p).ToArray() : new string[0];
            var log = new List<string>();
            foreach (var path in layouts) log.Add(Generate(path.Replace('\\', '/')));
            SceneSetup.ApplyBuildSettings();
            AssetDatabase.SaveAssets();
            return "[WS-GREYBOX] " + layouts.Length + " level(s)\n  " + string.Join("\n  ", log);
        }

        public static string Generate(string layoutPath)
        {
            var layout = JsonUtility.FromJson<LevelLayout>(File.ReadAllText(layoutPath));
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath) ?? throw new Exception("GameDatabase missing");
            var manifest = db.Level(layout.levelId) ?? throw new Exception("No manifest for " + layout.levelId);

            Directory.CreateDirectory(SceneFolder);
            string scenePath = $"{SceneFolder}/{manifest.sceneName}.unity";
            Scene scene = File.Exists(scenePath)
                ? EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Opening/creating a scene in Single mode can unload asset instances: re-fetch db + manifest afterwards.
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            db.InvalidateCaches();
            manifest = db.Level(layout.levelId);

            foreach (var go in scene.GetRootGameObjects()) if (go.name == GeneratedRoot) UnityEngine.Object.DestroyImmediate(go);
            if (!scene.GetRootGameObjects().Any(g => g.name == AuthoredRoot)) new GameObject(AuthoredRoot);
            var root = new GameObject(GeneratedRoot).transform;

            ApplyEnvironment(layout.environment, root);
            var surfaces = db.surfaces.Where(s => s).ToDictionary(s => s.id, s => s);
            int count = 0;
            foreach (var e in layout.elements) { Build(e, root, surfaces, db); count++; }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Save failed: " + scenePath);
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            db.InvalidateCaches();
            manifest = db.Level(layout.levelId);

            // Sync manifest from the authored layout (layout = source of truth for scene content).
            manifest.layout = AssetDatabase.LoadAssetAtPath<TextAsset>(layoutPath);
            manifest.objectiveSteps = layout.objectives.Select(o => new ObjectiveStepDef
            {
                id = o.id, kind = Enum.TryParse(o.kind, out ObjectiveKind k) ? k : ObjectiveKind.Reach,
                targetStableId = o.target, itemId = o.item, textKey = o.text,
            }).ToList();
            if (manifest.stage < LevelStage.Greybox) manifest.stage = LevelStage.Greybox;
            if (manifest.qaStatus == QaStatus.NotStarted) manifest.qaStatus = QaStatus.InProgress;
            EditorUtility.SetDirty(manifest);
            return $"{layout.levelId} → {scenePath} ({count} elements, {layout.objectives.Length} objectives)";
        }

        private static void ApplyEnvironment(LayoutEnvironment env, Transform root)
        {
            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional; sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
            var e = env.sunEuler != null && env.sunEuler.Length == 3 ? env.sunEuler : new float[] { 50, -40, 0 };
            sun.transform.rotation = Quaternion.Euler(e[0], e[1], e[2]);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex(env.ambient, new Color(0.6f, 0.65f, 0.7f));
            RenderSettings.fog = env.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex(env.fog, Color.gray);
            RenderSettings.fogDensity = env.fogDensity;
        }

        private static void Build(LayoutElement e, Transform root, Dictionary<string, SurfaceDefinition> surfaces, GameDatabase db)
        {
            Vector3 pos = V(e.pos), size = V(e.size, Vector3.one);
            switch (e.type)
            {
                case "block":
                {
                    surfaces.TryGetValue(e.surface ?? "surf.rock", out var surf);
                    var go = Primitive(PrimitiveType.Cube, e.id, root, pos, size, e.yaw, e.color != null ? Hex(e.color, Color.gray) : surf ? surf.greyboxColor : Color.gray);
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                    if (e.climbable)
                    {
                        go.layer = LayerMask.NameToLayer(Ids.Layers.Climbable);
                        go.AddComponent<ClimbSurface>().SetSurface(surf);
                    }
                    break;
                }
                case "checkpoint":
                {
                    var go = Trigger(e.id, root, pos + Vector3.up * size.y * 0.5f, size);
                    var cp = go.AddComponent<CheckpointMarker>(); cp.checkpointId = e.cp; cp.assistOnly = e.assistOnly;
                    // spawn pose = feet position at the volume's base
                    go.transform.position = pos + Vector3.up * 0.05f;
                    go.GetComponent<BoxCollider>().center = Vector3.up * size.y * 0.5f;
                    go.transform.rotation = Quaternion.Euler(0, e.yaw, 0);
                    var post = Primitive(PrimitiveType.Cylinder, "Post", go.transform, Vector3.zero, new Vector3(0.12f, 0.9f, 0.12f), 0, new Color(0.96f, 0.92f, 0.84f), local: true, collider: false);
                    post.transform.localPosition = new Vector3(-size.x * 0.5f + 0.2f, 0.9f, 0);
                    break;
                }
                case "pickup":
                {
                    var def = db.Item(e.item);
                    var go = Primitive(PrimitiveType.Cube, e.id, root, pos, Vector3.one * 0.32f, 0, def ? def.greyboxColor : Color.white, collider: false);
                    var p = go.AddComponent<PickupItem>(); p.itemId = e.item; p.count = Math.Max(1, e.count); p.objectiveStepId = e.objective;
                    break;
                }
                case "inspect":
                {
                    var go = Primitive(PrimitiveType.Cube, e.id, root, pos, new Vector3(0.35f, 0.04f, 0.45f), e.yaw, new Color(0.95f, 0.93f, 0.85f), collider: false);
                    var i = go.AddComponent<InspectTarget>(); i.titleKey = e.title; i.bodyKey = e.body; i.tokenId = e.token; i.objectiveStepId = e.objective;
                    break;
                }
                case "reach":
                {
                    var go = Trigger(e.id, root, pos, size);
                    var r = go.AddComponent<ReachTrigger>(); r.objectiveStepId = e.objective; r.tokenId = e.token; r.toastKey = e.toast;
                    break;
                }
                case "marker":
                {
                    var go = Primitive(PrimitiveType.Cylinder, e.id, root, pos + Vector3.up * 1.5f, new Vector3(0.25f, 1.5f, 0.25f), 0, UiCyan, collider: false);
                    var m = go.AddComponent<SignalMarker>(); m.order = e.order; m.objectiveStepId = e.objective;
                    var trig = Trigger(e.id + "_reach", root, pos + Vector3.up * 1f, size == Vector3.one ? new Vector3(4, 2.5f, 4) : size);
                    var r = trig.AddComponent<ReachTrigger>(); r.objectiveStepId = e.objective; r.tokenId = e.token; r.toastKey = e.toast;
                    break;
                }
                case "exit":
                {
                    var go = Trigger(e.id, root, pos, size);
                    go.AddComponent<ExitTrigger>();
                    var gold = new Color(0.84f, 0.69f, 0.30f);
                    float baseY = -size.y * 0.5f;
                    var l = Primitive(PrimitiveType.Cube, "ArchL", go.transform, new Vector3(-size.x * 0.5f, baseY + 1.6f, 0), new Vector3(0.25f, 3.2f, 0.25f), 0, gold, local: true, collider: false);
                    var r = Primitive(PrimitiveType.Cube, "ArchR", go.transform, new Vector3(size.x * 0.5f, baseY + 1.6f, 0), new Vector3(0.25f, 3.2f, 0.25f), 0, gold, local: true, collider: false);
                    var t = Primitive(PrimitiveType.Cube, "ArchTop", go.transform, new Vector3(0, baseY + 3.2f, 0), new Vector3(size.x + 0.25f, 0.25f, 0.25f), 0, gold, local: true, collider: false);
                    break;
                }
                case "reset":
                {
                    var go = Trigger(e.id, root, pos, size);
                    go.AddComponent<ResetVolume>().causeKey = string.IsNullOrEmpty(e.cause) ? "fail.out_of_bounds" : e.cause;
                    break;
                }
                case "prompt":
                {
                    var go = Trigger(e.id, root, pos, size);
                    var t = go.AddComponent<TutorialPrompt>(); t.textKey = e.text; t.requiresReceiver = e.receiver;
                    break;
                }
                default:
                    Debug.LogWarning($"[WS-GREYBOX] unknown element type '{e.type}' ({e.id})");
                    break;
            }
        }

        private static readonly Color UiCyan = new Color(0.35f, 0.78f, 1f);

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, float yaw, Color color, bool local = false, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local) { go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); }
            else { go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); }
            go.transform.localScale = size;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            go.AddComponent<StableId>().id = name;
            return go;
        }

        private static GameObject Trigger(string name, Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            go.AddComponent<StableId>().id = name;
            return go;
        }

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        private static Material MaterialFor(Color c)
        {
            string key = ColorUtility.ToHtmlStringRGB(c);
            if (MatCache.TryGetValue(key, out var cached) && cached) return cached;
            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/Greybox_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", c);
                mat.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(mat, path);
            }
            MatCache[key] = mat;
            return mat;
        }

        private static Vector3 V(float[] a, Vector3? fallback = null) => a != null && a.Length == 3 ? new Vector3(a[0], a[1], a[2]) : fallback ?? Vector3.zero;
        private static Color Hex(string h, Color fallback) => !string.IsNullOrEmpty(h) && ColorUtility.TryParseHtmlString(h, out var c) ? c : fallback;
    }

    /// <summary>Creates the shell scenes (Boot, MainMenu, Gameplay) and applies ordered Build Settings (M1-15).</summary>
    public static class SceneSetup
    {
        public const string ScenesRoot = "Assets/WildSummit/Scenes";

        [MenuItem("Wild Summit/Setup/Create Shell Scenes + Build Settings")]
        public static void CreateShellScenes()
        {
            // Boot: GameRoot with database reference (+ camera so a frame is drawn before the menu).
            // Load the database AFTER NewScene: a Single-mode scene switch can unload previously loaded assets.
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath) ?? throw new Exception("GameDatabase missing");
            var rootGo = new GameObject("GameRoot");
            var gr = rootGo.AddComponent<WildSummit.Game.GameRoot>();
            var so = new SerializedObject(gr); so.FindProperty("database").objectReferenceValue = db; so.ApplyModifiedPropertiesWithoutUndo();
            if (so.FindProperty("database").objectReferenceValue == null) throw new Exception("GameRoot.database failed to assign");
            var cam = new GameObject("BootCamera", typeof(Camera)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.16f, 0.29f);
            EditorSceneManager.SaveScene(boot, $"{ScenesRoot}/Boot.unity");

            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("MainMenu").AddComponent<WildSummit.Game.MainMenuController>();
            var mcam = new GameObject("MenuCamera", typeof(Camera)).GetComponent<Camera>();
            mcam.clearFlags = CameraClearFlags.SolidColor; mcam.backgroundColor = new Color(0.05f, 0.16f, 0.29f);
            EditorSceneManager.SaveScene(menu, $"{ScenesRoot}/MainMenu.unity");

            var gameplay = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Gameplay").AddComponent<WildSummit.Game.GameplayController>();
            EditorSceneManager.SaveScene(gameplay, $"{ScenesRoot}/Gameplay.unity");

            ApplyBuildSettings();
            Debug.Log("[WS-SCENES] Boot, MainMenu, Gameplay created; build settings applied");
        }

        public static void CreateShellScenesBatch() => BatchUtil.Run("CreateShellScenes", CreateShellScenes);

        /// <summary>Boot (0), MainMenu, Gameplay, then all level scenes in ID order.</summary>
        public static void ApplyBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var s in new[] { "Boot", "MainMenu", "Gameplay" })
            {
                string p = $"{ScenesRoot}/{s}.unity";
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            if (Directory.Exists(GreyboxGenerator.SceneFolder))
                foreach (var p in Directory.GetFiles(GreyboxGenerator.SceneFolder, "WS*.unity").OrderBy(x => x))
                    list.Add(new EditorBuildSettingsScene(p.Replace('\\', '/'), true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
