#!/bin/bash
# Runs a Shade batch method in Unity:  Tools/unity.sh BuildEverything|BuildMac|Screenshots
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}"
DIR="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$DIR/Logs"
"$UNITY" -batchmode -quit -projectPath "$DIR" -executeMethod "Shade.EditorTools.BatchTools.$1" -logFile "$DIR/Logs/batch_$1.log"
code=$?
grep -E "error CS|\[Shade\]|Exception|Error:" "$DIR/Logs/batch_$1.log" | grep -v "^UnityEngine" | head -40
exit $code
