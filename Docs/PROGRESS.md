# Progress

Status: **M1 implementation complete — gate BLOCKED on a device** (install + 5 human playthroughs) · M0 VERIFIED and pushed · 2026-11-30

## Milestone report — M1 (prototype, levels 1–3)
**Status:** IN PROGRESS: all implementation items done and automated-verified; **gate BLOCKED** until the owner connects a phone (KI-001).

| Evidence | Result |
|---|---|
| Compile | 0 errors / 0 warnings across 9 runtime + editor + 2 test assemblies |
| EditMode | **54/54** |
| PlayMode | **17/17** (11 motor + 6 route bots: L1/L2/L3 complete, L3 fail→retry, save/continue after restart, pause, L1→L2 transition) |
| Content validator | PASS, 0 errors (catalog, §21 graph, manifests, scenes/build for L1–3) |
| Android | debug APK 61.5 MB + release-config APK 34.9 MB, both 0 errors; arm64-v8a; minSdk 25 / target 36; 16 KB aligned |
| Device install, touch, 5 playthroughs | **BLOCKED** (no device) |

**Owner steps to finish M1:**
1. Connect an Android phone (USB debugging on) → I install `WildSummit-debug.apk` and check logcat.
2. Play New Expedition → L1 → L2 → L3, five times, and report time per level, falls, and how climbing feels.
3. I tune from your notes (M1-37), then you approve M1 (M1-40).

**Known gaps:** greybox levels are likely shorter than the target times (KI-012); touch feel is unverified (KI-013); INTERNET permission source still to trace (KI-007).

## Forgotten gear: map pins + red light beams (2026-12-02, D-83)
- **VERIFIED** (EditMode, PlayMode, emulator screenshots). Owner chose both highlights, with the beams switched on at the locked exit.
  - Map: every missing piece is pinned with its own picture inside a pulsing red ring; title "Map · Gear n/10"; legend row "Missing gear".
  - Beams: when the exit refuses ("Find N more pieces of gear first! Follow the red lights."), a tall red beam (70 m, own fog-free unlit shader) rises from every missing piece; it goes out when the piece is collected and stays on after a checkpoint retry.
  - Tests: EditMode 92/92 (new beam material/shader test); PlayMode full 68 passed / 0 failed / 2 explicit skips (new `WS001_ForgottenGear_RedBeamsAtTheLockedExit_AndPinnedOnTheMap`); emulator `ws_autoplay beams` PASS with screenshots.
  - First device check showed the beams too thin and pale on a phone; widened (1.4–5.5 m) and made a deeper, more solid red, then re-checked.

## Kids audience, new main menu, rendering optimisation, kids' guide (2026-12-01, D-74…D-76)
- **Children-only audience + main menu (D-74): VERIFIED** (tests + aapt).
  - Child-directed ads: rating G, child treatment, under-age-of-consent tag in the UMP request, non-personalised. Advertising-ID permissions (AD_ID, ACCESS_ADSERVICES_*) removed from the built manifest; aapt on the built APK shows none.
  - Next-level interstitial on every 2nd tap, at least 120 s apart, none in the first 30 s. Automatic "rate us" prompt off.
  - Main menu: Play / Settings / Privacy Policy / Exit. Play popup: Continue (only with progress), New Expedition, Daily Climb, Select Level. Credits and Rate moved into Settings. Exit and Back ask before closing.
  - Privacy Policy button: hosted URL once set in `.env`, otherwise an in-game privacy summary. Grown-up check before anything that leaves the app.
  - Tests: `MainMenu_FourButtons_PlayPopupHasModes_ContinueOnlyWithProgress` and `GrownUpCheck_RightAnswerPasses_WrongAnswerBlocks` pass; EditMode 77/77 after D-74.
- **Mobile rendering optimisation (D-75): VERIFIED on the emulator** (final triangle numbers pending).
  - Build-time merge of static, script-free meshes per 16 m cell (8 m for small shadow casters such as trees and bushes) and one palette material for plain-colour kit materials; triangles never removed; gameplay objects untouched. All builds now use `CleanBuildCache`.
  - `RenderOptimisationTests` (WS001/WS003/WS005): identical per-colour triangles, shadow geometry, colliders, checkpoints, climb surfaces and guide line; draw units cut by more than 75 %.
  - Emulator batches at CP0 (baseline → optimised): 990–1288 → 189–382 per level; shadow casters 264–396 → 19–28. Screenshots: correct colours and shadows, no missing geometry. Triangles were higher in that build (coarser culling); the follow-up restores culling, final device numbers: see TEST_REPORT. Full numbers in BUILD_REPORT.
- **Kids' level-start guide (D-76): VERIFIED by PlayMode tests; emulator preview pending.**
  - First play of each level: animated "how to play" cards with the game frozen, a pulsing ring and bouncing arrow on the control being explained; replay from the pause menu. 3D golden guide arrows after the cards and whenever the player is stuck (WS005: stuck hint only).
  - Tests: `KidsGuide_FirstPlayCards_FreezeGame_ThenArrows_RememberedAndReplayable` and `KidsGuide_StuckHint_BringsArrowsBack` pass.
- **Pending:** final EditMode suite run (more EditMode tests were added after the 77/77 run); human phone test (KI-001).
- **Owner next:** AdMob dashboard max ad content rating G + block sensitive categories; real AdMob ids and the privacy-policy URL into `.env`; Play Console target audience under 13 / Families policy.

## Ads polish (2026-12-01, owner requests, D-73)
- **Next level ad:** tapping Next level shows Google's skippable interstitial (countdown, then ✕), then the next level loads. At most one full-screen ad per minute; none in the first 30 s; never blocks.
- **Banner never covers UI:** sized to Android's safe area (the plugin's own "safe width" returned the full width on a cutout phone, so the banner ran 128 px off the right edge). Every modal card and the main-menu strip move above the real banner height.
- **Rate Wild Summit** button in Credits + one ask after the 3rd finished level (no reward, no third-party package).
- **Verified:** EditMode 76/76; new UI test `Banner_NeverCoversCardsOrMenuButtons`; `Ads_NextLevel_…` PlayMode test. Emulator: banner on menu, level map, Daily card, Settings and results all clear of buttons; Next level → interstitial (Google test ad) → Level 5 loaded; 0 exceptions.

## Release build + ads (2026-12-01, owner: "upload this game on playstore today")
- **Done:**
  - Google Mobile Ads 11.7.0 + UMP consent (D-72), placements and pacing per the monetization guide, optional rewarded revive.
  - Signed release **`Builds/Android/WildSummit-0.5.0-1.aab`** (65 MB; `jarsigner -verify` OK; com.wildsummit.game, API 36, 16 KB aligned), built from `.env`.
  - App icon (adaptive, round, legacy) and the 512 px icon, feature graphic, 8 gameplay screenshots (2160×1080).
  - Release docs: `Docs/release/` (store listing, privacy policy draft, Play Console checklist) and `RELEASE_CHECKLIST.md`.
  - The campaign-end text no longer says "prototype".
- **Verified:**
  - EditMode 75/75; PlayMode full suite 55/55 (+2 explicit); ad tests re-run after the banner fix 4/4.
  - Emulator: L1→L5 PASS with the ads SDK, 0 exceptions. The main menu showed Google's "Test Ad" adaptive banner in the bottom strip, clear of the buttons.
  - Ad smoke run (`--es ws_autoplay ads`): banner wanted on menus and off in levels. The emulator's DNS was down in that run, so it doubled as an offline test (no ads, nothing blocked, retries scheduled).
- **Owner next:** back up the upload key + `.env`; AdMob ids and privacy-policy URL into `.env` (rebuild); Play Console closed test (12+ testers, 14 days).

## Level 5 + Daily Climb (2026-12-01)
- **WS005 Broken Crossing (D-70):** collapsed main bridge, ledge path down to the anchor (objective 1), climb to the service landing (CP1), service bridge with missing planks and 4 cracked planks that give way after 2 s over a gorge (`fail.gorge`), wreck ledge (token), bridge post (objective 2). No path line. New kit pieces: Plank, PlankCracked, Rope, Item_Anchor.
- **Daily Climb (D-69):**
  - Main menu card. A date-seeded finished level and one twist: time trial / no setbacks / explorer / collector.
  - Isolated replay with no checkpoints; retries start fresh.
  - Streak, best streak and badges (first daily, 3/7/30 days).
- **Release groundwork (D-71):** package `com.wildsummit.game`, target API 36, version 0.5.0 (1), company "Wild Summit". Signed .aab build reading the upload key from the git-ignored `.env`, plus a `.env.example` template. Upload key created outside the repo (owner must back it up).
- **Verified:** EditMode 70/70; PlayMode full suite 53/53 (+2 explicit); validator 0; emulator autoplay L1→L5 PASS (1:06 / 1:25 / 1:07 / 0:55 / 0:42), 0 exceptions; Daily card screenshot on device.
- **Next (today, owner request):** Google ads SDK with keys from `.env`, app icon and store graphics, signed .aab, release documents, closed-testing upload (new personal account → 12 testers × 14 days before production).

## Engagement step 1 — earned stars and phone vibration (2026-12-01)
- **Done (D-67):** up to three stars per level: finished / no setbacks (no fails, damaging falls or hazard hits) / discovery.
  - Best stars are saved per level; old saves derive theirs.
  - Results: the stars pop in one by one with rising chimes; missed stars stay dim.
  - Level map: stars per level and per-chapter totals.
- **Done (D-68):** phone vibration for grabs, landings, pickups, objectives, checkpoints, trap warnings, collapse, rock hits, fails, level complete and stars, with a Settings → Vibration switch.
  - In-house: Android's vibrator service, a fallback for Android 7.1, Unity's built-in buzz as the last resort. Only new permission: `VIBRATE` (no prompt).
- **Verified:**
  - EditMode 65/65 (6 new); PlayMode full suite 48/48 (+2 explicit; new stars test, level-map stars UI test, vibration checks in the rockfall tests); validator 0.
  - Emulator autoplay L1→L4 PASS with 0 exceptions. Android's vibration log shows 102 vibrations from the game (amplitude control on).
  - Screenshots of the results stars, level map and Settings.
- **Next:** owner phone test (feel of the vibration, stars), then Level 5 or the next engagement items (ENG-3…).

## M1 step 19 — Level 4 River Bend (2026-12-01)
- **Done (D-66, owner go-ahead; rockfall hits 35 health):** moss shelf → rocky descent → food → cliff path with a 3-zone rockfall stretch and 2 alcoves → beach (CP1) → 7 stepping stones + gravel bar across the river bend (two sprint jumps; falling in = swept away) → supply-crate islet (optional) → river landing (CP2) → exit. No route guide line (D-65).
- **New systems:** `RockfallHazard` (seeded cycle, shadow, pebble trickle, falling rocks, dust, crash sound, 35 damage once per cycle, named fatal cause); generator `rockfall` element; soft-spot texture, shadow and dust materials; `sfx_trap_rockfall`.
- **Fixed (KI-027):** leaving a level during its outro pan (found by the Android autoplay going WS003 → WS004) destroyed the pan camera and left the cutscene state stuck, so the next level started with input suspended. The pan camera now lives in the rig's scene, cleanup always runs, and stale results never show. Regression test added.
- **Also:** WS003 surge visuals toned down (the widened curtain filled the screen on device); trap demo mode now includes the rockfall.
- **Verified:** EditMode 59/59; PlayMode full suite 46/46 on the final code (+2 explicit captures, job 262f47f6); validator 0; emulator autoplay L1→L4 PASS (1:06 / 1:26 / 1:07 / 0:55), 0 exceptions; trap demo PASS.
- **Next:** owner phone test of Level 4 and the traps, then Level 5 Broken Crossing.

## M1 step 18 — death traps in Levels 2 and 3 (2026-12-01)
- **Done (D-64, owner request):** WS002 rotten bridge over an 8 m ravine (2 s creak warning, sprint or take the safe climb); WS003 surging waterfall (rumble + widening warning, wait for the calm). Fail = fade to CP1; traps reset on respawn; new creak/rumble sounds.
- **Recorded (D-65):** no route guide line from Level 4 (harder).
- **Verified:** EditMode 59/59; PlayMode 41/41 (+2 explicit captures); validator 0; emulator autoplay PASS.
- **Next:** Level 4 River Bend (stepping stones, water reset boundary, telegraphed rockfall preview, no guide line).

## M1 step 17 — small fixes (2026-12-01)
- **KI-014 fixed:** the first Android Back press now opens pause (event-stream detection); regression test added; verified on the emulator.
- **KI-024 partly fixed:** quick slots moved to a 2×2 grid above the stick, so they no longer cover Rowan; camera distance waits for phone feedback.
- **KI-007 traced:** INTERNET comes from Unity's Auto rule matching debug-link and configuration types; no network calls. Kept for ads; Data safety noted.
- **Death traps:** none in L1–3, as agreed; the telegraphed rockfall is planned for WS004 (D-60).

## M1 step 16 — Level 3 lengthened (layout v2): moss gorge + panorama (2026-12-01)
- **Done (D-63):** waterfall gorge with three moss walls (4 / 7 / 10 m); bare vs stepped lines plus the dry token route; animated waterfalls; a valley vista and a panoramic outro before the results.
- **All three levels are now lengthened** (bot 1:06 / 1:22 / 1:02 vs 0:23 / 0:34 / 0:22). Human timing is pending a phone playtest (KI-012).
- **Verified:** EditMode 59/59; PlayMode 37/37 (+2 explicit captures); validator 0 issues; emulator autoplay PASS; outro seen on device.
- **Next (M1 sign-off):** owner phone playtests; small fixes (KI-014 Back press, KI-024 slots/framing, KI-007 permission); art polish; production Rowan when the GLB arrives; tuning from playtest notes.

## M1 step 15 — route guide line + selection ring (2026-12-01)
- **Done (D-62, owner request):** a glowing arrow path shows where to walk (yellow), jump (orange arcs) and climb (cyan up the rock). A gold ring plus a floating pointer marks the item you are about to pick up.
- **Verified:** EditMode 59/59; PlayMode 36/36 (+2 explicit captures); captures in `Docs/QA/Captures/levels/` (route_*, focus_ring*).
- **Next:** WS003 Moss Steps (gets its own route line).

## M1 step 14 — Level 2 lengthened (layout v2) + living jungle (2026-11-30)
- **Done (D-61):** fern maze, stream with log/stones, crawl gap, terraces with a ledge hop, safe descent, upper jungle and overlook. Plus five distinct markers with beams, moving water, butterflies and birds, and three story notes.
- **Owner decision recorded (D-60):** a telegraphed rockfall preview trap goes into WS004 when that phase starts.
- **Verified:** EditMode 59/59; PlayMode 34/34 (+1 explicit capture); validator 0 issues; emulator autoplay PASS (WS002 1:22, was 0:34).
- **Next:** WS003 Moss Steps (waterfalls, alternative lines, first real challenge, panoramic finish).

## M1 step 13 — Level 1 lengthened (layout v2) + intro cinematic (2026-11-30)
- **Done (D-59):** WS001 rebuilt as an S-shaped cove teaching one action per section, ending with a traverse, a rest ledge and a summit climb to the receiver shelter. Plus the skippable intro fly-over, guide waypoints that follow the route, and lookout fences.
- **Bug fixed (KI-026):** tutorial prompt stuck after a mantle.
- **Verified:** EditMode 59/59; PlayMode 33/33 (+1 explicit capture); content validator 0 issues; emulator autoplay PASS (WS001 1:06, was 0:23), intro checked on device.
- **Next:** WS002 Fern Trail (5 markers, stream, story spots, butterflies/birds), then WS003 Moss Steps (waterfalls, alternate lines, panoramic finish).

## M1 step 12 — third person phase 2: animations + climbing (2026-11-30)
- **Done (D-58):**
  - 15 authored animations matched to the motor speeds.
  - Climbing IK: hands and feet on the wall, stepping limb by limb; ledge grip during the mantle; low-stamina tremble.
  - Climbing camera framing and recentre.
- **Bug fixed (KI-025, Critical):** Continue after finishing Level 3 hung on the loading screen with NullReferenceExceptions. It now shows "More levels coming soon" and opens level select.
- **Verified:** EditMode 59/59, PlayMode 32/32 (+1 explicit capture test); emulator autoplay PASS; KI-025 repro re-tested on the emulator.
- **Still open:** production Rowan model (KI-020); remaining clips for later mechanics (KI-023); phone playtests (KI-001).

## M1 step 11 — PUBG-style third person, phase 1 (2026-11-30)
- **Owner plan:** smooth 360° movement + camera rotation first; animations and climbing next.
- **Done (D-57):**
  - Cinemachine third-person camera (default) with collision and smooth follow; first person kept as an option.
  - Camera-relative 360° movement; body turning; sprint any direction; crouch.
  - Prototype Rowan body with an Animator; grab/mantle from the chest; route bots pass in third person.
- **Verified:** EditMode 56/56, PlayMode 30/30 (6 new third-person tests); emulator autoplay PASS + manual orbit/move check.
- **Next (phase 2):** real animation set + climbing hand IK (KI-023); production Rowan model (KI-020).

## M1 step 10 — guide, map, mute, tools (2026-11-30)
- **Owner requests:**
  - objective guide: waypoint marker + edge arrow + distance (D-54);
  - level map;
  - quick mute + Music/Sound On-Off (D-55);
  - glTFast + Blender installed and verified (D-56);
  - 360° movement proven by test (it was already analog).
- **Third-person camera postponed** by the owner (design + estimate given: about 7–12 working days for the camera system, plus a production Rowan).
- **Tests:** EditMode 56/56, PlayMode 24/24 (focus-robust harness); emulator checks of mute, guide and map, 0 exceptions.

## M1 step 9 — UI polish, art pack, audio (2026-11-30)
- **UI polish (D-51):** UiTheme (generated kit + owner HD art), live 3D menu backdrop with Rowan render and logo, restyled HUD/touch/modals/settings/level picker. Device bugs found and fixed (TMP outline on hidden panels; Back on menu panels).
- **Art pack (D-53):** inspected 107 files; integrated 7 item icons, 5 glyphs, logo, 7 chapter cards. GLBs blocked on tooling (KI-018). HD Rowan masters missing (KI-019). Production Rowan research done (`ASSET_INTEGRATION_REPORT.md` §7).
- **Audio (D-52):** original synthesised music, ambience and SFX + AudioDirector + volume settings.
- **Final:** EditMode 56/56, PlayMode 20/20; debug APK and release-config APK (41.0 MB) both 0 errors; emulator autoplay PASS.

## M1 step 8 — art pass + Android emulator (2026-11-30)
- Owner feedback: the greybox "doesn't look like the design". Owner chose: keep first-person, free/own art, art pass on L1–3 now (D-48).
- Built: procedural low-poly kit (49 prefabs), runtime faceted terrain, beach/jungle skies, sun and fog, ocean with shallows, beach slope and foam, headlands, islands, the summit mountain range, clouds, decor scatter, climb-hold cues, item models, checkpoint flags, signal beacons, exit gates, and Rowan's first-person arms (animated by motor state). Colliders and triggers unchanged.
- Captures: `Docs/QA/Captures/art/` (8 shots).
- Emulator installed (D-50); dev-only autoplay director (D-47). APK installs and auto-plays L1→L3 on Android 15: PASS, 0 exceptions.
- Six UI/platform bugs found on the device and fixed (TEST_REPORT); one remaining (KI-014, first Back press).
- Final: EditMode 54/54, PlayMode 17/17, debug APK 0 errors / 0 warnings.

## M1 running log (2026-11-30)
| Step | Result | Evidence |
|---|---|---|
| 1 Foundations: 9 runtime asmdefs + Core (IDs, GameState, pausable clock, PCG32, InputHub, StringTable, GameEvents, SceneFlow, FrameDriver, definitions, save DTOs) | Compiles, 0 errors/warnings | Editor log; `Library/ScriptAssemblies` |
| 2 Persistence (atomic storage, versioned SaveService), Inventory (4×3, tools, quest states), Progression (canonical entry App. B, objectives, unlocks/records/replay isolation), Vitals, HazardCycle | **EditMode 48/48 passed** | MCP test job 6bc86482 |
| 2b Data pipeline: QuestMatrix (§21), CatalogMapping (20 strings), LevelCatalogImporter, ContentBootstrap, ContentValidator, `en.json` | Import 100 defs + 100 manifests; bootstrap 9 surfaces/11 items/7 chapters; **validator PASS 0 errors**; re-import idempotent (0 created, 100 unchanged, 100 manifests kept) | Console `[WS-IMPORT]`, `[WS-BOOTSTRAP]`, `[WS-VALIDATE]` |
| 3 Climbing (ClimbSurface, ClimbQuery), PlayerMotor (6 explicit states, grab/mantle/fall damage), KeyboardMouseSource, layers Climbable=8/Player=9 | **PlayMode 11/11 passed** after fixing frame-rate-dependent ground detection | MCP test jobs ab5bbf40 (8/11) → 433065b0 (11/11) |
| 4 UI (UiKit, SafeAreaFitter, touch controls with per-finger ownership, HUD, overlays: pause/fail/results/settings/confirm/note/fade, main menu), Game (GameRoot composition root, LevelRuntime, GameplayController, MainMenuController, 11 level components), TMP essentials imported | Compiles 0 errors/warnings | Editor log |
| 5 SceneSetup (Boot/MainMenu/Gameplay + build order), GreyboxGenerator (idempotent, layout JSON → scene, manifest sync), layouts WS001–WS003 | 3 levels generated; validator PASS 0 errors (incl. scene/build checks); overview captures `Docs/QA/Captures/WS00{1,2,3}_overview.png` | Console `[WS-GREYBOX]`, `[WS-VALIDATE]` |
| 6 Route bots (6) + data-pipeline tests (6) | **PlayMode 16/16** (11 motor + 6 bots: L1 complete+token, L2 markers+fall damage, L3 dry-route token, L3 fail→CP1 retry, pause) · **EditMode 54/54** | MCP jobs 23c810eb (PlayMode), aded20cb (EditMode). Fixes along the way: stale asset refs after scene switches (DB cache self-heal; re-fetch after NewScene/OpenScene; Boot database ref), bot harness timing |

## Milestone report — M0 (Environment, repository, Unity project)

**Status:** VERIFIED (gate met; blocker recorded). Dates: 2026-11-29 (planning) → 2026-11-30 (execution).

### Files changed / created (repo `wild-summit-3d/`, all uncommitted)
- Kit merged: local agent instruction files (kept outside Git), `tools/*`, `Docs/ASSET_KITS.md`, `Docs/README_KIT.md`, `Docs/WildSummit/**` (master spec, levels.json, PDF, README, 21 references), plus `references/extra/**` (8 renders + README).
- Docs: `IMPLEMENTATION_GUIDE.md`, `PLAN.md`, `PROGRESS.md`, `DECISIONS.md`, `ENVIRONMENT_REPORT.md`, `TEST_REPORT.md`, `BUILD_REPORT.md`, `KNOWN_ISSUES.md`, `ARCHITECTURE.md`, `THIRD_PARTY_NOTICES.md`, `LEVEL_QA.md` (100 rows), `ASSET_REGISTER.csv` (29 rows), `RELEASE_CHECKLIST.md`, `QA/Captures/M0-15_mcp_probe.png`.
- Git: `.gitignore` (keystores, .DS_Store, TestResults, profiler captures, .vscode), `.gitattributes` (eol rules, Unity YAML as text, LFS for binaries), Unity MCP client config kept local (not in Git).
- Unity: `Assets/`, `Packages/`, `ProjectSettings/` (6000.3.29f1, "3D URP" template). New: `Assets/WildSummit/Editor/**` (BatchUtil, ProjectSetup, QualitySetup, UnityMcpPrefs, M0Setup, AndroidBuild + asmdef), `Assets/WildSummit/Tests/EditMode/**` (smoke tests + asmdef), `Assets/WildSummit/Scenes/Boot.unity`, `Assets/WildSummit/Settings/Quality/WS_{Low,Medium,High}_RPAsset.asset`.
- `README.md` rewritten (setup + commands).

### Commands run → exit codes → evidence
| Step | Command (abridged) | Exit | Evidence |
|---|---|---|---|
| Env check | `python3 tools/check_environment.py` | 0 | ENVIRONMENT_REPORT |
| Data check | `python3 tools/validate_levels.py` | 0 | PASS line |
| Device | `adb devices -l` | 0 | empty list → BLOCKED |
| git-lfs | download v3.8.1 + `shasum -a 256` vs `sha256sums.asc`; `install`; `git lfs install --local` | 0 | hash `0ba10e89…222c` matched |
| Create project | `Unity -batchmode -quit -createProject … -cloneFromTemplate …3d-cross-platform-17.0.14.tgz` | 0 | 80 s; license OK; KI-002 (one shader-compiler restart) |
| Baseline | `Unity -batchmode -quit -projectPath … -buildTarget Android -executeMethod …ProjectSetup.ApplyBaselineBatch` | 0 | `Logs/m0-baseline.log` `[WS-SETUP]` |
| All setup | `… -executeMethod …M0Setup.RunAllBatch` | 0 | `Logs/m0-setup-all.log` `[WS-SETUP]`, `[WS-QUALITY]`, `[WS-MCP]` |
| Tests | `bash tools/run_unity_tests.sh EditMode` | 0 | `TestResults/EditMode.xml`: 2/2 passed |
| APK | `… -executeMethod …AndroidBuild.BuildDebugApk` | 0 | `Logs/m0-build-debug.log` `[WS-BUILD] result=Succeeded`; aapt2/zipalign checks (BUILD_REPORT) |
| MCP server | `uvx --from mcpforunityserver==10.3.0 mcp-for-unity --help`; MCP client registration (local) | 0 | MCP client reports UnityMCP Connected |
| MCP live | Editor opened (`open -na Unity.app --args -projectPath …`); MCP tools: manage_scene get_active/get_build_settings/load/get_hierarchy/save, read_console, manage_gameobject create/delete, find_gameobjects, manage_camera screenshot | success | `Logs/m0-mcp-editor2.log` "StdioBridgeHost started on port 6400 (server=10.3.0)"; console 0 errors/warnings; capture PNG |

### Manual editor/device steps
- Performed: the interactive Unity Editor was opened once for MCP verification. **It is still open on the owner's screen** (close it before any batch command). An "MCP Setup" window appears on first open: close it, and **don't click Configure** (it would rewrite the pinned, telemetry-off config).
- The first interactive launch (previous session) stalled on a pre-load dialog that couldn't be seen (no screen-recording/accessibility permission). A relaunch via `open -na` went straight through.
- Owner required: connect an Android device (KI-001); answer D-19 (remove template extras); approve the commit (M0-18).

### Acceptance checks (gate M0)
| Criterion | Result |
|---|---|
| Editor opens and compiles: batch exit 0, no CS errors | ✅ VERIFIED (batch and interactive) |
| ProjectVersion 6000.3.29f1 | ✅ |
| Packages resolve without errors | ✅ (lock file: URP 17.3.0, Input System 1.20.1, Test Framework 1.6.0, ProBuilder 6.1.4, Android Logcat 1.4.7, MCP for Unity aa5fc638) |
| Validators PASS | ✅ |
| Test pipeline produces XML | ✅ 2/2 |
| Blockers recorded | ✅ KI-001 (device), D-19 pending |
| Plan/state on disk | ✅ |

### Defects / missing assets / blockers
- KI-001 **BLOCKED**: no Android device. KI-007: INTERNET permission in the dev APK (re-check on a release build in M1). KI-002/003/004: low. See KNOWN_ISSUES.
- No production assets exist yet (expected at M0).

### Assumptions recorded
Placeholders `YourStudio` / `com.yourstudio.wildsummit` (D-04), version 0.1.0/1 (D-22), Unity MCP stdio with telemetry off and auto-register off (D-01).

### Next smallest task
1. **Owner:** approve committing M0 to a branch (proposed `m0-setup`) and decide D-19.
2. **Dev, M1-01:** create the runtime asmdefs per Guide §5.1, then M1-02 Core (IDs, IClock, PRNG + tests).

## History
- 2026-11-29: requirements explored; IMPLEMENTATION_GUIDE + PLAN written; independent review merged.
- 2026-11-30: M0 executed and verified (this report).
