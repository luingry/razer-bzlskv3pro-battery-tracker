<p align="center">
  <img src="assets/logo.png" alt="Basilisk Battery logo" width="112" height="112" />
</p>

<h1 align="center">Basilisk Battery</h1>

<p align="center">
  <strong>Your Razer Basilisk battery, next to the clock.</strong><br />
  The percentage of the V3 Pro and V3 Pro 35K always in sight, without Synapse.
</p>

<p align="center">
  <a href="https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest"><img src="https://img.shields.io/github/v/release/luingry/razer-bzlskv3pro-battery-tracker?style=flat-square&label=release&color=44D62C" alt="Latest release" /></a>
  <img src="https://img.shields.io/badge/SwissTechKnife-module-E8743C?style=flat-square" alt="Also a SwissTechKnife module" />
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows 10 | 11" />
  <img src="https://img.shields.io/badge/C%2B%2B-Win32-00599C?style=flat-square" alt="C++ and Win32" />
  <img src="https://img.shields.io/badge/language-Portugu%C3%AAs-555?style=flat-square" alt="Interface in Portuguese" />
  <img src="https://img.shields.io/badge/license-MIT-555?style=flat-square" alt="MIT license" />
</p>

<p align="center">
  <a href="https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest"><b>⬇ Download for Windows</b></a>
  &nbsp;·&nbsp;
  <a href="#how-it-works">How it works</a>
  &nbsp;·&nbsp;
  <a href="#swisstechknife-module">SwissTechKnife module</a>
  &nbsp;·&nbsp;
  <a href="#for-developers">For developers</a>
  &nbsp;·&nbsp;
  <a href="README.pt-BR.md">Leia em português</a>
</p>

<p align="center">
  <img src="docs/images/icons.png" alt="The Basilisk Battery icons: gray without a reading, red below 25%, yellow from 25% to 49%, green from 50%, with a bolt while charging and a check at 100%" width="720" />
</p>

## Why

A wireless mouse always tells you its battery is dead at the worst moment. And to see how much is left, you would have to keep Synapse open.

Basilisk Battery does just that one thing, and does it well: an icon with the number, in the notification area.

- **One glance is enough.** The icon is the percentage itself, with a color for each level.
- **No Synapse.** It reads the battery straight from the mouse and changes none of its settings.
- **Very light.** A small native program, with nothing extra to install.
- **Private.** It never goes online.

## Getting started

1. Download `BasiliskBattery-Setup-<version>.exe` from the [latest release](https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest) and install it. No administrator rights needed.
2. Look for the icon next to the clock. If Windows hides it, open the `^` arrow and drag it to the taskbar.
3. Click the icon and turn on **Iniciar com o Windows** (start with Windows) to have it every day.

Prefer not to install? The same page has the portable version, `BasiliskBattery-<version>.exe`.

The files have no digital signature, so Windows may show a warning: choose **More info** → **Run anyway**.

## How it works

| Icon | What it means |
|---|---|
| **Green** | 50% to 100% |
| **Yellow** | 25% to 49% |
| **Red** | Below 25% |
| **Check** | 100% |
| **Bolt** | Charging |
| **Gray with `?`** | Mouse off, disconnected or not answering |

| You want to… | Do this |
|---|---|
| See the details | Point at the icon |
| Refresh now, see the version or quit | Click the icon and choose from the menu |

The battery is read every 30 seconds, and whenever the mouse connects or the PC wakes up.

## SwissTechKnife module

Basilisk Battery is also a module of [SwissTechKnife](https://github.com/luingry/SwissTechKnife), the app that brings small Windows tools together. Open SwissTechKnife → **Modules** → **Basilisk Battery** → **Install**.

Besides the percentage on the icon, the module's page shows whether the mouse is charging and since when the battery has been at the same level. The module speaks English and Portuguese, following SwissTechKnife.

The module does not depend on this app. If you use the module, quit the app and turn off its **Iniciar com o Windows**, so you don't end up with two icons.

## Supported mice

| Mouse | USB cable | 2.4 GHz wireless receiver |
|---|---|---|
| Basilisk V3 Pro | `1532:00AA` | `1532:00AB` |
| Basilisk V3 Pro 35K | `1532:00CC` | `1532:00CD` |

The V3 Pro 35K over wireless was tested on a real mouse. The other connections are implemented but not yet confirmed on real hardware. If you have one of them, [tell us how it went](https://github.com/luingry/razer-bzlskv3pro-battery-tracker/issues).

Bluetooth and the Mouse Dock Pro are not supported.

## Requirements

Windows 10 or 11 (64-bit). The module needs SwissTechKnife 0.7.0 or newer.

## For developers

The app is C++17 on native Windows APIs, with no dependencies. The module is C#/WPF and lives in `module/`.

```powershell
./scripts/build.ps1 -Installer                                       # Visual Studio x64 Developer PowerShell + Inno Setup 6
./scripts/build.ps1 -Toolchain D:\Tools\w64devkit\bin -Installer     # alternative, with w64devkit
./scripts/pack-module.ps1                                            # SwissTechKnife module tests and package
./build/BasiliskBattery.exe --diagnose artifacts/battery.json        # one reading of the mouse, without staying open
./build/BasiliskBattery.exe --export-icons artifacts/icons           # exports the icons
```

The build tests the protocol and the thresholds, checks the version and writes the installer and its checksum to `artifacts/`. Pushing an unpublished `VERSION` to `main` creates the release; only the 3 most recent ones stay on GitHub.

- [Specification](docs/SPEC.md), [validation of the first version](docs/VALIDATION.md) and [project rules](AGENTS.md)
- Known problems and their fixes: [ERRORS.md](ERRORS.md)
- [w64devkit](https://github.com/skeeto/w64devkit), the alternative compiler

## Credits

The identifiers and the report format were checked against [OpenRazer](https://github.com/openrazer/openrazer/blob/master/driver/razermouse_driver.c), and the behavior of HID on Windows against [HIDAPI](https://github.com/libusb/hidapi/blob/master/windows/hid.c). None of their code was included. The logo was generated with ChatGPT ([details](docs/ASSETS.md)).

An independent project, not affiliated with Razer.

## License

[MIT](LICENSE) © luingry
