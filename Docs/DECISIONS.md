# Decisions

Status: IN PROGRESS (living log) · Last updated 2026-11-30 (M0)

Rules: v2 changes need explicit owner approval recorded here. Developer defaults are labeled as such. The full open-decision table with recommended defaults lives in `Docs/IMPLEMENTATION_GUIDE.md` §14.2. This file records what has been **decided**.

## Owner-approved decisions

| Date | ID | Decision | Approved by | Implementation |
|---|---|---|---|---|
| 2026-11-30 | M0-01 | Start M0 | Owner ("start M0") | This milestone |
| 2026-11-30 | D-01 | Install Unity MCP | Owner ("install both") | MCP for Unity **v10.3.0** (MIT, CoplayDev/unity-mcp, latest stable tag on 2026-11-30): Unity package `com.coplaydev.unity-mcp` pinned to `#v10.3.0`; server `mcpforunityserver==10.3.0` launched by the dev agent via `uvx`, **stdio** transport; telemetry disabled on both sides (EditorPrefs `MCPForUnity.TelemetryDisabled=true`, env `UNITY_MCP_DISABLE_TELEMETRY=true`) |
| 2026-11-30 | D-02 | Install git-lfs and use LFS for binaries | Owner ("install both") | git-lfs **v3.8.1** darwin-arm64 from the official GitHub release, SHA-256 verified against `sha256sums.asc` (`0ba10e89…222c`; the PGP signature was not checked because gpg isn't installed), installed to `~/.local/bin/git-lfs`. Enabled **per repository** (`git lfs install --local`; global git config untouched). Patterns in `.gitattributes` |
| 2026-11-30 | M0-18 | Commit M0 to branch `m0-setup` (no push) | Owner ("yes please") | Commit `30d5084` |
| 2026-11-30 | D-19 | Remove template packages: Visual Scripting, Collab Proxy, AI Navigation, Multiplayer Center | Owner ("yes please") | Removed through Unity Package Manager (MCP `manage_packages remove_package`); console showed no compile errors; EditMode 2/2 still pass (MCP test job) |
| 2026-11-30 | D-37 | **Add advertising (Google AdMob)**: banner, interstitial and rewarded, per `Docs/MONETIZATION_GUIDE.md`. **Supersedes v2** "no ads in prototype/default launch" (master §4, §8, §22) and narrows "no personal data/analytics" (master §11) to what the AdMob SDK + UMP consent require | Owner ("also we need to apply ads", pasted AdMob spec) | Ads track in PLAN.md; privacy policy, data safety and "contains ads" declarations must change accordingly (M5) |
| 2026-11-30 | D-38 | **Per-level phases after M1:** each level is its own phase → playable **greybox** + the mechanics it needs → **APK** → owner tests on a phone → only if it works does the next level start. Region art is applied in separate art phases | Owner (message + "Playable greybox" answer) | PLAN.md §1b; the per-level checklists under M2/M3 become one phase each |
| 2026-11-30 | D-39 | Rewarded ads **may** give gameplay help (revive, stamina, health, food/bandage) **with fairness rules**: free checkpoint retry always remains; every level stays beatable with no ads; ad-assisted runs are excluded from best-time records (like assist mode); quest items never come from ads. Deviation from v2 §8 "cosmetic rewards only" | Owner ("Allowed + fairness rules") | Ads track AD-F |
| 2026-11-30 | D-40 | **No economy for now:** no coins, shop, outfits/cosmetics or rope items (rope is not a v2 item). Rewarded ads only grant existing things. An economy can be designed later as a separate decision | Owner ("Skip for now") | The MONETIZATION_GUIDE "bonus coins", "equipment shop" and "cosmetic unlocks" items are deferred |
| 2026-11-30 | D-41 | **Ads timing:** from the first level phase, build the ad system with a mock provider and reserve banner space on every screen. Integrate the real Google Mobile Ads SDK (Google's demo IDs) once L1–L18 are stable. Production IDs only before release | Owner ("Mock early, real SDK after L18") | Ads track phases AD-B → AD-C…H → AD-I/J |
| 2026-11-30 | — | Development ad IDs = Google's public demo IDs supplied by the owner and verified against developers.google.com the same day (sample App ID `ca-app-pub-3940256099942544~3347511713`) | Owner (pasted list + link) | `MONETIZATION_GUIDE.md` "Development test configuration" |
| 2026-11-30 | D-05 | Energy meter **ON from L2** (deviation from the literal "after chapter 1") | Owner ("energy from level 2") | ChapterDefinition `energyEnabled`: tutorial (L1) = false; ch1–ch6 = true. Food in Chapter 1 therefore restores energy |

### D-01 implementation details (2026-11-30)
- Unity side (EditorPrefs, machine-local, applied by `UnityMcpPrefs.Apply`): `UseHttpTransport=false` (stdio), `TelemetryDisabled=true`, `AutoRegisterEnabled=false` (stops `StartupConfigRewrite` rewriting client configs at every start).
- MCP client side (local machine config, not in Git): entry `UnityMCP` → `uvx --from mcpforunityserver==10.3.0 mcp-for-unity --transport stdio`, env `UNITY_MCP_DISABLE_TELEMETRY=true`. Configured locally for the project folders on the dev machine.
- Verified live 2026-11-30 (see PROGRESS M0-15). Rules for use are in Guide §3 (no asset-generation or paid tools without approval).

## Dev defaults applied in M0 (from Guide §14; changeable)

| ID | Default applied | Where |
|---|---|---|
| D-04 | App ID placeholder `com.yourstudio.wildsummit`; company placeholder `YourStudio` | `ProjectSetup.cs` |
| D-22 | Internal version `0.1.0`, versionCode `1` | `ProjectSetup.cs` |
| D-29 | 8 root-only renders stored in `Docs/WildSummit/references/extra/{canonical,noncanonical}` | M0-05 |
| D-19 (part) | Added ProBuilder **6.1.4** and Android Logcat **1.4.7**: the versions the installed editor recommends (`…/PackageManager/Editor/manifest.json`); nothing guessed | `Packages/manifest.json` |
| M0-08 | Project created with the CLI (`-createProject` + `-cloneFromTemplate` with the bundled "3D URP" template `com.unity.template.3d-cross-platform-17.0.14`) in a temp folder, then `Assets/`, `Packages/` and `ProjectSettings/` moved into the repo | M0-08 |

## Implementation decisions in M1 (developer; changeable)
| ID | Decision | Why |
|---|---|---|
| D-35 | Confirmed: `WildSummit.Game` is a wiring-only composition root; Core owns GameState + SceneFlow | Matches master §10 ownership |
| D-42 | Save DTOs live in `WildSummit.Core.Data`; Persistence owns storage/versioning/migration | Lets Inventory/Progression export/import without depending on Persistence |
| D-43 | Debug input polls Keyboard/Mouse devices directly (no `.inputactions` asset); touch uses uGUI pointer handlers with per-finger ownership | Fewer moving parts; the gameplay layer only sees `InputHub` frames |
| D-44 | Route-bot routes are C# in `Tests/PlayMode/RouteBotTests.cs` (not JSON files) | Type-checked, refactor-safe; JSON can come later if designers need it |
| D-45 | UI built at runtime in code (uGUI + TMP), not prefabs | Reproducible and reviewable as diffs; the art pass restyles without changing structure |
| D-46 | M1 builds run from the open editor menu (same build method as batch) | MCP blocks programmatic editor quit (KI-011) |

## Art pass and emulator decisions (2026-11-30)
| ID | Decision | Why / owner input |
|---|---|---|
| D-47 | Dev-only **autoplay director** (`AutoplayDirector`, compiled only in development builds/editor) replays the route-bot routes inside the APK when launched with `--es ws_autoplay 1`; uses an isolated save folder | Lets the emulator verify the real Android build end to end; never ships in release builds |
| D-48 | **Original procedural low-poly art**: a code-built kit (49 prefabs: rocks, palms, jungle plants, camp props, markers, item models, mountains/islands/clouds, Rowan's first-person arms) plus runtime-generated faceted terrain (`FacetedBlockVisual`, no stored meshes). Colliders and triggers are unchanged. Owner chose: keep first-person, free/own art, art pass on L1–3 now | Owner feedback: greybox did not match the design. Kenney's site refused scripted downloads (HTTP 403), so no third-party art was imported |
| D-49 | Android **predictive back disabled** (`PlayerSettings.Android.predictiveBackSupport = false`, also in ProjectSetup) | With it on, Back never reached the game (emulator test). Android 16 allows this opt-out for now; implement predictive back before release (KI-014) |
| D-50 | Android Emulator + API 35 arm64 image installed to `~/Library/Android/sdk` (separate from Unity's bundled SDK); AVD `WS_Pixel6` configured by hand (Unity's avdmanager only sees its own SDK) | Owner approved the install; Unity's SDK left untouched |

## UI, art pack and audio decisions (2026-11-30)
| ID | Decision | Why / owner input |
|---|---|---|
| D-51 | **UI polish:** generated UI kit (rounded 9-slice panels, soft gloss, circles/rings, 16 SDF glyphs) + owner art (Rowan HD render and portrait, HD item/hazard icons) via a `UiTheme` asset; live 3D menu backdrop; restyled HUD, touch controls, modals, settings and level picker | Owner: "start the UI polish with existing icons"; layout follows the owner's `ui-guide.png` |
| D-53 | **Art pack integration:** pack icons fill the 7 items without art; pack run/map/inventory/cold/heat glyphs, logo and chapter cards integrated. HD versions win where both exist. Pack GLBs (character, animations, props) are not imported until a glTF tool is approved; the Rowan GLB is a temporary prototype only | Owner: HD references are the approved look; pack GLBs are prototypes |
| D-52 | **Original procedural audio** (`tools/audio/synth_audio.py`) + `AudioDirector`: looping music, chapter ambience, surface footsteps, jump/land/grab, pickup/checkpoint/complete, UI click; Music/Sound volume settings | Owner asked for non-copyright music and jump/grab/running sounds; synthesis guarantees ownership |

## Third-person upgrade, phase 1 (2026-11-30)
| ID | Decision | Why / owner input |
|---|---|---|
| D-57 | **PUBG-style third person is the default; first person stays as an option** (Settings toggle + HUD eye button + V key). Built on the existing motor as a view mode:<br>• camera yaw/pitch independent of the body (right-side drag);<br>• left stick moves relative to the camera at any angle;<br>• body turns smoothly toward the movement (SmoothDampAngle 0.08 s);<br>• sprint in any direction;<br>• new **crouch** (toggle; capsule 1.15 m, half speed, headroom check; jump stands up);<br>• grab/mantle aim from the chest along the camera, then the body facing (same 1.5 m reach);<br>• body faces the wall while climbing.<br>Cameras: **Cinemachine 3.1.8**, third-person follow (shoulder offset, 4.2 m, damping, obstacle avoidance) + first-person eye camera, blended. Body: the owner's **prototype Rowan GLB** as a temporary stand-in (KI-020) with an Animator Controller (locomotion blend, crouch, jump/fall/land, 2D climb, mantle) and authored crouch clips | Owner: "first achieve smooth 360-degree movement and camera rotation, then improve animations and climbing"; spec request for a PUBG-style third-person camera with Cinemachine |

## Guide, mute and tools (2026-11-30)
| ID | Decision | Why / owner input |
|---|---|---|
| D-54 | **Objective guide:** gold waypoint marker with distance over the current objective target (receiver, marker, reach area, pickup, note; else exit), clamped to the screen edge with an arrow when off-screen. **Map:** top-down render on demand (pauses; no per-frame cost) with you / objective / checkpoints / exit and a legend. Settings → "Guide arrows" turns both markers off. Hidden discovery tokens are never marked | Owner: "show player a guide like map or any arrows" |
| D-55 | **Quick mute:** speaker button on the main menu and pause card (mutes music + sound together); Settings has separate Music / Sound On-Off + volume. The audio system owns the only AudioListener | Owner: background music must be mutable |
| D-56 | **Tools installed (owner-approved, free):** Unity glTFast 6.21.0 (registry) and Blender 5.3.0 (blender.org, SHA-256 verified). Prototype Rowan GLBs imported into `Art/Staging/RowanPrototype` for verification only; not used by the game | Owner: "glTFast and Blender ok install"; third-person camera postponed |

## Pending owner decisions raised in M0

| ID | Question | Recommendation |
|---|---|---|
| — | The template ships sample content (`Assets/Scenes/SampleScene`, `Assets/TutorialInfo`, `Assets/Readme.asset`). Remove? | Remove once M1 scenes exist; it is kept for now and excluded from the build |
| — | Android test device | Needed for the M1 gate and for **every** per-level phase test (D-38). No device was connected on 2026-11-30 |
| D-24 (now urgent for ads) | **Target audience / age.** The cartoon art may appeal to children. If under-13s are a target audience, Google Play's Families policy and child-directed ad settings apply (restricted ad formats/content, `tagForChildDirectedTreatment`) | Decide **before the real AdMob SDK is integrated** (after L18). Recommendation to discuss: 13+ target audience, with ads configured for a general audience |
| — | Rewarded "checkpoint revival" must offer more than the free retry (D-39) | Proposed: revive at the checkpoint with full health and stamina instead of the free retry's health ≥ 50 floor. Confirm when AD-F is built |
| D-58 | **Phase 2 animation and climbing presentation, authored in Unity** (no paid packs or uploads):<br>• 15 keyframed clips on the rig's bone paths (`RowanAnimationAuthoring`): idle with breathing, walk 1.5 m/s, jog 3.5 (= walkSpeed), sprint 5.0 (= sprintSpeed), jump, fall, land, crouch idle/walk, climb up/down/left/right, hang, mantle (0.6 s = mantleDuration);<br>• locomotion blend thresholds match the motor speeds (0 / 1.5 / 3.5 / 5.0);<br>• **climbing IK** (`ClimbIK`, analytic two-bone, after the Animator): hands and feet planted on the wall, stepping one hand and one foot at a time on a short arc; hands grip the ledge during the mantle; tremble at low stamina; body shifted 12 cm toward the wall (visual only);<br>• climbing camera pulls back a little (4.7 m) and swings behind Rowan on the wall unless the player is dragging.<br>Climbing rules (reach, stamina, speed, collision-tested mantle) unchanged. Clips rebuild onto the production Rowan if it keeps the same bone names | Owner: "start phase 2 animations and climbing"; KI-023 |
| D-59 | **Levels lengthened to the spec targets, starting with WS001 (layout v2)** (plan: `Docs/LEVEL_EXPANSION_PLAN.md`, owner-approved):<br>• S-shaped cove with one action taught per section: look, walk, pick up, sprint, crouch under a fallen palm (optional: a walk-around exists), jump a trunk and stepping stones, grab + mantle, practice wall, **traverse** under an overhang, rest ledge, summit wall, receiver shelter;<br>• lookout fences (1.3 m, not mantle-able) along the headland edges;<br>• **intro fly-over** (owner request): skippable, letterboxed, about 10 s, plays only on a fresh start (not on continue/retry/respawn); timer and input frozen; logged because M1 scope had deferred narrative sequences;<br>• **guide waypoints**: the arrow follows the route, then points at the objective; a waypoint at each checkpoint resumes guidance after respawn.<br>Kept: catalog names and endpoints, CP0/CP1/CP2 IDs, safe level, food + bandage, crew note token. Crouch and sprint stay optional (v2 controls). Bot time 0:23 → 1:06; human time to be measured on a phone (KI-012) | Owner: "yes start making the levels longer" + level recommendations (intro cinematic, shelter visible from the start, damage-free tutorial) |
| D-60 | **Rockfall trap in WS004 River Bend (planned for the L4 phase).** The catalog's WS004 hazard is a water reset boundary, and the first telegraphed rockfall is WS009 "First Tremor", which teaches reading the receiver forecast. Resolution: WS004 keeps its catalog hazard and adds a **short rockfall preview stretch**:<br>• warning ≥ 2 s: pebble trickle, rumble, dust, and a ground shadow on the landing zone (not colour alone);<br>• a visible safe alcove/overhang and a clear safe timing;<br>• moderate damage, never instant death; a checkpoint just before;<br>• no receiver forecast yet (WS009 still introduces it).<br>Uses the M2-01 hazard manager, which is therefore built at the start of the L4 phase. Levels 1–3 stay trap-free | Owner: "yes add rockfall trap in level 4 later" (after the death-trap discussion: fair, telegraphed hazards only) |
| D-61 | **WS002 Fern Trail lengthened (layout v2) with the owner's level-2 recommendations:**<br>• route: fern maze → stream (fallen-log bridge or stepping stones; slipping in is harmless) → crawl gap under rocks (optional crouch; a long way round exists) → CP1 → five terraces with a 1.2 m ledge hop (low-ledges hazard: missed hop or careless drop = 10–25 damage) → step-ledge descent (safe) beside a 4 m drop (hurts) → upper jungle → fern overlook;<br>• **five distinct signal markers** (pole bands = number, flag shape, colour) with a light beam shown only on the current target;<br>• **moving water** (scrolling streak texture, foam edges), **butterflies and birds** (procedural, no colliders), denser vegetation;<br>• **story notes** (old survey camp, torn map, note from Sol) with **no token**; the single survey-tag token stays hidden off the path (§19: one token per level).<br>Kept: catalog names and endpoints, CP0/CP1/CP2, food supply, energy on. Objectives go from 3 to 5 markers (the catalog does not fix a count). Bot time 0:34 → 1:22 | Owner: level recommendations (environmental storytelling, moving water, butterflies, birds, vegetation, hidden discoveries, distinctive markers) |
