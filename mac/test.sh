#!/bin/bash
# Runs the real app on this Mac with sample data, uses it like a person would, photographs it and measures it. bash mac/test.sh <folder>
to=${1:-shots}; mkdir -p "$to"; bin=mac/build/WaveDesk.app/Contents/MacOS/WaveDesk; do=$(mktemp); log="$to/app.log"; bad=0
if [ ! -x mac/build/hand ]; then swiftc -O mac/tests/hand.swift -o mac/build/hand; fi
# the runner's own windows would cover the desktop
osascript -e 'tell application "System Events" to set visible of every process whose visible is true and name is not "Finder" to false' 2>/dev/null
echo "measure reduce transparency was $(defaults read com.apple.universalaccess reduceTransparency 2>&1 | tail -1)"; defaults write com.apple.universalaccess reduceTransparency -bool false 2>&1 | tail -1; echo "measure reduce motion was $(defaults read com.apple.universalaccess reduceMotion 2>&1 | tail -1)"; defaults write com.apple.universalaccess reduceMotion -bool false 2>&1 | tail -1; killall Dock SystemUIServer ControlCenter 2>/dev/null; sleep 3; osascript -e "tell application \"Finder\" to set desktop picture to POSIX file \"$PWD/$to/scene-gaming.png\"" >/dev/null 2>&1; sleep 3; screencapture -x "$to/0-before.png"; echo "measure wallpaper $(osascript -e 'tell application "Finder" to get POSIX path of (get desktop picture as alias)' 2>&1)"
$bin --demo --do "$do" > "$log" 2>&1 & id=$!; sleep 5
say() { echo "$@" >> "$do"; }
state() { say state "$1"; for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15; do sleep 0.2; l=$(grep "^state $1 " "$log"); [ -n "$l" ] && { echo "$l"; return; }; done; echo "state $1 none"; }
num() { sed -E "s/.* $1 (-?[0-9]+).*/\1/"; }
check() { if [ "$2" = 1 ]; then echo "OK $1"; else echo "FAIL $1"; bad=1; fi; }
at() { grep -oE "$2 [0-9]+,[0-9]+ [0-9]+x[0-9]+" <<< "$1" | head -1 | sed -E 's/^[a-z]+ ([0-9]+),([0-9]+) ([0-9]+)x([0-9]+)/\1 \2 \3 \4/'; }
kill -0 $id 2>/dev/null || { echo "WaveDesk stopped"; cat "$log"; exit 1; }
high=$(osascript -e 'tell application "Finder" to get bounds of window of desktop' | awk -F, '{print $4+0}'); echo "measure screen height $high"
s=$(state start); echo "measure $(grep -oE "solid [a-z]+" <<< "$s")"; echo "$s"; screencapture -x "$to/1-lofi.png"
a=$(num frames <<< "$s"); sleep 4; s=$(state later); b=$(num frames <<< "$s"); echo "measure pictures a second: $(( (b - a) / 4 ))"; echo "measure $(grep -oE "saving [a-z]+" <<< "$s") battery"; check "the background moves" $(( b - a > 60 ))
for r in "30 30 30" "30 60 30" "30 60 60" "20 60 30"; do for b in lofi plain; do say background $b; sleep 1.2; say rate $r; sleep 3; say speed "${r// /-}-$b"; sleep 0.3; done; done; say background lofi; say rate 30 30 30; grep "^speed" "$log" | sed "s/^/measure /"
# processor time, from two readings of the total
c1=$(ps -o time= -p $id | awk -F'[:.]' '{print $1*6000+$2*100+$3}'); sleep 8; c2=$(ps -o time= -p $id | awk -F'[:.]' '{print $1*6000+$2*100+$3}'); echo "measure processor while moving: $(( (c2 - c1) / 8 ))% of one core"
echo "measure memory: $(footprint -p $id 2>/dev/null | grep -m1 -i 'Footprint:' | tr -s ' ')"
# tick a task, then drag the clock to a free place
read x y w h <<< "$(at "$s" todo)"; mac/build/hand click $(( x + 30 )) $(( high - y - h + 58 )); sleep 1; t=$(state ticked); check "a click ticks a task" $([[ "$t" == *"Water the plants*"* ]] && echo 1 || echo 0)
read x y w h <<< "$(at "$s" clock)"; mac/build/hand drag $(( x + 80 )) $(( high - y - 80 )) $(( x + 80 + 700 )) $(( high - y - 80 + 340 )); sleep 1; t=$(state dragged); read x2 y2 w2 h2 <<< "$(at "$t" clock)"; echo "measure clock from $x,$y to $x2,$y2"; check "dragging moves a widget and it snaps" $(( x2 - x == 696 && y - y2 == 348 ))
# while it is dragged, a widget carries its own glass, so the words and the glass can't come apart
before=$(state glass1); g1=$(num glass <<< "$before")
read x y w h <<< "$(at "$before" weather)"
mac/build/hand shake $(( x + 120 )) $(( high - y - 100 )) 420 4 & shake=$!
sleep 1.2; mid=$(state glass2)
for i in 1 2 3 4 5; do screencapture -x "$to/drag-$i.png"; sleep 0.05; done
wait $shake; sleep 1; after=$(state glass3); echo "measure $before" | cut -c1-600; echo "measure $after" | cut -c1-600
echo "measure glass before $g1, dragging $(num glass <<< "$mid") + $(num carried <<< "$mid") carried, after $(num glass <<< "$after") + $(num carried <<< "$after") carried"
check "a dragged widget carries its own glass" $(( $(num glass <<< "$mid") == g1 - 1 && $(num carried <<< "$mid") == 1 ))
check "the background takes the glass back afterwards" $(( $(num glass <<< "$after") == g1 && $(num carried <<< "$after") == 0 ))
screencapture -x "$to/drag-after.png"
# typing a new task
read x y w h <<< "$(at "$s" todo)"; mac/build/hand click $(( x + w - 25 )) $(( high - y - h + 24 )); sleep 0.7; mac/build/hand type "Buy milk"; mac/build/hand return; sleep 1; t=$(state typed); check "typing adds a task" $([[ "$t" == *"Buy milk"* ]] && echo 1 || echo 0); screencapture -x "$to/2-typed.png"
read x y w h <<< "$(at "$s" weather)"; mac/build/hand right $(( x + 60 )) $(( high - y - 60 )); sleep 1; screencapture -x "$to/3-menu.png"; mac/build/hand click 5 $(( high - 5 )); sleep 0.5
a=$(state dock1 | num frames); osascript -e 'tell application "System Events" to set the autohide of the dock preferences to true' >/dev/null 2>&1; sleep 1.5; b=$(state dock2 | num frames); osascript -e 'tell application "System Events" to set the autohide of the dock preferences to false' >/dev/null 2>&1; sleep 1; c=$(state dock3 | num frames); echo "measure frames around a Dock change $a $b $c"; check "a Dock change does not restart the background" $(( b > a && c > b ))
i=4; for b in waves anime gaming chill plain wallpaper; do say background $b; sleep 1.6; screencapture -x "$to/$i-$b.png"; i=$((i+1)); done
near() { n=0; for q in "900 150" "900 600" "30 640"; do x=$(mac/build/hand colour "$1" $q); y=$(mac/build/hand colour "$2" $q); set -- "$1" "$2" $x $y; for k in 3 4 5; do a=${!k}; m=$((k+3)); b=${!m}; [ $(( a > b ? a - b : b - a )) -gt 14 ] && n=$((n+1)); done; done; echo $n; }
echo "measure wallpaper: $(near "$to/0-before.png" "$to/9-wallpaper.png") of 9 colours differ, $(mac/build/hand colour "$to/0-before.png" 900 600) before, $(mac/build/hand colour "$to/9-wallpaper.png" 900 600) with WaveDesk"; check "the real wallpaper shows" $(( $(near "$to/0-before.png" "$to/9-wallpaper.png") == 0 ))
say background wallpaper; sleep 1; a=$(state real1 | num frames); sleep 2; s=$(state real2); check "nothing is drawn over the real wallpaper, and widgets stay awake" $([[ "$(num frames <<< "$s")" = "$a" && "$s" == *"resting false"* ]] && echo 1 || echo 0); say background waves; sleep 1.5; b=$(state real3 | num frames); check "the moving background comes back" $(( b > a + 10 ))
say opt system show cpu,gpu; sleep 1.5; screencapture -x "$to/s-two.png"; say opt system show cpu,gpu,mem,bat,disk; say opt system graph gpu; sleep 1.5; screencapture -x "$to/s-five.png"; say showing; sleep 0.5; check "two quick changes both count" $(( $(grep -c "showing cpu,gpu,mem,bat,disk graph gpu" "$log") > 0 )); say edit system; sleep 1.5; screencapture -x "$to/e-system.png"; say close
say background lofi; say remove system; say size weather L; say tint 0 dark; say tint 1 white; say tint 3 orange; say remove music; say add quote; say opt quote text "Do one thing well"; say add photo; say add youtube; sleep 1.6; screencapture -x "$to/$i-tints.png"
for p in Backgrounds Music Widgets Layouts Settings; do say open $p; sleep 1.5; screencapture -x "$to/w-$p.png"; done
for p in weather countdown clock; do say edit $p; sleep 1.2; screencapture -x "$to/e-$p.png"; done; say close
say save Mine; say remove clock; sleep 0.5; t=$(state gone); say use Mine; sleep 0.5; u=$(state back); check "a layout brings a widget back" $([[ "$t" != *"clock "* && "$u" == *"clock "* ]] && echo 1 || echo 0)
say online London @YouTube; mac/build/hand movie "$PWD/mac/build/t.mp4"; say video "$PWD/mac/build/t.mp4"; sleep 2.5; screencapture -x "$to/v1.png"; sleep 0.7; screencapture -x "$to/v2.png"; v1=$(mac/build/hand colour "$to/v1.png" 900 $((high - 120))); v2=$(mac/build/hand colour "$to/v2.png" 900 $((high - 120))); echo "measure video colours $v1 then $v2"; check "a video plays in its own colours" $([[ "$v1" != "$v2" && $(cut -d" " -f3 <<< "$v1") -lt 60 ]] && echo 1 || echo 0)
say picture "$PWD/$to/scene-anime.png"; sleep 1.5; screencapture -x "$to/v3-picture.png"; v3=$(mac/build/hand colour "$to/v3-picture.png" 10 $((high - 28))); echo "measure picture corner $v3, should be near 27 20 60"; check "a picture keeps its colours" $([ $(cut -d" " -f3 <<< "$v3") -lt 110 ] && echo 1 || echo 0); say live; sleep 1; l=$(grep "^live" "$log" | tail -1); echo "measure $l"; check "live weather arrives" $([[ "$l" == *"city London temp "[0-9-]*"days 6"* ]] && echo 1 || echo 0); check "a YouTube channel arrives" $([[ "$l" =~ subs\ [0-9] ]] && echo 1 || echo 0); say background lofi
say music on; sleep 2; s=$(state song); echo "$s" | cut -c1-90; check "the song plays" $([[ "$s" == *"playing true"* ]] && echo 1 || echo 0); say music off

# ---- your own songs: a folder with a song that has a name inside, a file that isn't a song, and another song
song() {
    say song "$1"
    for i in 1 2 3 4 5 6 7 8 9 10; do
        sleep 0.2
        line=$(grep "^song $1 " "$log")
        [ -n "$line" ] && break
    done
    echo "$line"
}
has() { [[ "$1" == *"$2"* ]] && echo 1 || echo 0; }
say add music; say songs "$PWD/mac/tests/songs"; sleep 1
s=$(song first); echo "measure $s"
check "a song from your folder plays" "$(has "$s" "playing true title [First Song] artist [Tester]")"
screencapture -x "$to/m-songs.png"
# while another app is in front, one click on the pause button has to be enough
osascript -e 'tell application "Finder" to activate' >/dev/null 2>&1; sleep 1
read x y w h <<< "$(at "$(state music1)" music)"
mac/build/hand click $(( x + 34 )) $(( high - y - 31 )); sleep 1
check "one click pauses the music" "$(has "$(song click1)" "playing false")"
say songs "$PWD/mac/tests/songs/1 first.mp3"; sleep 0.5; say songs "$PWD/mac/tests/songs"; sleep 1
say source background; say background gaming; sleep 14; beats=""  # the song starts quietly
for i in 1 2 3 4 5 6 7 8 9 10 11 12; do beats="$beats $(sed -E 's/.* beat ([0-9.]+).*/\1/' <<< "$(song beat$i)")"; done
echo "measure beat:$beats, $(song calm | grep -oE "of [0-9]+ calm [a-z]+")"
check "the background moves with the song that plays" $(python3 -c 'import sys; b=[float(x) for x in sys.argv[1].split()]; print(int(max(b)>0.3 and max(b)-min(b)>0.2))' "$beats")
check "a playlist link is understood, and nonsense is not" "$(has "$(song links)" "links PLabc_123-XYZ none")"
# settings from the beta that played YouTube Music by itself
python3 - > "$to/yt.json" <<'PY'
import json
print(json.dumps({"source": "ytMusic", "music": True, "ytPlaylist": "x", "ytKeepConnected": True, "items": [{"id": "11111111-1111-1111-1111-111111111111", "type": "clock", "size": "S", "col": 0, "row": 0, "tint": "glass", "accent": "white", "opts": {}}],
    "ytPlaylists": [{"id": "22222222-2222-2222-2222-222222222222", "name": "Chill", "url": "https://music.youtube.com/playlist?list=PLabc_123-XYZ&si=q"}, {"id": "33333333-3333-3333-3333-333333333333", "name": "Bad", "url": "nonsense!"}]}))
PY
say read "$PWD/$to/yt.json"; sleep 0.6; r=$(grep '^read ' "$log" | tail -1); echo "measure $r"
check "playlists and widgets from the YouTube beta are kept" "$(has "$r" 'read background items 1 lists ["Chill=PLabc_123-XYZ"]')"
say background lofi; say songs "$PWD/mac/tests/songs"; sleep 1
say skip 1; sleep 0.3
s=$(song second); echo "measure $s"
check "the next button passes over a file that can't be played" "$(has "$s" "playing true title [3 third]")"
sleep 3
s=$(song third); echo "measure $s"
check "the next song starts by itself" "$(has "$s" "playing true title [First Song]")"
say background wallpaper; sleep 1
check "your songs also play over the Mac wallpaper" "$(has "$(song wall)" "playing true title [")"
say songs "$PWD/mac/tests/nothing-here"; sleep 1
s=$(song none); check "a folder that is gone is no problem" "$(has "$s" "count 0 playing false")"
say songs "$PWD/mac/tests/songs"; say open Music; sleep 1.5; screencapture -x "$to/m-card.png"; say close

# ---- Spotify and Apple Music
say background lofi; say source otherPlayer; sleep 0.5
mac/build/hand announce com.spotify.client.PlaybackStateChanged "Night Drive" "Some Band" Playing
s=$(song spotify); echo "measure $s"
check "it shows what Spotify plays" "$(has "$s" "other [com.spotify.client Night Drive by Some Band true]")"
check "WaveDesk is quiet meanwhile" "$(has "$s" "count 0 playing false")"
screencapture -x "$to/m-spotify.png"
say open Music; sleep 1.2; screencapture -x "$to/m-other.png"; say close
mac/build/hand announce com.apple.Music.playerInfo "Other" "Else" Paused
check "a paused player doesn't push it away" "$(has "$(song kept)" "Night Drive by Some Band true")"
mac/build/hand announce com.spotify.client.PlaybackStateChanged "Night Drive" "Some Band" Paused
check "it sees a pause" "$(has "$(song paused)" "Night Drive by Some Band false")"
mac/build/hand announce com.apple.Music.playerInfo "Other" "Else" Playing
check "it shows what Apple Music plays" "$(has "$(song music)" "other [com.apple.Music Other by Else true]")"
for command in "playpause" "next track" "previous track"; do
    osacompile -o /tmp/try.scpt -e "tell application id \"com.apple.Music\" to $command" 2>&1 | head -2
    check "Apple Music knows \"$command\"" $([ -f /tmp/try.scpt ] && echo 1 || echo 0); rm -f /tmp/try.scpt
done
question=$(sed -n '/static func question/,/^    }/p' mac/Sources/OtherPlayers.swift | sed -n '/tell application/,/end tell/p' | sed 's/\\(id)/com.apple.Music/')
osacompile -o /tmp/try.scpt -e "$question" 2>&1 | head -2
check "Apple Music understands the question about its song" $([ -f /tmp/try.scpt ] && echo 1 || echo 0); rm -f /tmp/try.scpt
say source background; say music off; sleep 0.5

mac/build/hand cover & cover=$!; sleep 3; a=$(state cover1 | num frames); sleep 3; s=$(state cover2); screencapture -x "$to/c-covered.png"; b=$(num frames <<< "$s"); check "it rests while a window covers the desktop" $([[ "$b" = "$a" && "$s" == *"resting true"* ]] && echo 1 || echo 0)
c1=$(ps -o time= -p $id | awk -F'[:.]' '{print $1*6000+$2*100+$3}'); sleep 6; c2=$(ps -o time= -p $id | awk -F'[:.]' '{print $1*6000+$2*100+$3}'); awk "BEGIN{printf \"measure processor while resting: %.1f%% of one core\n\", ($c2-$c1)/6}"
kill $cover; sleep 2; c=$(state uncover | num frames); check "it moves again afterwards" $(( c > b ))
kill -0 $id 2>/dev/null; check "it is still running" $(( $? == 0 )); kill $id; wait $id 2>/dev/null
# the real thing, with no sample data: first start, then a second start
f="$HOME/Library/Application Support/WaveDesk/settings.json"; $bin > "$to/real.log" 2>&1 & id=$!; sleep 4; screencapture -x "$to/r-first.png"; check "it saves its settings" $(grep -c '"welcomed" : true' "$f"); m1=$(md5 -q "$f"); kill $id; wait $id 2>/dev/null; $bin >> "$to/real.log" 2>&1 & id=$!; sleep 3; screencapture -x "$to/r-second.png"; check "a second start keeps them" $([ "$(md5 -q "$f")" = "$m1" ] && echo 1 || echo 0); kill $id; wait $id 2>/dev/null
# settings saved by an older version, without the newer choices
python3 - "$f" <<'PY'
import json, sys
s = json.load(open(sys.argv[1]))
for k in ("source", "songs", "shuffle"): s.pop(k, None)
s["channel"] = "@older"; s["items"] = s["items"][:2]
json.dump(s, open(sys.argv[1], "w"))
PY
$bin >> "$to/real.log" 2>&1 & id=$!; sleep 3
osascript -e 'tell application "System Events" to set frontmost of process "WaveDesk" to true' >/dev/null 2>&1
old=$(python3 -c 'import json,sys; s=json.load(open(sys.argv[1])); print(s["channel"], len(s["items"]))' "$f")
check "settings from an older version are kept" $([[ "$old" == "@older 2" && ! $(ls "$(dirname "$f")") == *unreadable* ]] && echo 1 || echo 0)
# opening WaveDesk while it is already open
$bin >> "$to/real.log" 2>&1 & second=$!; sleep 5
echo "measure copies running: $(pgrep -x WaveDesk | wc -l | tr -d ' ')"
check "only one copy keeps running" $(( $(pgrep -x WaveDesk | wc -l) == 1 ))
twice=$(python3 -c 'import json,sys; s=json.load(open(sys.argv[1])); print(s["channel"], len(s["items"]))' "$f")
echo "measure settings after a second copy: $twice"
check "a second copy doesn't lose your settings" $([ "$twice" = "@older 2" ] && echo 1 || echo 0)
kill $second 2>/dev/null; wait $second 2>/dev/null
kill $id; wait $id 2>/dev/null; cat "$to/real.log" | head
grep -v "^state\|^live\|^speed" "$log" | head -20; exit $bad
