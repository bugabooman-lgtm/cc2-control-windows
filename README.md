# CC2 Control (Windows)

A Windows app for the Elegoo Centauri Carbon 2 Community Firmware's web control center
(`http://<printer-ip>:8081`). It's the Windows port of
[cc2-control-android](https://github.com/bugabooman-lgtm/cc2-control-android) and uses the
Edge WebView2 engine that ships with Windows 11.

## Compatibility

Built against **CC2 Community Firmware 4.4.4** with **Control Center 1.2.29**; the Android
version is also confirmed on **Control Center 1.2.30**.

The app just shows whatever page the printer serves, so firmware and Control Center updates
normally work without an app update. The parts that depend on how the page behaves today:

- Control Center on port **8081** (changeable in settings)
- Camera and snapshot pop-outs opening through `window.open`
- Exports downloading through `blob:`/`data:` links

## Install

Open the latest release on this repo, download `CC2-Control.exe`, and put it somewhere
permanent (for example `Documents\CC2 Control`). Run it, then right-click its taskbar icon →
**Pin to taskbar** if you like.

The .exe isn't code-signed, so the first time Windows SmartScreen may say it "protected your PC":
click **More info → Run anyway**.

To update, download the new `CC2-Control.exe` and replace the old one. Settings and the LAN
code live in `%LOCALAPPDATA%\CC2Control`, so they carry over.

## Features

- Loads the printer's control page in its own window.
- Version number shown in the title bar (and in settings) The LAN code is remembered once you
  verify it, the same as in a browser.
- Printer address setting (IP or IP:port; port defaults to 8081)
- Keep screen awake, full screen (**F11**), always-on-top, and a settings button that can be
  hidden. If you hide it, press **Ctrl+,** or right-click the title bar → **CC2 Control settings**.
- Remembers window size and position
- File uploads from the Files tab use the normal Windows file picker
- Live camera and snapshot pop-outs open in their own window (**Esc** closes, **F11** full screen)
- Exports and downloads save straight to `Downloads\CC2`; click the notice to show the file
- Offline screen that retries every 10 seconds
- Links that leave the printer (GitHub, etc.) open in your normal browser
- **Ctrl+Home** back to the printer's home page, **F5** reload, **Ctrl + mouse wheel** zoom
- **F12** opens developer tools for troubleshooting

## Build

GitHub Actions builds on every push to `main` and publishes a release with `CC2-Control.exe`
(self-contained, no .NET install needed).

To build locally with the .NET 8 SDK:
`dotnet publish CC2Control.csproj -c Release -o publish`
