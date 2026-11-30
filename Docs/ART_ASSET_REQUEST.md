# Wild Summit 3D — Art asset request

Status: PARTLY DELIVERED (art pack 2026-11-30: see ASSET_INTEGRATION_REPORT.md; HD Rowan masters still missing) · Created 2026-11-30 · Drop files in `/Users/waleed/workspace/GAMES/Wild_Summit_3D_Game/Assets_Incoming/<Character|Animations|UI|Environment>/`

## Why the provided images are not in the game yet
All provided files are **2D PNG pictures** (concept art, character sheets, item and hazard renders). The folder contains **no 3D models (FBX/GLB/OBJ/BLEND) and no animation files**.
- A 3D game draws 3D geometry from every camera angle. A picture of a jungle can't become a walkable jungle, and a picture of Rowan can't become a moving 3D character.
- Animations only exist on a rigged 3D model.
- So far the 3D scenery was built in code to match the pictures' colours and style (D-48). The pictures that CAN be used as-is (item/hazard icons, character renders) belong in the UI pass and haven't been wired in yet.

## Usable right now (no new files needed)
| Provided file | Use in game |
|---|---|
| `HD/Inventory/food, medkit, battery, lantern` | Item icons (food, bandage, battery, headlamp). Slate background: usable as rounded tiles |
| `HD/Inventory/rope, gloves` | Equipment/menu art (no matching item yet) |
| `HD/Hazards/rockfall, lava, wind, ice, bridge` | Hazard forecast icons |
| `HD/Character/front, three-quarter, side, back` (transparent) | Rowan on the main menu, results and loading screens |
| `ui-guide.png` | Layout and style reference for the UI rework (round icon buttons, chapter cards, joystick) |

## Needed — priority 1: Rowan (this is what makes "the character" real)
| # | Asset | Format and limits |
|---|---|---|
| 1 | **Rowan full-body 3D model** (orange beanie and jacket, beige scarf, olive pants, brown boots, backpack with bedroll, rope coil, gloves, as in the character sheet) | FBX (or GLB); T-pose or A-pose; ≈1.7 m tall; 15k–30k triangles; 1–2 materials; 2048×2048 PNG base-colour texture (normal map optional); humanoid skeleton (Mixamo-compatible), or unrigged and we auto-rig |
| 2 | **First-person arms** (forearms and hands) | FBX; rigged with finger bones; 3k–8k triangles; 1024×1024 texture |
| 3 | **Animations** on the same skeleton | FBX, 30 fps (Mixamo "without skin" is fine). **First-person arms:** idle, walk, run, reach-grab L/R, climb loop up, climb sideways, hang idle, mantle (pull-up), jump, land, eat, apply bandage, pick up, raise receiver, rope climb. **Full body** (menu, story, ending): idle, walk, run, jump, fall, land, climb up/down/left/right, hang, mantle, rope climb, slide, take damage, eat, heal, pick up, victory/wave |

## Needed — priority 2: 2D UI art (PNG, transparent background unless stated)
| # | Asset | Size |
|---|---|---|
| 4 | Logo "WILD SUMMIT 3D" | 2048 px wide |
| 5 | Main menu background (island view; **no text or logo baked in**) | 2400×1080, opaque |
| 6 | Chapter card art ×7, no text: Beach Camp, Lost Jungle, Crystal Caves, Ancient Ruins, Frozen Heights, Burning Mountain, Sky Fortress | 600×800 each |
| 7 | Item icons for all 11 game items: food, bandage, battery, thermal pack, anchor, headlamp, receiver (radio), access module, power cell, relay battery, relay fuse | 512×512 each |
| 8 | HUD/control glyphs (white, simple): grab hand, jump, run, use, pause, inventory bag, map, settings gear, back arrow, lock, star, checkpoint flag, signal, heart, stamina bolt, energy, cold, heat | 256×256 each |
| 9 | Hazard icons, transparent versions of the 5 provided (rockfall, lava, wind, ice, broken bridge) | 512×512 each |
| 10 | Play Store graphics: app icon; feature graphic | 512×512; 1024×500 (needed before release) |

## Optional — priority 3: 3D environment kits (only to replace the code-built scenery)
| # | Region | Example pieces |
|---|---|---|
| 11 | Beach / Lost Jungle | palms, jungle trees, ferns, vines, rocks, wreck, tent, crates, rope bridge, waterfall |
| 12 | Crystal Caves / Ancient Ruins | crystal clusters, cave walls, temple blocks, statues, broken bridges, mechanisms |
| 13 | Frozen Heights / Burning Mountain / Sky Fortress | ice cliffs, snowy pines, lava rocks, research station, radio tower, helipad |

Limits: FBX/GLB, props ≤2k triangles, large pieces ≤8k, textures ≤1024 (mobile budget).

## Also helpful
- Font files (title and UI) with their licence.
- Audio comes later (music per region, sound effects).

## Rules for every file
- You own it, or its licence allows **commercial use in a Play Store game**. Give the source and licence per file (recorded in `ASSET_REGISTER.csv`).
- No copyrighted characters, logos or brands.
- Image tools (like the one that made the PNGs) produce pictures only, which is fine for #4–#10. 3D models and animations (#1–#3, #11–#13) need a 3D source: a 3D artist, an image-to-3D service (usually paid, and it means uploading your images there; your decision), a free animation library such as Mixamo (needs your own Adobe account), or an asset store.

## Open question
The gameplay concept images show **olive-green sleeves with bare hands**. The character sheet and spec show an **orange jacket with gloves** (current build). Which should the first-person hands use?
