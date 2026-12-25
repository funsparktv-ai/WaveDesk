# Set up WaveDesk

For Windows 10 and 11

**In short:** download `WaveDesk-Setup.exe`, run it, choose a background. No account and no administrator password needed.

## 1. Download

Get one of these from the [releases page](https://github.com/funsparktv-ai/WaveDesk/releases/latest):

- **WaveDesk-Setup.exe** is the normal choice. It installs WaveDesk, adds it to the Start menu, and can start it with Windows
- **WaveDesk-Standalone.zip** is for running it from a folder, without installing anything

## 2. Start it

**With the setup file:**

1. Open `WaveDesk-Setup.exe`
2. If Windows says it protected your PC, choose **More info**, then **Run anyway**. This appears because WaveDesk isn't signed with a paid certificate
3. Press **Install**. WaveDesk opens by itself

**With the zip:**

1. Right-click the zip and choose **Extract All**. Don't run it from inside the zip
2. Put the `WaveDesk` folder where it can stay, such as Documents. Your settings are saved inside it
3. Open `WaveDesk.exe` in that folder. If Windows warns you, choose **More info**, then **Run anyway**

## 3. Choose your look

First, pick a background. You can turn its music on here too. Then pick a set of widgets, such as Everyday, Study or Gaming, or start empty. Last come a few switches, and you can change them all later in Settings:

- **Glass dock** puts your folders in a bar at the bottom of the screen
- **Sort my apps into folders** makes Games, Code, Create, Social, Media and Tools on your desktop, with shortcuts to your apps. Folders you already have stay as they are
- **Clear taskbar** shows your background behind the Windows taskbar

While the dock is on, your normal desktop icons are hidden. They aren't deleted, and they come back when you quit WaveDesk.

## 4. The things you'll use most

After the first start, a short tour lets you try these for real. Take it again from **How it works** in Settings.

- **Dock:** point at a folder to see what's inside. Hold an icon and move it to rearrange
- **Search:** press Alt + Space, or Ctrl + Space if another app already uses that. Settings can also keep a search bar on the desktop
- **Move a widget:** drag it. To put widgets anywhere, turn on **Don't lock widgets to the grid** in Settings
- **Change a widget:** point at it, then press the gear in its corner
- **Ready-made widgets:** right-click the desktop and choose **Layouts**
- **Menu:** right-click an empty part of the desktop. Hold Shift for the normal Windows menu
- **Settings:** the gear at the end of the dock

## Update

WaveDesk looks for a new version once a day and shows a window when there is one. Press **Update now** and it downloads, installs and opens again by itself. Your settings stay, and a list shows what's new. This works for the setup file and the zip.

- **To check yourself:** right-click the WaveDesk icon by the clock and choose **Check for updates**
- **To turn it off:** switch off **Tell me about updates** in Settings
- **From version 1.0 or 1.0.1:** these don't have the update window yet. Download the newest file and run it once, or copy the new zip files over the old ones

## Remove

- **Setup file:** open Windows Settings, then Apps, Installed apps, WaveDesk, Uninstall
- **Zip:** turn off Start with Windows in WaveDesk's Settings if you turned it on, quit WaveDesk, then delete the folder. If Windows says `taskbar.dll` is in use, restart the PC and delete it then

## If something goes wrong

- **Windows blocks it and there is no Run anyway:** Smart App Control is on. It blocks apps that aren't signed, so WaveDesk can't run on that PC
- **My desktop icons are gone:** they're only hidden. Quit WaveDesk, or turn off Glass dock in Settings
- **The taskbar isn't clear:** move the Clear taskbar slider in Settings. If it says "Not on this PC", your version of Windows doesn't allow it
- **It isn't moving:** it pauses while windows cover the desktop. It also stays still if you paused it from the icon by the clock, or if the PC has no working graphics card or driver
- **Something else:** open an issue on [the project page](https://github.com/funsparktv-ai/WaveDesk/issues). Issues are public, so leave out private details
