# WaveDesk for Mac (beta)

Moving backgrounds with their own music, and glass widgets on your desktop. For macOS 14 or newer, on Apple silicon and Intel Macs.

## Install

1. Open the downloaded `WaveDesk-Mac.zip`, then drag **WaveDesk** into your **Applications** folder.
2. Open it. macOS says it can't check the app, because WaveDesk isn't registered with Apple yet. Press **Done**.
3. Open **System Settings, Privacy & Security**, scroll down to the line about WaveDesk and press **Open Anyway**. You only do this once.

WaveDesk is the small waves icon in the menu bar at the top.

## Use

- **Background:** click the waves icon, then **Background**. There are five moving scenes, plain colours, your Mac wallpaper, a picture or a video.
- **Music:** off until you turn it on. Each moving scene has its own song.
- **Widgets:** clock, calendar, weather, system, to do, countdown, music, photo, quote and YouTube. Drag one to move it. Right-click it to change or remove it.
- **Layouts:** save where your widgets are, and switch between them.

WaveDesk stops drawing while windows cover your desktop, and draws less often on battery.

## Not in the Mac version yet

The dock, search, game mode, bots, the clear taskbar and the Instagram widget are only in the Windows version.

## What it sends

Nothing about you. The weather widget asks Open-Meteo for the city you typed, the YouTube widget reads the public page of the channel you typed, and once a day WaveDesk asks GitHub if there is a new version. To know when your desktop is covered it reads where windows are, never what is in them. Everything it saves is in `~/Library/Application Support/WaveDesk`.

## Remove

Click the waves icon, then **Quit WaveDesk**. Drag WaveDesk from Applications to the Bin, and delete the `WaveDesk` folder in `~/Library/Application Support`.

## Build it yourself

`bash mac/build.sh` makes `mac/build/WaveDesk.app`. It needs Apple's command line tools. See the [licence](../LICENSE) for what you may do with the code.
