# Level expansion plan: WS001–WS003 (KI-012)

Status: **APPROVED by the owner 2026-11-30**, with the additions below · **WS001 DONE** (D-59: bot 0:23 → 1:06) · **WS002 DONE** (D-61: bot 0:34 → 1:22) · **WS003 DONE** (D-63: bot 0:22 → 1:02) · human timing pending (KI-012)

## 0. Owner additions (2026-11-30)
| Level | Owner recommendation | How it's built |
|---|---|---|
| WS001 | Short intro cinematic of the destroyed expedition camp | Skippable camera fly-over (about 8 s) when the level starts fresh at CP0: wrecked camp → boat wreck → receiver shelter on the cliff → back to Rowan. Letterbox bars, level title, "tap to skip". Not replayed after a respawn or a checkpoint continue. Uses the existing `Cutscene` game state. The M1 scope had deferred narrative sequences; this owner request is logged as a decision (D-59) |
| WS001 | Teach movement naturally; shelter visible from the start | Route curves around a bay so the shelter on the headland is in view from the tent; prompts appear only where each action is first needed |
| WS001 | Whole tutorial damage-free | `safeLevel` kept; no drop over the safe 1.8 m |
| WS002 | Environmental storytelling, moving water, butterflies, birds, vegetation, hidden discoveries | Animated stream; small butterfly and bird flocks (cheap, pooled); denser jungle dressing. Story spots (an abandoned survey camp, old gear) as readable notes. The **one** collectible token stays (§19: one token per level) |
| WS002 | Five visually distinctive signal markers | Each marker gets its own number, flag shape and colour plus a tall light beam above the ferns. Never colour alone (§19 accessibility) |
| WS003 | First genuinely challenging level: slippery moss, dramatic waterfalls, stamina management, alternative routes | Taller moss walls with rest ledges; animated waterfalls and spray; two lines on ledges 2 and 3 (short and draining vs longer with rests) plus the dry-route discovery |
| WS003 | Panoramic view as the reward | The moss shelf opens onto a vista over the jungle and sea toward the next chapter's mountains; a short camera pan before the results screen |

## 1. Problem
The spec targets are **3–5 min for L1 and 5–8 min for L2 and L3** (master §19). On Android, the autoplay bot finishes in **0:23 / 0:34 / 0:22**. A first-time human is perhaps 2–3× slower than the bot, so today's levels last only about 1–1.5 minutes.

## 2. Approach
- **Add more to do, not longer walks.** Every new section either teaches or tests something.
- **Use only existing mechanics:** walk, sprint, jump, climb up/down/sideways, mantle, pickups, notes, signal markers, rest on flat ground.
- **Crouch and sprint are never required.** Sprint is optional in the spec, and crouch arrived with third person (D-57). Both appear only as optional shortcuts or secrets, so the v2 controls stay intact.
- **Rest ledges** break up every long climb (§19 "intermediate rest sockets") and also catch falls, which keeps recovery quick (§7).
- **Rough timing targets:** bot time about 1:20 for L1 and about 2:00 for L2/L3, which works out to about 4–6 minutes for a first-time human.
  - These are estimates. Real timing comes from the owner's phone playtests (M1-36), and KI-012 stays open until then.
- **Order:** one level at a time (L1 → APK → L2 → APK → L3 → APK), matching the per-level workflow (D-38).

## 3. Level designs

Times are bot / first-time human estimates.

### WS001 Wrecked Shore: tutorial beach, no damage anywhere
Catalog: wrecked tent → receiver shelter · recover receiver; practice walk/look/grab/mantle · safe low ledge · food, bandage · optional crew note.
Route about 180 m, a cove that curves inland instead of today's straight corridor. Landmark: the shelter on the cliff top, visible from the tent.

| # | Section | Teaches (one action at a time) | Time |
|---|---|---|---|
| 1 | Wrecked tent, campfire (CP0) | Look | 3 s / 15 s |
| 2 | Shore path past the boat wreck; crew note in a crate (optional, existing) | Walk | 9 s / 25 s |
| 3 | Food + bandage on the sand (existing) | Pick up | 5 s / 20 s |
| 4 | Long open beach bend | Sprint (optional, uses stamina) | 12 s / 25 s |
| 5 | Fallen palm across the path: crouch under it as a shortcut, or walk around the rocks | Crouch (optional) | 5 s / 20 s |
| 6 | Stepping stones over a shallow tide pool; falling in is harmless, wade out by a ramp | Jump | 6 s / 30 s |
| 7 | CP1, then the low ledge (existing) | Grab + mantle | 6 s / 30 s |
| 8 | 3 m practice wall (existing stamina demo) | Climb + stamina bar | 5 s / 25 s |
| 9 | Wall about 1 m off the sand; shuffle 6 m sideways to reach a ledge | Climb left/right | 6 s / 30 s |
| 10 | Flat rest ledge, then a 5 m climb with a rest ledge halfway | Rest to refill stamina | 10 s / 45 s |
| 11 | Cliff-top path to the receiver shelter; take the receiver (objective) | Receiver | 10 s / 25 s |
| 12 | CP2 + exit | | 4 s / 10 s |
| | **Total** | | **≈1:20 / ≈5:00** |

### WS002 Fern Trail: horizontal jungle exploration, fall damage from careless drops
Catalog: receiver shelter → fern overlook · follow signal markers through foliage · low ledges · food · optional survey tag.
Route about 250 m, winding. The signal markers go **from 3 to 5**; the catalog doesn't fix a number. Landmark: a giant tree near the overlook.

| # | Section | Challenge | Time |
|---|---|---|---|
| 1 | Receiver shelter (CP0), signal prompt (existing) | Read the receiver | 3 s / 15 s |
| 2 | Fern maze to marker 1; food + energy prompt (existing) | Navigate by signal | 20 s / 60 s |
| 3 | Shallow stream: log bridge or stepping stones to marker 2 | Jump timing | 15 s / 45 s |
| 4 | Hollow fallen trunk: crouch shortcut, or a longer path around | Optional crouch | 8 s / 25 s |
| 5 | **CP1**, then a terraced hillside of 5 low ledges (mantles and short climbs, about 8 m rise); marker 3 halfway, marker 4 at the top | Low ledges (principal challenge) | 35 s / 100 s |
| 6 | Way down: a 4 m wall. Climbing down is safe; jumping costs health (fall-damage prompt, existing) | Climb down vs fall | 8 s / 30 s |
| 7 | Jungle path; survey tag hidden off the path (optional, existing) | Exploration | 15 s / 40 s |
| 8 | Climb the fern overlook rock (existing); marker 5 on top, CP2, exit | | 12 s / 40 s |
| | **Total** | | **≈2:00 / ≈6:00** |

### WS003 Moss Steps: vertical gorge climb, reduced grip
Catalog: fern overlook → moss shelf · climb three wet ledges · reduced grip on moss · bandage · optional dry alternate route.
A waterfall gorge. **Still exactly three moss ledges** (the three objectives), now taller and spread out, with non-moss sections between them so it plays differently from L2. Landmark: the waterfall.

| # | Section | Challenge | Time |
|---|---|---|---|
| 1 | Fern overlook (CP0), then down a dry rock path (3 m climb down + walk) | Connects to L2's end | 12 s / 40 s |
| 2 | Bandage + moss prompt (existing); a 3 m dry practice wall to feel the difference | Compare grip | 10 s / 40 s |
| 3 | **CP1**, then moss ledge 1 (4 m) → objective 1, wide rest ledge | Moss drain | 8 s / 35 s |
| 4 | Shelf traverse: 1.2 m gap jump, optional crouch under a root | Movement between climbs | 10 s / 35 s |
| 5 | Moss ledge 2 (7 m, rest ledge halfway, a sideways move to a better line) → objective 2. Dry alternate route beside it (optional discovery, existing idea) | Route choice | 15 s / 70 s |
| 6 | Gorge path beside the waterfall, short rock step | Breather | 12 s / 35 s |
| 7 | Moss ledge 3 (10 m, two rest ledges) → objective 3 | Stamina management | 20 s / 90 s |
| 8 | Moss shelf, CP2, exit | | 5 s / 15 s |
| | **Total** | | **≈1:30 / ≈6:00** |

Fall check for L3: a rest ledge sits under each climb section, so most falls are 2–4 m (about 0–20 damage) instead of a full-wall fall. Health 100 plus the bandage (+30) leaves room for mistakes.

## 4. Requirement cross-check

| Requirement (source) | How the plan meets it |
|---|---|
| L1 3–5 min, L2/L3 5–8 min (§19) | Estimates in §3; verified by phone playtests (M1-36) |
| Start/finish names connect between levels (§19) | L1 ends at the receiver shelter = L2 start; L2 ends at the fern overlook = L3 start; L3 opens by climbing down from the overlook |
| CP0 safe start; CP1 right before the principal challenge; CP2 after all objectives (§19) | Kept exactly; checkpoint IDs unchanged (CP0/CP1/CP2), so saves keep working |
| Rest sockets on long climbs (§19) | Rest ledges in L1 #10, L3 #3/#5/#7 |
| Onboarding teaches one action at a time (§5) | L1 table: one new action per section |
| L1 safe, no damage (catalog) | Safe-level flag kept; drops ≤ 1.8 m; the tide pool is harmless |
| L2 low ledges (catalog) | Terraced hillside + 4 m way down, with the climb-down choice |
| L3 three wet ledges, reduced grip (catalog) | Exactly three moss ledges = three objectives; moss drain ×1.5 (existing) |
| Guaranteed supplies and optional discoveries (catalog) | Food+bandage / food / bandage kept; crew note, survey tag, dry route kept (one token each) |
| Adjacent levels differ in layout and challenge (§19) | L2 horizontal + drops; L3 vertical + stamina |
| Landmarks, readable silhouettes, short recovery loops (§7) | One landmark per level; rest ledges catch falls |
| No untelegraphed unavoidable damage (§19) | Damage only from optional jumps/drops, with a prompt and a safe climb-down |
| Keep v2 mechanics (project rules) | No new mechanics; crouch and sprint optional only |
| Mobile performance (§12) | Reuse kit prefabs; prop count checked; real FPS needs a phone (KI-016) |

## 5. Work per level (repeat for L1, L2, L3)
1. New layout (v2 JSON) and any new tutorial strings (sprint, crouch, jump, traverse, rest, climb down) in `en.json`.
2. Regenerate the scene (GreyboxGenerator + LevelDresser); add props and landmark dressing.
3. Update the route bots (RouteBotTests from CP0 and CP1), the Android autoplay routes, and the tests that use fixed coordinates (CP1 spawn, climbing IK, QA capture).
4. Check: content validator 0 errors; EditMode + PlayMode pass; overview captures; level map still fits.
5. Emulator: autoplay PASS, 0 exceptions, screenshots of each new section; record the bot time.
6. Docs: LEVEL_QA (per-level evidence), DECISIONS D-59, KNOWN_ISSUES KI-012, TEST/BUILD/PROGRESS. Then commit, push, and give the owner the APK path.

**Estimate:** about 1 working day per level including bots and verification, so roughly 3–4 days for all three.
