#!/bin/bash
# Pushes an update to everyone: bash setup/release.sh 1.2.0
# The version must be on top of CHANGES.md first. That text becomes the release, and what people read after updating.
set -euo pipefail
cd "$(dirname "$0")/.."; v=${1:?which version, like 1.2.0}; R=funsparktv-ai/WaveDesk
stop() { echo "STOPPED: $1"; exit 1; }
[[ $v =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || stop "a version looks like 1.2.0"
[ "$(git branch --show-current)" = main ] || stop "releases come from the main branch"
[ -z "$(git status --porcelain)" ] || stop "there are unsaved changes"
git fetch -q origin main; [ "$(git rev-list --count HEAD..origin/main)" = 0 ] || stop "GitHub has something newer, pull first"
[ "$(grep -m1 -oE '^## [0-9.]+' CHANGES.md | cut -c4-)" = "$v" ] || stop "write the changes of $v on top of CHANGES.md first"
now=$(gh release view -R $R --json tagName -q .tagName); [ "$now" != "v$v" ] && [ "$(printf '%s\n' "${now#v}" "$v" | sort -V | tail -1)" = "$v" ] || stop "$v is not newer than $now"
sed -i -E "s/AssemblyVersion\(\"[0-9.]+\"\)/AssemblyVersion(\"$v.0\")/" Version.cs setup/Setup.cs; sed -i -E "s/const string Version = \"[0-9.]+\"/const string Version = \"$v\"/" setup/Setup.cs
python site.py; git add -A; git diff --cached --quiet || git commit -qm "WaveDesk $v"
cmd //c ".\\setup\\make.cmd" | tail -1; for f in dist/WaveDesk-Setup.exe dist/WaveDesk-Standalone.zip; do [ -s $f ] || stop "$f is missing"; done
[ "$(powershell -NoProfile -Command "(Get-Item dist/app/WaveDesk.exe).VersionInfo.FileVersion")" = "$v.0" ] || stop "the program has another version number"
awk -v v="$v" '$0=="## "v{on=1;next} /^## /{on=0} on' CHANGES.md | sed '/./,$!d' > dist/notes.md
{ echo; echo "## Updating"; echo; echo "WaveDesk shows an update window by itself within a day. To get it now, right-click the icon by the clock and choose **Check for updates**. Your settings stay."; echo
  echo "New here? Read the [setup guide](https://funsparktv-ai.github.io/WaveDesk/setup.html). Windows may say it protected your PC, because WaveDesk isn't signed with a paid certificate. Choose **More info**, then **Run anyway**."; echo; echo "SHA-256, to check a download:"; echo; echo '```'; (cd dist && sha256sum WaveDesk-Setup.exe WaveDesk-Standalone.zip | tr -d '*'); echo '```'; } >> dist/notes.md
if [ "${2:-}" = --dry ]; then echo "Everything is ready for $v. Nothing was sent."; cat dist/notes.md; exit 0; fi
git push -q origin main; gh release create "v$v" -R $R --target main --title "WaveDesk $v" --notes-file dist/notes.md dist/WaveDesk-Setup.exe dist/WaveDesk-Standalone.zip
# look at it the way everyone's WaveDesk does
back=$(mktemp -d); gh release download "v$v" -R $R -D "$back"; for f in WaveDesk-Setup.exe WaveDesk-Standalone.zip; do cmp dist/$f "$back/$f" || stop "the download of $f is different"; done; rm -r "$back"
[ "$(gh api repos/$R/releases/latest -q .tag_name)" = "v$v" ] || stop "GitHub does not call it the newest yet"
[ "$(gh api repos/$R/releases/latest -q '.assets[]|select(.name=="WaveDesk-Setup.exe").digest')" = "sha256:$(sha256sum dist/WaveDesk-Setup.exe | cut -d' ' -f1)" ] || stop "GitHub has another fingerprint"
echo "WaveDesk $v is out. Everyone gets the update window within a day."
