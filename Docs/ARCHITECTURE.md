# Architecture

Status: IN PROGRESS (M0: tooling assemblies only) · Last updated 2026-11-30

## Scope / date / milestone
The target architecture is specified in `Docs/IMPLEMENTATION_GUIDE.md` §5 (assemblies, ownership, scene architecture, game states) and §7–8 (data pipeline, level authoring). This file tracks what **actually exists** in the project against that target.

## Target (summary of Guide §5)
```
WildSummit.Core ◄── Persistence, Inventory, Climbing, Hazards, Audio
     ▲               ▲ Progression (→ Inventory)   ▲ Player (→ Climbing, InputSystem)
     │               ▲ Narrative (→ Audio)         ▲ UI (→ read models)
     └──── WildSummit.Game (composition root: GameRoot + LevelRuntime; wiring only, D-35)
WildSummit.EditorTools (Editor only) → runtime assemblies + UnityEditor
WildSummit.Tests.EditMode / .PlayMode
```
Core owns GameState and scene transitions. Persistence owns versioned snapshots. Levels are additive scenes loaded under a persistent Gameplay shell. One composition root, no singleton sprawl. ScriptableObjects are read-only at runtime.

## Current state (M0)
| Assembly | Path | Contents | Status |
|---|---|---|---|
| `WildSummit.EditorTools` (Editor only) | `Assets/WildSummit/Editor/` | `BatchUtil` (batch exit codes), `Setup/ProjectSetup` (baseline + Boot scene + settings report), `Setup/UnityMcpPrefs` (stdio, telemetry off), `Build/AndroidBuild` (debug APK, BuildReport handling) | See TEST_REPORT / BUILD_REPORT for verification |
| `WildSummit.Tests.EditMode` | `Assets/WildSummit/Tests/EditMode/` | `M0SmokeTests` (editor version, levels.json reachable with 100 sequential IDs) | See TEST_REPORT |
| Runtime assemblies | — | None yet (M1-01) | NOT STARTED |

Scenes: `Assets/WildSummit/Scenes/Boot.unity` (empty camera + light; build index 0). The template's `Assets/Scenes/SampleScene.unity` is kept but excluded from the build (cleanup pending owner, see DECISIONS).

## Blockers / open decisions
- D-35 (Game composition-root assembly) to confirm in M1.

## Next action and owner
- Dev, M1-01: create the runtime asmdefs per Guide §5.1 and confirm they compile.
