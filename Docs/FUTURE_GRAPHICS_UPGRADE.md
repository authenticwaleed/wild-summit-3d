# Future goal: free-tools graphics upgrade

Status: **FUTURE GOAL — NOT STARTED** (owner, 2026-12-02: "make this in future goals"). Nothing in this file is approved for implementation yet; it starts only on the owner's explicit go-ahead.

## Owner's zero-cost policy

Only free and open-source tools and free assets licensed for commercial game development. No paid APIs, paid asset packages, subscriptions, Meshy, Tripo or services that need extra purchases. Every downloaded asset's commercial-use licence is verified and recorded in `Docs/ASSET_REGISTER.csv` (name, source, licence, file location). Nothing is purchased. Builds, tests and visual improvements are never claimed without evidence.

**Budget for additional software and assets: $0.** (Developer tooling and the Google Play registration are separate.)

### Approved free tools
Unity 6.3 LTS Personal, Unity MCP (CoplayDev), Blender, Blender MCP (third-party: install only with owner approval), Blender Python API, URP, Unity Terrain, Shader Graph, ProBuilder, Cinemachine, Animation Rigging, Input System, Particle System, Profiler, Test Framework, Mixamo, Git, Google AdMob SDK.

### Approved free asset sources (licence checked per asset)
| Source | Typical licence | Use |
|---|---|---|
| https://polyhaven.com/ | CC0 | models, textures, HDRI lighting |
| https://ambientcg.com/ | CC0 | rock, sand, grass, wood textures |
| https://kenney.nl/assets | CC0 | game assets, UI |
| https://quaternius.com/ | CC0 | stylized characters and environments |
| https://www.mixamo.com/ | free with an Adobe account | rigging and animations |
| https://opengameart.org/ | mixed: CC0 / CC-BY ok (credit), avoid GPL / CC-BY-SA | graphics, music, sound |
| https://assetstore.unity.com/ (free items) | Unity Asset Store EULA | vegetation, environments, shaders |
| https://sonniss.com/gameaudiogdc | royalty-free bundle licence | sound effects |

## Scope (from the owner's brief)

- **Environment:** textured mountains and rock formations; natural sand, soil, grass and moss; detailed tropical trees, plants, ferns and bushes; animated rivers and waterfalls with foam and affordable reflections; detailed tents, shelters, bridges and equipment; terrain variation; environmental storytelling; distant mountains; skyboxes and atmospheric fog; natural lighting and soft shadows; colour grading and subtle post-processing; PBR materials and normal maps.
- **Rowan:** match the approved HD reference (face, orange beanie, orange jacket, beige scarf, olive trousers, climbing gloves, boots, expedition backpack); rig and animate with Blender and Mixamo; the current simplified mesh is not final art.
- **Gameplay and UI (preserve):** third-person movement, climbing, stamina, health, inventory, checkpoints, saves, ads, all 100 level definitions. Improve animations and camera framing, health/stamina bars, mobile controls, inventory and objective displays; integrate the supplied HD equipment and hazard icons; remove debug graphics.
- **Mobile performance:** Low / Medium / High presets; LODs, texture compression, GPU instancing, pooling, baked lighting where appropriate, occlusion culling, mobile shaders, optimised vegetation and particles. Target a stable 30 FPS on supported Android devices and 60 FPS on capable ones, verified by real measurements.
- **Documents:** GRAPHICS_AUDIT.md, GRAPHICS_UPGRADE_PLAN.md, MISSING_ASSETS.md, FREE_ASSET_SOURCES.md, ASSET_REGISTER.csv, PERFORMANCE_REPORT.md, LEVEL_QA.md.

## Process (when started)
1. Audit the current graphics. 2. Inspect the HD references. 3. Verify the free tools. 4. List missing production assets. 5. Find commercially licensed free assets. 6. Build reusable environment kits. 7. **Upgrade WS001 first.** 8. Rowan, terrain, vegetation, water, lighting, UI. 9. Compile and run the automated tests. 10. Real before/after screenshots. 11. Android APK. 12. **Owner approval.** 13. Reuse the approved standard level by level (never all 100 at once). Limits that free tools cannot solve are documented with free alternatives investigated.

## Recommendations recorded with the goal (2026-12-02)
1. **One art direction:** stylized semi-realistic (like the owner's gear pictures). Do not mix photo-real, low-poly and flat styles; use CC0 textures tuned to the stylized look.
2. **Keep the gameplay blocks underneath** (collision, climb surfaces, route bots and level data) and upgrade the visuals on top; use Unity Terrain only for distant backdrops.
3. **Rowan from a free CC0 rigged stylized base** (e.g. Quaternius), restyled in Blender to the reference, Mixamo animations retargeted; modelling from scratch is slower and its quality uncertain.
4. **Performance:** textured materials bypass the D-75 palette merge; plan texture atlases, instancing and presets, and measure every step.
5. **Blender automation** through its Python API (already installed and working headless); Blender MCP only if the owner approves installing it.

## Estimate (developer working time)
| Phase | Hours |
|---|---|
| Audit, plan, asset search and licence checks | 3–5 |
| Tool setup (presets, Shader Graph, ProBuilder, Blender pipeline) | 2–3 |
| WS001 environment kit (rocks, cliffs, ground materials, vegetation, LODs) in the level generator | 12–20 |
| Water, waterfall, foam, particles | 4–6 |
| Lighting, sky, fog, colour grading, shadows | 4–6 |
| Rowan from a CC0 base + Mixamo animations + climbing IK | 14–24 |
| HUD and controls redesign | 6–10 |
| Performance work with real measurements | 4–8 |
| Testing, fixes, before/after screenshots, APK | 4–6 |
| **WS001 total** | **≈ 55–90 h (8–12 working days)** |
| Apply the approved style to WS002–WS005 | +16–32 h |
| Rowan modelled from scratch instead | +15–25 h, uncertain quality |

## Open owner decisions (before starting)
1. Approve the single stylized semi-realistic direction.
2. Keep the gameplay blocks and upgrade visuals on top (recommended) vs rebuild with Unity Terrain.
3. Rowan from a CC0 base (recommended) vs from scratch.
4. Approve downloading CC0 / commercial-licence assets; Blender Python only (default) or also install Blender MCP.

## Owner actions needed then
- Free Unity Asset Store items are claimed with the owner's Unity account before import.
- Mixamo needs the owner's Adobe account (uploading Rowan there is an external upload).
