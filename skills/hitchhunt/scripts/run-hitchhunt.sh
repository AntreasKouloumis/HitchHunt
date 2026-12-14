#!/usr/bin/env bash
# Runs HitchHunt on a Profiler capture in Unity batch mode and prints the report path.
# Usage: ./run-hitchhunt.sh PROJECT CAPTURE.data [HZ] [OUT.json]
# Set UNITY to the editor binary to override the Unity Hub default location.
# Close the project in the Unity Editor first: batch mode cannot open a project that is already open.
set -euo pipefail

project="$1"
capture="$2"
hz="${3:-60}"
out="${4:-}"

if [ -z "${UNITY:-}" ]; then
  version="$(sed -n 's/^m_EditorVersion:[[:space:]]*//p' "$project/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
  if [ "$(uname)" = "Darwin" ]; then
    UNITY="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
  else
    UNITY="$HOME/Unity/Hub/Editor/$version/Editor/Unity"
  fi
fi

[ -x "$UNITY" ] || { echo "Unity not found at $UNITY. Set UNITY to the editor binary." >&2; exit 1; }

args=(-batchmode -nographics -projectPath "$project"
  -executeMethod LudoGrade.HitchHunt.Editor.HitchHuntRunner.RunFromCommandLine
  -hitchhuntCapture "$(cd "$(dirname "$capture")" && pwd)/$(basename "$capture")"
  -hitchhuntHz "$hz" -logFile -)
[ -n "$out" ] && args+=(-hitchhuntOut "$out")

"$UNITY" "${args[@]}" | grep "\[HitchHunt\]"
