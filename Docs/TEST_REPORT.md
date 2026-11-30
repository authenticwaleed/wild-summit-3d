# Test Report

Status: IN PROGRESS · Last updated 2026-11-30 (M1)

Rules: record the command, exit code, results and log path for every run. Static data checks are **not** gameplay validation. Unrun tests are never reported as passed.

## M0 — test pipeline and data checks

| Date | ID | Command | Exit | Result | Evidence |
|---|---|---|---|---|---|
| 2026-11-30 | M0-06 | `python3 tools/validate_levels.py` (repo root) | 0 | PASS: static catalog count, IDs, region order, links and required fields. *Not a gameplay or quest feasibility test* | console output |
| 2026-11-30 | M0-06 (pre-check) | Field-by-field MD catalog vs `levels.json` + endpoint continuity (scratchpad script `crosscheck.py`) | 0 | 100/100 rows parsed, 0 field mismatches, 0 of 99 endpoint breaks | planning session output |
| 2026-11-30 | M0-13 | `UNITY_PATH=…/6000.3.29f1/…/Unity bash tools/run_unity_tests.sh EditMode` | 0 | **Passed 2/2**, failed 0, skipped 0 (duration 0.02 s) | `TestResults/EditMode.xml`, `TestResults/EditMode.log` |

### EditMode cases (M0-13)
| Test | Result |
|---|---|
| `WildSummit.Tests.EditMode.M0SmokeTests.EditorRunsExpectedUnityVersion` | Passed |
| `WildSummit.Tests.EditMode.M0SmokeTests.CanonicalLevelCatalogIsReachableAndHas100SequentialLevels` | Passed |

These smoke tests prove that the Unity Test Framework runs in batch mode on 6000.3.29f1 and that `Docs/WildSummit/levels.json` is reachable from the project with 100 sequential WS IDs. They test no gameplay.

## M1 — automated suites (2026-11-30, via MCP test runner in the open 6000.3.29f1 Editor)

| Run | Suite | Result | Notes |
|---|---|---|---|
| job 6bc86482 | EditMode | 48/48 passed | Core, inventory, progression (App. B table), save (round-trip, corrupt→backup, migration fixture), vitals, hazards |
| job ab5bbf40 → 433065b0 | PlayMode (motor) | 8/11 → **11/11** | Fixed frame-rate-dependent ground detection (press ≥ skin width + ground snap) |
| job ae1224ea → 951a3fc0 → 23c810eb | PlayMode (+route bots) | 11/16 → 13/16 → **16/16** | Fixed stale asset reference in Boot (database null); bot harness timing (exit reached mid-walk; fade uses real time) |
| job aded20cb | EditMode (+data pipeline) | **54/54** | Mapping covers all 20 supply strings; QuestMatrix valid; ContentValidator 0 errors; importer idempotent; L1–3 built |
| job 51d491bb | PlayMode (+save/continue, transition) | **17/17** | Final M1 automated state |

### PlayMode cases (17)
- Motor (11): walk ≈ 3.5 m/s; grab valid; grab rejected when out of reach / wrong layer / through a blocking wall / bad slope; grip exhaustion releases; mantle with clearance; mantle refused without clearance; fall damage (safe 1 m, capped 10 m); paused clock freezes movement.
- Route bots (6): **WS001** complete from CP0 with crew-note token → receiver acquired → CP1/CP2 → WS002 unlocked → save on disk → **transition to WS002 carries receiver + food + bandage**; **WS001 save at CP1 → app restart → Continue resumes at CP1 with inventory**; **WS001 pause** freezes and resumes; **WS002** three signal markers → 2.4 m drop costs a little health → overlook climb → complete (token deliberately skipped); **WS003** dry-route token → three ledges → complete; **WS003 fail after CP1 → retry** restores checkpoint, objectives and inventory, then completes.

Bots drive input only (move/look/grab/use) and run at 3× time scale. They are traversal **regression evidence, not human playtests**.

## Not yet run
- **Human playthroughs (M1-36, 5× L1→L3) and all device/touch tests: BLOCKED (no Android device, KI-001).**
- Batch-mode reruns of the M1 suites: the interactive Editor stayed open for MCP work (one Editor per project), so M1 suites ran through the Editor's test runner. The batch command (`tools/run_unity_tests.sh`) was verified in M0.

## Next action and owner
- Dev: build the M1 EditMode/PlayMode suites alongside the systems (M1-33/34).
