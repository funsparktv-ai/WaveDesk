# WaveDesk for Mac (beta)

Moving backgrounds with their own music, and glass widgets on your desktop. For macOS 14 or newer, on Apple silicon and Intel Macs.

## Install

1. Open the downloaded `WaveDesk-Mac.zip`, then drag **WaveDesk** into your **Applications** folder.
2. Open it. macOS says it can't check the app, because WaveDesk isn't registered with Apple yet. Press **Done**.
3. Open **System Settings, Privacy & Security**, scroll down to the line about WaveDesk and press **Open Anyway**. You only do this once.

WaveDesk is the small waves icon in the menu bar at the top.

## Use

- **Background:** click the waves icon, then **Background**. There are five moving scenes, plain colours, your Mac wallpaper, a picture or a video.
- **Music:** off until you turn it on. On the **Music** page you choose where it comes from: the background's own song, your own songs (files or a whole folder, MP3, M4A, WAV, AIFF or FLAC), or what Spotify or Apple Music is playing. The Music widget pauses and skips. The background can move with the beat, and you can keep links to your YouTube Music playlists, which open in your browser.
- **Widgets:** clock, calendar, weather, system, to do, countdown, music, photo, quote and YouTube. Drag one to move it. Right-click it to change or remove it.
- **Layouts:** save where your widgets are, and switch between them.

WaveDesk stops drawing while windows cover your desktop, and draws less often on battery.

## Not in the Mac version yet

The dock, search, game mode, bots, the clear taskbar and the Instagram widget are only in the Windows version.

## What it sends

Nothing about you. The weather widget asks Open-Meteo for the city you typed, the YouTube widget reads the public page of the channel you typed, and once a day WaveDesk asks GitHub if there is a new version. To know when your desktop is covered it reads where windows are, never what is in them. For Spotify and Apple Music it reads the name of the song on this Mac, only if you choose that, and never sends it anywhere. Everything it saves is in `~/Library/Application Support/WaveDesk`.

## Remove

Click the waves icon, then **Quit WaveDesk**. Drag WaveDesk from Applications to the Bin, and delete the `WaveDesk` folder in `~/Library/Application Support`.

## The code

Everything is in `mac/Sources`, one subject per file:

| File | What it does |
| --- | --- |
| `App.swift` | Starts WaveDesk and decides when to draw or rest |
| `Store.swift` | Settings, tasks and layouts, and the colours |
| `Engine.swift` | Draws the background and the glass with Metal |
| `Board.swift` | The widgets on the desktop: dragging, snapping, changing |
| `Faces.swift` | What each widget looks like |
| `Live.swift` | Numbers, weather and YouTube |
| `Parts.swift` | What the System widget can show |
| `Music.swift` | Plays the background's song or your own songs |
| `OtherPlayers.swift` | Shows and controls Spotify and Apple Music |
| `Playlists.swift` | Saved YouTube Music playlists |
| `MusicViews.swift` | The Music widget and the music settings |
| `Windows.swift` | The WaveDesk window, the widget editor and the menu |
| `Checks.swift` | Only for tests |

The backgrounds are written once, in `shaders`, and `scenes.py` turns them into Metal. `swift format -i mac/Sources/*.swift` keeps the code tidy, with the settings in `.swift-format`.

## Build it yourself

`bash mac/build.sh` makes `mac/build/WaveDesk.app`. It needs Apple's command line tools. See the [licence](../LICENSE) for what you may do with the code.
