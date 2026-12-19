#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/ {print $2}' Unity/ProjectSettings/ProjectVersion.txt)
for root in "$HOME/Applications" /Applications; do
  app="$root/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
  if [[ -x "$app" ]]; then break; fi
done
editor="${UNITY_EDITOR:-$app}"
[[ -x "$editor" ]] || { echo "Unity $version required. Set UNITY_EDITOR to the Unity executable."; exit 1; }
task="${1:-Build}"
mkdir -p Unity/Logs
log="$PWD/Unity/Logs/$task.log"
echo "Unity $version · $task · $log"
export EMCC_CORES=2 BINARYEN_CORES=2
nice -n 10 "$editor" -quit -batchmode -nographics -job-worker-count 2 -projectPath "$PWD/Unity" -buildTarget WebGL \
  -executeMethod "LostDrive.WebBuilder.$task" -logFile "$log" || { tail -n 32 "$log"; exit 1; }
grep 'LOST DRIVE |' "$log"
if [[ "$task" == Build && -z "${LOST_DRIVE_OUTPUT:-}" ]]; then
  python3 deploy/release.py stamp
fi
