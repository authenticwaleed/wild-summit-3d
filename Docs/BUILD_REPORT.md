# Build Report

Status: IN PROGRESS · Last updated 2026-11-30 (M0)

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
