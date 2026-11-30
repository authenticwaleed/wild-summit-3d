# Environment Report

Status: VERIFIED (scan) · BLOCKED (Android device) · Date: 2026-11-30 · Milestone: M0 (items M0-02, M0-03, M0-06)

## Scope / date / milestone
Read-only discovery of the development machine and toolchain on 2026-11-30, plus the tools installed with owner approval in M0 (git-lfs, Unity MCP).

## Findings

| Item | Value | How verified |
|---|---|---|
| OS | macOS 27.2.1 (build 26B131), arm64 | `sw_vers`, `tools/check_environment.py` |
| CPU / GPU | Apple M2 Pro, 12 logical CPUs, 19-core GPU, Metal 4 | `sysctl`, `system_profiler SPDisplaysDataType` |
| RAM / disk | 32 GB / ~250 GB free | `sysctl hw.memsize`, `df -h` |
| Unity Hub | `/Applications/Unity Hub.app` | `ls` |
| **Unity editor (project)** | **6000.3.29f1** (revision 96d2fe17529c): `/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity` | `ProjectSettings/ProjectVersion.txt` after creation |
| Editor modules | AndroidPlayer, iOSSupport | `PlaybackEngines/` listing |
| Android SDK (bundled) | platforms android-34, 35, 36, 37.0; build-tools 36.0.0; cmdline-tools; platform-tools 37.0.1; cmake | `AndroidPlayer/SDK` listing |
| Android NDK | 27.2.12479018 (r27c) | `NDK/source.properties` |
| JDK (bundled) | OpenJDK Temurin 17.0.21+9 | `AndroidPlayer/OpenJDK/bin/java -version` |
| ADB | 1.0.41 (37.0.1-15733141), bundled; not on PATH | `adb version` |
| Other editor | 6000.6.11f1 (Mac/WebGL modules): **must not open this project** | `ls /Applications/Unity/Hub/Editor` |
| `~/.unity/bin/Unity` | x86_64 CLI binary (not the editor); unused | `file` |
| Unity license | Valid: batch runs connect to `LicenseClient-waleed` and update the license | `Logs/create-project.log` lines 12–29 |
| git | 2.54.0 (Apple Git-157) | `git --version` |
| **git-lfs** | **3.8.1** at `~/.local/bin/git-lfs`, installed 2026-11-30 (D-02), SHA-256 verified | `git lfs version` |
| GitHub CLI | 2.105.0, **not authenticated** (`gh auth login` needed for gh API/PR work) | `gh api` exit 4 |
| Python | 3.9.6 (system); uv 0.13.9 provides Python ≥ 3.10 for the MCP server | `python3 --version`, `uv --version` |
| Node | 26.13.1 (nvm) | `node --version` |
| Blender | **Not installed** (needed by M2 art; D-03) | `which`, `/Applications` |
| Homebrew | Not installed | `which brew` |
| System java | Not on PATH (use Unity's bundled JDK) | `java -version` |
| Env vars | ANDROID_HOME, ANDROID_SDK_ROOT, JAVA_HOME, UNITY_PATH unset (scripts take explicit paths) | `check_environment.py` |
| MCP servers before M0 | No Unity MCP | MCP server list |
| **Android device** | **None connected** (`adb devices -l` → empty list) | `adb devices -l`, exit 0 |

## Evidence (commands, exit codes)
- `python3 tools/check_environment.py` (repo root) → exit 0. Output: OS macOS-27.2.1-arm64, 12 CPUs, 250.6 GiB free; git/python3/java/Unity CLI found; blender, adb not on PATH. ProjectSettings/manifest were "not found" because the scan ran before project creation.
- `python3 tools/validate_levels.py` (repo root) → exit 0: `PASS: static catalog count, IDs, region order, links and required fields. Not a gameplay or quest feasibility test.`
- `"$ADB" devices -l` → exit 0, no devices listed (daemon started on tcp:5037).

## Blockers / open decisions
- **BLOCKED: no Android device.** The M1 gate needs device install, touch verification and 5 playthroughs on hardware. APKs can still be built. **(Owner: connect a phone with USB debugging enabled and authorize this Mac.)**
- `gh` is not authenticated. Not needed until pushing or opening PRs (owner permission required anyway).
- Blender is missing (needed in M2; D-03).

## Next action and owner
- Owner: provide an Android device (before the M1 gate).
- Dev: keep using the explicit editor/ADB paths from Guide §3.

## Android emulator (added 2026-11-30, owner-approved)
- SDK root: `~/Library/Android/sdk` (separate from Unity's bundled SDK). Packages via Unity's `cmdline-tools/21.0/sdkmanager`: `emulator` 37.3.10, `platform-tools` 37.0.3, `system-images;android-35;google_apis;arm64-v8a` r9 (1.78 GB download; 5.1 GB on disk total).
- AVD: `WS_Pixel6` (`~/.android/avd/WS_Pixel6.avd/config.ini`, written by hand: 1080×2400, 420 dpi, 4 GB RAM, landscape, host GPU).
- Start: `~/Library/Android/sdk/emulator/emulator -avd WS_Pixel6 -no-snapshot -no-audio -no-boot-anim -gpu host` (boot ≈30 s).
- adb: `~/Library/Android/sdk/platform-tools/adb`.

## Art tools (added 2026-11-30, owner-approved, free)
- **Unity glTFast 6.21.0** (`com.unity.cloud.gltfast`, Unity registry): `.glb/.gltf` import in Unity.
- **Blender 5.3.0** for macOS arm64: `/Applications/Blender.app`. Downloaded from download.blender.org; SHA-256 `2d802b54…a784720` matched the official checksum file. Headless use: `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python <script> -- <args>`.
- **Cinemachine 3.1.8** (`com.unity.cinemachine`, Unity registry, added 2026-11-30): third/first-person cameras (D-57).
