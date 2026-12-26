#!/bin/bash
# Builds WaveDesk.app for Apple silicon and Intel Macs. Needs only Apple's command line tools: bash mac/build.sh
# For a quicker build that runs only on Apple silicon: ARM_ONLY=1 bash mac/build.sh
set -euo pipefail
cd "$(dirname "$0")/.."; out=mac/build; app=$out/WaveDesk.app
rm -rf "$out"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

# The backgrounds. With Apple's Metal tools they are translated now, and the text stays inside for Macs that can't use that.
python3 mac/scenes.py "$app/Contents/Resources/Scenes.metal"
if xcrun -sdk macosx metal -O2 -mmacosx-version-min=14.0 -c "$app/Contents/Resources/Scenes.metal" -o "$out/Scenes.air" 2>/dev/null; then
  xcrun -sdk macosx metallib "$out/Scenes.air" -o "$app/Contents/Resources/default.metallib"; rm "$out/Scenes.air"
  echo "Backgrounds translated"
fi

swiftc -typecheck -swift-version 5 mac/Sources/*.swift      # mistakes show up here, in seconds
flags=(-Osize -wmo -swift-version 5 -Xlinker -dead_strip)
kinds=(arm64 x86_64); if [ "${ARM_ONLY:-0}" = 1 ]; then kinds=(arm64); fi
jobs=()
for a in "${kinds[@]}"; do swiftc "${flags[@]}" -target "$a-apple-macos14.0" mac/Sources/*.swift -o "$out/$a" & jobs+=($!); done
for j in "${jobs[@]}"; do wait "$j"; done      # one by one, so a mistake in either stops the build
lipo -create "${kinds[@]/#/$out/}" -output "$app/Contents/MacOS/WaveDesk"; rm "${kinds[@]/#/$out/}"
strip -x "$app/Contents/MacOS/WaveDesk"

cp mac/Info.plist "$app/Contents/"; cp music/*.m4a LICENSE "$app/Contents/Resources/"
if [ -f mac/WaveDesk.icns ]; then cp mac/WaveDesk.icns "$app/Contents/Resources/"; fi
codesign --force --sign - "$app"; codesign --verify --strict "$app"
echo "Made $app"; du -sh "$app"
