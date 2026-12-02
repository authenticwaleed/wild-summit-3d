# Test Report

Status: IN PROGRESS · Last updated 2026-12-02 (D-74…D-83)

Rules: record the command, exit code, results and log path for every run. Static data checks are **not** gameplay validation. Unrun tests are never reported as passed.

## Kids audience, menu, rendering optimisation, kids' guide, footsteps (2026-12-01, D-74…D-77)

Runs via the MCP test runner in the open 6000.3.29f1 Editor; device runs on the Pixel 6 emulator (`WS_Pixel6`, development APK, `adb … --es ws_autoplay <mode>`).

| Run | Suite / check | Result | Notes |
|---|---|---|---|
| job 34195f6a | EditMode | **77/77** | After D-74: every-2nd-tap Next-level rule, children-only config check |
| job 5fc4698d | PlayMode (menu + ads subset) | **5/5** | Four-button menu + Play popup, Rate in Settings, Daily card, banner layout, Next-level ad on the 2nd tap |
| job 26a69e79 | PlayMode (guide + grown-up check subset) | **5/5** | KidsGuide cards/arrows/replay, stuck hint, grown-up check, banner, Rate |
| job 024d0f0b → final | EditMode `RenderOptimisationTests` | **passed** | WS001/WS003/WS005: per-colour triangles, shadow geometry, colliders, checkpoints, climb surfaces and guide line identical; draw units cut > 75 % |
| job ad2a8d88 → 188fa927 | EditMode (full) | 79/80 → **81/81** | The old audio test expected 4 step variants; updated to 6 per surface + wood (D-77) and a footstep-surface test added |
| job 8765fcd8 | PlayMode (full) | **62 passed, 0 failed**, 2 skipped (explicit QA captures) | Duration 274 s |
| aapt `dump permissions` | Debug APK | **PASS** | No `AD_ID` / `ACCESS_ADSERVICES_*` permissions (AndroidManifestPatcher) |
| `ws_autoplay guide` | Emulator | **PASS** | WS001: 4 cards, ring on stick/look/jump, game frozen (timeScale 0); after the last card time resumes, arrows shown (12.4 s left), level remembered. WS004: 2 cards, same hand-back |
| `ws_autoplay stats` | Emulator render counters | see table | ProfilerRecorder averages over 30 frames at each checkpoint |
| `ws_autoplay 1` | Emulator, optimised build | **PASS** | Robot playthrough of all five levels: WS001 1:06, WS002 1:25, WS003 1:07, WS004 and WS005 done, falls 0, hp 100 (same as before the optimisation) |
| Release .aab | `Wild Summit/Build/Android Release AAB (signed)` | **Succeeded**, `jarsigner -verify` OK | 0.5.0 (1), target API 36, 80.7 MB; combiner ran on every scene; bundle manifest has no `AD_ID` / `ACCESS_ADSERVICES_*` |
| Privacy link (release .aab, 22:32) | bundletool `build-apks --connected-device` + `install-apks` on the emulator, tap main menu **Privacy policy** | **PASS** | The grown-up check appears (7 × 6); the right answer sends `android.intent.action.VIEW` with the Blogger policy URL to Chrome. The page itself returns HTTP 200 publicly |
| Owner phone bugs (23:00–23:45) | EditMode full | **81/81** | After the walking-sound change (D-78) and the bug fixes |
| | PlayMode full (sprint 5.6 m/s) | **65 passed, 0 failed**, 2 skipped (explicit) | New: `FailCard_TakesRealTaps_NotBlockedByFade_AllButtonsInsideCard` (KI-031), `WS004_PocketBelowShelf_IsNoLongerATrap_ClimbOutToTheRoute` and `Stuck_ForAWhile_OffersCheckpoint_YesTakesYouBack` (KI-032); all route bots pass at the faster sprint (D-80) |
| | Emulator `ws_autoplay failcard` + `adb input tap` | **PASS** | Setback card bright (fade 0.00); a real tap on Retry hands control back |
| | Emulator: real tap on the HUD map button | **PASS** | Map renders; no `samples were requested` / `EndRenderPass` errors in logcat (KI-033), so no development-console popup |
| | Release .aab 23:42 | **Succeeded**, `jarsigner -verify` OK | 0.5.0 (1), privacy link set, test ads |
| Level 1 gear (2026-12-02, D-81) | EditMode full | **83/83** | New `GearTests`: 10 pieces with badge, icon and name; every piece on solid ground, none buried |
| | PlayMode full | **67 passed, 0 failed**, 2 skipped (explicit) | WS001 route bot collects all 10 (rope and helmet detours, 8 on the route) and finishes; `WS001_ExitLockedUntilAllTenGear_GuideFindsTheMissingPiece`; `WS001_Gear_RestoresFromCheckpoint`; guide test updated (first stretch's gear before the first waypoint); kids-guide test: 5 cards |
| | Emulator `ws_autoplay 1` | **PASS** | All five levels done; WS001 1:08 with all 10 pieces (the exit refuses otherwise) |
| | Emulator `ws_autoplay guide` | **PASS** | WS001 shows 5 cards incl. "Find your gear"; banner "Gear 0/10 · …"; helmet badge by the tent visible at the start |
| | Release .aab 2026-12-02 00:45 | **Succeeded**, `jarsigner -verify` OK | 0.5.0 (1), 82.0 MB |
| Gear in every level (2026-12-02, D-82) | EditMode full | **91/91** | `GearTests` for WS001–WS005: 10 pieces each with badge/icon/name, all on solid ground, none buried (WS002 crampons moved under the crawl roof after this check caught them inside it) |
| | PlayMode: five full-route runs | **5/5** | Each robot collects all 10 pieces and finishes (gear required) |
| | PlayMode full | **67 passed, 0 failed**, 2 skipped (explicit) | Shortcut tests run with the gear lock off |
| | Emulator `ws_autoplay 1` (gear required) | **PASS** | All five levels done (WS001 1:08, WS002 1:26, WS003 1:07, …) with all 10 pieces in each |
| | Emulator `ws_autoplay guide` | **PASS** | WS004 opens with "Find your gear" (card 1/3); banner "Gear 0/10 · …"; arrows lead to the first piece |
| | Release .aab 2026-12-02 14:35 | **Succeeded**, `jarsigner -verify` OK | 0.5.0 (1), 82.0 MB |
| Forgotten gear highlight (2026-12-02, D-83) | EditMode full (job b390e3bd) | **92/92** | New `RedBeam_MaterialAndShader_AreReady`: material in Resources, `WildSummit/GearBeam` supported, no shader errors, red, transparent queue |
| | PlayMode full (job 8efbfc11) | **68 passed, 0 failed**, 2 skipped (explicit) | New `WS001_ForgottenGear_RedBeamsAtTheLockedExit_AndPinnedOnTheMap`: map pins 3 missing pieces and shows 7/10; no beams before the exit; after the exit refuses, beams on exactly the 3 missing pieces, 60 m+ tall, facing the camera; collecting one puts its beam out; checkpoint retry keeps beams exactly on missing pieces. All five route robots still pass |
| | PlayMode gear subset after the bolder beam (job 73437423) | **3/3** | Beam width 1.4–5.5 m, deeper red |
| | Emulator `ws_autoplay beams` (debug APK 17:38, installed 17:39:08) | **PASS** | WS001: exit refused with 3/10, 7 beams lit, map 7 pins, title "Map · Gear 3/10". Screenshots from the cliff top and the start beach: bold red beams visible across the level. The first device run (17:12, thinner pale beams) led to the bolder beam |
| | Release .aab 2026-12-02 18:34 | **Succeeded**, `jarsigner -verify` OK | 0.5.0 (1), 82.0 MB; bundle manifest permissions: INTERNET, VIBRATE, ACCESS_NETWORK_STATE, WAKE_LOCK, FOREGROUND_SERVICE (no `AD_ID` / `ACCESS_ADSERVICES_*`) |
| Release with the owner's AdMob ids (2026-12-02 20:58) | `AndroidRelease.Build()` | **Succeeded**, `jarsigner -verify`: jar verified | 0.5.0 (1), 82.0 MB; AdsBuildStep: "REAL AdMob ids from .env"; the manifest's AdMob app id is not Google's test id; privacy URL set; no `AD_ID` / `ACCESS_ADSERVICES_*` permissions; the repo's ad config was restored to test ids after the build |
| Store screenshots (2026-12-02) | Emulator `ws_autoplay shots` (robot playthrough of all 5 levels, RESULT PASS) + `storeshots` | **4 chosen**, 1920 x 1080 RGB PNG | See STORE_LISTING §7.3 |

### Device render counters at each level start (CP0), baseline → optimised (D-75)

Baseline = build before the combiner existed; optimised = final build (16 m cells, 8 m for small shadow casters, big shadow casters as their own chunks, one palette material, vertex weld).

| Level | Batches | SetPass | Triangles | Vertices | Shadow casters |
|---|---|---|---|---|---|
| WS001 | 990 → **246** (−75 %) | 39 → 35 | 213k → 228k | 562k → 557k | 264 → 30 |
| WS002 | 1,288 → **370** (−71 %) | 37 → 33 | 327k → 349k | 905k → 882k | 360 → 53 |
| WS003 | 1,187 → **440** (−63 %) | 42 → 37 | 376k → 394k | 1,050k → 1,027k | 396 → 46 |
| WS004 | 1,265 → **312** (−75 %) | 45 → 41 | 284k → 314k | 775k → 804k | 357 → 49 |
| WS005 | 1,037 → **284** (−73 %) | 33 → 31 | 270k → 309k | 733k → 782k | 373 → 52 |

Triangles drawn are 5–14 % higher at the level starts because a merged chunk is culled as a whole; the levels' triangle totals are unchanged (nothing removed, nothing simplified). Draw calls, the main mobile CPU cost, fall by about 70 %; shadow casters by about 87 %. The emulator holds 60 fps in both builds, so it says nothing about frame time on real phones: a physical low/mid-range phone profile is still pending (KI-001/KI-012).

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

## M1 art pass + Android emulator (2026-11-30)
**Automated (open Editor, MCP runner), final state:** EditMode **54/54** (job 81570a63), PlayMode **17/17** (job c46ba394). Console: 0 errors / 0 warnings.

**Emulator:** Android Emulator 37.3.10, AVD `WS_Pixel6` (Android 15 / API 35, arm64, 1080×2400 landscape), host GPU. Install with `adb install -r` → Success.

| # | Test | Result | Evidence |
|---|---|---|---|
| E1 | Cold launch (fresh install, `pm clear`) | PASS: launch 0.4 s to first frame, menu shown, no exceptions | logcat; screenshots |
| E2 | Autoplay L1→L3 (`--es ws_autoplay 1`, dev build only) | **PASS**: WS001 0:23 token ✓ · WS002 0:34 (1 designed fall, hp 94) · WS003 0:22 token ✓; load ≈1.1 s/level; 0 exceptions; 0 crash entries; PSS 273 MB | logcat `[WS-AUTOPLAY] RESULT PASS` (run twice) |
| E3 | Manual: New Expedition → walk with touch stick | PASS | screenshots |
| E4 | Settings: change sensitivity + invert, reopen | PASS: values persist; `settings.json` + `.bak` written | screenshots, `adb shell ls` |
| E5 | Save on device | PASS: `campaign.json` (CP0, hp 100) + `.bak` | file contents via adb |
| E6 | Pause button → pause menu → Quit → confirm → menu | PASS | screenshots |
| E7 | Kill app → relaunch → **Continue** → resumes at checkpoint | PASS | screenshots |
| E8 | App to background (Home) → return | PASS: auto-paused | screenshot |
| E9 | Android Back → pause | PARTIAL: 2nd and later presses toggle pause/resume; **1st press after launch is swallowed** (KI-014) | screenshots |

**Bugs found on the emulator and fixed (re-verified on device):** main-menu title overlapped the first button on 20:9 screens; level-select Back button covered level 2 and Credits Back covered the text (layout rect height not synced: `UiKit.Layout`); quick-slot label wrapped as "Bandag/e"; modal cards let the menu show through (now opaque); Back never paused with predictive back enabled (D-49); Android save emitted an SELinux `link` denial on every write (Android now uses the move-based replace directly).
**Limits:** emulator FPS (~60) uses the Mac GPU and is **not** phone performance; touch was injected with `adb input` (single-finger), so two-finger climbing feel is unverified. A physical phone test is still required (M1-36).

## Third-person phase 1 (2026-11-30)
**Automated:** EditMode **56/56** (job f545c4f9). PlayMode **30/30** (job cbb92ace). All route bots (L1–L3 climbing, mantling, pickups, save/continue, fail/retry) now run in **third person by default**. Console clean.

New tests:

| Test | Requirement checked |
|---|---|
| `ThirdPerson_MoveAndOrbitCamera_Simultaneously` | Stick + right-side look at the same time: camera turns 70–90°, player moves and runs toward the camera direction |
| `ThirdPerson_BodyTurnsSmoothlyTowardMovement_CameraStays` | Turn is smoothed, not instant; ends facing the movement direction (±5°); camera unchanged |
| `Crouch_TogglesHeightAndSpeed_ThenStandsUp` | Capsule < 1.3 m; speed ≈ half walk; stands back up |
| `ThirdPerson_CameraCollision_StaysInsideTheCanyon` | Back to the cliff: camera stays in front of the rock and the follow distance shortens |
| `ViewToggle_SwitchesFirstAndThirdPerson` | Arms hidden in third person, shown in first; choice saved |
| `ThirdPerson_AnimatorFollowsRunAndStop` | Sprint speed reaches the Animator; returns to idle |

**Rig QA:** pose captures in `Docs/QA/Captures/rowan/` (idle, walk, run, crouch idle/walk, jump, climb, mantle). The first captures were wrong because edit-mode skinning was stale; fixed by baking the pose. Skinning verified: all 604 lower-leg vertices are weighted to leg/foot bones.

**Emulator (Android 15):**
- Autoplay L1→L3 in third person: **PASS**, 0 exceptions.
- Manual: a right-side swipe orbits the camera 90° independently of Rowan; then the joystick runs Rowan in the camera direction and he turns to face it.
- 0 exceptions.

## Guide, map, mute, 360° movement (2026-11-30)
**Automated:** EditMode **56/56** (job bf047d5e). PlayMode **24/24** (job 5862fabd, run with the Editor *unfocused* after the harness fix, KI-022). Console clean (the audio-listener warnings are gone).

New PlayMode tests:

| Test | What it checks |
|---|---|
| `Movement_AnalogStick_MovesAtAnyAngle_360` | Stick at 45°/135°/225°/300° moves within 6° of that angle |
| `Guide_PointsAtCurrentObjective_AndShowsOnHud` | Targets the receiver in WS001; the setting hides it |
| `QuickMute_SilencesMusic_AndRestores` | Music volume drops to 0 and comes back |
| `Map_OpensWithRender_AndClosingResumes` | Map opens with a render; closing resumes the game |

**Emulator (API 35):**

| Check | Result |
|---|---|
| Menu mute | Icon changes to muted; `settings.json` saves `musicOn/soundOn: false` |
| Guide in WS001 | Gold marker "47 m" over the shelter |
| Map | Top-down render with you / objective / checkpoints / exit + legend; Close resumes play |
| Pause screen | Mute button present |
| Exceptions | 0 throughout |

**Tool verification:** glTFast imports `Rowan_FullBody.glb` (GltfImporter: 15,372 tris, 51 bones, 19 clips) and the arms (4,704 tris, 16 clips). Blender 5.3.0 headless import: 51 bones, 19 actions.

## UI polish + art pack + audio (2026-11-30)
**Automated (MCP runner):** EditMode **56/56** (job b3258775: +2 audio tests), PlayMode **20/20** (job 1c835cca: +2 UI regression tests, +1 audio walk/jump test). Console: 0 errors / 0 warnings.
**Bugs found and fixed:**
- **TMP outline on hidden panels threw `NullReferenceException` on device.** The level picker came out empty. TMP's `SetOutlineThickness` uses a field set only in Awake, so the outline is now deferred until the text is first shown (`DeferredTextOutline`). The new `UiTests.LevelPicker_BuiltWhileHidden…` reproduced it in the Editor first.
- **Android Back didn't close Select Level / Credits.** Fixed.
- **Button highlight and modal band had hard edges.** Replaced with a rounded fading gloss sprite.

**Emulator (API 35):**

| Test | Result |
|---|---|
| Fresh install launch | 0 exceptions; logo, menu and 3D backdrop render |
| Select Level | Chapter cards, lock icons, scroll; Back closes it |
| Settings | Two columns + Music/Sound volume |
| HUD in level | Portrait, icon bars, round controls, HD item icons in slots |
| Results screen | Renders correctly |
| Autoplay L1→L3 | **PASS**, 0 exceptions |
| Audio | Android reports an active AAudio media track from the game (`dumpsys audio`: `state:started`) |
| Autoplay save isolation | Fresh data → only `autoplay-save/` created |

**Not verified by ear (KI-021).**

## Phase 2: animations + climbing, and the Continue fix (2026-11-30)
**Automated (MCP runner):** EditMode **59/59** (job 1f00649a: +3 animation-set tests). PlayMode **32 passed, 1 skipped** (job 58599f9e; the skip is the explicit-only QA capture test, by design). Console: 0 errors / 0 warnings.

New tests:

| Test | Checks |
|---|---|
| `AllAuthoredClips_Exist_WithLengthAndLoopFlags` | 15 clips exist, correct lengths and loop flags, every clip keys the whole body |
| `Locomotion_BlendThresholds_MatchMotorSpeeds` | idle/walk/jog/sprint at 0/1.5/3.5/5.0; all states present |
| `BodyPrefab_HasAnimatorThirdPersonDriverAndClimbIK` | body prefab wiring |
| `Climbing_PlantsHandsAndFeetOnWall_ThenReleasesAfterMantle` | while climbing: IK weight > 0.9, Animator in Climb, both hands within 0.25 m of the wall plane and above the chest, foot on the wall; after the mantle the IK releases |
| `Continue_WhenSavedLevelNotBuilt_StaysSafe_AndFailedLoadReturnsToMenu` | KI-025 regression: Continue and StartLevel refuse an unbuilt level; a failed scene load returns to the main menu |
| `QA_CaptureClimbingPoses` (explicit) | renders `Docs/QA/Captures/climb/*.png` |

**Visual review:** 12 pose captures (`Docs/QA/Captures/rowan`) and 7 climbing close-ups (`Docs/QA/Captures/climb`). The first climbing captures showed the torso leaning away from the wall and the climbing camera too far back; both were fixed and re-captured.

**Emulator (API 35), new debug APK:**

| Test | Result |
|---|---|
| Autoplay L1→L3 (third person) | **PASS**, 0 exceptions (run twice) |
| KI-025 repro: finish L3 → Main menu → Continue | Shows "More levels coming soon"; Close opens level select; 0 exceptions (before the fix: stuck loading + NullReferenceException spam) |
| Replay L1 from level select | Loads; 0 errors in logcat |
| Continue with a save on a built level | Loads the level |

## Level 1 expansion (WS001 v2, 2026-11-30)
**Automated (MCP runner):** EditMode **59/59** (job 5198cbca). PlayMode **33 passed, 1 skipped** (job 6bb2aced; the skip is the explicit-only QA capture test, which also passed when run by name, job 157391a6). Content validator: 0 issues.

New or changed tests:

| Test | Checks |
|---|---|
| `WS001_WreckedShore_CompletesFromCP0_WithToken` (rewritten) | Full v2 route: note token, supplies, crouch under the palm, trunk jump, 4 stepping stones, shelf, CP1, mantle, practice wall, traverse under the overhang, rest, summit wall, receiver, CP2, exit; rest prompt cleared after the climb-out (KI-026) |
| `WS001_SaveAtCP1_ContinueAfterRestart_RestoresCheckpoint` (updated) | Reaches the new CP1 through the beach section; resumes at (−24, 0.9, 68); no intro on continue |
| `Guide_FollowsRouteWaypoints_ThenObjective_AndShowsOnHud` (was Guide_PointsAtCurrentObjective) | Arrow targets the next route waypoint, then the receiver after the last waypoint |
| `Intro_PlaysOnFreshStart_LocksInput_SkipReturnsControl` (new) | Intro on a fresh start: Cutscene state, input locked, HUD hidden, timer frozen, Rowan still; skip returns control and HUD; no intro after a retry |
| Climbing IK + QA capture (updated) | Use the new practice wall (face z = 86) |

**Emulator (API 35), debug APK 78.4 MB:**

| Test | Result |
|---|---|
| Autoplay L1→L3 | **PASS** twice, 0 exceptions, 0 Unity errors in logcat. WS001 1:06 (was 0:23), WS002 0:34, WS003 0:22 |
| Intro on device | Plays 10.5 s; letterbox, title and subtitle in the bar, "Tap to skip"; blends back to Rowan |
| Screenshots of each section | Prompts, guide distances, stepping stones, fences, results 1:06 |
| Issues found and fixed | Intro title overlapped the scene (moved into the bar); rest prompt stuck after the mantle (KI-026); the bot walked off the headland corner (fences added, which also protect players) |

## Level 2 expansion (WS002 v2, 2026-11-30)
**Automated (MCP runner):** EditMode **59/59** (job a96fdba7). PlayMode **34 passed, 1 skipped** (job 3bc7fc14; the skip is the explicit-only QA capture). Content validator: 0 issues.

| Test | Checks |
|---|---|
| `WS002_FernTrail_FollowsFiveMarkers_SafeDescent_Completes` (replaces the 3-marker route) | Maze path, story note opens with **no token**, beam shown only on the current marker (1 → 2), food, log crossing without slipping, crawl under the rocks, CP1, five terraces + 1.2 m hop, step-ledge descent with **no health loss**, Sol's note, overlook climb, all 5 markers, CP2, exit, survey tag skipped |
| `WS002_LongDrop_Hurts_StepLedgesAreSafe` (new) | 4 m drop costs > 5 health but is not fatal; the step ledges beside it cost nothing |

Route-bot fixes made while building (bot-only, not gameplay): climb helpers accept a direct pull-up (mantle) on short faces; grab aim raised to 1.5 m above the standing surface; ledge hop taken from the edge. Level change from testing: the hop gap was narrowed from 1.4 m to 1.2 m to be forgiving on touch screens.

**Emulator (API 35), debug APK 78.4 MB:** autoplay L1→L3 **PASS**, 0 exceptions, 0 Unity errors. WS001 1:06, **WS002 1:22** (was 0:34), WS003 0:22. Screenshots confirm: maze foliage, stream + log prompt, one beam at a time in each marker's colour, terraces, hop and drop prompts, overlook marker.

## Route guide line + selection ring (D-62, 2026-12-01)
**Automated (MCP runner):** EditMode **59/59** (job 8d857219). PlayMode **36 passed, 2 skipped** (job e5d0040a; the skips are the two explicit-only QA capture tests, both passing when run by name).

| Test | Checks |
|---|---|
| `PathLine_ShowsStretchAhead_FollowsProgress_RespectsGuideSetting` | WS001 line covers the route (> 150 m); at the start only the stretch ahead is shown; after moving to CP1 progress > 80 m and the start is hidden; Guide setting off hides everything, on shows it again |
| `FocusRing_CirclesTheItemInFocus_AndHidesWhenLookingAway` | Ring hidden with no focus; shown centred under the focused food (< 0.2 m) on the sand; hidden when looking away |
| `QA_CaptureGuideAndFocusRing` (explicit) | Game-camera capture of the ring + pointer and the path line |

**Found and fixed while building:**
- The path line was nearly invisible. The chevron texture generator used Unity's `Mathf.SmoothStep(a, b, t)` (which blends a→b) as if it were a smoothstep edge, so every pixel came out about 20 % opaque. A proper edge function was added, and the line was made bolder (solid strip, outlined chevrons, 0.6 m wide).
- The ring was hidden behind Rowan's body when the item was right in front of him. The ring was enlarged and a floating pointer added above the item.
- One full run had a single failure (`WS003_MossSteps_DryRouteToken_Completes`, "all objectives complete") during a run where the Editor bridge dropped for about 2 minutes. The test passes on its own. Cause: the check could run before the physics step that delivers the reach-trigger event. The climb/mantle helpers now wait two physics steps; the full suite then passed.

**Owner follow-up:** the line was made lighter (pastel, translucent, soft outline); captures re-rendered.

**Emulator (debug APK 78.4 MB):** autoplay L1→L3 **PASS** twice, 0 exceptions, 0 Unity errors (WS001 1:05, WS002 1:22, WS003 0:22). Screenshots show the path line in third person (original and lighter versions).

## Level 3 expansion (WS003 v2, D-63, 2026-12-01)
**Automated (MCP runner):** EditMode **59/59** (job c4c6c17d). PlayMode **37 passed, 2 skipped** (job 51c1dd88; the skips are the explicit QA captures). Content validator: 0 issues.

| Test | Checks |
|---|---|
| `WS003_MossSteps_DryRouteToken_SteppedLine_Completes` | Safe steps down (no health loss), bandage, dry wall, CP1, moss drain on ledge 1, gap jump, **dry route token**, stepped line on wall 3 (three climbs with rests), CP2, exit |
| `WS003_FailAfterCP1_Retry_SteppedAndBareLines_Complete` | Fail after ledge 1 → retry at CP1 restores inventory/objectives and counts one fall; then the **stepped line** on wall 2 and the **bare 10 m direct line** on wall 3 (no fall from full stamina) |
| `WS003_Outro_PanoramaPlaysBeforeResults_AndSkips` | At the exit the panorama plays first (results not yet shown); skipping shows the results |

Found and fixed while building: the third-ledge reach volume started 3 m past the bare line's top edge (the objective would not count there), so it was extended; the "safe" 1.6 m steps cost 2.3 health in one run (edge drop margin), so all steps were changed to 1.2 m (WS003) and 1.3–1.4 m (WS002).

**Emulator (debug APK 78.4 MB):** autoplay L1→L3 **PASS**, 0 exceptions, 0 Unity errors: WS001 1:06, WS002 1:22, **WS003 1:02** (was 0:22). Screenshots: climb arrows, CP1 saved, gap prompt, dry face, waterfall, wall 3, and the letterboxed panorama over the valley before the results.

## Small fixes (2026-12-01)
**Automated:** PlayMode new test `AndroidBack_FirstPressOnNewKeyboardDevice_OpensPause` (adds a fresh keyboard device and queues press + release in one update: the first press must pause, the second resumes). Pause + UI tests re-run: pass. Full suites in the commit run below.

**Emulator (debug APK):**

| Check | Before | After |
|---|---|---|
| First Back press after a fresh launch (in a level) | Nothing; the 2nd press opened pause (KI-014) | **Pause opens on the 1st press**; logcat `[WS-INPUT]` shows the device's first events, then down → pause |
| Quick slots in third person | Bottom-centre bar over Rowan's legs | 2×2 grid top-left above the stick; Rowan clear in the centre |
| Autoplay L1→L3 | PASS | **PASS**, 0 exceptions, 0 Unity errors (1:06 / 1:23 / 1:02) |

**KI-007 trace:** see KNOWN_ISSUES (engine "Auto" rule matched debug-link and configuration types; no network calls).

## Ads polish: banner layout, Next-level ad, rating (D-73, 2026-12-01)
**Automated:** EditMode **76/76** (job d74ea037; new `NextLevel_EveryTap_ButNotAfterLaunch_AndAMinuteApart`). PlayMode full suite **58 passed, 2 skipped, 0 failed** (job ab62451b). New tests:

| Test | Checks |
|---|---|
| `Banner_NeverCoversCardsOrMenuButtons` | With a simulated 160 px banner: Level select, Daily, Results and Settings card bottoms are above the banner and card tops are on screen; every main-menu button is above the banner; without a banner the cards are centred |
| `Ads_NextLevel_ShowsInterstitialThenLoadsNextLevel_MinuteApart` | Next level → interstitial → next level loads; a second Next within a minute loads with no ad |
| `Credits_HasRateButton_AskOnlyAfterThreeLevels_Once` | Rate button present; ask only after 3 finished levels, once; store URL format |

Test fixes during the run: the Next-level test now unlocks WS004/WS005 first (real play unlocks them by finishing levels).

**Emulator (owner screenshot follow-up):**
- **Banner width:** the plugin's `GetDeviceSafeWidth` returned 914 dp (the full 2400 px) although Android's safe area is x=128, width 2272 px on this cutout screen, so the banner ran 128 px off the right edge. After switching to `Screen.safeArea`, the logged banner geometry is **2270×162 px**; the OPEN button is fully visible.
- **Screens with the banner:** main menu, level map, Daily card, Settings and results all keep their buttons above the banner.
- **Next level:** Google's test interstitial (countdown bar, then ✕) shows; after closing, "next level loaded=WS005"; 0 exceptions.

## Ads and release build (D-71/D-72, 2026-12-01)
**Automated:** EditMode **75/75** (job 1807c90d; 5 new `AdsTests`: pacing, launch grace, 3 per 10 min, no interstitial after a rewarded ad, disabled config, `.env` parsing, repo holds only test ids). PlayMode full suite **55 passed, 2 skipped, 0 failed** (job 8b84f656), including `Ads_FailCard_RewardedRevive_FullHealth_AdAssisted_BannersOnlyOffGameplay` and `Ads_Daily_NoReviveOffer`. After the banner-refresh fix: the 4 ad-related tests re-run **4/4** (job e6180fb4).

**Release build:** `WildSummit-0.5.0-1.aab` Succeeded, 0 errors; `jarsigner -verify` → "jar verified" (upload key). The debug APK of the same code: `aapt` shows com.wildsummit.game, versionName 0.5.0, versionCode 1, targetSdk 36; permissions INTERNET, ACCESS_NETWORK_STATE, VIBRATE, AD_ID, ACCESS_ADSERVICES_AD_ID/ATTRIBUTION/TOPICS, WAKE_LOCK, FOREGROUND_SERVICE (WorkManager inside the ads SDK; no foreground-service type). `zipalign -c -P 16` PASS.

**Emulator:** autoplay L1→L5 PASS with the ads SDK, 0 exceptions. A normal launch shows UMP (gdprApplies=0 here), SDK ready in about 1.5 s, and Google's "Test Ad" adaptive banner on the main menu, clear of the buttons. The ad smoke run hit a DNS outage in the emulator ("Unable to resolve host"): the game kept working with no errors, and banner, interstitial and rewarded loads failed gracefully and were scheduled for retry. That counts as offline evidence; a real-network interstitial view on the emulator is still to be repeated.

## Level 5 and Daily Climb (D-69/D-70, 2026-12-01)
**Automated (MCP runner):** EditMode **70/70** (job 9300f712; 5 new Daily Climb tests). PlayMode full suite **53 passed, 2 skipped, 0 failed** (job 0d02c0a7). Content validator 0.

| Test | Checks |
|---|---|
| `Pick_SameDateSamePick_…` | Same date = same pick; levels and all 4 twists vary over a month; only finished levels; nothing finished = no daily |
| `TimeTrial_TargetIsBestPlus15Percent…` | 62 s best → 75 s target; no best time → explorer |
| `Succeeded_FollowsTheTwist` | Time, setbacks (hits count), collector, explorer rules |
| `Streak_ConsecutiveDaysGrow_…` | Streak across month and year ends; same day counts once; a missed day resets; best streak; badges |
| `Unlock_AfterFinishingLevel2` | Locked until Level 2 is finished |
| `WS005_BrokenCrossing_AnchorClimbPlanksWreck_Completes` | Full route, anchor in the pack, safe ledges, CP1, bridge, wreck token, post, CP2, 3 stars; no route line; 4 cracked planks |
| `WS005_CrackedPlank_GivesWayAfter2s_GorgeFall_RetryAtCP1_PlanksRestored` | Warning text, ≥ 1.9 s, gorge fail cause, CP1 respawn, plank restored |
| `Daily_Explorer_NoArrow_NoCheckpoints_Isolated_FinishExtendsStreak` | Replay mode, arrow off, CP1 ignored, streak 1 on finish, campaign untouched |
| `Daily_NoSetbacks_RockHit_EndsAttempt_RetryStartsFresh` | A rock hit fails with the daily cause; the retry resets the clock, falls and hits at CP0; no streak |
| `DailyCard_ShowsLevelTwistStreak_LockedDisablesPlay` (UI) | Menu button; card texts; locked = Play disabled; Back closes |

Test fix during the run: the retry assertion now checks the clock at the moment of retry (tests run at 3× time).

**Emulator:** autoplay L1→L5 PASS, 0 exceptions, 0 Unity errors (WS005 0:42); showcase screenshots of the level map, Settings and the Daily Climb card ("5. Broken Crossing · No setbacks").

## Earned stars and vibration (D-67/D-68, 2026-12-01)
**Automated (MCP runner):** EditMode **65/65** (job 67c36376, 6 new). PlayMode full suite **48 passed, 2 skipped, 0 failed** (job 126e1477; skips = explicit QA captures). Content validator: 0 issues.

| Test | Checks |
|---|---|
| `LevelStars_FinishedCleanDiscovery_RulesHold` | 3 for a perfect run; a fall or a hazard hit loses "no setbacks"; finishing always gives 1; no stars without finishing |
| `Progression_KeepsBestStars_…` | First finish is not a "record"; replays can improve; worse runs never lower; ad-assisted runs count only as finished |
| `LegacySave_WithoutStarRecord_DerivesStarsFromFallsAndToken` | Old saves: clean + token = 3; falls, no token = 1; unfinished = 0 |
| `SaveJson_RoundTripsBestStars_OldJsonHasNoStarRecord` | `bestStars` survives JSON; old records and checkpoints load with no stars and 0 hits |
| `Haptics_SwitchedOff_…`, `Haptics_EveryEventHasAShortDistinctPattern` | Switch off = no pulses; duplicates in one beat dropped; every pattern 450 ms or less; a hit is stronger than a grab |
| `Stars_FinishWithoutDiscovery_TwoStars_RevealWithVibration_Saved` (PlayMode) | WS003 finished without the dry route: finished + no setbacks earned, discovery dim; objectives and completion vibrate; 2 star chimes/vibrations; best stars saved |
| `LevelPicker_ShowsEarnedStarsPerLevel_AndChapterTotals` (PlayMode UI) | "5 / 9" chapter total; gold vs dim stars per tile; no stars on unfinished levels |
| Rockfall tests (updated) | Warning and hit vibrate; the hit counts as a setback; a fatal hit vibrates once |

**Emulator (debug APK):** autoplay L1→L4 PASS, 0 exceptions, 0 Unity errors. `[WS-HAPTICS] vibrator=True amplitude=True sdk=35`. `dumpsys vibrator_manager` lists 102 vibrations from `com.yourstudio.wildsummit`. Showcase screenshots: WS004 results (3 stars with captions), level map (Beach Camp 3/3, Lost Jungle 8/9, Fern Trail 2 stars), Settings with the Vibration switch. `aapt dump permissions`: INTERNET (KI-007, unchanged) + VIBRATE (new, normal permission).

## Level 4 River Bend (D-66, 2026-12-01)
**Automated (MCP runner):** EditMode **59/59** (job 68288391). PlayMode full suite **45 passed, 2 skipped** (job 7440e193; the skips are the explicit QA captures), then the new regression test plus the intro/outro tests after the KI-027 fix: **3/3** (jobs 2edbc9c1, 267b5166); final full suite on the committed code: **46 passed, 2 skipped, 0 failed** (job 262f47f6). Content validator: 0 issues.

| Test | Checks |
|---|---|
| `WS004_RiverBend_RockfallInCover_StonesAndCrate_Completes` | No route line (D-65); 3 rockfall stretches; safe descent; alcove-to-alcove in calm windows with no hit; CP1; 7 stones + sprint jumps; crate token; objective; CP2; finish at 100 health |
| `WS004_FallInRiver_SweptAway_RetryAtCP1_StonesComplete` | Walking into the river fails with `fail.river`; fail screen; retry respawns at CP1; stones route completes |
| `WS004_Rockfall_WarnsWithShadowAndPebbles_Hits35_AlcoveIsCover` | Warning ≥ 2 s with shadow (alpha > 0.3), pebbles and falling rocks; one hit = −35 health and no fail; in the alcove both stretches drop again with no damage |
| `WS004_Rockfall_FatalHit_FailsWithRockfallCause_RespawnResetsRocks` | At 30 health a hit fails with `fail.rockfall`; retry resets the cycle and clears the rocks |
| `WS003_LeaveDuringOutro_NextLevelStartsCleanAndPlayable` | Regression KI-027: leaving WS003 mid-outro leaves no cutscene state; input live; no stale results; Rowan moves in WS004 |

Found while testing: the first Android run failed with "WS004 intro never ended" plus a NullReferenceException in `PlayerCameraRig.PlayIntro` (KI-027, fixed above). After the fix: **emulator autoplay L1→L4 PASS**, 0 exceptions, 0 Unity errors: WS001 1:06, WS002 1:26, WS003 1:07, WS004 0:55 (rockfall crossed in cover, crate found). Trap demo (`--es ws_autoplay traps`) PASS: bridge collapse, sprint across, surge sweep, crossing in the calm, rock hit −35, safe in the alcove. Video: `Builds/Videos/trap_demo.mp4` (local, not committed).

## Death traps (D-64, 2026-12-01)
**Automated (MCP runner):** EditMode **59/59** (job 7df48a40). PlayMode **41 passed, 2 skipped** (job 6bc8c489; the skips are the explicit QA captures). Content validator: 0 issues.

| Test | Checks |
|---|---|
| `WS002_RottenBridge_WarnsTwoSeconds_Collapses_RespawnRestoresIt` | Stepping on starts the warning; collapse ≥ 1.9 s later (2.0 s by design); falling into the ravine = fail screen; retry → bridge intact with collider on |
| `WS002_RottenBridge_SprintAcross_BeatsTheCollapse` | Sprinting across reaches terrace 4b, no fail; the bridge still gives way behind |
| `WS003_WaterfallSurge_WarnsThenSweepsAnyoneInTheZone` | Warning always precedes active; standing in the zone while active = fail; retry resets the cycle |
| WS002/WS003 route bots (updated) | WS002 takes the safe west climb; WS003 waits for a calm window, then crosses (both runs) |

Found while testing (test harness only): the bridge warning starts as the capsule touches the bridge's edge, so the test now walks fully onto the planks; the Android autoplay's climb/mantle helpers now also wait two physics steps before checking triggers (the first device run failed its dry-route token check one step too early; the editor helpers already had this).

**Emulator (debug APK):** autoplay L1→L3 **PASS**, 0 exceptions, 0 Unity errors: WS001 1:06, WS002 1:25 (safe climb), WS003 1:07 (waited for the calm: "crossed the waterfall in the calm"). Screenshots show the surge warning toast, the wait-for-calm prompt and the crossing.

## Not yet run
- **Human playthroughs (M1-36, 5× L1→L3) on a physical phone: BLOCKED (no physical device, KI-001).** Emulator tests above are done.
- Batch-mode reruns of the M1 suites: the interactive Editor stayed open for MCP work (one Editor per project), so M1 suites ran through the Editor's test runner. The batch command (`tools/run_unity_tests.sh`) was verified in M0.

## Next action and owner
- Dev: build the M1 EditMode/PlayMode suites alongside the systems (M1-33/34).
