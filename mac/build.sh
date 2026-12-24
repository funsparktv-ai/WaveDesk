#!/bin/bash
# Builds WaveDesk.app for Apple silicon and Intel Macs. Needs only Apple's command line tools: bash mac/build.sh
set -euo pipefail
cd "$(dirname "$0")/.."; out=mac/build; app=$out/WaveDesk.app
rm -rf "$out"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
python3 mac/scenes.py "$app/Contents/Resources/Scenes.metal"
swiftc -typecheck -swift-version 5 mac/Sources/*.swift      # mistakes show up here, in seconds
for a in arm64 x86_64; do swiftc -O -wmo -swift-version 5 -target $a-apple-macos14.0 mac/Sources/*.swift -o "$out/$a" & done
wait %1; wait %2
lipo -create "$out/arm64" "$out/x86_64" -output "$app/Contents/MacOS/WaveDesk"; rm "$out/arm64" "$out/x86_64"
cp mac/Info.plist "$app/Contents/"; cp music/*.m4a LICENSE "$app/Contents/Resources/"
if [ -f mac/WaveDesk.icns ]; then cp mac/WaveDesk.icns "$app/Contents/Resources/"; fi
codesign --force --sign - "$app"; codesign --verify --strict "$app"
echo "Made $app"; du -sh "$app"
