# AudioSwitch

A small tray tool for Windows 11 that switches your audio output with one click.

Windows lists every output it knows about, including the ones you never use. AudioSwitch shows only the devices you picked, as big buttons, and lets you move single apps between them.

![AudioSwitch flyout with a headset and a speaker button](docs/screenshot.png)

## Features

- One button per output device. Click it and it becomes the Windows default.
- Every app that plays audio sits under the device it is using.
- Drag an app onto another device to route just that app there.
- Click an app for its lock, mute and volume controls.
  - Locked (the default after dragging): the app stays on its device when you switch.
  - Unlocked: the app follows along the next time you press a device button.
- Add devices with the plus button, remove them with the bin below it.
- The active device uses your Windows accent color, and the tray icon shows which kind of device is active.
- German, English, French, Italian and Spanish. Pick the language in the installer or later in the tray menu.
- A 50 KB exe that does nothing while the flyout is closed.

## Install

Download `AudioSwitch-Setup.exe` from the [latest release](../../releases/latest) and run it. It installs for the current user into `%LOCALAPPDATA%\Programs\AudioSwitch`, needs no admin rights, and can add itself to autostart. Uninstall it from Windows Settings under Installed apps.

For a portable copy, download `AudioSwitch.exe` and run it from any folder. It keeps its settings in `AudioSwitch.cfg` next to the exe.

The files are not code-signed, so Windows SmartScreen may ask for confirmation on first start.

## Use

- Left-click the tray icon to open the flyout, click outside or press Esc to close it.
- Right-click the tray icon for autostart, language and exit.
- To rename a button, edit the label after the tab in `AudioSwitch.cfg` and restart.

## Requirements

Windows 11 (Windows 10 21H2 or later should work too) and the .NET Framework 4.8 that ships with Windows.

## How it works

Device and session handling uses the Core Audio API. Setting the default device and routing single apps go through `IPolicyConfig` and `IAudioPolicyConfigFactory`, which are the interfaces the Windows volume mixer uses. Microsoft does not document them, so a future Windows update could break those two features.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows, so no SDK is needed, and writes both exes to `dist\`.

`tools\make-icon.ps1` regenerates `res\app.ico`.

## License

[MIT](LICENSE)
