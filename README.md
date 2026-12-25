# WaveDesk

A small, light desktop for Windows 10 and 11: moving backgrounds with their own music, glass widgets, and a glass dock with folders that open when you hover over them.

![WaveDesk](docs/screenshot.jpg)

## Install

1. Download [WaveDesk-Setup.exe](https://github.com/funsparktv-ai/WaveDesk/releases/latest/download/WaveDesk-Setup.exe) and open it.
2. If Windows says it protected your PC, choose **More info**, then **Run anyway**. WaveDesk isn't signed with a paid certificate.
3. Press **Install**, then choose a background.

Don't want to install anything? Use [WaveDesk-Standalone.zip](https://github.com/funsparktv-ai/WaveDesk/releases/latest/download/WaveDesk-Standalone.zip): extract it and open `WaveDesk.exe`.

The [setup guide](SETUP.md) covers the first start, updating, removing it, and what to do if something goes wrong.

## What it does

- **Backgrounds.** Five moving scenes (Waves, Anime, Gaming, Chill and Lofi), your own video or GIF, the wallpaper you already have, a picture, or plain colours.
- **Your own video.** MP4, MOV, WMV, MKV, WebM and GIF, up to 2 minutes. It's compressed once to fit your screen, so it stays light. Your original file isn't changed.
- **Windows that match.** Plain charcoal windows with small drawings from your scene on their top edge: a cat and a mug for Lofi, cherry blossom for Anime, a moon and pines for Chill, a paper boat and a lighthouse for Waves, a sun and pixel sprites for Gaming.
- **Music.** Each scene has its own original track, off until you turn it on. You can choose your own file, and each background remembers its choice. Music pauses for games, films, other players and a locked PC.

- **Colours that follow the day.** With Waves and Plain colours: pink sunrise, blue day, orange sunset, and deep purple with twinkling stars at night.
- **Glass dock.** Matching rounded icons on a bar that bends the waves behind it. Icons grow under the mouse. Hold one and move it to rearrange the dock. While it's on, the normal desktop icons are hidden.
- **Hover folders.** Point at a folder and a panel shows what's inside (first 20 items). Click the folder to keep the panel open. Click an item to open it, or right-click to move or remove it. "Open folder" shows it in File Explorer.
- **A short tour.** After the first start you try four things for real: move a widget, move a dock icon, open the menu and search. Take it again from "How it works" in Settings.
- **Widgets.** Clock (round, digital or world), calendar, weather, system, to-do, YouTube, Instagram, music, photo, quote, apps and countdown, in small and medium (wide or tall), and many in large. Drag them on a grid, or turn on "Don't lock widgets to the grid" in Settings and put them anywhere. Point at one and its options gear appears in the corner. Up to 13 at once.
- **Ready-made widget sets.** Everyday, Simple, Study, Gaming and Creator, one click each. Your own dates, quotes and photos come along.
- **Layouts.** Save an arrangement under a name and switch between them from the right-click menu, the Layouts window, or quick search (`layout: name`). The last ten arrangements are kept, so a switch, a reset or a removed widget can be undone. An Undo button appears each time.
- **Bots.** In the dock folder named `Bots`, VS Code shortcuts to Python Discord bots get a run and stop button, with a log for each.
- **Quick search.** The magnifier in the dock or Alt+Space opens a search bar for apps, projects and small sums. It falls back to Ctrl+Space if Alt+Space is taken. A search bar can also stay on the desktop, switched on in Settings.
- **Game mode.** Nothing is ticked until you choose. It closes the apps you tick, pauses the wallpaper and shows how much memory came free. It closes windows the way the X button does, and leaves an app alone if its window stays open.
- **Dock folders made for you.** The first start can make Games, Code, Create, Social, Media and Tools and fill them with the apps you already have. Folders you made yourself are left alone.
- **Automatic sorting.** Newly installed apps get a shortcut in the folder that fits (Games, Code, Create, Social, Media, or Tools when unsure). It also repairs shortcuts that break when an app's update moves it.
- **Livelier sky.** With Waves: aurora, shooting stars, and waves that shift slightly with the mouse.
- **Its own right-click menu.** Right-click the empty desktop to change the background, music, widgets or layout. Hold Shift, or choose "Windows menu", for the normal one.
- **Clear taskbar.** A slider in Settings, off at first. Windows has no setting for this. On Windows 11 WaveDesk loads a small piece (`native/taskbar.dll`) into Windows Explorer. On Windows 10 it asks Windows directly instead, and loads nothing. It only changes the taskbar's background, and puts it back when WaveDesk closes. Some antivirus programs may ask about it, and a big Windows update could stop it working.
- **Dock extras.** Dots for open apps, a right-click menu, and dragging files or shortcuts onto a folder.
- **System details.** The system widget shows processor, graphics, memory, battery and disk use. In its options you choose which ones, and which graphics card or disk. Click it to see what is using the most memory.
- **Updates.** A window tells you when there is a new version, then downloads it from GitHub, checks its fingerprint and installs it with one click. Afterwards a list shows what's new. You can turn it off in Settings.
- **Settings window.** From the gear in the dock, the tray icon, or quick search.
- **Stays out of the way.** Drawing stops while windows hide the desktop (one maximised, or several side by side), while the PC is locked and while the screen is off. It runs at half speed on battery and after three minutes without mouse or keyboard use.

Measured on an i5-1135G7 laptop at 1366x768: about 95 MB of memory in Task Manager with the desktop showing, about 6% graphics use with Waves and up to 16% with the busier scenes, and 0% behind a full-screen window. On a PC without a working graphics card the picture slows down or stays still, so the PC stays fast. A video background uses about 100 MB more memory.

## Build

Nothing to install. It uses the C# compiler that comes with Windows.

1. Close WaveDesk if it's running.
2. Run `build.cmd`.
3. Run `WaveDesk.exe`.

`setup\make.cmd` builds both downloads into `dist`.

To add it to the Start menu, start it with Windows and have it come back if it ever stops, run `install.cmd`.

## Privacy and terms

The full [privacy policy](PRIVACY.md), [terms of use](TERMS.md) and [licence](LICENSE). WaveDesk is free to use but not open source: you can read the code, but not copy it, share the files or use parts of it elsewhere.

Videos, pictures and music you choose stay on your PC.

Your settings, tasks and widgets stay on your PC. What goes out, and for the widgets only if you use them:

- **Updates:** once a day WaveDesk asks GitHub for the newest version number. Nothing about you is sent, and you can turn it off.
- **Weather:** the city you type and its rounded position go to [Open-Meteo](https://open-meteo.com/).
- **YouTube:** the public channel page, video feed and thumbnails are read without signing in.
- **Instagram:** your access key is sent only to Meta's official API and never logged. A key you paste is saved encrypted for your Windows account; a key file is read where it is. The account is found from the key. Some keys aren't allowed to say, so the widget's edit window also has a box for the account number.

Choosing "Search Google" in quick search opens your browser.

## Make it yours

- **Dock order:** copy `dock.example.txt` to `dock.txt` and list your items, one name per line. Any other folder or shortcut on the desktop is added after them, up to 16.
- **Dock icons:** put a square PNG in `icons/dock/` with the same name as the folder or shortcut. Without one, the app's own icon goes on a rounded tile.
- **Colours and times of day:** the `Night`, `Dawn`, `Day`, `Dusk` and `KeyHour` lines in `WaveDesk.cs`. Preview any time with `WaveDesk.exe --hour 18`.
- **Scenes and glass:** the `shaders` folder. `common.hlsl` and `glass.hlsl` are shared, and every other file is one background. Run `build.cmd` again after any change. `WaveDesk.exe --scenes <folder> 1366 768 20` saves a picture of each.
- **Clear taskbar:** `native/taskbar.cpp`, built with `native/make.cmd` (needs [Zig](https://ziglang.org/), which includes a C++ compiler).
- **Music:** `music.py` makes the five tracks (needs Python with numpy and scipy, and ffmpeg).
- **Sorting rules:** the `Rules` list in `Sorter.cs`.
- **Bots:** WaveDesk looks for `bot.py` or `main.py` in the project. To set it yourself, or for a project outside the `Bots` folder, add a line to `bots.txt`: `Name | folder | bot.py`, plus `| online` if it also runs on a host, so it asks before starting a second copy.
- **Testing:** `--awake` keeps it drawing behind other windows, `--shot` makes the running copy save a picture of itself to `shot.png`, and `--menu` opens the dock menu.
- `icons.py` draws the included icons (needs Python with numpy and Pillow).

Right-click the tray icon to pause the animation, switch the dock off (your normal icons come back), or quit. Errors are written to `log.txt`.

## How it works

`WaveDesk.cs` holds the wallpaper, dock and hover panels. `Widgets.cs` is the widget board and its editor, `Faces.cs` draws each widget, and `Search.cs`, `GameMode.cs`, `Settings.cs`, `Sorter.cs`, `Bots.cs`, `Guide.cs` (guide, system details, text boxes and dates), `Todo.cs` (tasks and YouTube), `Insta.cs` and `Live.cs` (music, weather, open apps) hold the rest, `Back.cs` switches backgrounds and compresses videos, `Player.cs` plays video and music with Windows' own media engine, `Update.cs` finds and installs new versions, `Welcome.cs` is the background window and the first start, `Look.cs` holds the colours and the small drawings (`WaveDesk.exe --windows <folder>` saves a picture of every window), and the `shaders` folder draws the picture.

It places its window between the desktop icons and the wallpaper, the same layer that live wallpaper apps use. Hover detection asks Windows' accessibility interface which icon is under the mouse. This depends on how Explorer lays out the desktop, so a big Windows update could break it. Tested on Windows 11 26H2 with one screen, and against a stand-in for the older desktop layout that 23H2 and earlier use.
