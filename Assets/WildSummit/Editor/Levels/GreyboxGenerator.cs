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
    [Serializable] public sealed class LayoutEnvironment { public bool vista; public string theme = "jungle"; public string sky = "#9CC7E8"; public string ambient = "#9FB0C2"; public string fog = ""; public float fogDensity; public float[] sunEuler = { 42, -35, 0 }; }
    /// <summary>Authored set dressing (art pass): a kit prefab placed at pos/yaw/scale, optionally with its collider.</summary>
    [Serializable] public sealed class LayoutProp { public string id; public string prefab; public float[] pos; public float yaw; public float scale = 1f; public bool collider; }
    [Serializable] public sealed class LayoutObjective { public string id; public string kind = "Reach"; public string target; public string item; public string text; }
    [Serializable] public sealed class LayoutCapture { public string name; public float[] pos; public float[] lookAt; }
    /// <summary>Intro fly-over keyframe (D-59): camera position, look-at point, time in seconds.</summary>
    [Serializable] public sealed class LayoutIntroKey { public float[] pos; public float[] look; public float time; }
    [Serializable] public sealed class LayoutIntro { public string title; public string subtitle; public LayoutIntroKey[] keys = new LayoutIntroKey[0]; }
    /// <summary>Ambient wildlife (D-61): butterflies = flattened xyz anchors; birds = flattened xyz + radius per flock.</summary>
    /// <summary>Route guide line point (D-62): k = kind of the segment that ends here (walk | jump | climb).</summary>
    [Serializable] public sealed class LayoutRoutePoint { public float[] p; public string k = "walk"; }
    [Serializable] public sealed class LayoutAmbient { public float[] butterflies = new float[0]; public float[] birds = new float[0]; }
    [Serializable] public sealed class LayoutElement
    {
        public string id; public string type;
        public float[] pos; public float[] size; public float yaw;
        public string surface; public bool climbable;
        public string cp; public bool assistOnly;
        public string item; public int count = 1; public string objective; public string token;
        public string title; public string body; public string toast; public string cause; public string text; public bool receiver;
        public int order; public string color;
        public string visual;          // art pass: sand|jungle|rock|moss|dry|cliff|soil|foliage|rail|invisible|prop:<KitPrefab> (inferred when empty)
        public float altTopFromZ;      // sand ground: local z beyond which the top turns to grass (0 = none)
        public float flow;             // water: flow speed m/s along +x (yaw 0) or +z (yaw 90); 0 = still shimmer
        public string trap;            // block: "collapse" = rotten bridge death trap (D-64)
        public float damage;           // rockfall: damage per hit (0 = component default, 35)
        public float pitch, roll;      // block: extra rotation (e.g. a broken bridge section hanging into a gorge)
        public string link;            // surge: id of the waterfall element it drives (D-64)
    }
    [Serializable] public sealed class LevelLayout
    {
        public string levelId; public int layoutVersion = 1;
        public LayoutEnvironment environment = new LayoutEnvironment();
        public LayoutObjective[] objectives = new LayoutObjective[0];
        public LayoutElement[] elements = new LayoutElement[0];
        public LayoutCapture[] captures = new LayoutCapture[0];
        public LayoutProp[] props = new LayoutProp[0];
        public LayoutIntro intro;
        public LayoutIntro outro;
        public LayoutAmbient ambient;
        public LayoutRoutePoint[] route;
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

            LevelDresser.ApplyEnvironment(layout.environment, root);
            BuildIntro(layout, root);
            var surfaces = db.surfaces.Where(s => s).ToDictionary(s => s.id, s => s);
            int count = 0;
            var blocks = new List<(LayoutElement e, Vector3 pos, Vector3 size)>();
            var blockObjects = new List<GameObject>();
            var avoid = new List<LevelDresser.Avoid>();
            foreach (var e in layout.elements)
            {
                var go = Build(e, root, surfaces, db);
                count++;
                if (e.type == "block") { blocks.Add((e, V(e.pos), V(e.size, Vector3.one))); blockObjects.Add(go); }
                else if (e.type != "prompt" && e.type != "reset" && e.type != "reach" && e.type != "waypoint" && e.type != "water" && e.type != "waterfall" && e.type != "surge" && e.type != "rockfall")
                    avoid.Add(new LevelDresser.Avoid { Pos = V(e.pos), Radius = e.type == "exit" ? 2.6f : e.type == "checkpoint" ? 1.8f : 1.5f });
            }
            // art pass (visual only; colliders/triggers above are untouched)
            string theme = string.IsNullOrEmpty(layout.environment.theme) ? "jungle" : layout.environment.theme;
            var levelBounds = LevelDresser.LevelBounds(blocks, theme);
            for (int i = 0; i < blocks.Count; i++) LevelDresser.DressBlock(blocks[i].e, blockObjects[i], blocks[i].size, theme, levelBounds);
            LevelDresser.PlaceProps(layout, root);
            if (layout.props != null) foreach (var p in layout.props) if (p.pos != null && p.pos.Length == 3) avoid.Add(new LevelDresser.Avoid { Pos = V(p.pos), Radius = 1.2f * Mathf.Max(1f, p.scale) });
            LevelDresser.BuildBackdrop(layout, root, levelBounds);
            LevelDresser.Scatter(layout, root, blocks, avoid);
            BuildAmbient(layout, root);
            BuildRoute(layout, root);
            BuildFocusRing(root);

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

        private static GameObject Build(LayoutElement e, Transform root, Dictionary<string, SurfaceDefinition> surfaces, GameDatabase db)
        {
            Vector3 pos = V(e.pos), size = V(e.size, Vector3.one);
            switch (e.type)
            {
                case "block":
                {
                    // collision volume only (exact greybox box); visuals are added by LevelDresser as children
                    surfaces.TryGetValue(e.surface ?? "surf.rock", out var surf);
                    var go = new GameObject(e.id);
                    go.transform.SetParent(root, false);
                    go.transform.position = pos;
                    go.transform.rotation = Quaternion.Euler(e.pitch, e.yaw, e.roll);
                    go.AddComponent<BoxCollider>().size = size;
                    go.AddComponent<StableId>().id = e.id;
                    if (e.climbable)
                    {
                        go.layer = LayerMask.NameToLayer(Ids.Layers.Climbable);
                        go.AddComponent<ClimbSurface>().SetSurface(surf);
                    }
                    if (e.trap == "collapse")
                    {
                        // rotten bridge (D-64): collapses after a >= 2 s warning once the player steps on it
                        var bridge = go.AddComponent<CollapsingBridge>();
                        if (!string.IsNullOrEmpty(e.toast)) bridge.warningKey = e.toast;   // e.g. cracked planks (L5)
                        var trig = new GameObject("BridgeTrigger");
                        trig.transform.SetParent(go.transform, false);
                        var tc = trig.AddComponent<BoxCollider>(); tc.isTrigger = true;
                        tc.size = new Vector3(size.x, 1.2f, size.z); tc.center = new Vector3(0f, size.y * 0.5f + 0.6f, 0f);
                        trig.AddComponent<BridgeTrigger>().bridge = bridge;
                    }
                    return go;
                }
                case "checkpoint":
                {
                    var go = Trigger(e.id, root, pos + Vector3.up * size.y * 0.5f, size);
                    var cp = go.AddComponent<CheckpointMarker>(); cp.checkpointId = e.cp; cp.assistOnly = e.assistOnly;
                    // spawn pose = feet position at the volume's base
                    go.transform.position = pos + Vector3.up * 0.05f;
                    go.GetComponent<BoxCollider>().center = Vector3.up * size.y * 0.5f;
                    go.transform.rotation = Quaternion.Euler(0, e.yaw, 0);
                    LevelDresser.AttachVisual("CheckpointFlag", go.transform, new Vector3(-size.x * 0.5f + 0.3f, 0f, 0), 0f, 1f);
                    return go;
                }
                case "pickup":
                {
                    var go = Empty(e.id, root, pos, 0f);
                    var p = go.AddComponent<PickupItem>(); p.itemId = e.item; p.count = Math.Max(1, e.count); p.objectiveStepId = e.objective;
                    string model = ItemModel(e.item);
                    if (model != null) LevelDresser.AttachVisual(model, go.transform, new Vector3(0, -0.2f, 0), 25f, 1.5f, idle: true);
                    else
                    {
                        var def = db.Item(e.item);
                        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        cube.name = "Visual"; UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
                        cube.transform.SetParent(go.transform, false); cube.transform.localScale = Vector3.one * 0.32f;
                        cube.GetComponent<Renderer>().sharedMaterial = MaterialFor(def ? def.greyboxColor : Color.white);
                        cube.AddComponent<WildSummit.Core.Art.PickupIdle>();
                    }
                    return go;
                }
                case "inspect":
                {
                    var go = Empty(e.id, root, pos, e.yaw);
                    var i = go.AddComponent<InspectTarget>(); i.titleKey = e.title; i.bodyKey = e.body; i.tokenId = e.token; i.objectiveStepId = e.objective;
                    LevelDresser.AttachVisual("Note_Paper", go.transform, new Vector3(0, -0.02f, 0), 0f, 1.2f);
                    return go;
                }
                case "reach":
                {
                    var go = Trigger(e.id, root, pos, size);
                    var r = go.AddComponent<ReachTrigger>(); r.objectiveStepId = e.objective; r.tokenId = e.token; r.toastKey = e.toast;
                    return go;
                }
                case "marker":
                {
                    var go = Empty(e.id, root, pos + Vector3.up * 1.5f, 0f);
                    var m = go.AddComponent<SignalMarker>(); m.order = e.order; m.objectiveStepId = e.objective;
                    // distinct marker per number (shape + colour + pole bands, D-61) and a light beam shown while it is the target
                    bool distinct = e.order >= 1 && e.order <= 5 && WildSummit.EditorTools.Art.ProceduralKit.LoadPrefab("SignalMarker_" + e.order) != null;
                    LevelDresser.AttachVisual(distinct ? "SignalMarker_" + e.order : "SignalBeacon", go.transform, new Vector3(0, -1.5f, 0), e.order * 47f, distinct ? 1.15f : 1f);
                    if (distinct)
                    {
                        var beam = LevelDresser.AttachVisual("MarkerBeam", go.transform, new Vector3(0, 2.4f, 0), 0f, 1f);
                        if (beam != null)
                        {
                            beam.name = "Beam";
                            var br = beam.GetComponent<MeshRenderer>();
                            br.sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.BeamMaterial(e.order);
                            br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;
                            GameObjectUtility.SetStaticEditorFlags(beam, 0);   // toggled at runtime: never static-batched
                        }
                    }
                    var trig = Trigger(e.id + "_reach", root, pos + Vector3.up * 1f, size == Vector3.one ? new Vector3(4, 2.5f, 4) : size);
                    var r = trig.AddComponent<ReachTrigger>(); r.objectiveStepId = e.objective; r.tokenId = e.token; r.toastKey = e.toast;
                    return go;
                }
                case "exit":
                {
                    var go = Trigger(e.id, root, pos, size);
                    go.AddComponent<ExitTrigger>();
                    LevelDresser.AttachVisual("ExitGate", go.transform, new Vector3(0, -size.y * 0.5f, 0), 180f, Mathf.Max(0.8f, size.x / 4f));
                    return go;
                }
                case "reset":
                {
                    var go = Trigger(e.id, root, pos, size);
                    go.AddComponent<ResetVolume>().causeKey = string.IsNullOrEmpty(e.cause) ? "fail.out_of_bounds" : e.cause;
                    return go;
                }
                case "prompt":
                {
                    var go = Trigger(e.id, root, pos, size);
                    var t = go.AddComponent<TutorialPrompt>(); t.textKey = e.text; t.requiresReceiver = e.receiver;
                    return go;
                }
                case "surge":
                {
                    // waterfall surge death trap (D-64): zone trigger + link to a waterfall built earlier in the layout
                    var go = Trigger(e.id, root, pos, size);
                    var s = go.AddComponent<SurgeHazard>();
                    s.seed = (ulong)LevelDresser.StableSeed(e.id);
                    var wfRoot = string.IsNullOrEmpty(e.link) ? null : root.Find(e.link);
                    var curtain = wfRoot != null ? wfRoot.Find("Curtain") : null;
                    if (curtain != null) { s.curtain = curtain; s.curtainFlow = curtain.GetComponent<WildSummit.Core.Art.WaterFlow>(); }
                    // sheet of water sweeping across the path while active
                    var sweepGo = new GameObject("Sweep");
                    sweepGo.transform.SetParent(go.transform, false);
                    Vector3 sp = new Vector3(pos.x, pos.y - size.y * 0.5f + 0.6f, pos.z);   // knee-high so it reads on screen
                    LevelDresser.Quad(sweepGo.transform, "Sheet", sp, new Vector2(size.x, size.z), "WaterShallow");
                    var sheet = sweepGo.transform.Find("Sheet");
                    sheet.GetComponent<MeshRenderer>().sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.WaterFallMaterial();
                    GameObjectUtility.SetStaticEditorFlags(sheet.gameObject, 0);
                    var swf = sheet.gameObject.AddComponent<WildSummit.Core.Art.WaterFlow>(); swf.velocity = new Vector2(4f, 0f); swf.tileMeters = 2f;
                    s.sweep = sweepGo;
                    return go;
                }
                case "rockfall":
                {
                    // rockfall stretch (D-60/D-66): landing-zone trigger + ground shadow, falling rocks, pebble trickle, impact dust
                    var go = Trigger(e.id, root, pos, size);
                    var r = go.AddComponent<RockfallHazard>();
                    int seed = LevelDresser.StableSeed(e.id);
                    r.seed = (ulong)(uint)seed;
                    if (e.damage > 0f) r.damage = e.damage;
                    float floorY = pos.y - size.y * 0.5f;
                    LevelDresser.Quad(go.transform, "Shadow", new Vector3(pos.x, floorY + 0.08f, pos.z), new Vector2(size.x, size.z), "WaterShallow");
                    var sh = go.transform.Find("Shadow");
                    var shr = sh.GetComponent<MeshRenderer>();
                    shr.sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.RockShadowMaterial();
                    shr.shadowCastingMode = ShadowCastingMode.Off; shr.receiveShadows = false; shr.enabled = false;
                    GameObjectUtility.SetStaticEditorFlags(sh.gameObject, 0);
                    r.shadow = shr;
                    var rocksRoot = new GameObject("Rocks").transform;
                    rocksRoot.SetParent(go.transform, false);
                    var rng = new System.Random(seed);
                    string[] kinds = { "Boulder_A", "Rock_A", "Rock_C", "Rock_B" };
                    var rockList = new List<Transform>();
                    for (int i = 0; i < 4; i++)
                    {
                        float fx = (float)(rng.NextDouble() - 0.5) * size.x * 0.6f;
                        float fz = ((i + 0.5f) / 4f - 0.5f) * size.z * 0.85f + (float)(rng.NextDouble() - 0.5) * 0.6f;
                        var rock = LevelDresser.Spawn(kinds[i], rocksRoot, new Vector3(pos.x + fx, floorY, pos.z + fz),
                            Quaternion.Euler(0f, rng.Next(360), 0f), Vector3.one * (1.3f + 0.4f * (float)rng.NextDouble()), false, true, false);
                        if (rock != null) { rock.SetActive(false); rockList.Add(rock.transform); }
                    }
                    r.rocks = rockList.ToArray();
                    r.pebbles = RockfallParticles(go.transform, "Pebbles", new Vector3(pos.x, floorY + 9f, pos.z), new Vector3(size.x * 0.8f, size.z * 0.9f, 0.2f), false);
                    r.dust = RockfallParticles(go.transform, "Dust", new Vector3(pos.x, floorY + 0.3f, pos.z), new Vector3(size.x * 0.8f, size.z * 0.8f, 0.2f), true);
                    return go;
                }
                case "waypoint":
                {
                    // guide-arrow route point (D-59); size.x = reach radius when given
                    var go = Empty(e.id, root, pos, 0f);
                    var w = go.AddComponent<GuideWaypoint>(); w.order = e.order; w.objectiveStepId = e.objective;
                    if (e.size != null && e.size.Length == 3 && e.size[0] > 0f) w.radius = e.size[0];
                    return go;
                }
                case "waterfall":
                {
                    // falling water curtain (D-63): pos = top centre, size.x = width, size.y = drop height; yaw turns the face
                    var go = Empty(e.id, root, pos, e.yaw);
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = "Curtain";
                    UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.transform.SetParent(go.transform, false);
                    q.transform.localPosition = new Vector3(0f, -size.y * 0.5f, 0f);
                    q.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // texture U runs vertically: streaks fall
                    q.transform.localScale = new Vector3(size.y, size.x, 1f);
                    var qr = q.GetComponent<MeshRenderer>();
                    qr.sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.WaterFallMaterial();
                    qr.shadowCastingMode = ShadowCastingMode.Off;
                    var wf = q.AddComponent<WildSummit.Core.Art.WaterFlow>();
                    wf.velocity = new Vector2(-(Mathf.Abs(e.flow) > 0.01f ? e.flow : 3.2f), 0f); wf.tileMeters = 2.5f;
                    bool sideways = Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0f, e.yaw)) - 90f) < 1f;
                    Vector3 basePos = pos + Vector3.down * size.y + Vector3.up * 0.05f;
                    LevelDresser.Quad(go.transform, "Splash", basePos, sideways ? new Vector2(1.8f, size.x + 1.4f) : new Vector2(size.x + 1.4f, 1.8f), "Foam");
                    return go;
                }
                case "water":
                {
                    // visual water surface only (no collider): pos = surface centre, size = x/z extent; scrolling streaks (D-61)
                    var go = Empty(e.id, root, pos, 0f);
                    LevelDresser.Quad(go.transform, "Surface", pos, new Vector2(size.x, size.z), "WaterShallow");
                    var surf = go.transform.Find("Surface");
                    surf.GetComponent<MeshRenderer>().sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.WaterFlowMaterial();
                    GameObjectUtility.SetStaticEditorFlags(surf.gameObject, 0);   // material offset animates
                    var wf = surf.gameObject.AddComponent<WildSummit.Core.Art.WaterFlow>();
                    float speed = Mathf.Abs(e.flow) > 0.001f ? e.flow : 0.06f;
                    wf.velocity = Mathf.Abs(e.yaw - 90f) < 1f ? new Vector2(0f, speed) : new Vector2(speed, 0f);
                    if (Mathf.Abs(e.flow) > 0.001f)
                    {
                        bool alongX = Mathf.Abs(e.yaw - 90f) >= 1f;
                        foreach (float side in new[] { -1f, 1f })   // foam lines on both banks of a flowing stream
                        {
                            Vector3 fp = alongX ? pos + new Vector3(0, 0.01f, side * (size.z * 0.5f - 0.18f)) : pos + new Vector3(side * (size.x * 0.5f - 0.18f), 0.01f, 0);
                            LevelDresser.Quad(go.transform, "Foam", fp, alongX ? new Vector2(size.x, 0.35f) : new Vector2(0.35f, size.z), "Foam");
                        }
                    }
                    return go;
                }
                default:
                    Debug.LogWarning($"[WS-GREYBOX] unknown element type '{e.type}' ({e.id})");
                    return null;
            }
        }

        // ------------------------------------------------------------------ route guide line + focus ring (D-62)
        private static void BuildFocusRing(Transform root)
        {
            var go = new GameObject("FocusRing");
            go.transform.SetParent(root, false);
            var fr = go.AddComponent<WildSummit.Core.Art.FocusRing>();
            var ring = LevelDresser.Spawn("FocusRing", go.transform, Vector3.zero, Quaternion.identity, Vector3.one, false, false, isStatic: false);
            var ptr = LevelDresser.Spawn("FocusPointer", go.transform, Vector3.up * 1.25f, Quaternion.identity, Vector3.one, false, false, isStatic: false);
            fr.ring = ring != null ? ring.transform : null;
            fr.pointer = ptr != null ? ptr.transform : null;
            go.SetActive(false);
        }

        /// <summary>
        /// Rockfall particles (D-60): pebble trickle (looping, falls under gravity) or an impact dust burst.
        /// The system is rotated so its local +Z points up; <paramref name="box"/> is (world x, world z, thickness).
        /// </summary>
        private static ParticleSystem RockfallParticles(Transform parent, string name, Vector3 worldPos, Vector3 box, bool dust)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(-90f, 0f, 0f));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            var shape = ps.shape;
            shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            if (dust)
            {
                main.loop = false; main.duration = 0.6f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
                main.startColor = new Color(0.66f, 0.58f, 0.47f, 0.8f);
                main.gravityModifier = -0.04f;
                main.maxParticles = 40;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
                shape.randomDirectionAmount = 0.5f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var sol = ps.sizeOverLifetime; sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));
            }
            else
            {
                main.loop = true; main.duration = 1f;
                main.startLifetime = 1.4f;                       // 9 m fall under gravity reaches the path
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
                main.startColor = new Color(0.3f, 0.27f, 0.23f, 1f);
                main.gravityModifier = 1f;
                main.maxParticles = 90;
                em.rateOverTime = 34f;
            }
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.DustMaterial();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            return ps;
        }

        private static void BuildRoute(LevelLayout layout, Transform root)
        {
            var pts = layout.route;
            if (pts == null || pts.Length < 2) return;
            Physics.SyncTransforms();
            int mask = ~0; int player = LayerMask.NameToLayer(Ids.Layers.Player); if (player >= 0) mask &= ~(1 << player); mask &= ~(1 << 2);
            var samples = new List<Vector3>(); var normals = new List<Vector3>(); var kinds = new List<string>();
            Vector3 Snap(Vector3 q)
            {
                if (Physics.Raycast(q + Vector3.up * 0.9f, Vector3.down, out var hit, 2.6f, mask, QueryTriggerInteraction.Ignore)) return new Vector3(q.x, hit.point.y + 0.04f, q.z);
                return q + Vector3.up * 0.04f;
            }
            Vector3 first = V(pts[0].p);
            samples.Add(Snap(first)); normals.Add(Vector3.up); kinds.Add(pts[1].k ?? "walk");
            Vector3 wallN = Vector3.back;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = V(pts[i - 1].p), b = V(pts[i].p);
                string k = string.IsNullOrEmpty(pts[i].k) ? "walk" : pts[i].k;
                float len = Vector3.Distance(a, b);
                if (k == "climb")
                {
                    if (pts[i - 1].k != "climb")
                    {
                        Vector3 prev = samples.Count >= 2 ? samples[samples.Count - 2] : a - Vector3.forward;
                        Vector3 d = Vector3.ProjectOnPlane(a - prev, Vector3.up);
                        wallN = d.sqrMagnitude > 1e-4f ? -d.normalized : Vector3.back;
                    }
                    int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.4f));
                    for (int s = 1; s <= n; s++) { samples.Add(Vector3.Lerp(a, b, s / (float)n) + wallN * 0.06f); normals.Add(wallN); kinds.Add(k); }
                }
                else if (k == "jump")
                {
                    float h = 0.7f + Mathf.Max(0f, b.y - a.y) * 0.6f;
                    const int n = 12;
                    for (int s = 1; s <= n; s++)
                    {
                        float t = s / (float)n;
                        samples.Add(Vector3.Lerp(a, b, t) + Vector3.up * (4f * h * t * (1f - t) + 0.05f)); normals.Add(Vector3.up); kinds.Add(k);
                    }
                }
                else
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f));
                    for (int s = 1; s <= n; s++) { samples.Add(Snap(Vector3.Lerp(a, b, s / (float)n))); normals.Add(Vector3.up); kinds.Add("walk"); }
                }
            }
            var dist = new float[samples.Count];
            for (int i = 1; i < samples.Count; i++) dist[i] = dist[i - 1] + Vector3.Distance(samples[i - 1], samples[i]);

            var go = new GameObject("RouteLine");
            go.transform.SetParent(root, false);
            var line = go.AddComponent<RouteLine>();
            var chunks = new List<GameObject>(); var c0 = new List<float>(); var c1 = new List<float>();
            int start = 0;
            for (int i = 1; i < samples.Count; i++)
            {
                bool split = i == samples.Count - 1 || kinds[i + 1] != kinds[i] || dist[i] - dist[start] >= 8f;
                if (!split) continue;
                chunks.Add(RibbonChunk(go.transform, $"Route_{chunks.Count:000}_{kinds[i]}", samples, normals, dist, start, i, kinds[i], line.tileMeters));
                c0.Add(dist[start]); c1.Add(dist[i]);
                start = i;
            }
            line.samples = samples.ToArray(); line.distances = dist;
            line.chunks = chunks.ToArray(); line.chunkStart = c0.ToArray(); line.chunkEnd = c1.ToArray();
        }

        private static GameObject RibbonChunk(Transform parent, string name, List<Vector3> s, List<Vector3> n, float[] dist, int from, int to, string kind, float tile)
        {
            float half = kind == "climb" ? 0.23f : 0.3f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var nrm = new List<Vector3>(); var tris = new List<int>();
            for (int i = from; i <= to; i++)
            {
                Vector3 prev = s[Mathf.Max(i - 1, from)], next = s[Mathf.Min(i + 1, to)];
                Vector3 tan = (next - prev); if (tan.sqrMagnitude < 1e-6f) tan = Vector3.forward; tan.Normalize();
                Vector3 nn = kind == "climb" ? n[Mathf.Min(i + 1, to)] : n[i];
                Vector3 side = Vector3.Cross(nn, tan); if (side.sqrMagnitude < 1e-6f) side = Vector3.right; side = side.normalized * half;
                verts.Add(s[i] - side); verts.Add(s[i] + side);
                float u = dist[i] / tile; uvs.Add(new Vector2(u, 0f)); uvs.Add(new Vector2(u, 1f));
                nrm.Add(nn); nrm.Add(nn);
                if (i > from) { int b = verts.Count - 4; tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetNormals(nrm); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = WildSummit.EditorTools.Art.ProceduralKit.RouteMaterial(kind == "climb" ? "Climb" : kind == "jump" ? "Jump" : "Walk");
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go;
        }

        private static void BuildAmbient(LevelLayout layout, Transform root)
        {
            var a = layout.ambient;
            if (a == null || ((a.butterflies == null || a.butterflies.Length < 3) && (a.birds == null || a.birds.Length < 4))) return;
            var go = new GameObject("AmbientLife");
            go.transform.SetParent(root, false);
            var life = go.AddComponent<WildSummit.Core.Art.AmbientLife>();
            var bf = new List<Vector3>();
            for (int i = 0; a.butterflies != null && i + 2 < a.butterflies.Length; i += 3) bf.Add(new Vector3(a.butterflies[i], a.butterflies[i + 1], a.butterflies[i + 2]));
            life.butterflyAnchors = bf.ToArray();
            var flocks = new List<Vector4>();
            for (int i = 0; a.birds != null && i + 3 < a.birds.Length; i += 4) flocks.Add(new Vector4(a.birds[i], a.birds[i + 1], a.birds[i + 2], a.birds[i + 3]));
            life.birdFlocks = flocks.ToArray();
            life.butterflyMaterials = WildSummit.EditorTools.Art.ProceduralKit.MaterialsFor(new[] { "FlowerYellow", "FlagOrange", "CyanCloth", "Paper", "Mk4" });
            life.birdMaterial = WildSummit.EditorTools.Art.ProceduralKit.MaterialFor("WoodDark");
        }

        private static void BuildIntro(LevelLayout layout, Transform root)
        {
            BuildCamPath(layout.intro, root, "LevelIntro", false);
            BuildCamPath(layout.outro, root, "LevelOutro", true);
        }

        private static void BuildCamPath(LayoutIntro data, Transform root, string name, bool outro)
        {
            var keys = data?.keys;
            if (keys == null || keys.Length < 2) return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var intro = go.AddComponent<LevelIntro>();
            intro.positions = keys.Select(k => V(k.pos)).ToArray();
            intro.lookAts = keys.Select(k => V(k.look)).ToArray();
            intro.times = keys.Select(k => k.time).ToArray();
            intro.titleKey = data.title;
            intro.subtitleKey = data.subtitle;
            intro.isOutro = outro;
        }

        private static string ItemModel(string itemId)
        {
            switch (itemId)
            {
                case "item.food": return "Item_Food";
                case "item.bandage": return "Item_Bandage";
                case "tool.receiver": return "Item_Receiver";
                case "item.anchor": return "Item_Anchor";
                default: return null;
            }
        }

        private static GameObject Empty(string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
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
