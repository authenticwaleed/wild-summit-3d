# Wild Summit 3D — Plan and Phase Checklists

Status: M0 VERIFIED (pushed) · **M1 implementation complete; gate BLOCKED on a device** (install + 5 playthroughs, KI-001) · 2026-11-30 · Created 2026-11-30 · Revised 2026-11-30 after independent review · Engineering details: `Docs/IMPLEMENTATION_GUIDE.md` (cited as "Guide §x")

**Current position (2026-11-30):** M0 complete. The Unity 6000.3.29f1 URP project is in the repo; it compiles, tests pass (2/2) and a debug APK builds. Unity MCP and git-lfs are installed and verified. **Blocker:** no Android device. **Next:** owner approves the M0 commit (M0-18), then M1.

Status vocabulary (dev guide §19; used for every item, level and report): **NOT STARTED** `[ ]` · **IN PROGRESS** `[~]` · **IMPLEMENTED BUT UNVERIFIED** `[?]` · **VERIFIED** `[x]` (evidence recorded) · **BLOCKED** `[!]`. **(Owner)** marks owner action. Items without an owner tag are the developer's.

---

## 1. Milestone overview

| Milestone | Scope (spec) | Exit gate (summary) | Owner gate |
|---|---|---|---|
| **M0** Setup | Inspect env, kit merge, Unity 6000.3.29f1 URP project, packages, git hygiene, docs | Editor opens and compiles; validators pass; test pipeline runs; blockers recorded | Review setup |
| **M1** Prototype (P0) | Greybox L1–3, FP movement, climbing, touch, stamina, safe rest, one hazard (L3 moss reduced grip), checkpoint, win/fail, Android debug build | 5 successful playthroughs; no blockers or console errors; device install (or explicitly BLOCKED) | **Approval required before M2** |
| **M2** Vertical slice (P1) | **One phase per level, L4 → L18** (D-38), plus forecast, anchors, survival, inventory, narrative, audio, UI, settings, persistence, art direction; ad system with mock provider (D-41) | Each level phase: APK + owner phone test passed. Chapter gate: 5 external testers finish without guidance; approved visual direction | **Owner tests every level APK** |
| **ADS-1** Real ad SDK | After L1–18 are stable: Google Mobile Ads SDK with Google's demo IDs, banners/interstitials/rewarded, UMP consent, offline behavior (AD-C…H) | Ads work on a real phone with test ads; gameplay unaffected; tests pass | Owner tests the APK; D-24 decided |
| **M3** Campaign (P2 content) | **One phase per level, L19 → L100** (D-38), within 5 chapter batches in order | Each level phase: APK + owner phone test passed. Chapter gate: all chapter levels complete from canonical entry and retry; no softlocks | **Owner tests every level APK** |
| **M4** Hardening | Saves, lifecycle, accessibility, performance on real devices, full tests | Measured targets or approved exceptions; zero critical defects | Approve RC |
| **M5** Release | Signed AAB, store materials, policy re-check, closed testing | Builds and logs verified; policy and owner approval recorded | **Explicit publish authorization** |
| **M6** Optional | Daily routes, cosmetics, opt-in ads, localization, cloud saves, multiplayer feasibility | Only after feedback and owner decision | Scope decision |

Dependencies: M0 → M1 → (owner approval) → M2 [L4 → … → L18, one phase each] → (approval, 5 testers) → ADS-1 → M3a → M3b → M3c → M3d → M3e [L19 → … → L100, one phase each] → M4 → M5 (incl. production ad IDs) → (M6).

### 1b. Delivery workflow after M1: one phase per level (owner decision D-38, 2026-11-30)

Every level from L4 to L100 is its own phase, done strictly in order:

```
  Level phase N  ──►  build  ──►  APK  ──►  owner tests on phone  ──►  pass? ──yes──► commit ──► Level phase N+1
                                                    │
                                                    └──no──► fix ──► new APK ──► test again
```

**Definition of done for one level phase** (phase ID `P0NN`, e.g. `P004`):
1. **Mechanics:** any system the level needs for the first time is implemented and tested (Guide App. A mechanic map; e.g. P009 adds telegraphed rockfall + receiver forecast, P010 adds anchor deploy).
2. **Level:** playable **greybox** (simple shapes, D-38) built per the per-level contract (Guide §8): CP0/CP1/CP2 (+ assist), objective, guaranteed supplies, hazards with ≥ 2 s warning, optional discovery, endpoints.
3. **Automated checks:** compile clean; EditMode + PlayMode suites green; route bot completes the level from CP0, from each checkpoint, and in assist mode; regression bots for all previous levels green.
4. **Ads (from P004, D-41):** screens added in the phase reserve the banner area, and banners stay hidden during gameplay (mock provider until ADS-1).
5. **APK:** debug APK built with the batch build method (exit code + BuildReport recorded); version code incremented.
6. **Owner phone test:** the owner installs the APK and plays the new level (plus a quick check of the previous one), then reports pass or fail with notes. The developer records the result in LEVEL_QA (human normal + assist when ready).
7. **Close:** fixes applied until pass → docs updated → commit on the level branch (with permission) → next phase.

Region **art phases** (beach/jungle kit, cave kit, …) are separate phases scheduled at chapter boundaries. They replace greybox shapes for the levels already passed and re-test them with an APK. Within milestones: data pipeline → player/climbing → level runtime → content; persistence v0 (M1) → full (M2) → hardened (M4); hazard core (M1, recommended) → forecast and chapter hazards (M2+).

---

## 2. Owner inputs and lead times

| Needed for | Item | Notes |
|---|---|---|
| M0 | Go-ahead; approvals D-01 (Unity MCP), D-02 (git-lfs + LFS quota), D-19 (packages) | Guide §14 |
| M0/M1 | **Physical Android device** (USB debugging authorized) | Without one the M1 device gate is BLOCKED; an emulator doesn't count for touch feel or performance |
| M1 | Hands-on playtests on device (5 successful playthroughs) + feel feedback | The automated developer can't play by hand; route bots cover regression only |
| M1 | Decisions D-05 (energy), D-09 (sprint), D-13, D-17 (defaults otherwise) | |
| M2 | Approve visual direction; D-03 Blender install; D-20 audio/font sources; D-21 AI-image rights; D-06/D-07/D-08 scope | |
| M2 | **5 external testers** | Recruit early |
| M4 | ≥ 1 low-tier and ≥ 1 mid/high-tier physical Android device | |
| M5 | Final app ID, upload keystore (owner-held), Play Console, privacy-policy URL, support contact, target audience, content-rating answers, trademark clearance, closed testers | Closed testing has a multi-week lead time (verify the current rule) |

---

## 3. Risk register

| # | Risk | Impact | Mitigation |
|---|---|---|---|
| R1 | Touch climbing may not feel good (spec §17) | High | M1 focuses on feel; all values in SOs; hold/toggle; early device tests; assist mode |
| R2 | 100 levels exceed small-team capacity (§17) | High | Data-driven pipeline, greybox-as-data generator, modular kits, route bots, chapter gates; smaller release only with approval (D-33) |
| R3 | No Android device confirmed yet | Med | M0-03 check; owner supplies one; device gates marked BLOCKED rather than skipped |
| R4 | The automated developer cannot hand-play or see the running game | Med | Route bots, batch route captures, Unity MCP if approved, owner playtests |
| R5 | Art production volume (character, 7 kits, icons, VFX) | High | Greybox first; kits; Blender automation; licensed packs only with approval |
| R6 | Rights to AI-generated reference images | Med | Owner confirms; register provenance; never used as store screenshots |
| R7 | Play policy changes (target API, 16 KB pages, testing rules) | Med | Re-verify at release from official docs; schedule closed testing early |
| R8 | Low-end device performance | Med | Budgets from M1, device baseline in M2, profiling in M4, quality presets |
| R9 | Save corruption or migration bugs | Med | Atomic write + backup; migration fixtures; interrupted-save tests |
| R10 | Title not trademark-cleared | Med | Owner clearance before release |
| R11 | Accidental editor or package upgrade (6000.6 installed) | Med | Pin 6000.3.29f1 paths in tools; never open with 6000.6; no silent upgrades |
| R12 | Repo bloat from binaries | Med | LFS decision (D-02) |
| R13 | Hazard unfairness or softlocks | Med | ≥ 2 s telegraphs, quest-graph checks, route bots per checkpoint, LEVEL_QA |
| R14 | Narrative content volume (100 discovery texts, radio lines, intros) | Med | Writing tasks per chapter batch; short texts |

---

## 4. Phase checklists

### M0 — Environment, repository, Unity project (no gameplay)

Entry: owner go-ahead.
- [x] **M0-01** Record owner go-ahead and approvals (D-01, D-02, D-19, D-29) in DECISIONS.md. **(Owner)** → VERIFIED: owner "start M0, install both, energy from level 2" → DECISIONS.md
- [x] **M0-02** Re-run the environment scan and write `Docs/ENVIRONMENT_REPORT.md`: OS, CPU/GPU, RAM, disk, Unity editors and modules, SDK/NDK/JDK, adb, Blender, git/git-lfs, python, license presence, MCP server list, each with its command and exit code. → VERIFIED: ENVIRONMENT_REPORT.md
- [!] **M0-03** Android device check: `"$ADB" devices -l` → record model, Android version and authorization. If no device: M1 device gate = BLOCKED. **(Owner: connect a device)** → BLOCKED: check ran (`adb devices -l` exit 0), **no device connected** (KI-001)
- [x] **M0-04** Merge the kit into the repo root per the kit README (review diffs, no blind overwrites): local agent files (kept outside Git), `tools/`, `Docs/ASSET_KITS.md`, `Docs/WildSummit/` (master MD, levels.json, PDF, README, references). Copy missing templates into `Docs/`; keep the existing PLAN.md and IMPLEMENTATION_GUIDE.md. Merge README.md by hand. → VERIFIED: kit merged, `--ignore-existing`, docs byte-identical to kit
- [x] **M0-05** Reference intake: put the 8 root-only renders in `Docs/WildSummit/references/extra/` with a README (2 canonical orange, 6 noncanonical teal) (D-29). Register all references in ASSET_REGISTER.csv as `kind=reference`, `status=not-production`. → VERIFIED: references/extra/ + README; 29 references registered
- [x] **M0-06** From the repo root run `python3 tools/validate_levels.py` and `python3 tools/check_environment.py`; record outputs and exit codes. → VERIFIED: both tools exit 0; validate_levels PASS
- [x] **M0-07** Git hygiene: extend `.gitignore` (`.DS_Store`, `*.keystore`, `*.jks`, `/TestResults/`, `.vscode/`); add `.gitattributes` (text/eol, optional Unity YAML merge, LFS patterns only if D-02 is approved). → VERIFIED: ignore rules + LFS attributes checked with git check-ignore/check-attr; `git lfs install --local`
- [x] **M0-08** Create the Unity project with **6000.3.29f1** from the bundled "3D URP" template into the repo root. Path A: Unity Hub steps for the owner. Path B: CLI `-createProject` + `-cloneFromTemplate`, after verifying the flags in the 6000.3 manual. Fallback: create it in a temp folder and move Assets/Packages/ProjectSettings in. Never use 6000.6.11f1. → VERIFIED: CLI clone of "3D URP" template, exit 0 in 80 s; moved into repo
- [x] **M0-09** First batch import/compile: exit 0, no `error CS`. ProjectVersion.txt = 6000.3.29f1. Record the resolved versions from manifest.json and packages-lock.json. → VERIFIED: ProjectVersion 6000.3.29f1; batch exit 0; no `error CS`; versions in THIRD_PARTY_NOTICES
- [x] **M0-10** Switch to the Android target. Player Settings baseline: product "Wild Summit 3D" (working title), app ID placeholder (D-04), version 0.1.0 / code 1 (D-22), landscape left+right only, IL2CPP, ARM64 only, Linear color space, Active Input Handling = Input System, ASTC. Verify Visible Meta Files and Force Text. **Disable Unity Analytics, Cloud Diagnostics and Performance Reporting** (offline, no data collection). → VERIFIED: `[WS-SETUP]` report in Logs/m0-setup-all.log
- [x] **M0-11** URP baseline: Low/Medium/High quality levels mapped to URP assets with mobile-friendly defaults (limited shadows, HDR/MSAA per tier). → VERIFIED: Low/Medium/High URP assets; Android default Medium (`[WS-QUALITY]`)
- [x] **M0-12** Packages: verify URP, Input System, Test Framework, uGUI/TextMeshPro, Timeline. Add ProBuilder and Android Logcat at the versions the 6000.3 Package Manager offers. Decide whether to remove Visual Scripting, Collab Proxy and AI Navigation (D-19). Compile after each change; record versions in THIRD_PARTY_NOTICES. → VERIFIED: ProBuilder 6.1.4 + Android Logcat 1.4.7 + MCP for Unity v10.3.0 resolved; removal of template extras **pending owner (D-19)**
- [x] **M0-13** Test pipeline smoke: one EditMode smoke test + test asmdef; `UNITY_PATH=… bash tools/run_unity_tests.sh EditMode`; record the XML and log. → VERIFIED: EditMode 2/2 passed, TestResults/EditMode.xml
- [x] **M0-14** Toolchain smoke build (recommended de-risk): `AndroidBuild.BuildDebugApk` with BuildReport checks on an empty Boot scene. Install and launch on a device if one is available; record size, time and logcat. → VERIFIED: APK built (exit 0, 40.9 MiB, arm64, 16 KB aligned); **device install BLOCKED (KI-001)**
- [x] **M0-15** Unity MCP (only if D-01 is approved): read the current CoplayDev/unity-mcp docs, pin a version compatible with 6000.3, install, list MCP servers, inspect the scene and console, create and delete a temp object in a sandbox scene, take a screenshot if supported. Otherwise document the batch-mode fallback. → VERIFIED: live MCP session: scene/console/build-settings read, temp object create→find→delete, screenshot Docs/QA/Captures/M0-15_mcp_probe.png
- [x] **M0-16** Docs bootstrap: PROGRESS, DECISIONS (seeded from Guide §14), KNOWN_ISSUES, TEST_REPORT, BUILD_REPORT, ARCHITECTURE (from Guide §5), THIRD_PARTY_NOTICES, RELEASE_CHECKLIST skeleton, LEVEL_QA (100 rows, all NOT STARTED). → VERIFIED: all report files populated
- [x] **M0-17** README.md: summary, exact setup (editor version, modules, paths), how to run validators, tests and builds; controls placeholder. → VERIFIED: README rewritten (setup, commands)
- [ ] **M0-18** Walk the owner through the diff; commit on a branch only with permission. **(Owner)** → NOT STARTED: awaiting owner permission to commit

**Gate M0 → VERIFIED 2026-11-30** (all criteria met; the device blocker is recorded as KI-001, which the M0 gate allows: "blockers recorded"): batch compile exit 0 with no CS errors · ProjectVersion 6000.3.29f1 · packages resolve cleanly · validators PASS · test pipeline produces XML · blockers recorded (device, MCP, LFS) · plan and state on disk.

### M1 — Greybox prototype, levels 1–3 (P0)

Entry: M0 gate passed. Out of scope: art, audio polish, L4+, narrative sequences.

P0 scope mapping (master §4: "first-person movement, climbing, touch controls, stamina, safe rest, one hazard, checkpoint, win/fail, Android test build"):
- **One hazard** = the catalog's L3 "Reduced grip on moss" (M1-10/M1-31), plus fall damage on L2's low ledges.
- **Safe rest** = grounded stamina recovery on rest ledges and shelters (M1-12), designed into the L1–3 layouts.
- Telegraphed hazards (first catalog use L9) arrive in M2. The M1-23 hazard core is an early de-risk.

**A. Foundations**
- [x] **M1-01** Folder layout + asmdefs (Guide §5.1); everything compiles. → VERIFIED: 9 runtime + editor + 2 test asmdefs compile, 0 errors/warnings
- [x] **M1-02** Core: IDs, GameState, pausable `IClock`, seeded `IRandomSource` (PCG32/xorshift), `ISaveStorage`, `IPlayerInput`, `ILocalizer` (EN table), event channels. EditMode tests: PRNG determinism, clock pause. → VERIFIED: Core services + EditMode tests (PCG32, clock, InputHub, StringTable)
- [x] **M1-03** ScriptableObject definitions: PlayerTuning, SurfaceDefinition, ItemDefinition (all v2 items, tools and quest items), ChapterDefinition (tutorial + 6, incl. `energyEnabled`), HazardDefinition, AudioCatalog (stub), LevelDefinition (generated), LevelManifest (authored). → VERIFIED: SOs split one-per-file; ContentBootstrap creates them
- [x] **M1-04** `LevelCatalogImporter`: reads `Docs/WildSummit/levels.json`; dry-run diff; generates 100 LevelDefinitions; creates missing manifests and never overwrites them; records importer version and source hash; menu + batch. → VERIFIED: 100 defs + 100 manifests; dry-run; idempotent re-import (EditMode test)
- [x] **M1-05** Catalog mapping table: the 20 supply/prerequisite strings → structured grants, requirements and consumption; quest matrix §21 + `headlampAcquired`; unmapped strings fail. → VERIFIED: 20/20 strings mapped (EditMode test); QuestMatrix in code
- [x] **M1-06** `ContentValidator`: count, IDs, names, region order, chain, endpoint continuity, objective handlers, checkpoint refs, item/flag IDs, quest graph, scenes; menu + batch + EditMode tests. → VERIFIED: ContentValidator 0 errors incl. scene/build checks (EditMode test)

**B. Player, input, climbing**
- [x] **M1-07** Input Actions asset (Gameplay/UI) + keyboard/mouse debug adapter + `FakePlayerInput` for tests. → VERIFIED: KeyboardMouseSource (direct device polling, no .inputactions asset; DECISIONS) + ScriptedInputSource
- [?] **M1-08** Touch router with per-finger ownership: left stick, right drag-look, buttons (grab hold/toggle, jump, interact, inventory, pause, optional sprint). Simultaneous move + look + grab. Input clears on pause, focus loss, `OnApplicationPause` and scene unload. → IMPLEMENTED BUT UNVERIFIED: touch router with per-finger ownership built; **multi-touch needs a phone (BLOCKED)**
- [x] **M1-09** Player motor: CharacterController with explicit states (Grounded, Airborne, Climbing, Mantling, Incapacitated, Respawning); tuning per Guide §6.1; FP camera (pitch clamp, no roll); fall damage (threshold + cap). → VERIFIED (automated): PlayMode motor tests 11/11; feel unverified on device
- [x] **M1-10** Climbing: 1.5 m reach, Climbable mask, slope check, first-hit rule (no through-wall grabs), capsule fit, cooldown, minimum stamina; 1.8 m/s surface movement with edge blocking; release, push-off, mid-air re-grab; rock and moss surfaces; anti-exploit bounds. → VERIFIED (automated): valid/invalid grab tests, moss drain
- [x] **M1-11** Mantle: ledge detection, standing-capsule clearance, Mantling curve, input lock; ground-to-ledge mantle. → VERIFIED (automated): mantle clear vs blocked tests; ground mantle in bots
- [x] **M1-12** Vitals: stamina (100 / 8 / 5 / 12, warning ≤ 25 %, safe release at 0), health (fall damage, zero → fail), energy per D-05 (data toggle), modifier clamp. EditMode boundary tests. → VERIFIED (automated): vitals EditMode tests; energy on from L2

**C. Level runtime**
- [x] **M1-13** Greybox prefabs (ProBuilder/primitives): block, climb wall, moss wall, ledge, shelter, checkpoint, pickup, signal marker, exit volume, reset volume, tutorial prompt, optional discovery; `StableId` component. → VERIFIED: generator builds greybox primitives + StableIds
- [x] **M1-14** Layout JSON format + `GreyboxGenerator`: idempotent (`__Generated` root only, `Authored` untouched), deterministic IDs, Build Settings registration; menu + batch. → VERIFIED: idempotent generator; 3 scenes in Build Settings
- [x] **M1-15** Scene flow: Boot (GameRoot) → minimal MainMenu (Continue, New Expedition with confirm, L1–3 select, Settings) → Gameplay shell + additive level (set active for lighting) → unload/transition. → VERIFIED (automated): Boot→Gameplay+level in bots; main menu built (human check pending)
- [x] **M1-16** Checkpoints CP0/CP1/CP2 + snapshot capture/restore (Guide §6.9); story checkpoints preserve objectives; respawn floors (D-13). → VERIFIED (automated): CP snapshots, CP2-after-objectives rule, save/continue after restart
- [x] **M1-17** Fail and reset: non-graphic fade → cause message → Retry/Quit; reset volumes (fade-respawn, fall counted); respawn grace. → VERIFIED (automated): fail→fade→cause→retry bot
- [x] **M1-18** Objective framework: ReachVolume, CollectItem, Inspect/Read, FollowSignal. Idempotent. Exit requires objectives. Completion persisted atomically before the successor unlocks. → VERIFIED (automated): objectives in all 3 bots; exit locked until complete
- [x] **M1-19** Minimal inventory: 4 slots × 3, separate tools and quest pouch, pickup with full-inventory handling, use bandage and food. EditMode tests: stacking, slot limit, quest protection. → VERIFIED (automated): inventory EditMode + pickups/carry in bots
- [x] **M1-20** Receiver v0: acquired in L1 as a permanent tool; signal-locator indicator for L2 markers; forecast widget placeholder. → VERIFIED (automated): receiver pickup + signal targets (markers L2)
- [x] **M1-21** Optional discoveries: one token per level (`WS00x.OPT`); never blocks; no duplicates. → VERIFIED (automated): tokens WS001/WS003 found, WS002 skipped
- [x] **M1-22** Results v0 (time, falls, token) + next-level unlock. Level-select replay uses the canonical entry snapshot (App. B, D-17) with isolated state. → VERIFIED (automated): results + unlock + transition; replay mode implemented (bot TBD)
- [x] **M1-23** *(Recommended, not gate-blocking)* Hazard core: HazardController Warning/Active/Cooldown on `IClock`, seeded schedule, forecast registration, ≥ 2 s warning enforced. Sandbox scene only (first catalog use is L9 in M2). EditMode determinism tests. → VERIFIED (logic): HazardCycle + EditMode tests; sandbox scene not built (first use L9, M2)

**D. UI, settings, persistence**
- [?] **M1-24** HUD v0: red health and cyan stamina bars with icon + number, gold objective, touch interaction prompts, receiver widget, quick inventory, pause button, safe-area fitter; 16:9 and ~20:9 layouts. → IMPLEMENTED BUT UNVERIFIED: HUD built; readability on device BLOCKED
- [x] **M1-25** Pause menu (resume, retry checkpoint, settings, quit with confirm): freezes simulation, timers and input; resumes cleanly; Android back opens pause. → VERIFIED (automated): pause bot; Android back = Escape mapping unverified on device
- [?] **M1-26** Settings v0: look sensitivity, invert Y, hold/toggle grab, left-handed layout, button scale; persisted. → IMPLEMENTED BUT UNVERIFIED: settings v0 UI + persistence; needs human check
- [x] **M1-27** Persistence v0: schema-v1 JSON, temp→replace with `.bak`, corruption fallback, migration hook. Save at checkpoint, level end, pause, background and settings change. EditMode tests: round-trip, corrupt → backup, migration fixture. → VERIFIED: SaveService EditMode tests + restart/continue bot
- [x] **M1-28** All UI strings go through `ILocalizer` keys from the start. → VERIFIED: all UI text via en.json keys (107 strings)

**E. Levels**
- [?] **M1-29** **WS001 Wrecked Shore** (3–5 min, `safeLevel` = no damage): wrecked tent CP0 → look/walk prompts (one action at a time) → food + bandage pickups → safe low ledge grab/mantle (CP1 before it) → short stamina demo wall → receiver shelter (objective: recover receiver) → exit CP2. Optional: crew note. → IMPLEMENTED BUT UNVERIFIED: greybox built, bot-complete; human playtest BLOCKED
- [?] **M1-30** **WS002 Fern Trail** (5–8 min): receiver shelter CP0 → follow signal markers through foliage with the receiver → low ledges with fall damage active (CP1 before the main ledge section) → fern overlook CP2. Supply: food. Optional: survey tag. → IMPLEMENTED BUT UNVERIFIED: greybox built, bot-complete; human playtest BLOCKED
- [?] **M1-31** **WS003 Moss Steps** (5–8 min): fern overlook CP0 → climb three wet moss ledges with reduced grip (CP1 before them) → moss shelf CP2. Supply: bandage. Optional: dry alternate route (discovery volume). → IMPLEMENTED BUT UNVERIFIED: greybox built, bot-complete; human playtest BLOCKED
- [x] **M1-32** Route bots (PlayMode) for L1–3 from CP0 and CP1; batch route captures to `Docs/QA/Captures/`. → VERIFIED: 6 route bots + overview captures (routes kept in C#; DECISIONS)

**F. Tests, build, playtest, docs**
- [x] **M1-33** EditMode suite (Guide §10, items in M1 scope) passes via `run_unity_tests.sh`; XML recorded. → VERIFIED: EditMode 54/54
- [x] **M1-34** PlayMode suite: movement, valid/invalid grab, grip exhaustion, mantle clear vs blocked, checkpoint retry, objective sequence, fail/win, pause, scene transition, HUD binding, route bots. → VERIFIED: PlayMode 17/17
- [~] **M1-35** Android debug APK via `BuildDebugApk` (BuildReport handling, exit code); ADB install and launch on an authorized device; logcat free of errors and exceptions; multi-finger touch check. → IMPLEMENTED BUT UNVERIFIED on a phone: APK installs, launches and auto-plays L1→L3 on the Android emulator (API 35); physical device still pending (KI-001)
- [!] **M1-36** Five successful L1→L3 playthroughs on device, recording date, device, time per level, falls and issues. Zero blockers, zero console errors. **(Owner plays; dev records and runs bots)** → BLOCKED: needs the owner's phone (KI-001)
- [!] **M1-37** Tuning pass from playtest evidence (PlayerTuning, SurfaceDefinition); log changes in DECISIONS.md. → BLOCKED: depends on M1-36 playtest evidence
- [~] **M1-38** Docs: README (setup + controls), ARCHITECTURE, LEVEL_QA (WS001–003 with evidence), TEST_REPORT, BUILD_REPORT, KNOWN_ISSUES, PROGRESS; milestone report (Guide §13). → IN PROGRESS: reports updated 2026-11-30; final report after playtests
- [~] **M1-39** Validate the §17 draft decisions against prototype evidence and record the verdicts in DECISIONS.md: landscape, first-person solo, handcrafted chapters, radio-based NPCs, the forecast/anchor differentiator, no ads/backend. Forecast and anchor are judged from the M1-23 sandbox plus the M2 plan. → IN PROGRESS: architecture/landscape/FP verified in code; feel-dependent verdicts await playtests
- [ ] **M1-40** **STOP: owner approval required** ("first three genuinely enjoyable") before any M2 work. **(Owner)** → NOT STARTED: owner approval after playtests

**Gate M1:** clean compile · EditMode + PlayMode pass (XML) · L1–3 completable (bots + 5 human playthroughs) · no blockers or console errors · Android debug install verified on device **or explicitly BLOCKED** · owner approval.

### M2 — Vertical slice, levels 1–18 (P1)

**A. Systems**
- [ ] **M2-01** Production hazard manager: Warning/Active/Cooldown, ≥ 2 s warning, audio + visual + non-color cues, safe paths, deterministic reset, pooling, physics caps, simple colliders, respawn grace.
- [ ] **M2-02** Forecast receiver UI: upcoming type + relative direction; tremor/weather signals (rumble, reduced-motion-aware shake, optional vibration); no exact-simulation claims.
- [ ] **M2-03** Chapter 1 hazards: water reset (L4), **rockfall preview (L4, owner D-60; needs M2-01 early)**, missing/loose planks (L5, L15), wet grip (L6, L17), swaying bridge (L7, D-26), low ceiling (L8), telegraphed rockfall (L9, L17), minor debris (L12), gusts (L14), scripted trail collapse with safe alternative (L18).
- [ ] **M2-04** Anchors (Guide §6.7): sockets, deploy prompt, rest point, persistence, refill caches before mandatory sockets (L10), snapshot/restore, tether visual (D-06).
- [ ] **M2-05** Full inventory panel: 4×3 slots, tools, quest pouch, use and discard (supplies only, D-31), full-inventory swap prompt, icons.
- [ ] **M2-06** Energy/survival system per D-05 (**owner decision: ON from L2**): meter, slow drain, food +25, bounded effect, HUD, per-chapter toggle (tutorial off). M1-12 already builds the meter for L2–3. No water meter (D-36).
- [ ] **M2-07** Assist mode: slower drain + assist checkpoints (D-14), separate best times, toggle rules.
- [ ] **M2-08** Moving-platform carry for the CharacterController (D-26).
- [ ] **M2-09** Full receiver signal mode: relay locate (L14), strength UI.
- [ ] **M2-10** Chapter 1 quest chain: fuse collected (L12) and protected until L16 → install + activate relay one (L16): fuse consumed **once**, sets `relay1`, Mira's radio line (D-34) → headlamp grant (L18) → `headlampAcquired`.
- [ ] **M2-11** Route choice (L11 short exposed vs long sheltered); both completable.

**B. Content**
- [ ] **M2-12** Layouts + scenes WS004–WS018 per the per-level contract (Guide §8).
  - Per-level checklist (WS004–WS018; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [~] WS004 River Bend (layout v1 built and bot-verified, D-66; owner phone test pending): Cross stepping stones · Hazard: Water reset boundary · Supply: Food · Optional: Find supply crate · **+ owner add-on (D-60): short telegraphed rockfall preview stretch with a safe alcove** · **no route guide line (D-65)**
    - [~] WS005 Broken Crossing (layout v1 built and bot-verified, D-70; owner phone test pending): Recover anchor and bypass collapsed bridge · Hazard: Missing planks · Supply: Anchor · Optional: Inspect wreck
    - [ ] WS006 Waterfall Wall: Climb beside falling water · Hazard: Wet grip, stamina · Supply: Food · Optional: Dry side ledge
    - [ ] WS007 Canopy Walk: Cross elevated walkway · Hazard: Swaying bridge · Supply: Bandage · Optional: Find survey tag
    - [ ] WS008 Root Passage: Navigate roots and mantle · Hazard: Low ceiling · Supply: Food · Optional: Hidden cache
    - [ ] WS009 First Tremor: Read receiver and cross after warning · Hazard: Telegraphed rockfall · Supply: Bandage · Optional: Sheltered route
    - [ ] WS010 Anchor Practice: Deploy anchor in marked socket and rest · Hazard: Long climb · Supply: Anchor · Optional: Reach optional ledge
    - [ ] WS011 Twin Ravines: Choose short exposed or long sheltered route · Hazard: Wet holds or longer climb · Supply: Food · Optional: Find survey tag
    - [ ] WS012 Ranger Cache: Recover relay fuse · Hazard: Minor debris · Supply: Bandage · Optional: Open side crate
    - [ ] WS013 High Canopy: Traverse staggered handholds · Hazard: Grip management · Supply: Anchor · Optional: Find journal scrap
    - [ ] WS014 Signal Ridge: Locate relay using receiver · Hazard: Gusts · Supply: Food · Optional: Optional lookout
    - [ ] WS015 Relay Approach: Cross damaged maintenance path · Hazard: Loose planks · Supply: Bandage · Optional: Find spare food
    - [ ] WS016 Power the Signal: Install fuse and activate relay one · Hazard: Safe puzzle area · Supply: Fuse guaranteed from L12 · Optional: Read Mira message
    - [ ] WS017 Ranger Shelter: Reach ranger shelter · Hazard: Wet climb and brief rockfall · Supply: Food · Optional: Find shelter log
    - [ ] WS018 Trail Collapse: Follow detour after trail collapse · Hazard: Scripted collapse, safe alternative · Supply: Headlamp · Optional: Find trail marker
- [ ] **M2-13** Route bots L1–18: normal + assist, from each checkpoint.
- [ ] **M2-14** LEVEL_QA evidence WS001–018.

**C. Narrative and UX**
- [ ] **M2-15** Prologue intro (L1) + Chapter 1 intro/outro (10–20 s, Timeline, subtitles, skip/replay).
- [ ] **M2-16** Radio messages (Mira/Sol) with subtitles and VO hooks; optional-discovery texts L1–18; all original writing.
- [ ] **M2-17** Original Mira and Sol radio portraits (D-25).
- [ ] **M2-18** Onboarding polish: one action at a time, replayable tips.
- [ ] **M2-19** Full main menu (Continue / New Expedition + confirm (D-28) / Chapters / Settings / Credits), chapter select (tutorial + 6, lock status, token progress), level select, loading screen.
- [ ] **M2-20** Level results (time, falls, supplies found, token, badges) + Chapter 1 results + badge award (D-15).
- [ ] **M2-21** Full settings: controls (incl. vibration, sprint button), audio sliders, graphics (preset, render scale, shadow distance, particles), accessibility (reduced motion, subtitles, assist).
- [ ] **M2-22** Accessibility: non-color warning indicators, subtitles for critical cues, readable text. **Gate (dev guide §9): UI readable on a real device**, checked on at least one phone at 16:9 and one wider screen.

**D. Art and audio**
- [ ] **M2-23** Visual direction style frames (orange Rowan, muted teal/ochre world, region accents, navy/cream/gold UI) → **owner approval**.
- [ ] **M2-24** Production FP arms (orange sleeves, olive gloves/cuffs): mesh, rig, procedural sway; grab, climb, mantle, eat, heal, pickup and damage animations; optional Animation Rigging hand IK (D-08). Requires Blender (D-03). **Gates (dev guide §6–7):** production mesh inspected (scale, topology, UVs, materials, textures), rig and weights validated, placeholders flagged; transitions and deformation tested with no major clipping.
- [ ] **M2-25** Original receiver and anchor designs (models + icons).
- [ ] **M2-26** Beach Camp + Lost Jungle kits (meshes, materials, collision, LODs, VFX: waterfall, moss drips, dust); generator maps L1–18 to the kits.
- [ ] **M2-27** UI icons: process the 6 inventory + 5 hazard references and create the missing ones (Guide §9); register provenance (D-21).
- [ ] **M2-28** Licensed fonts (D-20) + palette tokens; UI skin pass.
- [ ] **M2-29** Audio: mixer + sliders, footsteps by surface, grip, wind, warnings, UI, radio, jungle ambience + original music; loudness check; licenses registered.
- [ ] **M2-30** URP mobile lighting baseline: baked static lighting, limited realtime shadows, fog, LODs, atlases.

**E. Quality**
- [ ] **M2-31** Full persistence schema (§11 fields), separate settings file, migration tests, background save.
- [ ] **M2-32** Device performance baseline for the slice (FPS, frame time, memory, load times), with device model and Android version.
- [ ] **M2-33** Extended tests (gate-blocking): **EditMode seeded hazard sequence determinism** and **PlayMode hazard warning ≥ 2 s before Active** (master §14), plus forecast, anchors, assist, replay isolation, the Chapter 1 quest chain and inventory UI state.
- [ ] **M2-34** External playtest: **5 external testers complete L1–18 without developer guidance**; record failures and feedback verbatim; iterate. **(Owner recruits)**

**Gate M2:** approved visual direction · documented tester feedback (5 unguided completions) · all suites green · no blockers.

### ENG — Player engagement track (owner growth plan, 2026-12-01; free and in-house only, no third-party code)
- [x] **ENG-1** Earned stars per level: finished / no setbacks / discovery; saved best; results reveal; level map + chapter totals (D-67)
- [x] **ENG-2** Phone vibration for game events with a Settings switch (D-68)
- [x] **ENG-3** Daily Climb: one finished level per day with a twist, seeded by the date (offline), streak + badges (D-69)
- [ ] **ENG-4** Expedition journal: story notes, discoveries, region progress
- [ ] **ENG-5** Photo mode at summits with the phone's own share menu
- [ ] **ENG-6** Own "Rate us" button with a plain Play Store link (no Google review package, owner rule)
- [ ] **ENG-7** Slow motion on near misses; best-run ghost on replays
- [ ] **ENG-8** Trailer and store screenshots recorded from the game (after real art)

### GFX — Free-tools graphics upgrade (FUTURE GOAL, not started; owner 2026-12-02)
Zero-cost policy: free/open-source tools and CC0 or commercial-licence assets only, every licence recorded. Full brief, recommendations, estimate (WS001 ≈ 55–90 h, then +16–32 h for WS002–WS005) and open decisions: `Docs/FUTURE_GRAPHICS_UPGRADE.md`. Starts only on the owner's go-ahead.
- [ ] **GFX-0** Owner decisions: art direction, keep gameplay blocks, Rowan route, asset downloads / Blender MCP.
- [ ] **GFX-1** Audit + plan docs (GRAPHICS_AUDIT, GRAPHICS_UPGRADE_PLAN, MISSING_ASSETS, FREE_ASSET_SOURCES).
- [ ] **GFX-2** WS001 environment kit, water, lighting, presets (real before/after screenshots, performance report).
- [ ] **GFX-3** Rowan upgrade (CC0 base + Mixamo) and HUD/controls redesign.
- [ ] **GFX-4** WS001 APK → owner approval → apply level by level.

### ADS — Advertising track (owner requirement D-37; spec `Docs/MONETIZATION_GUIDE.md`)

Rules: ads only through the centralized AdManager; never during active gameplay, cutscenes or loading; free checkpoint retry always stays; every level beatable without ads; ad-assisted runs excluded from best times (D-39); no coins/shop/cosmetics/rope (D-40); offline play is never blocked.

- [ ] **AD-A** *(with P004)* Inspect dependencies; check the official Google Mobile Ads Unity plugin docs for Unity 6.3 compatibility; choose a version to pin later. No install yet.
- [ ] **AD-B** *(with P004, D-41)* Architecture with **mock provider**: `IAdProvider`, `AdManager` (one persistent instance in Boot), `AdConfiguration` SO (Google demo IDs, test mode on, all flags/limits configurable), `AdFrequencyController`, `AdRewardHandler`, `AdPlacementController` (screen-state eligibility), `AdConsentManager` (stub), `AdEventLogger` (local only, no analytics), `MockAdProvider`. Reserve the bottom banner area in the safe-area layouts of menus, results and pause. EditMode tests: placement rules for all 100 levels, frequency limits, tutorial/first-3-level exclusion, duplicate-reward prevention, offline.
- [ ] **ADS-1 / AD-C** *(after L1–18 stable)* Install the official Google Mobile Ads Unity plugin at a pinned version (+ its Android dependency resolver); app ID = Google sample `ca-app-pub-3940256099942544~3347511713`; verify the manifest, Gradle resolution and minSdk compatibility; record new permissions (INTERNET, AD_ID).
- [ ] **AD-D** Anchored adaptive banners on main menu, chapter/level select, level intro, pause (when safe), level complete, game over, campaign complete. Hidden during gameplay. Safe-area aware. One reused instance.
- [ ] **AD-E** Interstitials: never in the tutorial or the first 3 levels; after every 3 eligible completed levels; ≥ 120 s cooldown; ≤ 3 per 10 min; never at launch, at exit or right after a rewarded ad.
- [ ] **AD-F** Rewarded (D-39): revive at checkpoint with full health/stamina (proposal), stamina refill at safe spots, health, food/bandage. Clear explanation first, explicit tap, reward only on the SDK callback, no duplicate claims; ad-assisted runs flagged.
- [ ] **AD-G** UMP consent (forms, privacy-options entry in Settings), eligibility checks before any request, age settings per D-24; offline: hide ads, explain unavailable rewards, bounded retries, no blocking.
- [ ] **AD-H** Device testing with Google test ads on a real phone (never click live ads); measure FPS/memory before vs after; ANR/crash check; `Docs/MONETIZATION_REPORT.md`.
- [ ] **AD-I** *(M5)* Owner supplies production App ID + ad unit IDs; build preflight blocks a release that contains demo IDs or test-device code.
- [ ] **AD-J** *(M5)* Compliance: privacy policy updated for ads, Data safety (advertising ID / ad data), "Contains ads" declaration, target audience (D-24), policy re-check at submission.

### M3 — Campaign L19–100 (five batches, strictly in order)

**Per-batch checklist** (repeat for M3a–M3e):
- [ ] **C1** Chapter mechanics implemented and tested
- [ ] **C2** Region kit verified (meshes, materials, collision, LOD, VFX) and registered
- [ ] **C3** Levels authored per the contract (layouts, scenes, CPs + assist CPs, supplies, hazards, discovery, endpoints)
- [ ] **C4** Narrative: chapter intro/outro, radio beats, discovery texts
- [ ] **C5** Route bots: normal + assist, from canonical entry and each checkpoint
- [ ] **C6** LEVEL_QA evidence per level, including replay from level select
- [ ] **C7** Chapter transition + chapter results + badge
- [ ] **C8** Device spot-check (performance, memory) + regression of earlier chapters
- [ ] **C9** **Human playthrough of every level in normal AND assist mode** (master §14, §19; dev guide §16), recorded in LEVEL_QA
- [ ] **C10** Difficulty curve review: difficulty rises within the chapter through hold spacing, hazard combinations or route decisions, never through untelegraphed damage (§19). The relay/finale objective exists only at its designated level (§7)
- [ ] **C11** Every per-level line for the batch (generated from levels.json, below) is VERIFIED

- [ ] **M3a Crystal Caves L19–34:** headlamp charge + batteries + lamp drain (L26, D-12); mobile darkness lighting; narrow ledges (L20); plank bridge (L21); dust-warning rockfall (L22, L31); **relay battery quest L23 → L32** (distinct from headlamp battery); underground river boundary (L24); timed falling-stone lanes (L25); split tunnel choice (L26); vertical shaft (L27); lift switch + moving platform (L28); broken rail gap + debris (L29); receiver alignment (L30); switch + gate (L31); relay two (L32): relay battery consumed **once**, sets `relay2`, **opens the maintenance exit** (§3), Sol's power-cell radio line; maintenance ladder (L33); cold intro + thermal pack (L34).
  - Per-level checklist (WS019–WS034; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [ ] WS019 Into Darkness: Switch on headlamp and descend · Hazard: Darkness · Supply: Headlamp charge · Optional: Find miner note
    - [ ] WS020 Blue Glow: Follow crystal landmarks · Hazard: Narrow ledges · Supply: Food · Optional: Collect crystal sample
    - [ ] WS021 Echo Bridge: Cross plank bridge · Hazard: Missing planks · Supply: Bandage · Optional: Find crystal sample
    - [ ] WS022 Dust Warning: Wait for dust warning to clear · Hazard: Rockfall · Supply: Food · Optional: Find safe alcove
    - [ ] WS023 Battery Cache: Recover backup battery · Hazard: Darkness · Supply: Relay battery quest item · Optional: Find maintenance note
    - [ ] WS024 Underground River: Cross via dry ledges · Hazard: Water boundary · Supply: Anchor · Optional: Find crystal sample
    - [ ] WS025 Stalactite Hall: Traverse timed debris lanes · Hazard: Falling stones · Supply: Bandage · Optional: Sheltered route
    - [ ] WS026 Split Tunnel: Choose lit detour or short dark route · Hazard: Lamp drain · Supply: Battery · Optional: Find cache
    - [ ] WS027 Crystal Shaft: Climb vertical shaft · Hazard: Stamina, darkness · Supply: Anchor · Optional: Find crystal sample
    - [ ] WS028 Old Lift: Restore lift switch and ride platform · Hazard: Moving platform · Supply: Food · Optional: Find service note
    - [ ] WS029 Broken Rail: Bypass broken rail · Hazard: Gap, debris · Supply: Bandage · Optional: Find spare battery
    - [ ] WS030 Signal Echo: Align receiver with signal marker · Hazard: Dark passages · Supply: Battery · Optional: Optional crystal
    - [ ] WS031 Maintenance Gate: Locate switch and open gate · Hazard: Rockfall warning · Supply: Food · Optional: Find service log
    - [ ] WS032 Relay Two: Install recovered battery in relay and activate · Hazard: Safe interaction area · Supply: Quest battery reserved from L23 · Optional: Read Sol message
    - [ ] WS033 Upper Shaft: Ascend maintenance ladder and holds · Hazard: Long climb · Supply: Anchor · Optional: Find supply pack
    - [ ] WS034 Snowlight Exit: Exit cavern into frozen ridge · Hazard: Cold introduced · Supply: Thermal pack · Optional: Find expedition marker
- [ ] **M3b Frozen Heights L35–50:** cold meter, warming, shelters, thermal pack (L35, D-11); ice holds (L36); forecast gusts (L37); icy bridge slip risk (L38); blizzard/whiteout + flags (L39); staged frozen-waterfall climb (L40); heater switch (L41); **power cell L42** (protected until L93, never a headlamp battery); ridge choice (L43); scripted snow slide (L44); crevasse reset (L45); weather mast (L46); relay three (L48): sets `relay3`, power cell **retained**, Mira's helicopter radio line; upper ridge (L49); ice-to-rock transition (L50).
  - Per-level checklist (WS035–WS050; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [ ] WS035 Frost Line: Learn temperature and warming · Hazard: Cold · Supply: Thermal pack · Optional: Find insulated cache
    - [ ] WS036 Ice Steps: Climb spaced ice holds · Hazard: Low grip · Supply: Food · Optional: Dry rock detour
    - [ ] WS037 Windbreak: Cross between gusts · Hazard: Forecast gust · Supply: Bandage · Optional: Find weather log
    - [ ] WS038 Snow Bridge: Traverse icy bridge · Hazard: Slip risk · Supply: Anchor · Optional: Find spare food
    - [ ] WS039 Whiteout: Follow flags in reduced visibility · Hazard: Blizzard · Supply: Thermal pack · Optional: Find marker tag
    - [ ] WS040 Frozen Waterfall: Climb ice wall in stages · Hazard: Cold, stamina · Supply: Anchor · Optional: Find optional rest shelf
    - [ ] WS041 Thermal Hut: Restore heater switch · Hazard: Cold before shelter · Supply: Food · Optional: Find engineer log
    - [ ] WS042 Power Cell: Recover summit power cell · Hazard: Short ice traverse · Supply: Power cell quest item · Optional: Find spare thermal pack
    - [ ] WS043 Ridge Choice: Choose exposed ridge or sheltered climb · Hazard: Wind or longer route · Supply: Thermal pack · Optional: Find survey tag
    - [ ] WS044 Snow Slab: Cross after warning · Hazard: Scripted snow slide · Supply: Bandage · Optional: Find safe alcove
    - [ ] WS045 Glacier Split: Cross via marked ledges · Hazard: Crevasse reset boundary · Supply: Anchor · Optional: Find cache
    - [ ] WS046 Weather Mast: Read forecast and activate mast · Hazard: Gusts · Supply: Food · Optional: Find weather data
    - [ ] WS047 Ridge Relay Approach: Reach ridge relay · Hazard: Ice and wind · Supply: Thermal pack · Optional: Find lookout
    - [ ] WS048 Relay Three: Activate relay three · Hazard: Safe interaction · Supply: Quest power cell retained · Optional: Read Mira message
    - [ ] WS049 High Pass: Traverse upper ridge · Hazard: Cold and stamina · Supply: Anchor · Optional: Find expedition tag
    - [ ] WS050 Thawing Gate: Descend into protected ruins approach · Hazard: Ice-to-rock transition · Supply: Food · Optional: Find ruin inscription
- [ ] **M3c Ancient Ruins L51–66:** inspectables (L51, L60); puzzle framework with reset controls and visible clues: counterweight on plate (L52, D-32), sun dial three symbols (L54), twin gates + reset lever (L58), counterweight variant + **access module** (L61), timed stone gate with reset (L64); moving stone platforms (L55, L62); flooded gallery boundary (L56); watcher tower climb (L57); loose masonry (L59); archive volcanic-research reveal (L60); relay four (L63): sets `relay4`, module **retained**, reveals the safe upper passage and the network's volcanic-detection purpose; ash visibility (L65); warm terrain intro (L66).
  - Per-level checklist (WS051–WS066; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [ ] WS051 Stone Threshold: Inspect old observation complex · Hazard: Low broken steps · Supply: Food · Optional: Find inscription
    - [ ] WS052 Counterweight: Move counterweight onto marked plate · Hazard: Safe puzzle · Supply: Bandage · Optional: Find optional note
    - [ ] WS053 Broken Aqueduct: Cross stone arches · Hazard: Gaps · Supply: Anchor · Optional: Find relic fragment
    - [ ] WS054 Sun Dial: Align three symbols using clues · Hazard: Safe puzzle · Supply: Food · Optional: Find archive note
    - [ ] WS055 Moving Stones: Time moving platform crossing · Hazard: Moving platforms · Supply: Bandage · Optional: Find hidden ledge
    - [ ] WS056 Flooded Gallery: Follow dry stepping stones · Hazard: Water boundary · Supply: Food · Optional: Find relic fragment
    - [ ] WS057 Watcher Tower: Climb exterior tower · Hazard: Stamina · Supply: Anchor · Optional: Find observation log
    - [ ] WS058 Twin Gates: Open one of two route gates · Hazard: Puzzle reset lever · Supply: Food · Optional: Find alternate cache
    - [ ] WS059 Suspended Walk: Cross suspended stone walkway · Hazard: Loose masonry · Supply: Bandage · Optional: Find relic fragment
    - [ ] WS060 Archive Room: Read volcanic research records · Hazard: Safe exploration · Supply: Food · Optional: Find full archive entry
    - [ ] WS061 Access Module: Solve counterweight variant and recover module · Hazard: Safe puzzle · Supply: Access module quest item · Optional: Find relic fragment
    - [ ] WS062 Relay Courtyard: Reach relay via restored bridge · Hazard: Moving platform · Supply: Anchor · Optional: Find supply box
    - [ ] WS063 Relay Four: Activate relay four · Hazard: Safe interaction · Supply: Module retained · Optional: Read network log
    - [ ] WS064 Upper Passage: Unlock safe upper passage · Hazard: Timed stone gate, reset · Supply: Food · Optional: Find optional inscription
    - [ ] WS065 Ash Horizon: Cross final terrace as ash appears · Hazard: Reduced visibility · Supply: Bandage · Optional: Find weather log
    - [ ] WS066 Volcanic Door: Open exit and enter upper slope · Hazard: Warm terrain introduction · Supply: Food · Optional: Find expedition tag
- [ ] **M3d Burning Mountain L67–83:** ash visibility + forecast (L67, L79); heat meter + cool shelters (L68); telegraphed lava lanes with non-graphic reset (L69); rockfall cycles (L70, L78); basalt low grip (L71); timed steam vents (L72); anchor above fire (L73); ash-bridge debris + wind (L74); split-flow choice (L75); telegraphed rising lava with a local timer (L76); dark hot service tunnel (L77); relay five (L80): sets `relay5`, power cell and module **both retained**, Sol's beacon-ready radio line; staged hazard sequence with safe windows (L81); basalt stair (L82); wind transition + thermal pack (L83).
  - Per-level checklist (WS067–WS083; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [ ] WS067 Ash Trail: Follow forecast through ash · Hazard: Visibility · Supply: Food · Optional: Find survey tag
    - [ ] WS068 Heat Warning: Learn heat meter and rest · Hazard: Heat zones · Supply: Bandage · Optional: Find cool detour
    - [ ] WS069 Lava Channels: Cross marked solid ledges · Hazard: Telegraphed lava lanes · Supply: Anchor · Optional: Find supply cache
    - [ ] WS070 Rockfall Ridge: Wait for rockfall cycle · Hazard: Falling debris · Supply: Bandage · Optional: Find alternate ledge
    - [ ] WS071 Black Glass: Climb basalt holds · Hazard: Low grip · Supply: Food · Optional: Find sample
    - [ ] WS072 Steam Vents: Cross after vent warnings · Hazard: Timed steam · Supply: Bandage · Optional: Find sheltered path
    - [ ] WS073 Anchor Above Fire: Deploy anchor and climb · Hazard: Long climb, heat · Supply: Anchor · Optional: Find cache
    - [ ] WS074 Ash Bridge: Cross intact bridge segment · Hazard: Debris, wind · Supply: Food · Optional: Find service tag
    - [ ] WS075 Split Flow: Choose cool detour or short ledge route · Hazard: Heat or stamina · Supply: Bandage · Optional: Find optional sample
    - [ ] WS076 Lava Surge: Reach marked safe terrace before surge · Hazard: Telegraphed rising lava · Supply: Anchor · Optional: Find lookout
    - [ ] WS077 Service Tunnel: Traverse old maintenance tunnel · Hazard: Darkness, heat · Supply: Battery · Optional: Find engineer note
    - [ ] WS078 Crater Edge: Climb protected crater-side route · Hazard: Ash and rockfall · Supply: Food · Optional: Find sample
    - [ ] WS079 Signal Through Ash: Locate relay using receiver · Hazard: Low visibility · Supply: Bandage · Optional: Find supply cache
    - [ ] WS080 Relay Five: Activate relay five · Hazard: Safe interaction · Supply: Power cell and module retained · Optional: Read Sol message
    - [ ] WS081 Last Eruption: Cross staged hazard sequence · Hazard: Lava, debris; safe windows · Supply: Anchor · Optional: Find optional ledge
    - [ ] WS082 Basalt Stair: Ascend final basalt steps · Hazard: Heat and stamina · Supply: Food · Optional: Find survey tag
    - [ ] WS083 Summit Passage: Reach cooler summit approach · Hazard: Wind transition · Supply: Thermal pack · Optional: Find rescue marker
- [ ] **M3e Sky Fortress L84–100:** gust wall climbs (L84); missing-rung ladder bypass (L85); cable walkway (L86); backup switch puzzle (L87); lift timing (L88); storm window = forecast calm (L89); antenna long climb (L90); broken catwalk (L91); research logs → `recoveredLogs` (L92); install power cell → `powerInstalled` (L93); install module → `moduleInstalled` (L94); resettable three-control signal alignment → `alignmentComplete` (L95); final climb (L96); beacon with full flag check → `beaconActive` (L97); landing route gusts + moving platform (L98); scripted crew reunion with Mira and Sol → `crewReady` (L99, models per D-25); rescue at dawn: helipad, final short gust window, **no forced timer**, rescue ending, credits, epilogue (logs, expedition badge once, replay challenges unlocked) → `campaignComplete` (L100). Kit includes helicopter; optional full-body Rowan for menu/ending (D-08). **Any production character mesh (Rowan full-body, Mira, Sol) must pass the dev guide §6–7 gates:** mesh inspected, rig/weights validated, placeholders flagged, deformation/clipping tested.
  - Per-level checklist (WS084–WS100; each line reaches VERIFIED only with LEVEL_QA evidence: bots + human normal/assist):
    - [ ] WS084 First Ascent: Climb research station access wall · Hazard: Gusts · Supply: Anchor · Optional: Find station log
    - [ ] WS085 Service Ladder: Ascend damaged ladder bypass · Hazard: Missing rungs · Supply: Bandage · Optional: Find service tag
    - [ ] WS086 Cable Walk: Cross maintenance walkway · Hazard: Wind · Supply: Food · Optional: Find optional lookout
    - [ ] WS087 Backup Switch: Restore local platform power · Hazard: Safe puzzle · Supply: Battery · Optional: Find maintenance note
    - [ ] WS088 Lift Timing: Ride powered platform · Hazard: Moving platform · Supply: Food · Optional: Find service tag
    - [ ] WS089 Storm Window: Cross during forecast calm · Hazard: Gusts · Supply: Thermal pack · Optional: Find sheltered detour
    - [ ] WS090 Antenna Base: Reach antenna support · Hazard: Long climb · Supply: Anchor · Optional: Find station log
    - [ ] WS091 Broken Catwalk: Bypass damaged catwalk · Hazard: Gaps and wind · Supply: Bandage · Optional: Find cache
    - [ ] WS092 Research Archive: Recover research logs · Hazard: Safe exploration · Supply: Food · Optional: Find optional extra log
    - [ ] WS093 Power Socket: Install summit power cell · Hazard: Safe interaction · Supply: Quest cell from L42 · Optional: Find diagnostics log
    - [ ] WS094 Access Console: Install beacon access module · Hazard: Safe interaction · Supply: Quest module from L61 · Optional: Find engineer note
    - [ ] WS095 Signal Alignment: Align signal using three marked controls · Hazard: Resettable puzzle · Supply: Food · Optional: Find weather data
    - [ ] WS096 Final Climb: Climb final exterior holds · Hazard: Wind, stamina · Supply: Anchor · Optional: Find expedition tag
    - [ ] WS097 Beacon Online: Activate beacon and confirm signal · Hazard: Safe interaction · Supply: Power and access flags required · Optional: Read Mira message
    - [ ] WS098 Landing Route: Follow rescue route · Hazard: Gusts, moving platform · Supply: Bandage · Optional: Find final cache
    - [ ] WS099 Crew Reunion: Meet Mira and Sol in scripted scene · Hazard: Safe zone · Supply: Food · Optional: Read crew dialogue
    - [ ] WS100 Rescue at Dawn: Reach marked helipad and trigger rescue ending · Hazard: Final short gust window; no forced timer · Supply: All rescue flags required · Optional: Recover expedition badge
- [ ] **M3-F1** Time trial / replay challenges: isolated replay, separate normal and assist bests.
- [ ] **M3-F2** Campaign ending + credits content (people, tools, third-party assets).
- [ ] **M3-F3** Full quest-graph check + softlock audit + all-100 route-bot run (canonical entry and retry).
- [ ] **M3-F4** If a smaller interim public release is wanted: owner approval, accurate claims, satisfying interim ending (D-33). **(Owner)**

**Gate M3:** every level completes from canonical entry and on retry · every chapter transition works · whole campaign completable without softlocks · LEVEL_QA complete for all 100.

### M4 — Hardening

- [ ] **M4-01** Lifecycle: suspend/resume, OS kill/relaunch, low memory, scene reload, audio interruption, focus loss; input clears; clean resume.
- [ ] **M4-02** Save robustness: interrupted save (kill mid-write), corrupt main → backup, both corrupt → safe reset with notice, migration from older fixtures, install/update over the previous versionCode keeps the save.
- [ ] **M4-03** Accessibility audit (reduced motion, subtitles, non-color cues, button scale, left-handed, hold/toggle, vibration, text, assist).
- [ ] **M4-04** Device-matrix performance (≥ 1 low + 1 mid/high physical device): 30 FPS (60 optional), CPU/GPU ms, GC, memory < 500 MB, load times, 15-minute thermal run, 30-minute session; record device and Android version; optimize (pooling, LOD, culling, compression, baked lighting, shadows, overdraw, batching when measured). **(Owner provides devices)**
- [ ] **M4-05** Quality presets tuned; render scale, shadow distance, particle caps; default preset by device tier + manual override; graceful degradation.
- [ ] **M4-06** Download size vs the 150 MB goal; Addressables/compression decision only if measured (D-19).
- [ ] **M4-07** Automated suites green + manual device matrix (multi-touch, cutouts, 30-min session, background/resume, airplane-mode cold start, OS kill, interrupted save, volume, accessibility toggles, install/update, no permission prompts).
- [ ] **M4-08** **Every level** re-verified in normal and assist mode after hardening: bots plus a manual playthrough of each level (dev guide §16 "Manual: … every level"; master §14). Not sampled.
- [ ] **M4-09** ASSET_REGISTER complete; THIRD_PARTY_NOTICES + software bill of materials (packages, plugins, fonts, audio) with license evidence.
- [ ] **M4-10** KNOWN_ISSUES severity-ranked with repro steps; zero critical or blocking defects.
- [ ] **M4-11** **Full campaign end-to-end** (master §22 "M4 full campaign end-to-end"): one continuous New Expedition run L1→L100 with *carried* campaign state (D-13), not canonical entries. Include save/quit/Continue at chapter boundaries. Verifies the ending, credits, badge-once and replay unlock. Run it on a real device in normal mode, and as a bot run in normal and assist modes.

**Gate M4:** measured targets met or exceptions approved · zero critical/blocking defects · required automated tests pass · asset manifest complete · no mandatory internet.

### M5 — Release candidate and store readiness (no automatic publication)

- [ ] **M5-01** Owner inputs (Section 2 list) received and recorded. **(Owner)**
- [ ] **M5-02** Re-verify current Google Play requirements at submission time (target API, 16 KB page size, bundle size limits, personal-account testing rules, privacy/data safety) from the official sources listed in Guide §11 (Play Console Help, testing requirements answer 14151465, Unity 6000.3 Manual); record links and the date checked.
- [ ] **M5-02b** Legal check before commercial release (§9, §17): trademarks, **patents** and asset licenses reviewed by the owner. **No trademark claim** (™/®/"official") in the store listing or game until clearance. **(Owner)**
- [ ] **M5-03** Signed release AAB (IL2CPP, ARM64, versionName 1.0.0, incremented versionCode) + debug APK; BuildReport checks; verify package ID, orientation, min/target API, page-size compliance, merged-manifest permissions, no data-collecting SDKs.
- [ ] **M5-04** Release preflight blocks any advertised level lacking validated geometry or QA status; store claims match the actual content. RELEASE_CHECKLIST lists the **release scope** (built + VERIFIED) separately from the planned scope in this plan (§22).
- [ ] **M5-05** Store listing: original icon, feature graphic, **real gameplay screenshots** (never concept art), short and full description, privacy policy matching real behavior, data safety, content rating, target audience, ads declaration (**contains ads**, D-37), Data safety incl. advertising ID/ad data (AD-J), app access (no login), support contact.
- [ ] **M5-06** Closed testing with genuine testers per the current rule (historical reference for new personal accounts: ≥ 12 opted-in testers for 14 consecutive days; **verify**); pre-launch report; Android vitals (crashes, ANRs). **(Owner)**
- [ ] **M5-07** Staged rollout, support and update plan; crash/ANR monitoring.
- [ ] **M5-08** Publication **only** after explicit owner authorization, recorded. **(Owner)**

**Gate M5:** build outputs and logs verified · policy checks recorded · owner approval recorded.

### M6 — Optional, after feedback only

- [ ] **M6-01** Feedback review → scope decision. **(Owner)**
- [ ] **M6-02** Daily seeded routes from validated templates (no impossible procedural paths).
- [ ] **M6-03** Cosmetics (no gameplay advantage).
- [x] **M6-04** ~~Optional rewarded ads~~ → **moved into the ADS track** (owner decision D-37, 2026-11-30).
- [ ] **M6-04b** Economy (coins, shop, cosmetic outfits) and a one-time "Remove Ads" purchase: only if the owner decides (D-40; the architecture keeps a hook).
- [ ] **M6-05** Localization (strings already externalized).
- [ ] **M6-06** Cloud saves.
- [ ] **M6-07** Multiplayer feasibility plan (authoritative state, network physics, latency, disconnect/rejoin, moderation/privacy, server budget); no easy-retrofit promise.
- [ ] **M6-08** Two-hand advanced climbing mode (after usability tests, D-23).

### Cross-cutting (every milestone)

- [ ] **X-01** Milestone report per Guide §13 (status vocabulary, commands, exit codes, files, **manual editor/device steps**, tests, builds, captures, defects, missing assets, blockers, assumptions, next task).
- [ ] **X-02** Update PROGRESS, DECISIONS, KNOWN_ISSUES, TEST_REPORT, LEVEL_QA, BUILD_REPORT, ASSET_REGISTER, THIRD_PARTY_NOTICES, RELEASE_CHECKLIST.
- [ ] **X-03** Git: inspect diffs, preserve user changes and `.meta` GUIDs, commit only with permission, no secrets.
- [ ] **X-04** Re-review the spec at each milestone; record requirement changes and exceptions in DECISIONS.md.
- [ ] **X-05** After compaction or a new session, reload the full persistent set (Guide §0: PLAN, PROGRESS, DECISIONS, KNOWN_ISSUES, TEST_REPORT, LEVEL_QA, BUILD_REPORT, RELEASE_CHECKLIST, ASSET_REGISTER).
- [ ] **X-06** Error protocol (Guide §2); stop after repeated failures.
- [ ] **X-07** License and provenance recorded for every asset, font, sound and plugin.
- [ ] **X-08** No concept images as store screenshots; no PEAK or other-game assets; no real-world safety claims.
- [ ] **X-09** Keep release scope distinct from planned scope (§22); never advertise missing chapters (§4).

---

## 5. Requirements traceability (plan vs actual requirements)

### 5.1 Master specification v2

"Covered" reflects the plan **after** the independent-review fixes in 5.4. The first draft overstated coverage for §13, §14, §20 and §22; those gaps are now closed by G-31…G-48.

| § | Requirement area | Covered by | Result |
|---|---|---|---|
| 1 | Operating contract: inspect first, Unity 6000.3.29f1 + URP, landscape, touch, offline, no silent upgrades, no paid/secret/publish actions, real evidence, maintained reports | Guide §2–3; M0-01…18; X-01…08 | Covered |
| 2 | Vision: FP expedition, forecast + anchor differentiator, exactly 100 levels, 5–8 min, offline, English + externalized strings, landscape L/R | M1-09, M1-28, M2-01/02/04, M0-10, Guide §6.16, per-level target times | Covered |
| 3 | Storyline (prologue, 6 chapters, ending), narrative delivery, radio NPCs, skip/replay, non-graphic failure, no safety claims | M2-15/16/17, M3 C4, M3e (L99/L100), M3-F2, M1-17, X-08 | Covered |
| 4 | Scope P0/P1/P2/P3; labeled smaller campaign only with approval; no MP/ads/analytics/IAP/cloud by default | M1, M2, M3+M4+M5, M6; M3-F4; Guide §2 | Covered |
| 5 | Controls, climbing rules (1.5 m reach, layers, slopes, obstruction, cooldown, bounded velocity, mantle), settings, multi-touch ownership, input clearing, keyboard debug, onboarding | M1-07…11, M1-25/26, M2-18/21 | Covered |
| 6 | Movement/stamina/health numbers, states, energy, cold/heat bounded, inventory 4×3 + quest pouch, items, checkpoint rules, assist mode | M1-09/12/16/19, M2-04…07, M3a/b/d; D-05, D-10…D-14 | Covered (decisions noted) |
| 7 | Level anatomy, hazards per region, Warning/Active/Cooldown ≥ 2 s, forecast type + direction, pooling, seeded reproducibility, no impossible paths | M1-23, M2-01…03, M3a–e, Guide §6.5/§8 | Covered |
| 8 | Screens, confirm reset, pause, Android back, safe area, results, unlocks, replay, cosmetic rewards, local best times, ~~no ads~~ (ads now owner-required, D-37) | M1-15/22/24/25, M2-19/20/21, M3-F1, ADS track | Covered (amended by D-37) |
| 9 | Original low-poly art, muted teal/ochre, FP hands, placeholders → original/licensed, URP lighting, audio, subtitles, provenance | M1-13, M2-23…30, M3 C2, M4-09, X-07 | Covered |
| 10 | Folder layout, asmdefs, module ownership, SOs (PlayerTuning, ChapterDefinition, HazardDefinition, ItemDefinition, AudioCatalog), interfaces, no singleton sprawl, stable IDs, Input System, README | Guide §4–5, §15; M1-01…03, M0-17, M1-38 | Covered |
| 11 | Save contents, atomic write + backup, corruption, migration, save triggers, privacy, lifecycle, ignores, SBOM | M1-27, M2-31, M4-01/02/09, M0-07/10 | Covered |
| 12 | 30 FPS / optional 60, presets, budgets (33.3 ms, < 500 MB, < 150 MB), 15-min profiling, real devices | M2-32, M4-04/05/06 | Covered |
| 13 | M0–M6 definitions and gates | Section 4 structure | Covered |
| 14 | EditMode/PlayMode/device tests; acceptance criteria; no fabrication; severity-ranked issues | M1-33/34, M2-33/34, M3 C5/C6, M4-07/08/10, Guide §10 | Covered |
| 15 | Android build settings, debug APK + signed AAB, batch build + BuildReport, owner keys, permissions, store materials, closed testing, vitals, owner authorization | M0-10/14, M1-35, M5-01…08, Guide §11 | Covered |
| 16 | First action, batch commands with detected paths, test invocation, report format, no routine questions | Guide §3, §13; M0 | Covered |
| 17 | Identified risks and open decisions | Section 3; Guide §14 | Covered |
| 18 | Region table, Beach Camp = tutorial, discrete level scenes, no global countdown, rescue only in L100, release batches | Guide §5.2, App. A; M3a–e; C8 resolution | Covered |
| 19 | Level contract: IDs, scene names, CP0/1/2, layout, resources, quest items, objectives, tokens, replay isolation, entry snapshots, fair hazards, per-level acceptance | Guide §6.8–6.10, §7, §8; M1-16/18/21/22, M2-07/12/14, M3 C3/C6 | Covered |
| 20 | 100-level catalog | M1-04 import; M1-29…31, M2-12, M3a–e | Covered |
| 21 | Quest dependency matrix, atomic flags, retry pre/post state, graph checks | M1-05/06, M2-10, M3a/b/c/d/e quest items; App. B | Covered |
| 22 | levels.json import into SOs, validation set, no overwrite of manual edits, dry-run, manifests, build preflight, modular kits, unload on transition, excluded features | Guide §7; M1-04/05/06/14, M5-04, M2-26, M3 C2 | Covered |
| 23 | Visual conflict resolution, palette, orange jacket/olive cuffs, red/cyan bars, touch prompts, 1 discovery per level | Guide §6.12, §14.1; M2-23/24/27/28 | Covered |
| 24 | Final review checks; exceptions recorded in DECISIONS.md | X-04; LEVEL_QA; M3-F3 | Covered |

### 5.2 Execution guide, kit and handoff

| Source | Requirement | Covered by |
|---|---|---|
| Dev §1 Environment | Detect tools, run check_environment.py, ENVIRONMENT_REPORT, no reinstall | M0-02/03/06 |
| Dev §2 Persistent context | Maintain report set; reload after compaction | M0-16, X-02, X-05 |
| Dev §3 Unity MCP | Evaluate, pin, ask before install, verify or document fallback | M0-15 (D-01) |
| Dev §4 Packages | URP, Input System, Test Framework, Animation Rigging, ProBuilder; optional Cinemachine/Addressables/Shader Graph; pin; compile | M0-12, M2-24 (Animation Rigging), D-19 |
| Dev §5 Architecture | Separated systems incl. "rope", interfaces/events/config, asmdefs, GUIDs | M1-01…03, Guide §5; "rope" → D-06 |
| Dev §6 Character mesh | Original or Blender mesh, validation, orange canonical, teal noncanonical | M2-24, M3e, D-08, Guide §9 |
| Dev §7 Animation | Animation list, IK, FP arms | M2-24, D-08 |
| Dev §8 Environment kits | Seven kits with collision, LODs, effects | M2-26, M3 C2 |
| Dev §9 UI and audio | Process 6 + 5 reference sprites; bandage/medkit + headlamp/lantern mapping; licensed audio | M2-27/29, Guide §6.4 |
| Dev §10 Controls | State machine, 1.5 m reach, mantle, stamina, multi-touch, focus loss, left-handed, sensitivity, keyboard debug, optional sprint | M1-07…12, M1-26, D-09 |
| Dev §11 Level data | validate_levels.py, import, IDs, quest deps, deterministic reset | M0-06, M1-04…06, M2-01 |
| Dev §12 Prototype gate | L1–3 greybox, Android debug, screenshots, 5 playthroughs, stop for approval | M1-29…39 |
| Dev §13–15 | Vertical slice, campaign batches, performance | M2, M3, M4-04/05 |
| Dev §16 Testing and recovery | Suites + error protocol | M1-33/34, Guide §10, X-06 |
| Dev §17 Git and security | Diff review, GUIDs, ignore, LFS, permission | M0-07/18, X-03, D-02 |
| Dev §18 Android and release | BuildPipeline, APK/AAB, policy checks, ADB, store, closed testing | M0-14, M1-35, M5 |
| Dev §19 Reporting | Status vocabulary, evidence | X-01, Guide §13 |
| README_KIT | Merge without overwriting, templates, run tools, run_unity_tests.sh, HD refs not rigged | M0-04/06/13/16, Guide §9 |
| Agent instructions + rules (local) | Read PLAN/PROGRESS each session, M0→M1 stop, no invented APIs, PNG ≠ mesh, record evidence | Guide §0/§2 |
| Handoff README | Execute M0 + M1 (L1–3) first, real files, tests, debug build if tools exist | M0, M1 |

### 5.3 Gaps found and added to the phases

Origin key: **S** = required or implied by the sources but missing or underspecified in the kit guide or data. **C** = the dev team's chosen approach to meet a source requirement (not itself a spec requirement). All entries are now in the checklists.

| # | Gap | Origin | Added to |
|---|---|---|---|
| G-01 | Receiver **signal-locator mode** (L2 markers, L14/L79 locate relay, L30 align), distinct from forecast. Using it for L39's flags is an interpretation | S | M1-20, M2-09, M3a (L30), M3d (L79) |
| G-02 | Headlamp acquisition (L18) and charge model are absent from the §21 matrix | S | M1-05, M2-10, M3a, D-12, App. B |
| G-03 | `levels.json` has no structured objective/item/flag IDs needed by the validator | S | M1-03/04/05 (mapping table + manifests) |
| G-04 | Kit validator doesn't check endpoint continuity or the quest graph | S | M1-06 |
| G-05 | No assist-mode checkpoint IDs in the data (all rows are CP0–CP2) | S | M2-07, D-14, LevelManifest |
| G-06 | Missing icon art: anchor, thermal pack, fuse, relay battery, power cell, module, receiver, headlamp, logs, token, badges, and most forecast hazard types | S | M2-27, M3 C2 |
| G-07 | No Mira or Sol designs, yet L99 and radio require them | S | M2-17, M3e, D-25 |
| G-08 | No receiver or anchor design, though these are the signature items | S | M2-25 |
| G-09 | Narrative scripts, 100 discovery texts and credits not written | S | M2-16, M3 C4, M3-F2 |
| G-10 | No audio, music or fonts exist | S | M2-28/29, D-20 |
| G-11 | Packages needed but not in the dev guide list (uGUI/TMP, Timeline, Android Logcat, Memory Profiler, Localization evaluation) | S/C | M0-12, D-18, D-19 |
| G-12 | `.gitignore` lacks keystores, `.DS_Store`, TestResults; LFS undecided | S | M0-07, D-02 |
| G-13 | Unity project must be created inside the existing non-empty repo | S | M0-08 |
| G-14 | Template ships unneeded packages (Visual Scripting, Collab, AI Navigation) | C | M0-12, D-19 |
| G-15 | Unity Analytics/diagnostics must be off and the merged manifest checked to honor "no analytics, no unnecessary permissions" | S | M0-10, M5-03 |
| G-16 | CharacterController needs platform-carry for swaying bridges, lifts and moving platforms | S | M2-08, D-26 |
| G-17 | Canonical entry consumables unspecified | S | D-17, M1-22, M3-F3 |
| G-18 | Level-entry and respawn vitals unspecified ("never trap the player") | S | D-13, M1-16 |
| G-19 | Automation can't hand-play: route bots added as traversability evidence (not a replacement for humans) | C | M1-32, M2-13, M3 C5, M3-F3 |
| G-20 | Screenshot evidence pipeline for LEVEL_QA | C | M1-32 (RouteCapture) |
| G-21 | Owner-dependent items (devices, testers, keys, privacy URL, trademark) with lead times | S | Section 2; M0-03, M2-34, M5-01/06 |
| G-22 | L1 "no damage" needs a safe-level flag | S | M1-29, Guide §6.1 |
| G-23 | New Expedition reset scope undefined | S | D-28, M2-19 |
| G-24 | Low ceilings without a crouch mechanic | S | D-30 |
| G-25 | Counterweight interaction model undefined | S | D-32, M3c |
| G-26 | Lava contact behavior undefined | S | D-11, M3d |
| G-27 | Tokens vs badges vs L100 "expedition badge" ambiguity | S | D-15 |
| G-28 | Energy meter timing ambiguous ("after chapter 1") vs food in Chapter 1 | S | D-05 |
| G-29 | Default quality preset by device tier ("gracefully degrade") | C | M4-05 |
| G-30 | Internal build version naming before 1.0.0 | C | D-22 |
| G-31 | No continuous L1→L100 campaign run with carried state (§22 "M4 full campaign end-to-end") | S | M4-11 |
| G-32 | §14 hazard tests (seeded sequence, warning) had no gate-blocking milestone | S | M2-33 |
| G-33 | P0 "one hazard" and "safe rest" not mapped | S | M1 scope mapping, milestone table |
| G-34 | Per-level human playthroughs in normal + assist were "sampled" | S | M3 C9, M4-08, Guide §8 |
| G-35 | Status vocabulary (dev guide §19) not adopted | S | Legend, Guide §2, manifest `qaStatus` |
| G-36 | Reports lacked "manual editor/device steps" (§1) | S | X-01, Guide §13 |
| G-37 | Manifest lacked start/exit anchors (§19, §22) | S | Guide §7–8 |
| G-38 | Patents check and "no trademark claim until clearance" (§9, §17) | S | M5-02b, Guide §11 |
| G-39 | Reload-after-compaction set incomplete (dev guide §2) | S | X-05, Guide §0 |
| G-40 | Dev guide §6–7 art gates and §9 "UI readable on device" gate not tracked | S | M2-22, M2-24, M3e |
| G-41 | Difficulty curve within chapter; relay/finale only at designated levels (§19, §7) | S | M3 C10, validator (Guide §7) |
| G-42 | §17 draft decisions must be validated in the prototype | S | M1-39 |
| G-43 | Relay two opens the maintenance exit (§3); relay2–5 flags and consume/retain semantics not in checklists | S | M2-10, M3a–d, Guide §6.8 |
| G-44 | Release scope vs planned scope (§22); official reference links (§15, §22) | S | M5-04, X-09, Guide §11 |
| G-45 | Radio story beats vs "Read Mira/Sol message" optional discoveries (L16/32/48/80/97) | S | D-34, Guide §6.15 |
| G-46 | Three levels (L13, L47, L53) unnamed and ~13 levels half-reflected in checklists | S | Per-level checklists under M2 and M3a–e (all 97 rows generated from levels.json) |
| G-47 | Water meter ("optional only if meaningful") undecided | S | D-36 |
| G-48 | Spec-vs-dev-default numbers indistinguishable; flag names misattributed to §21; module ownership deviated from §10 | S | † markers (Guide §0/§6), Guide §6.8, D-35 |

### 5.4 Independent review (2026-11-30) and resolution

After drafting, a separate reviewer checked this plan and the guide sentence by sentence against the master spec, levels.json, the dev guide, the kit and the README, without trusting the tables above. It confirmed:
- the core numbers (speeds, stamina, jump/gravity, reach, warning time, inventory, item effects, budgets, target minutes, region ranges);
- the milestone order and gates;
- the data claims (20 supply strings, 99 matching endpoints, 8 root-only renders);
- all 17 quest-matrix rows and the App. B entry states.

It found 17 missing items, 7 contradictions/errors, 3 unlabeled inventions and level-coverage gaps. **All findings are resolved** (G-31…G-48 above, D-34…D-36 in Guide §14), including:
- **Corrected errors:** the Chapter 1 food count is 7 drops (8 with L1), not 6; Appendix A wrongly listed L81 under wind and omitted L43; the M4-08 "sampled manual" wording is replaced by every level.
- **D-05 default changed** to the literal spec reading (energy ON from L19). The L2 alternative is offered to the owner as a question rather than recommended.
- **Coverage now generated from data:** every level has an explicit checklist line built from levels.json (L1–3 in M1-29…31, L4–100 under M2 and M3a–e), so no level depends on generic wording.

Coverage check (automated after the merge): every level ID WS001–WS100 appears in Section 4.
