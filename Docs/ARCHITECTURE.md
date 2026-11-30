# Architecture

Status: IN PROGRESS (M1: all runtime assemblies implemented) · Last updated 2026-11-30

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

## Current state (M1, 2026-11-30)
| Assembly | Contents |
|---|---|
| WildSummit.Core | Ids, GameStateMachine, GameClock, Pcg32, InputHub + ScriptedInputSource, StringTable, GameEvents, SceneFlow, FrameDriver, definitions (PlayerTuning, SurfaceDefinition, ItemDefinition, ChapterDefinition, HazardDefinition, LevelDefinition, LevelManifest, GameDatabase), save DTOs (Core.Data, D-42) |
| WildSummit.Persistence | AtomicFileStorage, MemoryStorage, SaveService (versioned, backup, migration) |
| WildSummit.Inventory | InventoryModel (4×3, tools, quest states), DatabaseItemCatalog |
| WildSummit.Progression | CanonicalEntry (App. B), QuestFlags, ObjectiveTracker, ProgressionModel, QuestMatrix (§21) |
| WildSummit.Climbing | ClimbSurface, ClimbQuery |
| WildSummit.Player | PlayerMotor (6 states), PlayerVitals, KeyboardMouseSource |
| WildSummit.Hazards | HazardCycle (logic only; scene hazards in M2) |
| WildSummit.UI | UiKit, SafeAreaFitter, touch controls, HudView, Overlays, SettingsView, MainMenuView |
| WildSummit.Game | GameRoot (composition root), LevelRuntime, GameplayController, MainMenuController, Level components |
| WildSummit.EditorTools | setup, data pipeline, validator, greybox generator, scene setup, Android builds |
| Tests | EditMode 54, PlayMode 17 |

Scenes: Boot (GameRoot) → MainMenu → Gameplay (persistent shell) + additive WS001–WS003.

## Blockers / open decisions
- D-35 (Game composition-root assembly) to confirm in M1.

## Next action and owner
- Dev, M1-01: create the runtime asmdefs per Guide §5.1 and confirm they compile.
