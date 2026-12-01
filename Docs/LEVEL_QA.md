# Level QA

Status: WS001–WS003 IMPLEMENTED BUT UNVERIFIED (greybox; human playthrough BLOCKED on device) · WS004–WS100 NOT STARTED · Last updated 2026-11-30 (M0) · Generated from `Docs/WildSummit/levels.json`

Rules (master §19, Guide §8): a level is **VERIFIED** only with evidence for every per-level acceptance item: valid ID/predecessor, start and exit anchors, references assigned, mandatory objective, hazard warning + safe path, reachable CP1, checkpoint retry, optional reward granted once, save/reload, no out-of-bounds exploit, **human playthrough in normal AND assist mode**, route bots, clean transition to the successor. Data validation is never gameplay validation.

Status values: NOT STARTED · IN PROGRESS · IMPLEMENTED BUT UNVERIFIED · VERIFIED · BLOCKED. Stage: Greybox · Playable · ArtPass.

| ID | Name | Region | Status | Stage | Bots (N/A) | Human N | Human A | Retry | Save/Reload | Transition | Time (target) | Evidence |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| WS001 | Wrecked Shore | Beach Camp | IMPLEMENTED BUT UNVERIFIED | Art pass (procedural), **layout v2** (D-59) | CP0 ✓ full v2 route (+token, crouch, jumps, traverse, CP2, exit), save/continue at new CP1, pause, guide waypoints, intro | BLOCKED (no physical phone) | — | n/a (safe level) | ✓ CP1 continue after restart (no intro replay) | ✓ unlock + carry to WS002 | Bot 1:06 on Android (was 0:23); human est. 3–5 min (3–5 min) | 2026-11-30: `Docs/QA/Captures/levels/WS001_*.png`; emulator autoplay PASS 1:06, intro 10.5 s, 0 exceptions |
| WS002 | Fern Trail | Lost Jungle | IMPLEMENTED BUT UNVERIFIED | Art pass (procedural), **layout v2** (D-61) | CP0 ✓ full v2 route (maze, story note, 5 markers + beam handover, food, log crossing, crawl, CP1, terraces + hop, safe descent, Sol's note, overlook, CP2, exit); long-drop hazard test (4 m hurts, steps safe); **death trap** rotten bridge: ≥2 s warning, collapse, ravine death → CP1, bridge restored; sprint across wins | BLOCKED (no physical phone) | — | via WS003-style retry tests (shared runtime) | ✓ (shared save system) | ✓ unlock WS003 | Bot 1:22 on Android (was 0:34); human est. 4–6 min (5–8 min) | 2026-11-30: `Docs/QA/Captures/levels/WS002_*.png`; emulator autoplay PASS 1:22, 0 exceptions |
| WS003 | Moss Steps | Lost Jungle | IMPLEMENTED BUT UNVERIFIED | Art pass (procedural), **layout v2** (D-63) | CP0 ✓ dry-token route + stepped lines; fail after CP1 → retry restores snapshot → stepped line (wall 2) + bare direct line (wall 3); outro panorama before results; **death trap** waterfall surge: warning then sweep, cycle reset on respawn; routes wait for the calm | BLOCKED (no physical phone) | — | ✓ fail/retry from CP1 (inventory, objectives, falls) | ✓ (shared save system) | ✓ end of prototype levels | Bot 1:02 on Android (was 0:22); human est. 5–7 min (5–8 min) | 2026-12-01: `Docs/QA/Captures/levels/WS003_*.png`; emulator autoplay PASS 1:02, outro on device, 0 exceptions |
| WS004 | River Bend | Lost Jungle | IMPLEMENTED BUT UNVERIFIED | Art pass (procedural), **layout v1** (D-66); no route line (D-65) | CP0 ✓ full route: safe descent, food, rockfall stretch alcove to alcove (no hit), CP1, stepping stones incl. two sprint jumps, supply-crate islet (token), CP2, exit; ✓ river = reset (`fail.river`) → retry at CP1 → stones; ✓ rockfall: ≥ 2 s warning with shadow, pebbles and visibly falling rocks, hit = −35 health, not instant death, alcove is cover; ✓ fatal hit → `fail.rockfall`, cycle and rocks reset on respawn | BLOCKED (no physical phone) | — | ✓ fail/retry from CP1 | ✓ (shared save system) | ✓ WS003 → WS004 (incl. leaving during the WS003 outro, regression test) | Bot 0:55 on Android; human est. 3–5 min (5–8 min target, see KI-012) | 2026-12-01: `Docs/QA/Captures/levels/WS004_*.png`; emulator autoplay L1→L4 PASS, 0 exceptions; trap demo video incl. rockfall |
| WS005 | Broken Crossing | Lost Jungle | IMPLEMENTED BUT UNVERIFIED | Art pass (procedural), **layout v1** (D-70); no route line | CP0 ✓ full route: ledge path down (safe drops), anchor recovered (objective 1, in the pack), 6.5 m climb with rest, CP1, service bridge with missing planks (two sprint jumps) and cracked planks, wreck ledge (token), bridge post (objective 2), CP2, exit, 3 stars; ✓ cracked plank warns ≥ 2 s, gives way, gorge = `fail.gorge` → retry at CP1, plank restored | BLOCKED (no physical phone) | — | ✓ fail/retry from CP1 | ✓ (shared save system) | ✓ WS004 → WS005 | Bot 0:42 on Android; human est. 3–5 min (5–8 min target, KI-012) | 2026-12-01: `Docs/QA/Captures/levels/WS005_*.png`; emulator autoplay L1→L5 PASS, 0 exceptions |
| WS006 | Waterfall Wall | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS007 | Canopy Walk | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS008 | Root Passage | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS009 | First Tremor | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS010 | Anchor Practice | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS011 | Twin Ravines | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS012 | Ranger Cache | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS013 | High Canopy | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS014 | Signal Ridge | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS015 | Relay Approach | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS016 | Power the Signal | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS017 | Ranger Shelter | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS018 | Trail Collapse | Lost Jungle | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS019 | Into Darkness | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS020 | Blue Glow | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS021 | Echo Bridge | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS022 | Dust Warning | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS023 | Battery Cache | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS024 | Underground River | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS025 | Stalactite Hall | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS026 | Split Tunnel | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS027 | Crystal Shaft | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS028 | Old Lift | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS029 | Broken Rail | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS030 | Signal Echo | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS031 | Maintenance Gate | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS032 | Relay Two | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS033 | Upper Shaft | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS034 | Snowlight Exit | Crystal Caves | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS035 | Frost Line | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS036 | Ice Steps | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS037 | Windbreak | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS038 | Snow Bridge | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS039 | Whiteout | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS040 | Frozen Waterfall | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS041 | Thermal Hut | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS042 | Power Cell | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS043 | Ridge Choice | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS044 | Snow Slab | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS045 | Glacier Split | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS046 | Weather Mast | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS047 | Ridge Relay Approach | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS048 | Relay Three | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS049 | High Pass | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS050 | Thawing Gate | Frozen Heights | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS051 | Stone Threshold | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS052 | Counterweight | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS053 | Broken Aqueduct | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS054 | Sun Dial | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS055 | Moving Stones | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS056 | Flooded Gallery | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS057 | Watcher Tower | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS058 | Twin Gates | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS059 | Suspended Walk | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS060 | Archive Room | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS061 | Access Module | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS062 | Relay Courtyard | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS063 | Relay Four | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS064 | Upper Passage | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS065 | Ash Horizon | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS066 | Volcanic Door | Ancient Ruins | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS067 | Ash Trail | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS068 | Heat Warning | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS069 | Lava Channels | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS070 | Rockfall Ridge | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS071 | Black Glass | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS072 | Steam Vents | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS073 | Anchor Above Fire | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS074 | Ash Bridge | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS075 | Split Flow | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS076 | Lava Surge | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS077 | Service Tunnel | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS078 | Crater Edge | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS079 | Signal Through Ash | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS080 | Relay Five | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS081 | Last Eruption | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS082 | Basalt Stair | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS083 | Summit Passage | Burning Mountain | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS084 | First Ascent | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS085 | Service Ladder | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS086 | Cable Walk | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS087 | Backup Switch | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS088 | Lift Timing | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS089 | Storm Window | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS090 | Antenna Base | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS091 | Broken Catwalk | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS092 | Research Archive | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS093 | Power Socket | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS094 | Access Console | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS095 | Signal Alignment | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS096 | Final Climb | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS097 | Beacon Online | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS098 | Landing Route | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS099 | Crew Reunion | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |
| WS100 | Rescue at Dawn | Sky Fortress | NOT STARTED | — | — | — | — | — | — | — | — (5–8 min) | — |

## Next action and owner
- Dev, M1: greybox WS001–WS003, run route bots, capture screenshots; owner plays on device (BLOCKED until a device is connected).
