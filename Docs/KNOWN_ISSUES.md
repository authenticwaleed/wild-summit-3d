# Known Issues

Status: IN PROGRESS · Last updated 2026-11-30 (M0)

Severity: **Critical** (blocks the milestone/release) · **High** · **Medium** · **Low**. Each issue includes repro steps and evidence.

| ID | Severity | Status | Summary | Repro / evidence | Owner / next step |
|---|---|---|---|---|---|
| KI-001 | High (gate) | BLOCKED | No Android device connected. Device install, touch verification and the 5 on-device playthroughs required by the M1 gate cannot run | `adb devices -l` on 2026-11-30 → empty list (`ENVIRONMENT_REPORT.md`) | **Owner:** connect an Android phone with USB debugging and authorize this Mac |
| KI-002 | Low | MONITORING | During first project import the Unity shader compiler crashed once ("Shader Compiler IPC Exception … Protocol error - failed to read magic number") compiling the built-in `Hidden/ProbeVolume/VoxelizeScene` (Metal). It restarted automatically and the batch run still exited 0 | `scratchpad/logs/create-project.log` lines 4331–4392 (temp-folder creation run) | Dev: watch later batch logs for recurrence; report upstream only if it repeats |
| KI-003 | Low | OPEN | `GraphicsSettings.defaultRenderPipeline` still points to the template's `PC_RPAsset`. Every quality level has its own WS URP asset, so it is only a fallback | `[WS-QUALITY]` report in `Logs/m0-setup-all.log` | Dev (M1): point it to `WS_Medium_RPAsset` or document the choice |
| KI-004 | Low | OPEN (part resolved) | Template sample content remains (`Assets/Scenes/SampleScene.unity`, `Assets/TutorialInfo`, `Assets/Readme.asset`). The unneeded template packages were **removed 2026-11-30** (D-19) | `Assets/` | Dev: remove the sample content once the M1 scenes exist |
| KI-005 | Info | RESOLVED 2026-11-30 | MCP for Unity tools only become available to the MCP client in a **new** session | Next session: all 48 `mcp__UnityMCP__*` tools present and used for M0-15 | — |
| KI-006 | Info | OPEN | `gh` CLI not authenticated | `gh api …` → exit 4 | Owner: `! gh auth login` if PR/GitHub automation is wanted |
| KI-007 | Medium | OPEN | The debug APK requests `android.permission.INTERNET` although `ForceInternetPermission: 0`. Likely caused by the Development build (profiler/debugger); conflicts with "no unnecessary permissions" (master §11) | `aapt2 dump badging Builds/Android/WildSummit-debug.apk` (BUILD_REPORT) | Dev (M1): build a non-development variant, inspect the merged manifest, remove the source if still present |
| KI-008 | Low | MONITORING | Even with auto-register off, MCP for Unity's `StdIoVersionMigration` runs once per package version at editor start ("Updated stdio MCP configs to package version 10.3.0"). On 2026-11-30 both local MCP client entries stayed intact (pinned + telemetry env) and no other client config was touched | `Logs/m0-mcp-editor2.log` line 421; local MCP client configs checked afterwards | Re-check the configs after any MCP for Unity version change |
| KI-009 | Info | OPEN | The first interactive editor launch (from a shell) stalled after licensing on an unseen ~640×508 pre-load dialog. Relaunching via `open -na …Unity.app --args -projectPath …` worked | `Logs/m0-mcp-editor.log` (stops at line 31) vs `m0-mcp-editor2.log` | If it recurs, ask the owner what the dialog says |
| KI-010 | Info | NOTED | Saving `Boot.unity` in the interactive editor persisted URP's auto-added `UniversalAdditionalLightData` on the Directional Light (the scene was created in batch mode without it). Expected URP behavior; the MCP probe object left no trace | `diff` of Boot.unity before/after save | — |
