#!/usr/bin/env bash
# Builds the release ZIP in dist/.
set -euo pipefail
cd "$(dirname "$0")"; bash build.sh
v=$(grep -oP 'AssemblyVersion\("\K[0-9]+\.[0-9]+\.[0-9]+' Source/Version.cs); t="$(mktemp -d)"; mkdir -p dist
cp -r GameData "$t/"; cp README.md LICENSE CHANGELOG.md "$t/GameData/KerbalChronicles/"
(cd "$t" && zip -qr KerbalChronicles.zip GameData); mv "$t/KerbalChronicles.zip" "dist/KerbalChronicles-$v.zip"; echo "dist/KerbalChronicles-$v.zip"
