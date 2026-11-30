# Test Report

Status: IN PROGRESS · Last updated 2026-11-30 (M0)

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

## Not yet run
- PlayMode suite: no runtime code exists yet (M1-34).
- All gameplay, device and manual tests (M1+). **Device tests are BLOCKED: no Android device connected.**

## Next action and owner
- Dev: build the M1 EditMode/PlayMode suites alongside the systems (M1-33/34).
