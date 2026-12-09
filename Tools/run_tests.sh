#!/bin/bash
# Runs PlayMode movement tests headless and prints a summary.
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}"
DIR="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$DIR/Logs"
"$UNITY" -batchmode -projectPath "$DIR" -runTests -testPlatform PlayMode \
  -testResults "$DIR/Logs/test-results.xml" -logFile "$DIR/Logs/tests.log"
code=$?
python3 - "$DIR/Logs/test-results.xml" <<'PY'
import sys, xml.etree.ElementTree as ET
r = ET.parse(sys.argv[1]).getroot()
print(f"total={r.get('total')} passed={r.get('passed')} failed={r.get('failed')}")
for tc in r.iter('test-case'):
    msg = tc.find('failure/message')
    print(f"  {tc.get('result'):7} {tc.get('name')}" + (f"  -> {msg.text.strip()[:200]}" if msg is not None and msg.text else ""))
PY
grep -h "\[Measure\]" "$DIR/Logs/tests.log" | sort -u
exit $code
