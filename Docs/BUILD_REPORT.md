# Build Report

Status: IN PROGRESS · Last updated 2026-12-01 (D-75)

## Rendering optimisation builds (2026-12-01, D-75)
`StaticMeshCombiner` (build-time scene processing, player builds only) merges static, script-free meshes per 16 m cell (8 m for small shadow casters such as trees and bushes), keeps big shadow casters as their own chunks, replaces plain-colour kit materials with one `Kit_Palette` material and welds duplicate vertices. Triangles are never removed; colliders and gameplay objects are untouched.

**Clean builds:** the debug, release-check and release .aab builds now use `BuildOptions.CleanBuildCache`, because Unity's incremental build cache reused stale processed scenes.

| Scene | Draws in build log (before → after) | Batches on emulator at CP0 (baseline → optimised) |
|---|---|---|
| MainMenu | 410 → 39 | — |
| WS001 | 1983 → 95 | 990 → 189 |
| WS002 | 3365 → 132 | 1288 → 268 |
| WS003 | 3135 → 251 | 1187 → 382 |
| WS004 | 2594 → 107 | 1265 → 239 |
| WS005 | 2413 → 94 | 1037 → 208 |

- Emulator: Pixel 6 AVD, development build, `ProfilerRecorder` read at each level start (CP0).
- Shadow casters: 264–396 → 19–28. Vertices: about 8–10 % lower (welding).
- Triangles were 7–24 % higher in that emulator build because of coarser culling. The follow-up keeps big shadow casters as their own chunks to restore culling; final device numbers: see TEST_REPORT.
- A hidden-face cull was tried and dropped (it saved only about 0.04 % of triangles).
- Screenshots from the optimised build on the emulator: correct colours and shadows, no missing geometry.
- Children-only manifest (D-74): aapt on the built APK shows no advertising-ID permissions (AD_ID and ACCESS_ADSERVICES_* removed by `AndroidManifestPatcher`).

## First release build (2026-12-01)
`Wild Summit/Build/Android Release AAB (signed)` → `Builds/Android/WildSummit-0.5.0-1.aab` (65.3 MB), Succeeded, 0 errors, 3 warnings: the plugin's iOS xcframework is not used on Android, and round and legacy icons are deprecated but kept for Android 7.1 devices. Signed with the owner's upload key from `.env`; keystore path and passwords are not saved to ProjectSettings. Ads: Google test ids (no AdMob keys in `.env` yet). Gradle templates (`Assets/Plugins/Android/mainTemplate.gradle`, `gradleTemplate.properties`, `settingsTemplate.gradle`) are created by the ads plugin and committed.

## Stars + vibration build (2026-12-01)
Debug APK: Succeeded, 0 errors / 0 warnings (78.5 MB). Permissions (aapt): INTERNET (traced in KI-007) and **VIBRATE** (new; normal permission, no runtime prompt, no data collected; add to the data-safety notes at release). Emulator autoplay L1→L4 PASS.

## Level 4 build (2026-12-01)
Debug APK: Succeeded, 0 errors / 0 warnings (78.4 MB). Build scenes now include `WS004_RiverBend`. Emulator autoplay L1→L4 PASS; trap demo PASS.

## Death traps build (2026-12-01)
Debug APK: Succeeded, 0 errors / 0 warnings. File 99.2 MB, but the zip holds only 64.0 MB of entries (556 files): about 35 MB is unused space left by incremental Gradle packaging. That explains why the debug APK alternates between about 78 and 99 MB across builds; release builds are clean AABs (to confirm at the release check). Autoplay PASS on the emulator.

## Level 3 expansion build (2026-12-01)
Debug APK: Succeeded, 0 errors / 0 warnings, **78.4 MB**. Installed on the emulator; autoplay PASS (0 exceptions).

## Route guide + selection ring build (2026-12-01)
Debug APK: Succeeded, 0 errors / 0 warnings, **78.4 MB**. Installed on the emulator; autoplay PASS (0 exceptions).

## Level 2 expansion build (2026-11-30)
Debug APK: Succeeded, 0 errors / 0 warnings, **78.4 MB** (development build). Installed on the emulator; autoplay PASS.

## Level 1 expansion build (2026-11-30)
Debug APK: Succeeded, 0 errors / 0 warnings, **78.4 MB** (development build). The previous 99.2 MB build was not reproduced by this clean rebuild, so it was most likely an incremental-build artifact; still to be confirmed with a release-config build at the release check. Installed on the emulator; autoplay PASS.

## Phase 2 build (2026-11-30)
Debug APK: Succeeded, 0 errors / 0 warnings. APK file 99.2 MB; zip contents 56.7 MB compressed, 535 files (development build). Largest entry: `libil2cpp.so`, 71.6 MB uncompressed / 19.8 MB compressed. The growth since the 78 MB third-person build isn't analysed yet, and neither is the gap between file size and zip contents. **Action:** re-measure a release-config APK/AAB at the next release check (the last one was 41.0 MB, before third person). Installed and verified on the emulator (autoplay PASS, KI-025 repro fixed).

## Third-person build (2026-11-30)
Debug APK: Succeeded, 0 errors / 0 warnings, ≈78 MB (development; adds Cinemachine, glTFast runtime and the prototype Rowan). Installed and verified on the emulator. Release-config size to be re-measured at the next release check.

## Guide/map/mute build (2026-11-30)
Debug APK: Succeeded, 0 errors / 0 warnings, **72.2 MB** (development build). Installed and checked on the emulator (TEST_REPORT).

**Size correction:** the debug APK ranged from 72 to 94 MB across today's builds. Those sizes are dominated by the development `libil2cpp.so`; the release-config APK measured 41.0 MB.

## UI polish + audio builds (2026-11-30)
| Build | Result | Size |
|---|---|---|
| Debug APK (development) | Succeeded, 0 errors / 0 warnings | 75.7 MB (mostly the development `libil2cpp.so`, 65 MB raw; user assets total 12.6 MB uncompressed) |
| **Release-config check APK** | Succeeded, 0 errors / 0 warnings, 1 m 32 s | **41.0 MB** (was 34.9 MB before art/UI/audio) |

Release-config checks: targetSdk 36, arm64-v8a only, `zipalign -c -P 16` OK.

## M1 art pass build (2026-11-30, final)
`Builds/Android/WildSummit-debug.apk`: **Succeeded, 0 errors, 0 warnings**, ≈61.6 MB, development build with the art pass (procedural kit, faceted terrain, backdrop, first-person arms) and the dev-only autoplay director.
Manifest change: `android:enableOnBackInvokedCallback=false` (predictive back off, D-49), verified with aapt2.
**Installed and run on the Android emulator** (API 35 arm64): see TEST_REPORT "M1 art pass + Android emulator". A physical device is still not connected (KI-001).

## M1-35 — Android builds with levels 1–3 (2026-11-30)

| Build | Method | Result | Size | Notes |
|---|---|---|---|---|
| `Builds/Android/WildSummit-debug.apk` | `Wild Summit → Build → Android Debug APK` (same `AndroidBuild.Build` code path as the batch method), run inside the open Editor | **Succeeded**, 0 errors, 0 warnings, 1 m 44 s | **61,483,731 B** | Development; scenes Boot, MainMenu, Gameplay, WS001–WS003 |
| `Builds/Android/WildSummit-releasecheck.apk` | `Android Release-Config Check APK` (non-development, debug-signed, never distributed) | **Succeeded**, 0 errors, 0 warnings, 2 m 58 s | **34,891,175 B** | For manifest/size checks only; the real release is a signed AAB (M5) |

aapt2 for both: `com.yourstudio.wildsummit` 0.1.0 (1) · minSdk 25 · targetSdk 36 · **arm64-v8a only** · GameActivity. `zipalign -c -P 16` → **Verification successful** (16 KB pages) for both.
**Permissions:** INTERNET is present in the release-config build too (not only development) → KI-007 updated. Once AdMob lands (ADS-1, D-37) INTERNET becomes required anyway. The exact current source is still to be traced before the data-safety form.
**Size vs 150 MB download goal:** release-config APK 34.9 MB.
**Device install / launch / logcat: BLOCKED (no device, KI-001).**
The editor-menu route was used because MCP blocks programmatic editor quit, and the open Editor prevents a second (batch) instance on the same project.

## M0-14 — Android toolchain smoke build (debug APK, empty Boot scene)

| Field | Value |
|---|---|
| Date | 2026-11-30 |
| Command | `"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -buildTarget Android -executeMethod WildSummit.EditorTools.Build.AndroidBuild.BuildDebugApk -logFile Logs/m0-build-debug.log` |
| Exit code | **0** |
| BuildReport | `result=Succeeded`, errors=0, warnings=0, duration 00:03:59.8 (first IL2CPP build), scenes=[Assets/WildSummit/Scenes/Boot.unity]. BuildReport `totalSize` = 803,124,484 bytes (Unity's aggregate figure, not the APK size) |
| Output | `Builds/Android/WildSummit-debug.apk`: **42,908,984 bytes (40.9 MiB)**, Development build. Burst debug info in `Builds/Android/Wild Summit 3D_BurstDebugInformation_DoNotShip/` (not shipped; gitignored) |
| Package (aapt2 dump badging) | `com.yourstudio.wildsummit` (placeholder, D-04) · versionCode 1 · versionName 0.1.0 · **minSdk 25 · targetSdk 36** · compileSdk 36 |
| ABI | **arm64-v8a only** (`lib/arm64-v8a/`: libil2cpp.so 65.6 MB, libunity.so 35.4 MB, lib_burst_generated.so, libc++_shared.so, libgame.so, libmain.so; uncompressed sizes) |
| Entry point | `com.unity3d.player.UnityPlayerGameActivity` (GameActivity) |
| 16 KB page size | `zipalign -c -P 16 -v 4` → **Verification successful** (still to be re-verified against current Play rules at release, M5-02) |
| Permissions | `android.permission.INTERNET`; `com.yourstudio.wildsummit.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` (signature-level, auto-added by AndroidX; no prompt) |
| Device install | **BLOCKED**: no Android device connected (KI-001) |

### Findings
- **INTERNET permission:** `ForceInternetPermission: 0` in ProjectSettings, so Unity added it, most likely because this is a Development build (the profiler and debugger connect over the network). It contradicts "no unnecessary permissions" (master §11). **Action:** in M1 build a non-development variant and inspect its merged manifest. If INTERNET is still present, identify the source (engine modules such as `unitywebrequest*`/`unityanalytics`, or packages) and remove it. Tracked as KI-007.
- The first IL2CPP build took about 4 minutes; incremental builds should be faster (measure in M1).

## Next action and owner
- Owner: connect a device so the APK can be installed (`adb install -r`), launched and checked in logcat.
- Dev (M1): add a release-style (non-development) build variant, check permissions, and track size against the 150 MB download goal.
