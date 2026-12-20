#!/usr/bin/env bash
# Gate 2: Unity im Batchmode starten und ein Xcode Projekt erzeugen. UNGETESTET bis Unity installiert ist.
# Voraussetzung: BuildScript.cs aus scripts/unity liegt in unity/Assets/Editor (siehe docs/AGENTS.md).
# Nutzung: scripts/build-ios.sh [Unity Version, z.B. 6000.3.0f1]   Standard: neueste Version unter Unity Hub
set -euo pipefail
cd "$(dirname "$0")/.."
hub="/Applications/Unity/Hub/Editor"
ver="${1:-$(ls "$hub" 2>/dev/null | sort -V | tail -1)}"
[ -n "$ver" ] || { echo "Keine Unity Version unter $hub gefunden"; exit 1; }
unity="$hub/$ver/Unity.app/Contents/MacOS/Unity"
[ -x "$unity" ] || { echo "Unity nicht gefunden: $unity"; exit 1; }
mkdir -p Builds/logs
start=$(date +%s)
"$unity" -batchmode -nographics -quit -projectPath unity -buildTarget iOS \
  -executeMethod Gatewright.EditorTools.BuildScript.BuildIOS -logFile Builds/logs/build-ios.log
echo "Build fertig in $(( $(date +%s) - start )) s. Ziel: Builds/iOS (Xcode Projekt). Log: Builds/logs/build-ios.log"
