# wild-summit-3d

An original 3D mountain-climbing survival adventure: first person, 100 levels across a Beach Camp tutorial and six regions, built with Unity, C# and URP for Android (landscape, touch, offline).

> **Status:** M1 prototype: levels 1–3 playable with stylized low-poly art; automated tests and Android-emulator autoplay pass; waiting for a phone playtest. See `Docs/PLAN.md` and `Docs/PROGRESS.md`.

## Requirements
| Tool | Version / location |
|---|---|
| Unity Editor | **6000.3.29f1** (6.3 LTS) with **Android Build Support** (SDK, NDK, OpenJDK) via Unity Hub. **Do not open with any other editor version.** |
| Git + Git LFS | Git LFS is required: binary art and audio are stored in LFS. Run `git lfs install` once per machine (this repo was set up with `git lfs install --local`). |
| Python 3 | For `tools/*.py` (stdlib only) |
| uv (optional) | Runs the MCP for Unity server for MCP clients (`uvx`) |

## Setup
1. Clone with LFS: `git clone git@github.com:authenticwaleed/wild-summit-3d.git && cd wild-summit-3d && git lfs pull`
2. Open the folder with Unity **6000.3.29f1** (Unity Hub → Add project from disk). The active build target should be **Android**.
3. Optional (editor automation over MCP): the project includes MCP for Unity v10.3.0. Run `Wild Summit → Setup → Apply Unity MCP Preferences` once per machine (stdio transport, telemetry off).

## Common commands (macOS paths)
```bash
export UNITY_PATH="/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity"
PROJ="$(pwd)"

# Validate the level catalog (static data check only)
python3 tools/validate_levels.py

# Compile/import check (close the interactive Editor first: one Editor per project)
"$UNITY_PATH" -batchmode -nographics -quit -projectPath "$PROJ" -buildTarget Android -logFile Logs/batch-compile.log

# Apply the project baseline (idempotent)
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -buildTarget Android \
  -executeMethod WildSummit.EditorTools.Setup.ProjectSetup.ApplyBaselineBatch -logFile Logs/baseline.log

# Tests (writes TestResults/<Mode>.xml)
bash tools/run_unity_tests.sh EditMode
bash tools/run_unity_tests.sh PlayMode

# Android debug APK → Builds/Android/WildSummit-debug.apk
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJ" -buildTarget Android \
  -executeMethod WildSummit.EditorTools.Build.AndroidBuild.BuildDebugApk -logFile Logs/build-debug.log
```
Editor menu equivalents are under **Wild Summit → Setup / Build**.

## Controls
**Touch (phone):** left half: move stick · right side: drag to look · **Grab** (hold, or tap in toggle mode) to climb; push the stick up to climb and you'll pull over ledges automatically · **Jump** · **Use** (pick up / read) · **Run** (optional) · quick slots (tap to eat food or use a bandage) · **II** pause. Android back = pause.
**Editor (keyboard + mouse):** WASD/arrows move · mouse look (cursor locks while playing) · LMB or F grab · Space jump · E use · Left Shift run · C / Left Ctrl crouch · V switch camera view · 1–4 quick slots · Esc/P pause.
**Camera:** third person behind Rowan by default (drag on the right side to orbit; the left stick moves relative to the camera). First person is available via the eye button or Settings → Third-person camera.
Settings: look sensitivity, invert Y, toggle grab, left-handed layout, button size, run button.

## Play in the editor
Open `Assets/WildSummit/Scenes/Boot.unity` and press Play (Boot → main menu → New Expedition).

## Documentation
- `Docs/WildSummit/`: design inputs (`levels.json` canonical level catalog, concept references)
- `Docs/IMPLEMENTATION_GUIDE.md`: engineering guide · `Docs/PLAN.md`: phase checklists
- Reports: `Docs/PROGRESS.md`, `DECISIONS.md`, `KNOWN_ISSUES.md`, `TEST_REPORT.md`, `BUILD_REPORT.md`, `LEVEL_QA.md`, `ENVIRONMENT_REPORT.md`, `ASSET_REGISTER.csv`, `THIRD_PARTY_NOTICES.md`

"Wild Summit" is a working title, not trademark-cleared. Concept images are illustrative only and are not game assets.
