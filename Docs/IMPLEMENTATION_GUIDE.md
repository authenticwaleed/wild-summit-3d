# Wild Summit 3D — Implementation Guide (for the dev agent)

Status: ACTIVE · Created 2026-11-30 · Covers M0–M6 · Companion: `Docs/PLAN.md` (phase checklists + traceability)

This guide condenses the v2 master specification, `levels.json`, the development kit (local agent instructions, execution guide, rules, tools, templates) and the concept references into concrete engineering instructions. It is **derived** material: if it ever disagrees with the sources ranked above it in §1, the sources win and this guide must be corrected.

---

## 0. Session start protocol

1. Read the local agent instructions, then the current milestone section of `Docs/PLAN.md` and `Docs/PROGRESS.md`.
2. Read only the sections of this guide the task needs (TOC below). Don't load all 100 levels or the images into context without a reason.
3. Check `Docs/DECISIONS.md` for approved deviations and for open decisions that touch the task. Also review the rest of the persistent set required by dev guide §2: `KNOWN_ISSUES.md`, `TEST_REPORT.md`, `LEVEL_QA.md`, `BUILD_REPORT.md`, `RELEASE_CHECKLIST.md`, `ASSET_REGISTER.csv`. Read at least their status headers, and read in full whatever touches the task.
4. Before editing: `git status`. Before any batch command: make sure no interactive Editor has this project open (one Editor per project).
5. After compaction or in a new session, repeat steps 1–3. Never rely on remembered test results: re-run them or cite logged evidence.

**Provenance marker:** in this guide, a value marked **†** is a developer starting default that is *not* in the spec. It exists so the work can start; tune it from evidence, and record any change in DECISIONS.md. Unmarked numbers in §6 come from the master spec.

**TOC:** §1 Sources · §2 Rules · §3 Environment & commands · §4 Repo layout · §5 Architecture · §6 Gameplay systems · §7 Level data pipeline · §8 Level authoring · §9 Art & assets · §10 Testing · §11 Android build & release · §12 Git & security · §13 Reporting · §14 Conflicts & open decisions · §15 IDs & naming · App. A Mechanic introduction map · App. B Canonical entry state

---

## 1. Sources of truth and precedence

| Rank | Source | Governs |
|---|---|---|
| 1 | v2 master specification (v2.0, 28 Nov 2026; local design input kept outside Git, with its PDF copy) + `Docs/WildSummit/levels.json` (schema_version 2, 100 rows) | Product, gameplay, story, tuning numbers, catalog, quest matrix. §18–24 refine §1–17; §23 resolves visual conflicts. |
| 2 | Execution guide (local, kept outside Git; cited as "dev guide §n") | Execution process, gates, tooling. It does not add gameplay: where it seems to (full-body animation list, "rope"), v2 governs and the conflict is logged (§14). |
| 3 | Local agent instructions and rules (kept outside Git) | Persistent working rules. |
| 4 | `Docs/DECISIONS.md` + `Docs/MONETIZATION_GUIDE.md` | Owner-approved clarifications and deviations. The monetization guide (owner requirement 2026-11-30) governs ads and supersedes the v2 "no ads" statements. |
| 5 | This guide + `Docs/PLAN.md` | Derived engineering plan. |
| 6 | `Wild_Summit_3D_Game_Development_Specification_v2.pdf` | Human review copy: same text as the MD plus a 4-page visual appendix whose captions repeat §23. |
| 7 | Concept boards, character renders, icon PNGs | Illustrative only. Never requirements, meshes, licenses, or store screenshots. |

Verified on 2026-11-30: the MD catalog and `levels.json` match on all 100 rows, field by field. `finish(N) == start(N+1)` holds for all 99 links (case-insensitive). `tools/validate_levels.py` → PASS (exit 0). The handoff copies of the master MD, levels.json, PDF and execution guide are byte-identical to the kit copies. **v1.0 and the 60-level proposal are never requirements.**

---

## 2. Non-negotiable operating rules

- **Inspect before changing.** Preserve user work, `.meta` GUIDs and ProjectSettings. Use idempotent generators.
- **Editor version:** Unity **6000.3.29f1** only. **Never open this project with 6000.6.11f1** (it is also installed); that would upgrade the project. Never silently upgrade the editor or packages.
- **Ask first:** paid assets or services, package upgrades, installing external code or tools (Unity MCP, git-lfs, Blender, Homebrew, asset packs), external uploads, destructive changes, credentials and signing, publishing, scope changes, git commits and pushes.
- **Don't ask routine questions** when a safe default exists (master §16). Apply the documented default from §14 and record it.
- **Evidence or it didn't happen.** Report exact commands, exit codes, log paths, test XML, BuildReports, and device model plus Android version. Never fabricate tests, screenshots, performance numbers or tester feedback.
- **Status vocabulary (mandatory everywhere: PLAN, PROGRESS, LEVEL_QA, reports):** VERIFIED · IMPLEMENTED BUT UNVERIFIED · IN PROGRESS · BLOCKED · NOT STARTED. "Done" (VERIFIED) means compile + the applicable tests + a gameplay check, plus art, performance and docs where applicable.
- **Gates:** when a gate fails, stop expanding scope and fix or document the blocker. **Stop after M1 for owner approval.** Don't build more levels until L1–3 are genuinely enjoyable.
- **Scope honesty:** keep release scope distinct from planned scope (master §22). PLAN.md tracks planned scope; RELEASE_CHECKLIST.md tracks only what is built and verified. Never advertise missing chapters.
- **Not interchangeable:** static data validation is not gameplay validation, a PNG is not a mesh, and an editor run is not a device run.
- **Error protocol:** capture the exact error → reproduce → check official docs → make the smallest fix → compile → run regression → document. After about 3 failed attempts on the same error, stop making speculative edits and report.
- **Originality:** original assets only. No PEAK (or any other game's) characters, uniforms, island layout, icons, UI, music, animations, logos or compositions. No real-world disaster-safety claims.
- **Privacy:** no accounts, analytics, IAP, location, microphone, network requirement or cloud dependency. **Exception (owner decision D-37, 2026-11-30): Google AdMob ads** per `Docs/MONETIZATION_GUIDE.md`, with UMP consent, never during gameplay, never blocking offline play, never required to progress (D-39), and no coins/shop/cosmetics (D-40). No other ad or analytics SDKs.

---

## 3. Verified environment (read-only scan, 2026-11-30) and canonical commands

| Item | Finding |
|---|---|
| Machine | macOS 27.2.1 arm64 · Apple M2 Pro (12 CPU cores, 19-core GPU, Metal 4) · 32 GB RAM · 249 GB free |
| Unity Hub | `/Applications/Unity Hub.app` |
| **Unity 6000.3.29f1** (required) | `/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity`. Modules: AndroidPlayer, iOSSupport (no Mac Standalone module; not needed) |
| Android toolchain (bundled) | SDK platforms android-34/35/36/37.0 · build-tools 36.0.0 · NDK 27.2.12479018 (r27c) · OpenJDK Temurin 17.0.21 · adb 1.0.41 (platform-tools 37.0.1) · cmdline-tools · cmake |
| Other editor | 6000.6.11f1 (Mac/WebGL only): **do not use** |
| `~/.unity/bin/Unity` | x86_64 CLI binary, not the Editor. Don't use it for builds |
| License | `~/Library/Unity/licenses/UnityEntitlementLicense.xml` exists (contents not read). Validity is confirmed only by a batch run |
| URP template | `…/Resources/PackageManager/ProjectTemplates/com.unity.template.3d-cross-platform-17.0.14.tgz` = **"3D URP"** (deps: URP, Input System, Test Framework, Timeline, uGUI, AI Navigation, Visual Scripting, Collab Proxy) |
| Tools present | git 2.54.0 · gh 2.105.0 · python3 3.9.6 · node 26.13.1 · uv 0.13.9 |
| Installed in M0 | **git-lfs 3.8.1** (`~/.local/bin`, per-repo LFS) · **MCP for Unity v10.3.0** (Unity package + `mcpforunityserver==10.3.0` via uvx; MCP client entry `UnityMCP`) |
| Missing | Blender, Homebrew. System `java` is not on PATH (use Unity's bundled JDK). ANDROID_HOME, JAVA_HOME and UNITY_PATH are unset |
| MCP servers | **UnityMCP** (verified live 2026-11-30) plus unrelated cloud connectors |
| Android device | **None connected** (2026-11-30): device gates BLOCKED (KI-001) |
| Repo | `wild-summit-3d/`: branch `main`, 1 commit ("Initial commit"), clean, origin `git@github.com:authenticwaleed/wild-summit-3d.git`; tracks README.md and .gitignore (GitHub Unity template) |

```bash
# ---- canonical variables (macOS) ----
export UNITY_PATH="/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity"
export PROJ="/Users/waleed/workspace/GAMES/Wild_Summit_3D_Game/wild-summit-3d"
export ANDROID_PLAYER="/Applications/Unity/Hub/Editor/6000.3.29f1/PlaybackEngines/AndroidPlayer"
export ADB="$ANDROID_PLAYER/SDK/platform-tools/adb"
mkdir -p "$PROJ/Logs" "$PROJ/TestResults"

# Import/compile check (no interactive Editor open on this project)
"$UNITY_PATH" -batchmode -nographics -quit -projectPath "$PROJ" -buildTarget Android \
  -logFile "$PROJ/Logs/batch-compile.log"; echo "exit=$?"
grep -nE "error CS|Scripts have compiler errors|Compilation failed" "$PROJ/Logs/batch-compile.log"

# Editor automation entry points (implemented in M0/M1; names are the contract)
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -executeMethod WildSummit.EditorTools.Data.LevelCatalogImporter.ImportBatch     -logFile "$PROJ/Logs/import-levels.log"
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -executeMethod WildSummit.EditorTools.Validation.ContentValidator.ValidateBatch  -logFile "$PROJ/Logs/validate.log"
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -executeMethod WildSummit.EditorTools.Levels.GreyboxGenerator.GenerateBatch    -logFile "$PROJ/Logs/greybox.log"
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -executeMethod WildSummit.EditorTools.QA.RouteCapture.CaptureBatch             -logFile "$PROJ/Logs/capture.log"   # needs graphics: no -nographics
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -buildTarget Android -executeMethod WildSummit.EditorTools.Build.AndroidBuild.BuildDebugApk -logFile "$PROJ/Logs/build-debug.log"

# Tests (never pass -quit together with -runTests)
UNITY_PATH="$UNITY_PATH" bash tools/run_unity_tests.sh EditMode   # → TestResults/EditMode.xml + .log
UNITY_PATH="$UNITY_PATH" bash tools/run_unity_tests.sh PlayMode

# Data
python3 tools/validate_levels.py

# Device
"$ADB" devices -l
"$ADB" install -r "$PROJ/Builds/Android/WildSummit-debug.apk"
"$ADB" shell monkey -p com.yourstudio.wildsummit -c android.intent.category.LAUNCHER 1
"$ADB" logcat -v time -s Unity AndroidRuntime
```

**Unity MCP (installed in M0, D-01):**
- MCP for Unity v10.3.0, stdio transport. The MCP client entry `UnityMCP` is configured locally on the dev machine (not in Git).
- It needs the **interactive** Editor open on this project. The bridge is disabled in batch mode, so batch commands and MCP can't run at the same time: one Editor per project.
- Use it for inspection and editor operations: scene hierarchy, console, GameObjects, tests, screenshots.
- **Never** call `generate_image`, `generate_model` or `generate_audio`, nor anything that uploads or uses paid services, without owner approval.
- `execute_code` runs arbitrary C# inside the Editor: prefer versioned editor scripts so the work stays reproducible.
- Auto-register is disabled (`MCPForUnity.AutoRegisterEnabled=false`) so the package can't rewrite the pinned, telemetry-off config.

Batch rules: every `-executeMethod` entry wraps its work in try/catch and calls `EditorApplication.Exit(0|1)`, so exit codes mean something. Check the log for `error CS` even when the exit code is 0. Verify any command-line flag not shown above (e.g. `-cloneFromTemplate`) against the 6000.3 manual before using it.

---

## 4. Repository layout (target after M0)

```
wild-summit-3d/                         git root = Unity project root
├─ (local only, excluded from Git) agent instructions, execution guide, agent rules, MCP config, v2 spec MD/PDF
├─ README.md                             exact setup + controls (master §10)
├─ .gitignore, .gitattributes            + keystores, .DS_Store, TestResults, .vscode; LFS for binaries
├─ tools/                                validate_levels.py, check_environment.py, run_unity_tests.sh (+ future helpers)
├─ Docs/
│  ├─ IMPLEMENTATION_GUIDE.md, PLAN.md
│  ├─ PROGRESS.md, DECISIONS.md, KNOWN_ISSUES.md, TEST_REPORT.md, LEVEL_QA.md, BUILD_REPORT.md,
│  │  RELEASE_CHECKLIST.md, ENVIRONMENT_REPORT.md, ARCHITECTURE.md, THIRD_PARTY_NOTICES.md, ASSET_REGISTER.csv
│  ├─ ASSET_KITS.md
│  ├─ QA/Captures/                       route screenshots used as LEVEL_QA evidence
│  └─ WildSummit/                        master MD, levels.json, PDF, README, references/ (+ references/extra/)
├─ Assets/WildSummit/
│  ├─ Scenes/        Boot, MainMenu, Gameplay, Levels/WS###_Name, Sandbox/ (not in build)
│  ├─ Scripts/       Core, Persistence, Inventory, Progression, Climbing, Player, Hazards, Audio, Narrative, UI, Game
│  ├─ Data/          Generated/Levels (importer output) · Authored/{Levels,Layouts,Routes,Items,Surfaces,Hazards,Chapters,Tuning,Audio,Strings}
│  ├─ Prefabs/       Player, Greybox, Climbing, Hazards, Pickups, Interactables, Checkpoints, UI, Kits/<Region>
│  ├─ Art/           Materials, Meshes, Textures, UI, VFX, Shaders
│  ├─ Audio/         Music, SFX, Mixers
│  ├─ Tests/         EditMode, PlayMode
│  └─ Editor/        Data (importer), Validation, Levels (generator), Build, QA (capture), Preflight
├─ Packages/, ProjectSettings/           created by Unity, committed
└─ (ignored) Library/ Temp/ Logs/ obj/ Builds/ TestResults/ UserSettings/
```

This follows the master §10 layout. The added script folders (Narrative, Game) are the justified extras: narrative delivery, plus a composition root that is allowed to depend on every module.

---

## 5. Architecture

### 5.1 Assemblies (asmdef) and ownership

| Assembly | Owns | References |
|---|---|---|
| `WildSummit.Core` | Stable IDs, **GameState and scene transitions** (the SceneFlow implementation, per master §10), typed event channels, service interfaces (`IClock`, `IRandomSource`, `ISaveStorage`, `IPlayerInput`, `ILocalizer`), ScriptableObject definitions, seeded PRNG | Unity only |
| `WildSummit.Persistence` | **Versioned save snapshots** (per master §10): schema-versioned DTOs incl. the checkpoint snapshot format, JSON serialization, atomic file storage, migrations, settings store | Core |
| `WildSummit.Inventory` | Supply slots and stacks, tools, quest pouch, item-use routing | Core |
| `WildSummit.Progression` | Objectives, quest flags and quest-item state machines, unlocks, records (times, falls, tokens, badges), canonical entry snapshot, replay isolation | Core, Inventory |
| `WildSummit.Climbing` | Grab queries, surface types, climb motor, mantle validation, anchor sockets and rest points | Core |
| `WildSummit.Player` | CharacterController motor and state machine, FP camera, vitals (health/stamina/energy/temperature), input adapters (keyboard/mouse, touch router) | Core, Climbing, Unity.InputSystem |
| `WildSummit.Hazards` | Hazard state machines, seeded schedules, telegraphs, forecast service, pools, reset volumes | Core |
| `WildSummit.Audio` | Mixer control, AudioCatalog, surface footsteps, cue playback, interruption handling | Core |
| `WildSummit.Narrative` | Radio messages, subtitles, intro/outro sequences (Timeline), story flags | Core, Audio |
| `WildSummit.UI` | HUD, menus, touch widgets, safe area, settings screens. It subscribes to events/read models and sends commands | Core + read-model interfaces of the gameplay modules |
| `WildSummit.Game` (D-35) | Composition root only: `GameRoot` (Boot scene) and `LevelRuntime`, which wires a loaded level by asking each module to capture/restore its state into the Persistence snapshot format. It owns no rules of its own: GameState and scene transitions stay in Core, snapshots in Persistence | all runtime |
| `WildSummit.EditorTools` | Importer, validators, greybox generator, route capture, build pipeline, release preflight (Editor platform only) | all runtime + UnityEditor |
| `WildSummit.Tests.EditMode` / `.PlayMode` | Tests | as needed + test runner |

**Rules**
- Runtime never references editor code. UI never mutates gameplay state directly; it calls command interfaces (e.g. `IInventoryCommands.Use(slotIndex)`).
- ScriptableObjects are read-only at runtime. Runtime state lives in plain C# objects built from definitions ("runtime state must not mutate shared assets").
- There is one composition root (`GameRoot`, DontDestroyOnLoad, in Boot). It builds services and passes them to scenes. No other singletons.
- Use interfaces for input, clock, save storage and randomness, so systems can be tested without devices.
- No per-frame allocations: use `Physics.*NonAlloc` queries, cached buffers, no LINQ in Update, and pooled VFX/debris (`UnityEngine.Pool.ObjectPool<T>`).
- Subscribe in `OnEnable`, unsubscribe in `OnDisable` (no event leaks).
- Unity 6 API notes: `FindAnyObjectByType`/`FindFirstObjectByType` replace `FindObjectOfType`; `Rigidbody.linearVelocity` replaces `velocity`; use `NamedBuildTarget` in PlayerSettings APIs. Use `[FormerlySerializedAs]` when renaming serialized fields.

### 5.2 Scene architecture

- `Boot.unity` (build index 0) holds GameRoot and its services, loads settings and the save, then goes to MainMenu.
- `MainMenu.unity`.
- `Gameplay.unity` is the persistent gameplay shell: player rig, HUD/touch canvas, EventSystem, pause/results/fail UI, LevelRuntime host.
- `Levels/WS###_Name.unity` holds the level content: geometry, `StableId` objects, lighting/fog/skybox, baked lightmaps. It is loaded **additively** and set as the active scene (`SceneManager.SetActiveScene`) so its RenderSettings apply, then unloaded on transition. This satisfies "load only current level and shared assets; unload on transition."
- `Sandbox/*.unity` holds climbing and hazard test beds. They are not in the build.

Flow: MainMenu → loading overlay → Gameplay (single) + level (additive) → `LevelRuntime.Begin(entrySnapshot)` → play → results → unload the level → load the successor additively (the Gameplay shell persists).

### 5.3 Game states and pause

`Booting, MainMenu, Loading, Playing, Paused, Cutscene, LevelComplete, Failed, ChapterResults, CampaignEnding`.

Pause does four things: `Time.timeScale = 0`, pauses `IClock`, clears all input, and pauses gameplay audio (UI audio stays active). All gameplay timers run on `IClock`, so they freeze while paused.

Android back maps to Playing ⇄ Paused; in menus it goes to the previous screen; on MainMenu it asks for exit confirmation. Unity reports Android back as the Escape key; verify this on device.

---

## 6. Gameplay systems specification

All numbers are **initial tuning targets** stored in ScriptableObjects. Tune them from evidence and log the changes in DECISIONS.md. **† = developer default, not in the spec** (see §0). Section headings cite where the *requirement* comes from, not where each number comes from.

### 6.1 Player motor (master §5–6)

| PlayerTuning | Value | Derived / note |
|---|---|---|
| Walk | 3.5 m/s | |
| Sprint (optional, D-09) | 5 m/s, drains 5 stamina/s | |
| Climb | 1.8 m/s | |
| Jump height | 1.0 m | v₀ = √(2·18·1) = 6 m/s; airtime 0.67 s; jump distance ≈ 2.3 m walking, ≈ 3.3 m sprinting |
| Gravity | −18 m/s² | |
| CharacterController † | height 1.8, radius 0.3, skin 0.03, step 0.3, slope limit 45°, eye height 1.6 | starting values |
| Camera | first person, **no roll** (spec); pitch clamp ±80° † | reduced motion disables bob, sway and shake |

States: **Grounded, Airborne, Climbing, Mantling, Incapacitated, Respawning**, with an explicit transition table and no implicit state flags. Use a CharacterController for the player; use Rigidbody only for dynamic objects (debris, counterweights), never as competing player motion.

Fall damage (spec: "based on landing speed with safe threshold and capped damage"): landing speed below `safeSpeed` (8 m/s †, roughly a 1.8 m drop) does no damage; above it, `damage = min(cap, (v − safe)·k)` with k = 6 † and cap = 60 † (cap reached at about 9 m). Reset volumes (sea, river, crevasse, lava, out of bounds) bypass damage: fade, respawn, count one fall. Levels with the `safeLevel` flag (WS001) apply no damage at all.

### 6.2 Climbing (master §5, dev guide §10)

Spec requirements: 1.5 m reach, surface layer mask, slope checks, obstruction raycasts, cooldown, bounded velocity, safe ledge transitions, auto mantle with collision-tested capsule clearance, no grabbing through walls, no infinite stamina, no teleport exploit. The concrete thresholds below are † defaults.

**Grab query** (one press or one hold-start):
1. Cooldown has elapsed (0.3 s †) and stamina ≥ `minGrabStamina` (10 †).
2. `SphereCast` (r = 0.12 m †) from the camera along the view direction, max distance **1.5 m** (reach), mask = Climbable plus all blocking layers. **Accept only if the first hit is on the `Climbable` layer.** This makes grabbing through walls impossible.
3. Slope check: the angle between the normal and world up is within [55°, 125°] † (walls to mild overhangs; per-surface override allowed).
4. Fit check: `CheckCapsule` at the attach pose (`hit.point + normal·(radius+0.05)`) must be clear.
5. Attach smoothly within 0.15 s. Reject if the required offset is larger than reach (anti-teleport).

**On-wall movement:** map the stick to the surface tangent basis (up = world up projected onto the surface plane, right = cross(normal, up)), at 1.8 m/s × the surface factor. Probe ahead each frame for continuous Climbable surface. If none is found, block that direction (no climbing into air). Moving up into a top edge triggers the mantle check. Velocity is clamped.

**Mantle (auto, validated):** probe down from above the edge for a walkable top no more than 1.2 m † above the hands, then check standing-capsule clearance. If clear, enter Mantling: an up-then-forward curve over about 0.6 s † with input locked and no fall damage, ending in Grounded. If not clear (e.g. a low ceiling), show "no room" feedback and stay climbing. Ground-to-ledge mantle is also allowed when facing a ledge top ≤ 1.2 m and pressing grab or jump.

**Release:** in hold mode, release the button; in toggle mode, tap again. Stamina reaching 0 forces a release into Airborne with a 0.5 m/s † push-off. Re-grabbing in mid-air is allowed after the cooldown; this is how spaced holds are traversed.

**Surface types** (`SurfaceDefinition` SO; stamina-drain multiplier, all values †): rock ×1.0 · moss/wet ×1.5 ("reduced grip") · ice ×1.75 · basalt ×1.5 · metal ×1.0 · wood ×1.0 · ladder ×0.75 (vertical only). An optional idle slip is available per surface and is **off by default** (D-27).

**Exploit guards:** drain also applies while hanging still (no infinite stamina), attach/mantle validation (no teleports), bounded velocities, no camera roll.

**Level metrics** (all †; derived from spec speeds and stamina; validate in M1): rock ≤ 12 m vertical between rests (about 6.7 s, 53 % stamina) · moss/wet ≤ 7 m · hold spacing easy ≤ 1.2 m, hard 1.2–1.5 m, > 1.5 m means release-and-regrab (late chapters only) · mantle ledges ≤ 1.2 m above the hands · safe drops ≤ 1.8 m · walking gaps ≤ 1.8 m, sprint gaps ≤ 2.8 m.

### 6.3 Vitals (master §6)

| Vital | Rules |
|---|---|
| Stamina 100 | Climb drain 8/s × surface × modifiers (also while hanging †). Sprint drain 5/s. Recovery 12/s when grounded and not sprinting ("safe grounded recovery"), or resting at an anchor † (0.5 s † delay). Warning at ≤ 25 % † (HUD pulse, audio, optional vibration). At 0, release grip safely. |
| Health 100 | Fall and hazard damage, bandage +30. Zero → Incapacitated → fail flow (§6.9). |
| Energy 100 (D-05) | Spec: optional simple meter **after chapter 1**, slow drain, food +25. Toggled per chapter in data. **Owner decision 2026-11-30: ON from L2** (off in the L1 tutorial). Drain about 0.15/s † (~11 min from full to empty). Bounded effect: below 25, stamina recovery ×0.75 †. Never deals damage. Water meter: not included (D-36). |
| Cold / Heat (D-11) | Spec: bounded modifiers; cold and ice reduce grip and stamina recovery. Exposure meters shown only in the relevant chapters. Shelters, huts and the thermal pack reduce them. Effects † (cold: recovery ×0.5 and climb drain ×1.15 at high exposure; heat: drain ×1.25). No damage, no permanent debuffs. |
| Clamp policy † | Implements the spec's "avoid stacking modifiers that make recovery impossible": total drain multiplier ≤ 2.0, total recovery multiplier ≥ 0.4, so recovery is always possible in a safe zone (EditMode-tested). |

HUD: **red health bar, cyan stamina bar** (§23), each with an icon and a number (never color alone). Energy and temperature are shown contextually.

### 6.4 Inventory and items (master §6, §21)

- **4 supply slots, stacks of up to 3** (spec). Quest items are separate and non-discardable (spec). The **tools** container for the receiver and headlamp is a developer decision (D-12): the spec lists "headlamp/battery" among the items and calls the receiver a permanent quest tool. Supplies are discardable (D-31). Item values live in `ItemDefinition` SOs. No paywalls.

| ID | Category | Effect / rule | First source |
|---|---|---|---|
| `item.food` | Supply | +25 energy | L1 |
| `item.bandage` | Supply | +30 health | L1 |
| `item.anchor` | Supply | Deploy at an authored socket only → temporary rest point (§6.7) | L5 |
| `item.battery` | Supply | Restores headlamp charge (not a quest battery) | L19 ("Headlamp charge"), L26 |
| `item.thermal_pack` | Supply | Cold exposure −60 † and 30 s † protection (D-11) | L34 |
| `tool.receiver` | Tool (permanent) | Forecast + signal locator (§6.6) | L1 |
| `tool.headlamp` | Tool (permanent) | Light; charge drains while on (D-12) | L18 |
| `quest.relay_fuse` | Quest | Absent → Held (L12) → Consumed (L16) | L12 |
| `quest.relay_battery` | Quest | Absent → Held (L23) → Consumed (L32); **distinct from headlamp battery** | L23 |
| `quest.power_cell` | Quest | Absent → Held (L42) → Consumed (L93); **never usable as a headlamp battery** | L42 |
| `quest.access_module` | Quest | Absent → Held (L61) → Consumed (L94) | L61 |

Reference-art label mapping (dev guide §9): the **medkit** art means Bandage; the **lantern** art is a placeholder for the Headlamp (a headlamp icon must be made); the **rope** art has no item (D-06); the **gloves** art has no item (D-07).

### 6.5 Hazards (master §7)

- `HazardDefinition` SO: id, type, warning duration (**≥ 2 s initially**), active duration, cooldown, damage or reset behavior, audio and visual telegraphs, forecast icon, direction relevance.
- `HazardController`: Idle → **Warning → Active → Cooldown** → Idle, driven by `IClock` (so it pauses) and scheduled by an `IRandomSource` seeded from (levelId, hazardStableId, checkpointId). Use our own PCG32/xorshift implementation so results are identical across Mono, IL2CPP and tests. Restoring a checkpoint restores the schedule deterministically.
- **Fairness:** audio plus visual plus non-color cue (shape, icon, text), a feasible safe path, no unavoidable damage on spawn (3 s † respawn grace, hazards restart from Idle), and no procedural path that can't be completed.
- **Performance:** pooled debris and particles, a cap on concurrent physics bodies (≤ 20 †), simple colliders, no destructible full-building physics.
- Wind/gust while Active †: bounded lateral push (≤ 1.5 m/s) when grounded or airborne, extra climb drain (×1.5) when climbing. Windbreaks and shelters negate it.

### 6.6 Receiver (signature mechanic: master §2–3, §7, catalog)

- **Forecast mode:** lists upcoming hazard events in the current zone within a window (e.g. 10 s). Each shows a type icon, a direction arrow relative to the camera and a coarse timing ("soon"/"now"), with an audio ping. The copy must not claim exact simulation. It also surfaces tremor and weather signals (rumble, shake that respects reduced motion, optional vibration).
- **Signal mode:** a direction and strength indicator toward the current objective target (signal markers L2, relay locate L14/L79, receiver alignment L30, flags L39).
- It is acquired in L1 (`Recover receiver`). Before that, its widgets are hidden. A first-person receiver prop is shown when it is "read" (e.g. L9).

### 6.7 Anchors and rest points (D-10)

- `AnchorSocket` is authored, marked and visible. When the player is climbing within reach and holds an anchor, a **Deploy anchor** prompt appears. Deploying consumes 1 anchor and creates a rest point: while attached there, climb drain stops and stamina recovers at 12/s.
- A deployed anchor persists until checkpoint reload or level exit. Re-using an occupied socket costs nothing. Sockets make wasted anchors impossible.
- Every **mandatory** socket (e.g. L10, L73) has an anchor refill cache before it. Retry restores the snapshot, including anchors.

### 6.8 Objectives and quest state (master §19, §21)

- Step types: `ReachVolume`, `CollectItem`, `Interact(requiresItem?, consumesItem?)`, `Puzzle(puzzleId)`, `DeployAnchorAndRest`, `Inspect/Read`, `FollowSignal`, `ScriptedSequence`, `RouteChoice` (all branches valid). Steps are ordered and composite where needed (e.g. L28 = Interact + Reach).
- Each step has an explicit ID, **triggers once, is idempotent**, and its completion is **persisted atomically before the successor is unlocked**. A level is won only when its objectives **and** the exit trigger (CP2) both succeed.
- Quest flags. **Exact names from §21:** `relay1, relay2, relay3, relay4, relay5, recoveredLogs, powerInstalled, moduleInstalled, alignmentComplete, beaconActive, crewReady, campaignComplete`. **Developer-added names** for §21's events that the spec leaves unnamed: `receiverAcquired` (L1), `fuseCollected` (L12), `relayBatteryCollected` (L23), `powerCellCollected` (L42), `moduleCollected` (L61), plus `headlampAcquired` (L18), which is not in the matrix at all.
- §21 semantics to enforce: fuse consumed **once** at L16 · relay battery consumed **once** at L32 (relay two also **opens the maintenance exit**, §3) · power cell **retained** at L48 and L80, consumed once at L93 · module **retained** at L63 and L80, consumed once at L94.
- Relay and finale objectives exist **only** at their designated levels (master §7: L16, L32, L48, L63, L80, and L97/L100). The validator enforces this.
- Progression uses **ordered state transitions**, never guessed inventory contents. Graph checks (editor + EditMode): every consumption has an earlier origin, nothing is consumed twice, every required flag is set earlier, and L100 is reachable. L97 requires relay1–5, powerInstalled, moduleInstalled and alignmentComplete. L100 requires all flags (including recoveredLogs and crewReady) plus the exit.

### 6.9 Checkpoints, failure and retry (master §3, §6, §19)

- Every level has **CP0** (safe start), **CP1** (immediately before the principal challenge, or at the start for tiny safe puzzle levels) and **CP2** (exit, after all required objectives). Long climbs add rest sockets. Assist mode adds assist-only checkpoints (`CP1A`, `CP1B`, …) (D-14).
- **Snapshot** contains: checkpoint ID and pose; vitals (respawn floors: health ≥ 50, full stamina, D-13); inventory (supplies, tools, quest states); objective step states; level-local flags; interactable/puzzle/switch states; collected pickups; deployed anchors; hazard RNG and schedule state; optional discovery state. Story checkpoints preserve objectives, not just position.
- **Fail flow:** Incapacitated → non-graphic fade → explain the cause ("You fell too far", "Caught by falling rocks") → Retry from checkpoint / Quit to menu. Reset volumes go straight to fade + respawn + fall count. The player is never trapped without supplies, and a retry route always stays available.

### 6.10 Progression, records and replay (master §8, §19)

- Success unlocks the next numbered level. A chapter becomes accessible once its first level is unlocked. Completed levels can be replayed.
- **Campaign entry:** carried inventory, health and energy, with floors (health ≥ 50, energy ≥ 25), full stamina, neutral temperature (D-13).
- **Replay / level select:** uses the **canonical entry snapshot** (App. B): tools and quest state for that level, full vitals, **zero consumables**. Every level must be completable with its own guaranteed pickups (D-17). Replay runs on isolated temporary state: it can record best times, falls and a not-yet-earned token, but it never changes campaign flags, inventory or position, and never mints duplicates.
- **Records:** best time per level, kept separately for normal and assist (runs that used an ad reward are flagged and don't set best times, D-39); falls; the optional token (one per level, `WS###.OPT`); badges (cosmetic only, D-15). No online leaderboard.
- **Screens:** level results (time, falls, supplies found, token, badges), chapter results, campaign ending + credits. The epilogue unlocks replay challenges (time trial).

### 6.11 Save and lifecycle (master §11)

- Path: `Application.persistentDataPath/save/campaign.json` plus `.bak`; settings live in a separate `settings.json`. Every file carries `schemaVersion`.
- **Atomic write:** write `*.tmp` and flush, then `File.Replace(tmp, main, bak)`. If unsupported, fall back to: delete old bak → move main→bak → move tmp→main.
- **Load:** validate; if corrupt, use `.bak`; if both are corrupt, quarantine the files, start fresh and tell the user. Migrations are sequential per version (`vN → vN+1`) with fixtures in tests.
- **Contents:** schema version, unlocked chapters/levels, completed level IDs, current level, checkpoint snapshot and objective flags, inventory snapshot, quest/story flags, best times (normal and assist), falls, tokens, badges. Settings are stored separately.
- **When to save:** at checkpoints, level end, pause, background (`OnApplicationPause(true)` / focus loss) and settings changes (debounced). Never every frame.
- **Serializer:** `JsonUtility` with list-based DTOs; no new dependency (D-16).
- **Lifecycle:** suspend/resume, OS kill, low memory, scene reload and audio interruption must all resume cleanly with input cleared. Offline cold start must work.

### 6.12 UI and UX (master §8, §23)

- **Tech:** uGUI + TextMeshPro (D-17b). Canvas Scaler set to Scale With Screen Size at 1920×1080. A SafeArea fitter handles cutouts. Test 16:9 and wider aspect ratios (e.g. 20:9) in both landscape-left and landscape-right.
- **Screens:** Boot · MainMenu (**Continue / New Expedition / Chapters / Settings / Credits**) · chapter select (tutorial + six chapters, lock status, token progress out of 100) · level select · loading · HUD · pause · fail/retry · level results · chapter results · campaign ending + credits · settings · inventory panel · radio/subtitle overlay · skip control for intros · confirmation dialog for destructive actions (New Expedition when a save exists).
- **HUD:** health/stamina (+ energy/temperature when relevant), objective (gold), receiver forecast/signal widget, touch interaction prompt (icon + label, **no PC key prompts**), quick inventory, pause button.
- **Touch layout:** left virtual stick, right-side drag to look, Grab (large), Jump, Interact (contextual), Inventory, Pause, optional Sprint. Supports a left-handed mirror and a button-scale setting.
- **Palette tokens** (from the UI board; they match the §23 wording): UI background navy `#0D2A49` · cream surface/text `#F4EBD6` · objectives gold `#D6B04C` · health red `#E84B3C` · stamina cyan `#58C6FF` · region accents: jungle `#36B36B`, caves `#B062FF`, ice `#58C6FF`, ruins (ochre) `#D6B04C`, volcano (ember) `#E84B3C`, fortress (slate-blue) `#6F7A8C`. World art uses a muted teal/ochre base (§9). Check contrast before locking the tokens.

### 6.13 Settings and accessibility (master §5, §8, §9, §19)

- **Controls:** look sensitivity, invert Y, left-handed layout, button scale, hold/toggle grab, optional vibration, sprint button visibility.
- **Audio:** master/music/SFX sliders.
- **Graphics:** quality preset (low/med/high), render scale, shadow distance, particle cap, optional 60 FPS on capable devices.
- **Accessibility:** reduced motion, subtitles for dialogue **and critical cues**, warnings that never rely on color alone, readable and scalable text, assist mode (slower stamina drain + extra checkpoints; records kept separately; switching mid-run marks the run as assist).
- **Onboarding** teaches one action at a time and can be replayed (pause → tips).

### 6.14 Audio (master §9)

- AudioMixer groups: Master → Music, SFX (Ambience, UI, Radio). Sliders drive exposed parameters (dB = 20·log10(linear)). A limiter on Master; no loud sudden peaks.
- `AudioCatalog` SO: footsteps by surface (sand, dirt, grass, rock, wood, metal, snow, ice), grip, wind, per-hazard warnings, UI, radio, per-region ambience, original music.
- Pause gameplay audio on app pause; handle `AudioSettings.OnAudioConfigurationChanged`. Record the license and provenance of every clip.

### 6.15 Narrative delivery (master §3)

- 10–20 s intro/outro sequences per chapter (and the prologue in L1), using in-engine cameras via Timeline, with subtitles and **skip/replay** controls.
- Short radio messages at objectives (Mira = rescue coordinator, Sol = engineer). Subtitles always; voice-over is optional and needs documented rights. Story line at relay one (L16), from §3: Mira: "Follow the signal. Keep your strength for the climb."
- **Radio beat vs optional discovery (D-34):** §3 makes the radio messages story beats, but §20 lists "Read Mira/Sol message" as the *optional* discovery at L16, L32, L48, L80 and L97. Default resolution: a short mandatory radio line (subtitled, never blocking) plays when the objective completes. The optional token is a separate, longer archived message at a relay terminal, readable off the critical path.
- NPCs are radio-only or scripted at safe locations (L99 reunion, L100 rescue). They are never AI climbing companions.
- Failure is non-graphic. No real-world disaster safety claims. The ending is satisfying with no cliffhanger: logs recovered, expedition badge, replay challenges unlocked.

### 6.16 Localization readiness (master §2)

English only at first, but **every** user-facing string goes through `ILocalizer` with keys from day one (e.g. `ui.menu.continue`, `level.WS001.name`, `radio.WS016.mira_relay1`). Start with a lightweight key table; evaluate Unity Localization in M2 (D-18).

### 6.17 Performance budgets (master §12)

30 FPS on a representative lower-midrange Android device (33.3 ms frame); optional 60 FPS. Under 500 MB working memory where feasible. Initial download under 150 MB as a product goal. Low/medium/high presets. Pooling, baked lighting, limited realtime shadows, compressed textures (ASTC) and audio, LOD/frustum culling, batching/instancing only when measurement shows it helps. Avoid transparent overdraw, per-frame LINQ and uncontrolled Rigidbody counts. Profile over 15 minutes (CPU, GPU, GC, memory, thermals) and record device model and Android version. Degrade quality gracefully. Never fake results.

---

## 7. Level data pipeline (master §19, §22)

1. **Canonical input:** `Docs/WildSummit/levels.json` stays unchanged. The importer reads it in place, so no duplicate source exists.
2. **`LevelCatalogImporter`** (editor menu + `ImportBatch`):
   - Dry-run mode prints a diff and writes nothing.
   - Generates 100 `LevelDefinition` assets in `Data/Generated/Levels/WS###.asset` (verbatim fields + importer version + source SHA-256).
   - Creates **missing** `LevelManifest` assets in `Data/Authored/Levels/WS###_Manifest.asset`, seeded from the mapping table, and **never overwrites an existing manifest**. Reimport only reports differences, and migrations are explicit.
3. **Mapping table** (editor code, versioned): maps each of the 20 distinct supply/prerequisite strings (Food · Bandage · Anchor · Thermal pack · Battery · "Food, bandage" · Headlamp · Headlamp charge · Relay battery quest item · Quest battery reserved from L23 · Fuse guaranteed from L12 · Power cell quest item · Quest power cell retained · Access module quest item · Module retained · Power cell and module retained · Quest cell from L42 · Quest module from L61 · Power and access flags required · All rescue flags required) to structured grants, required flags and consumption rules. Unmapped strings fail validation. The quest-flag rules come from §21 plus `headlampAcquired`.
4. **`LevelManifest` (authored):**
   - `levelId`, definition ref, scene path, layout and route TextAssets
   - objective steps (IDs + types + targets); required, set and consumed flags
   - guaranteed pickups (item IDs + spawn StableIds), hazard configs, refill caches
   - optional token `WS###.OPT` + target StableId
   - **start and exit anchor transforms** (the §19 "start and exit anchors"; the start anchor coincides with the CP0 spawn and the exit anchor with the exit trigger) + checkpoint IDs (CP0–CP2) + assist checkpoint IDs; level flags (`safeLevel`, `energyEnabled` override)
   - difficulty, target minutes, `qaStatus` using the dev guide §19 vocabulary (NOT STARTED · IN PROGRESS · IMPLEMENTED BUT UNVERIFIED · VERIFIED · BLOCKED) plus a separate `stage` field (Greybox · Playable · ArtPass), test status (normal / assist / retry / save-reload / transition + date)
5. **`ContentValidator`** (menu + `ValidateBatch` + EditMode tests + build preflight) rejects:
   - duplicate IDs or names, count ≠ 100, wrong region order or counts
   - broken predecessor/successor chain, inconsistent endpoints
   - missing objective handlers, missing checkpoint or StableId references in the scene
   - invalid item or flag IDs, quest-graph violations, scenes missing from Build Settings
   - missing start/exit anchors; relay or finale objectives outside their designated levels (§7)
   - advisory warning when difficulty does not increase within a chapter (§19: hold spacing, hazard combinations or route decisions); the human review is recorded in LEVEL_QA
   - **Release preflight additionally** blocks any advertised level that lacks validated geometry or QA status.
6. Stable data IDs everywhere. Never use scene build indices as identity. Generated assets live apart from authored ones.

---

## 8. Level authoring workflow

**Greybox-as-data (recommended approach).** Each level has `Data/Authored/Layouts/WS###.layout.json`: elements with `id`, `type` (block, climbWall, ledge, holdStrip, ladder, shelter, checkpoint, pickup, objective, exitVolume, resetVolume, hazard, anchorSocket, signalMarker, tutorialPrompt, optionalDiscovery, landmark), `pos`, `rotY`, `size`, `surface` and params, in meters.

- `GreyboxGenerator` builds or refreshes `Scenes/Levels/WS###_Name.unity` **idempotently**. It rebuilds only the `__Generated` root, never touches the `Authored` root, uses deterministic names and StableIds, assigns layers and colliders, and registers the scene in Build Settings.
- In the art phase, the generator maps element types to region kit prefabs.
- This gives exact coordinates, diffs that can be reviewed, and reproducible scenes, all of which matter because the level author works through automation rather than hand placement.

**Route bots.** `Data/Authored/Routes/WS###.route.json` is a scripted action list (moveTo, look, grab, climbTo, mantle, interact, deploy, wait-for-hazard-window, use item). PlayMode tests run it through `FakePlayerInput` from CP0, from each checkpoint, and in assist mode. Bots provide traversability evidence but **do not replace** human playtests.

**Route captures.** `RouteCapture.CaptureBatch` renders overview and key-spot images to `Docs/QA/Captures/WS###_*.png` for LEVEL_QA (and visual inspection during review).

**Per-level contract** (record in `LEVEL_QA.md`; never mark a level ready from data validation alone):
- [ ] Valid ID and predecessor; definition imported, manifest authored, scene generated, all references assigned
- [ ] Start and exit anchors placed and validated
- [ ] Layout: start shelter → readable approach → principal challenge → objective → safe exit; visible landmarks; differs from adjacent levels; difficulty fits its place in the chapter curve
- [ ] CP0 / CP1 / CP2 + assist checkpoints placed and validated; CP1 reachable
- [ ] Objective steps wired with IDs; idempotent; exit requires objectives
- [ ] Guaranteed supplies placed before they are needed; refill caches where required; completable from the canonical entry (zero consumables)
- [ ] Hazards: ≥ 2 s warning, audio + visual + non-color cue, safe path, deterministic reset, timers pause
- [ ] Optional discovery placed off the critical path, one token, never blocks progress
- [ ] Climb segments within the stamina metrics (§6.2) in normal and assist modes
- [ ] Reset volumes and bounds; no out-of-bounds or grab-through-wall exploit
- [ ] Endpoint matches the successor's start narratively; clean transition
- [ ] Target time measured (L1 3–5 min; L2–100 5–8 min)
- [ ] Evidence: route bots (normal/assist/each CP), **human playthrough in normal AND assist mode (every level, not sampled)**, retry, optional reward granted only once, save/reload, replay from level select, screenshots

---

## 9. Art and asset pipeline (master §9, §23; dev guide §6–9)

- **Canonical Rowan:** orange beanie and jacket, beige scarf, olive pants, expedition gear (harness, backpack with bedroll, carabiners, rope coil as dressing), original receiver. **First-person arms: orange sleeves with olive gloves/cuffs (§23).** **Teal variants are noncanonical**, as is the brown-pants three-quarter view.
- **Reference inventory:**
  - Kit HD set: canonical orange character (4 views + 2 originals), 6 inventory icons (medkit and gloves on white backgrounds, the rest on navy), 5 full-bleed hazard images.
  - Root-only renders: 8 total. Canonical orange: *Alpine Cliffside Climber at Sunrise*, *Rowan's Mountain Climb*. Noncanonical teal: character reference sheet, crystal cave explorer, jungle trek, snowbound climb, mountain explorer rocky cliff, stylized mountain explorer. Two of these show an **ice axe, which is not a v2 item**.
  - All appear to be AI-generated ("ChatGPT Image" filenames). The owner must confirm usage rights; provenance goes in ASSET_REGISTER.
- **Production rules:** a PNG is not a mesh. Greybox first with primitives/ProBuilder. Production assets are original Blender work (install needs approval, D-03) or properly licensed. Meshy/Tripo only with permission and a license review. For every asset, verify scale, topology, UVs, materials, rig and weights, LODs, collision and the mobile budget, then add an `ASSET_REGISTER.csv` row (id, path, kind, source, license, evidence, tris, texture size, status).
- **UI sprites:** process the 6 inventory and 5 hazard references (consistent frame, background cleanup, size, compression). **Missing art to create:** anchor, thermal pack, relay fuse, relay battery, power cell, access module, receiver, headlamp, research logs, expedition token, badges; forecast icons for darkness, cold, heat, water/crevasse, steam, ash/visibility, moving platform, snow slide, debris, collapse, blizzard. Also missing: **Mira and Sol designs** (no references exist), and receiver and anchor 3D designs.
- **Kits** (ASSET_KITS.md): Beach Camp, Lost Jungle, Crystal Caves, Frozen Heights, Ancient Ruins, Burning Mountain, Sky Fortress, plus shared items (player rig, FP arms, anchors, items, checkpoints, hazards, UI, audio). Use six regional libraries, not 100 unique sets.
- **Rendering:** URP Lit/Simple Lit; Shader Graph only for lava, water and ice when needed; baked static lighting; limited realtime shadows; fog; texture atlases.
- **Never** use concept images as store screenshots or as proof of implementation.

---

## 10. Testing (master §14; dev guide §16)

| Suite | Must cover |
|---|---|
| EditMode | Stamina boundaries and modifier clamp; fall-damage curve, threshold and cap; item stacking, slot limit, quest-item protection; progression unlock and chapter access; seeded hazard sequence determinism; save serialization, migration and corrupt recovery; catalog import and validation; quest graph; canonical entry snapshot (App. B); objective idempotence; replay isolation |
| PlayMode | Ground movement; valid and invalid grab (out of reach, wrong layer, bad slope, through wall); grip exhaustion; mantle clear vs blocked; checkpoint retry restores the snapshot; objective sequence; hazard warning ≥ 2 s before Active; fail and win; pause freezes timers and input; scene transition (load/unload, no leaks); UI state binding; route bots |
| Device / manual | Multi-touch and pointer ownership; layout and cutouts; 30-minute session; background/resume; airplane-mode cold start; OS kill/relaunch; interrupted save; volume controls; accessibility toggles; install/update keeps the save; no permission prompts; every level in normal and assist mode |

Record the command, exit code, XML path, pass/fail counts and log excerpts in TEST_REPORT.md. Keep a severity-ranked issue list with repro steps in KNOWN_ISSUES.md. A device test without a device is **BLOCKED**, not passed.

---

## 11. Android build and release engineering (master §15; dev guide §18)

- `WildSummit.EditorTools.Build.AndroidBuild`: `BuildDebugApk()` and `BuildReleaseAab()` use `BuildPipeline.BuildPlayer(BuildPlayerOptions)` and check `report.summary.result`. On failure they log the errors and call `EditorApplication.Exit(1)`. Append size, duration, warnings and errors to BUILD_REPORT.md. Builds go to `Builds/Android/` (gitignored).
- **Player settings:**
  - App ID placeholder `com.yourstudio.wildsummit`; the owner confirms it before release (D-04).
  - versionName 1.0.0 at release (internal builds 0.x, D-22); versionCode strictly increasing.
  - Auto-rotation with landscape left and right only.
  - **IL2CPP + ARM64**; Vulkan with GLES3 fallback (validate on device); ASTC.
  - Minimum API chosen from tested devices; target API and **16 KB native page-size** compliance verified against the current official Play docs **at release time** (never hardcode an assumed policy).
- **Signing:** the owner's keystore lives outside the repo. Passwords are entered by the owner or come from environment variables, and are never committed or printed.
- **Privacy:** disable Unity Analytics, Cloud Diagnostics and Performance Reporting. Inspect the merged manifest: no permissions without justification (vibration adds VIBRATE, a normal permission, which must be disclosed accurately). No third-party data-collecting SDKs.
- **Device loop:** ADB install, launch, logcat (commands in §3). Record device model, Android version, FPS and memory.
- **Official references named by the spec** (re-read at release; record date checked):
  - Google Play Console Help: https://support.google.com/googleplay/android-developer/
  - Play testing requirements: https://support.google.com/googleplay/android-developer/answer/14151465
  - Unity 6000.3 Manual: https://docs.unity3d.com/6000.3/Documentation/Manual/
- **Legal before commercial release (master §9, §17):** check trademarks, patents and asset licenses. Make **no trademark claim** (™/®, "official") for "Wild Summit" until it is cleared. "Wild Summit" is a working title.

---

## 12. Git and security (master §11; dev guide §17)

- Ignore: Library, Temp, Logs, obj, Builds, UserSettings, TestResults, keystores (`*.keystore`, `*.jks`), `.DS_Store`. Commit `.meta` files, `Packages/` and `ProjectSettings/`.
- Visible Meta Files + Force Text serialization. Optional Unity YAML merge driver in `.gitattributes`. Git LFS for binaries only if approved (D-02; requires installing git-lfs and using GitHub LFS quota).
- Inspect the diff before every commit; keep commits small and reviewable, on a milestone branch. **Commit or push only with owner permission.** No destructive git commands. No secrets in the repo.

---

## 13. Reporting template (master §16; dev guide §19)

```
Milestone / task:            Status: VERIFIED | IMPLEMENTED BUT UNVERIFIED | IN PROGRESS | BLOCKED | NOT STARTED
Files changed:
Commands run → exit codes → log paths:
Manual editor/device steps (performed or required from the owner):
Tests: suite, passed/failed, XML path
Builds: target, result, size, path, device install/launch evidence
Screenshots / captures:
Acceptance checks (per gate item): evidence
Defects (severity) / missing assets / blockers:
Assumptions & decisions recorded:
Next smallest task:
```

---

## 14. Conflict register and open decisions

### 14.1 Conflicts already resolved by the spec (no owner action needed)

| # | Reference shows | Canonical resolution |
|---|---|---|
| C1 | World map orders Ruins before Frozen | Beach Camp → Lost Jungle → Crystal Caves → Frozen Heights → Ancient Ruins → Burning Mountain → Sky Fortress (§18, §23) |
| C2 | UI board: no Crystal Caves, Beach Camp counted as a chapter, 12 levels per chapter, "32/60" | Tutorial + 6 chapters, 100 levels with the canonical counts; token progress out of 100 (§18, §23) |
| C3 | Green sleeves in gameplay boards | Orange jacket, olive gloves/cuffs (§23) |
| C4 | Heart icons / green health bars | Red health bar, cyan stamina bar (§23) |
| C5 | "E" PC key prompts | Touch interaction prompts (§23) |
| C6 | Crafting, upgrades, gear weight, XP "Lv.12", QTE "DODGE!", mini-map, day/time clock, journal/achievements menus, collectible counters (0/5, 3/5…) | Excluded; one optional discovery per level (§22, §23) |
| C7 | "Island size ~12 km²" | Measured modular level layouts; no fixed world area (§23) |
| C8 | "Extraction in 00:42" timer | No forced timer in L100; only explicitly authored local hazards use timers (§18, §20) |
| C9 | "Explore 5 unique regions" | Six regions + tutorial |
| C10 | Teal character variants; ice axe | Noncanonical (dev guide §6); ice axe is not an item |
| C11 | Stacks ×4/×5, 6+ inventory slots | 4 slots, stacks of ≤ 3 (§6) |
| C12 | Menu: Play/Settings/Journal/Achievements/Quit | Continue / New Expedition / Chapters / Settings / Credits (§8) |
| C13 | Vibrant palette | Muted teal/ochre world art (§9); UI per §23 tokens (§6.12) |
| C14 | "Collect Rare Crystals (0/5)" | At most one crystal sample per level, as that level's optional discovery |
| C15 | "Age: late teens" | Not canonical; v2 says rookie field technician (keep neutral) |

### 14.2 Open decisions (recommended default in **bold**; needed by milestone)

| ID | Decision | Recommended default | By |
|---|---|---|---|
| D-01 | Install Unity MCP (CoplayDev/unity-mcp) | ✅ **APPROVED 2026-11-30**: v10.3.0 pinned, stdio, telemetry off (DECISIONS.md) | M0 |
| D-02 | Git LFS (needs git-lfs install + GitHub LFS quota) | ✅ **APPROVED 2026-11-30**: git-lfs 3.8.1, per-repo LFS, patterns in `.gitattributes` | M0 |
| D-03 | Install Blender (free) | **Approve before M2 art work** | M2 |
| D-04 | Application ID | **`com.yourstudio.wildsummit` placeholder until the owner supplies the final ID** | M5 |
| D-05 | Energy meter start ("optional simple meter after chapter 1") | ✅ **OWNER DECIDED 2026-11-30: ON from L2** (tutorial L1 off; ch1–ch6 on). This is an approved deviation from the literal spec text, made so the 7 Chapter 1 food drops have a purpose. It is a data toggle per chapter | M1 |
| D-06 | Rope (concept "rope climbing system"; dev guide lists "rope" and "rope climb") vs no rope in v2 | **No rope item. Rope appears as the anchor tether visual; fixed ropes only as an optional climb-surface type if approved** | M2 |
| D-07 | Gloves icon | **No gloves item; use as FP-arm art reference only** | M2 |
| D-08 | Full-body Rowan + dev guide §7 animation list vs v2 first-person hands | **M1: placeholder FP arms → M2: production FP arms + anims; full-body rig only for menu/ending/store art (M3e)** | M2 |
| D-09 | Sprint | **Include (5 m/s, 5/s drain), with a setting to hide the button** | M1 |
| D-10 | Anchor rules | **As in §6.7** | M2 |
| D-11 | Cold/heat/thermal pack values; lava contact | **Bounded stamina modifiers only; thermal pack −60 + 30 s protection; lava contact = non-graphic reset** | M3 |
| D-12 | Headlamp model | **Permanent tool with charge (e.g. 120 s); battery restores charge; tools separate from the 4 slots** | M3a |
| D-13 | Vitals at level entry and respawn | **Campaign: carry health/energy (floors 50/25), full stamina. Respawn: health ≥ 50, full stamina** | M1 |
| D-14 | Assist checkpoints | **IDs CP1A/CP1B…; active only in assist; switching mid-run marks the run as assist** | M2 |
| D-15 | Tokens and badges (cosmetic) | **100 tokens; tutorial + 6 chapter badges + Expedition Badge (on L100 completion). L100's optional "Recover expedition badge" is that level's token (a separate record)** | M2 |
| D-16 | Save serializer | **JsonUtility + DTO lists (no new dependency)** | M1 |
| D-17 | Canonical entry consumables | **Zero consumables; tools + quest state only; levels must be self-sufficient** | M1 |
| D-17b | UI tech | **uGUI + TextMeshPro** | M1 |
| D-18 | Localization tech | **Lightweight key table now; evaluate Unity Localization in M2** | M2 |
| D-19 | Packages | **Add ProBuilder + Android Logcat in M0; Cinemachine (if needed) + Animation Rigging in M2; Memory Profiler in M4; Addressables only if measured need. Remove Visual Scripting / Collab Proxy / AI Navigation if unused (with approval)** | M0 |
| D-20 | Placeholder audio/fonts sources | **CC0/OFL sources, each approved, registered** | M2 |
| D-21 | Owner's AI-generated PNGs as UI sprites | **Owner confirms rights; provenance registered** | M2 |
| D-22 | Internal version names | **0.1.x (M1), 0.2.x (M2)…; 1.0.0 at release** | M1 |
| D-23 | Two-hand advanced climbing | **Deferred until usability tests (M6)** | M6 |
| D-24 | Target audience, content rating, privacy-policy URL, support contact, trademark clearance | **Owner provides by M5** | M5 |
| D-25 | Mira and Sol look | **Original concepts in M2 (radio portraits); models in M3e (L99/L100)** | M2 |
| D-26 | Swaying bridge / moving platforms | **Visual sway with a stable collider for swaying bridges; platform-carry for true movers** | M2 |
| D-27 | "Reduced grip" semantics | **Stamina-drain multiplier per surface; idle slip off** | M1 |
| D-28 | New Expedition reset scope | **Wipes campaign, unlocks, records, tokens and badges after confirmation; keeps settings** | M2 |
| D-29 | Root-only reference images | **Store in `Docs/WildSummit/references/extra/` labeled canonical/noncanonical** | M0 |
| D-30 | Crouch | **Not in v2: no crouch. Low ceilings constrain jump and mantle only** | M2 |
| D-31 | Discard | **Supplies discardable from the inventory panel; tools and quest items never** | M2 |
| D-32 | Counterweight interaction | **Rail-constrained counterweight moved with hold-interact (deterministic)** | M3c |
| D-33 | Smaller interim public release | **Only with owner approval, accurate claims and a satisfying interim ending** | M3–M5 |
| D-34 | Radio story beats vs "Read Mira/Sol message" optional discoveries (L16, L32, L48, L80, L97) | **Short mandatory radio line at objective completion; optional token = longer archived message at a relay terminal** (§6.15) | M2 |
| D-35 | Added `WildSummit.Game` composition-root assembly (not in the §10 module list) | **Keep it as a wiring-only root; Core keeps GameState + scene transitions, Persistence keeps snapshots** (§5.1) | M1 |
| D-37…D-41 | Ads (AdMob), per-level phases, ad reward fairness, no economy, ads timing | ✅ **OWNER DECIDED 2026-11-30**: see DECISIONS.md and MONETIZATION_GUIDE.md | — |
| D-36 | Water meter ("water optional only if meaningful") | **Not included in MVP: no meaningful mechanic identified; revisit after playtests** | M2 |

---

## 15. IDs and naming conventions

| Kind | Format | Example |
|---|---|---|
| Level | `WS###` | `WS001` … `WS100` |
| Level scene | `WS###_PascalName` | `WS001_WreckedShore`, `WS100_RescueAtDawn` |
| Chapter | `tutorial.beach_camp`, `ch1.lost_jungle`, `ch2.crystal_caves`, `ch3.frozen_heights`, `ch4.ancient_ruins`, `ch5.burning_mountain`, `ch6.sky_fortress` | |
| Checkpoint | `WS###.CP0/1/2`, assist `WS###.CP1A` | `WS010.CP1A` |
| Objective step | `WS###.OBJ.<snake>` | `WS016.OBJ.install_fuse` |
| Optional token | `WS###.OPT` | `WS003.OPT` |
| Item | `item.*`, `tool.*`, `quest.*` | `quest.power_cell` |
| Flag | §21 camelCase names | `relay3`, `beaconActive` |
| Hazard / surface | `hz.*` / `surf.*` | `hz.rockfall`, `surf.moss` |
| StableId (scene object) | unique per level, snake case | `pk_food_01`, `sock_anchor_02` |
| String key | `ui.*`, `level.*`, `radio.*`, `note.*`, `tut.*`, `fail.*` | `fail.fall_too_far` |
| Audio cue | `sfx.*`, `amb.*`, `music.*`, `vo.*` | `sfx.footstep.rock` |
| C# namespace | `WildSummit.<Module>` | `WildSummit.Climbing` |

---

## Appendix A. Mechanic introduction map (first level that needs it; later uses)

| Mechanic / system | First | Later |
|---|---|---|
| Walk, look, grab, mantle, pickups, receiver, safe level (no damage) | L1 | all |
| Receiver signal mode (markers/locate/align) | L2 | L14, L30, L39 flags, L79 |
| Fall damage on low ledges | L2 | all |
| Reduced grip surfaces | L3 moss | L6 wet, L17, L36 ice, L71 basalt |
| Water / crevasse reset boundary | L4 | L24, L56, L45 crevasse |
| Anchor pickup → anchor deploy objective | L5 → L10 | L73 + many anchor supplies |
| Missing/loose planks, plank bridges | L5 | L15, L21 |
| Swaying bridge | L7 | — |
| Low ceiling | L8 | — |
| Telegraphed rockfall + forecast | L9 | L17, L22 dust, L31, L70, L78 |
| Long climb / rest planning | L10 | L33, L73, L90 |
| Route choice | L11 | L26, L43, L58 gates, L75 |
| Quest item collect / protected | L12 fuse | L23, L42, L61 |
| Debris | L12 | L29, L74, L81 |
| Staggered handholds | L13 | L36, L71, L96 |
| Gusts / wind | L14 | L37, L43, L46, L47, L74, L83, L84, L86, L89, L91, L96, L98, L100 |
| Install + activate relay (consume once) | L16 | L32; L48/L63/L80 without consumption; L93/L94 installs |
| Scripted collapse + headlamp grant | L18 | — |
| Darkness, headlamp charge, batteries | L19 | L23, L26 lamp drain, L27, L30, L77 |
| Narrow ledges | L20 | — |
| Timed falling-stone lanes | L25 | — |
| Moving platform + switch | L28 | L55, L62, L88, L98 |
| Gaps | L29 | L53, L91 |
| Switch + gate | L31 | L41 heater, L87 |
| Ladder (missing rungs later) | L33 | L85 |
| Cold + thermal pack | L34 | L35–L50, L83, L89 |
| Blizzard / whiteout | L39 | — |
| Scripted snow slide | L44 | — |
| Weather mast | L46 | — |
| Counterweight puzzle | L52 | L61 variant |
| Symbol alignment | L54 | L95 three controls |
| Gate choice + reset lever | L58 | — |
| Loose masonry | L59 | — |
| Inspect / read records | L51, L60 | L92 logs |
| Timed stone gate (local timer, reset) | L64 | — |
| Ash / low visibility | L65 | L67, L79 |
| Heat meter + cool shelters | L68 (L66 intro) | L73, L75, L77, L82 |
| Telegraphed lava lanes (reset) | L69 | L81 |
| Timed steam vents | L72 | — |
| Rising lava surge (local timer) | L76 | — |
| Storm window (forecast calm) | L89 | — |
| Beacon full-flag check | L97 | — |
| Scripted reunion (Mira, Sol) | L99 | — |
| Rescue ending, credits, epilogue, badge, replay challenges | L100 | — |

## Appendix B. Canonical entry state by level (derived from §21 + `headlampAcquired`)

Entry state for level N contains every event from levels < N. Consumables are zero (D-17); vitals are full.

| Levels | Tools | Quest items held | Flags already set |
|---|---|---|---|
| 1 | — | — | — |
| 2–12 | receiver | — | receiverAcquired |
| 13–16 | receiver | fuse | + fuseCollected |
| 17–18 | receiver | — (fuse consumed) | + relay1 |
| 19–23 | receiver, headlamp | — | + headlampAcquired |
| 24–32 | receiver, headlamp | relay battery | + relayBatteryCollected |
| 33–42 | receiver, headlamp | — (battery consumed) | + relay2 |
| 43–48 | receiver, headlamp | power cell | + powerCellCollected |
| 49–61 | receiver, headlamp | power cell | + relay3 |
| 62–63 | receiver, headlamp | power cell, module | + moduleCollected |
| 64–80 | receiver, headlamp | power cell, module | + relay4 |
| 81–92 | receiver, headlamp | power cell, module | + relay5 |
| 93 | receiver, headlamp | power cell, module | + recoveredLogs |
| 94 | receiver, headlamp | module (cell consumed) | + powerInstalled |
| 95 | receiver, headlamp | — (module consumed) | + moduleInstalled |
| 96–97 | receiver, headlamp | — | + alignmentComplete |
| 98–99 | receiver, headlamp | — | + beaconActive |
| 100 | receiver, headlamp | — | + crewReady |
