# AudioSwitcher

A lightweight, native Windows 10/11 system tray app that lets you **switch audio output devices with a single click** and **adjust volume by scrolling the mouse wheel** over the tray icon.

## Features
- **1-click left click** on the tray icon: instantly cycles to the next active audio output device (updates Console, Multimedia, and Communications default endpoints together).
- **Mouse wheel over the tray icon**: raises or lowers system volume in 2% steps (automatically unmutes when scrolling up).
- **Middle click** on the tray icon: toggles Mute.
- **Right-click menu**:
  - Pick any playback device directly.
  - Choose which devices are included in the 1-click cycle (*Devices in 1-click cycle*) — handy to skip unused HDMI monitors or virtual cables.
  - Toggle the floating OSD popup.
  - Toggle **Start with Windows**.
  - Switch UI language or keep it on **Auto (Windows)**.
- **Dynamic icon**: automatically switches between **speakers** (emerald) and **headphones** (sky blue) and adapts to Windows light/dark taskbar themes.
- **Minimal floating OSD**: sleek non-intrusive popup near the clock showing the active output or volume bar without stealing focus.
- **Multilingual (auto-detected)**: **English**, **Español**, **Français**, **Deutsch**, **Português**, and **Italiano**.
- **Zero external dependencies**: pure C# (.NET 8) using native Windows `Core Audio` and `Raw Input` APIs.

## Download & Install
1. Go to [**Releases**](../../releases/latest) and download `AudioSwitcher-v1.1.0.zip`.
2. Extract it anywhere (for example `Documents\AudioSwitcher`).
3. Run `AudioSwitcher.exe` *(requires [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) on Windows)*.
4. **Windows 11 tip:** open the system tray overflow (`^`) near the clock and **drag the AudioSwitcher icon** onto the taskbar so it's always visible for 1-click switching.

## Build from Source
Requires [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0):

```powershell
git clone https://github.com/bverger/AudioSwitcher.git
cd AudioSwitcher
dotnet publish -c Release -p:DebugType=None -p:DebugSymbols=false -o publish
```

You can also inspect detected playback devices and current volume from the terminal:
```powershell
.\publish\AudioSwitcher.exe --list
```

## License
[MIT](LICENSE)
