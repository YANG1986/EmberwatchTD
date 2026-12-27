#!/bin/bash
# Opens the Emberwatch TD project in the Unity editor installed on this Mac.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"
UNITY="/Applications/Unity/Hub/Editor/2022.3.59f1c1/Unity.app/Contents/MacOS/Unity"
if [ ! -x "$UNITY" ]; then
  echo "Unity 2022.3.59f1c1 was not found at $UNITY"
  echo "Open this folder from Unity Hub with Unity 2022.3 LTS instead."
  exit 1
fi
exec "$UNITY" -projectPath "$ROOT"
