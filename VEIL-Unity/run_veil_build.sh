#!/usr/bin/env bash
# VEIL full in-editor build. Requires an activated Unity license (Personal).
# Run 1: enables the VEIL_URP scripting define and recompiles (exits after).
# Run 2: executes the full pipeline — sprite slicing, animation, prefabs,
#        campaign scenes, build settings. Safe to repeat; idempotent.
set -e
export LD_LIBRARY_PATH="$HOME/tools/gllib/usr/lib/x86_64-linux-gnu:$LD_LIBRARY_PATH"
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
UNITY="$HOME/tools/Editor/Unity"
PROJECT="$(cd "$(dirname "$0")" && pwd)"

echo "== VEIL pass 1: define + import =="
"$UNITY" -batchmode -nographics -projectPath "$PROJECT" \
  -executeMethod VEIL.EditorTools.VeilAutoBuild.Run \
  -logFile /tmp/veil_pass1.log || true

echo "== VEIL pass 2: full build =="
"$UNITY" -batchmode -nographics -projectPath "$PROJECT" \
  -executeMethod VEIL.EditorTools.VeilAutoBuild.Run \
  -logFile /tmp/veil_pass2.log

echo "== VEIL pass 3: EditMode tests =="
"$UNITY" -batchmode -nographics -projectPath "$PROJECT" \
  -runTests -testPlatform EditMode \
  -testResults /tmp/veil_tests.xml \
  -logFile /tmp/veil_tests.log || true
