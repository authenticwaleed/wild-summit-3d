#!/usr/bin/env bash
set -euo pipefail
: "${UNITY_PATH:?Set UNITY_PATH to the exact Unity executable}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MODE="${1:-EditMode}"
[[ "$MODE" == EditMode || "$MODE" == PlayMode ]] || exit 2
[[ -x "$UNITY_PATH" && -f "$ROOT/ProjectSettings/ProjectVersion.txt" ]] || exit 2
mkdir -p "$ROOT/TestResults"
# Close interactive Unity for this project before running. No -quit with -runTests.
"$UNITY_PATH" -batchmode -projectPath "$ROOT" -runTests -testPlatform "$MODE" -testResults "$ROOT/TestResults/$MODE.xml" -logFile "$ROOT/TestResults/$MODE.log"
python3 - "$ROOT/TestResults/$MODE.xml" <<'EOF'
import sys,xml.etree.ElementTree as E
r=E.parse(sys.argv[1]).getroot()
assert r.get('result')=='Passed' and int(r.get('passed','0'))>0 and int(r.get('failed','0'))==0, r.attrib
print('Unity test XML reports passing tests:',r.get('passed'))
EOF
