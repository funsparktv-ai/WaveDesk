#!/bin/bash
# Builds WaveDesk.app. Pass UNIVERSAL=1 to include Intel (x86_64).
set -euo pipefail
cd "$(dirname "$0")/.."; out=mac/build; app=$out/WaveDesk.app
rm -rf "$out"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
python3 mac/scenes.py "$out/Scenes.metal"

if xcrun -sdk macosx metal -O2 -c "$out/Scenes.metal" -o "$out/Scenes.air" 2>/dev/null; then
  xcrun -sdk macosx metallib "$out/Scenes.air" -o "$app/Contents/Resources/default.metallib"
else
  cp "$out/Scenes.metal" "$app/Contents/Resources/Scenes.metal"
fi

FLAGS=(-Osize -wmo -swift-version 5 -Xlinker -dead_strip)

if [ "${UNIVERSAL:-0}" = "1" ]; then
  for a in arm64 x86_64; do
    swiftc "${FLAGS[@]}" -target "$a-apple-macos14.0" mac/Sources/*.swift -o "$out/$a" &
  done
  wait
  lipo -create "$out/arm64" "$out/x86_64" -output "$app/Contents/MacOS/WaveDesk"
  rm "$out/arm64" "$out/x86_64"
else
  swiftc "${FLAGS[@]}" -target arm64-apple-macos14.0 mac/Sources/*.swift -o "$app/Contents/MacOS/WaveDesk"
fi

strip -x "$app/Contents/MacOS/WaveDesk"
cp mac/Info.plist "$app/Contents/"; cp music/*.m4a LICENSE "$app/Contents/Resources/"
[ -f mac/WaveDesk.icns ] && cp mac/WaveDesk.icns "$app/Contents/Resources/"
codesign --force --sign - "$app"; codesign --verify --strict "$app"
echo "Made $app"; du -sh "$app"
