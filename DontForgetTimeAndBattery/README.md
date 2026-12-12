# Don't Forget Time & Battery

[![Latest release](https://img.shields.io/github/v/release/stawan15/don-t-forget-time-and-battery?label=download)](https://github.com/stawan15/don-t-forget-time-and-battery/releases/latest)

A small [SMAPI](https://smapi.io/) mod for **Stardew Valley 1.6** that shows your **real-world clock** and your **laptop battery percentage** in the corner of the screen while you play. Never lose track of time (or forget to plug in) during "one more day".

![Don't Forget Time & Battery preview](../artwork/export/preview-1280x720.png)

**[⬇ Download the latest release](https://github.com/stawan15/don-t-forget-time-and-battery/releases/latest)** — unzip it into your `Mods` folder and start the game through SMAPI.

- Works on **Windows** and **macOS** (Linux is supported as a bonus).
- No Harmony patches, no save data, no multiplayer sync: it's purely a client-side HUD overlay.
- Optional [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) integration, plus a plain `config.json`.

## What it looks like

![HUD overlay close-up](../artwork/export/detail-overlay.png)

Press `F8` to toggle the overlay on/off — the battery icon fills green while charging and switches to red at low battery (`≤ 20%`):

![Toggle and low-battery state demo](../artwork/export/toggle.gif)

---

## Features

| Feature | Details |
| --- | --- |
| Real-life clock | 24-hour (`18:42`) or 12-hour (`6:42 PM`), optional seconds |
| Battery percentage | Read from Windows `GetSystemPowerStatus` / macOS `pmset` / Linux sysfs |
| Battery icon | Fills with the charge level; green while charging, red when low |
| Battery refresh | Background thread, default every 30 s, never stalls the game |
| Placement | Any corner, adjustable offset and scale |
| Toggle | `F8` by default (configurable) |
| Looks | Dark background box, text colour, opacity, shadow for readability |
| No battery? | On a desktop it shows `AC` (can be hidden) |

## Requirements

- Stardew Valley **1.6+**
- SMAPI **4.0+** (developed and tested against SMAPI 4.5.2)
- Windows 10/11, macOS 10.15+, or Linux

## Install

1. Install [SMAPI](https://smapi.io/) for your platform.
2. Download the **[latest release](https://github.com/stawan15/don-t-forget-time-and-battery/releases/latest)** and unzip it into your `Mods` folder.
3. Or build from source (see below); the build copies itself into the default `Mods` folder.
4. Launch the game **through SMAPI**.
5. Press `F8` in-game to show/hide the overlay. Edit `config.json` (or use Generic Mod Config Menu) to move it.

Default `Mods` locations if you install by hand:

- **Windows:** `%APPDATA%\StardewValley\Mods` *(or the game's `Mods` folder if you use that layout)*
- **macOS:** `~/Library/Application Support/Steam/steamapps/common/Stardew Valley/Contents/MacOS/Mods`

## Build from source

The project uses [Pathoschild.Stardew.ModBuildConfig](https://github.com/Pathoschild/SMAPI-ModBuildConfig), which finds the game install automatically on Windows, macOS and Linux and copies the built mod into the game's `Mods` folder.

```bash
cd DontForgetTimeAndBattery
dotnet build -c Release
```

Requirements:

- .NET SDK 6 or newer
- The game installed (Steam/GOG). If auto-detection fails, pass the path explicitly:

```bash
# Windows
dotnet build -c Release -p:GamePath="C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley"

# macOS
dotnet build -c Release -p:GamePath="$HOME/Library/Application Support/Steam/steamapps/common/Stardew Valley/Contents/MacOS"
```

The built `DontForgetTimeAndBattery.dll` and `manifest.json` are also in `bin/Release/net6.0/` if you want to package it for Nexus manually.

## Configuration

`config.json` is created next to the mod's DLL on first launch. All options are also editable in-game through Generic Mod Config Menu.

```jsonc
{
  "Enabled": true,
  "ToggleKey": "F8",

  "ShowTime": true,
  "Use24HourClock": true,
  "ShowSeconds": false,

  "ShowBattery": true,
  "ShowBatteryIcon": true,
  "ShowAcWhenNoBattery": true,

  "Position": "TopLeft",       // TopLeft, TopCenter, TopRight, BottomLeft, BottomCenter, BottomRight
  "OffsetX": 16,
  "OffsetY": 16,
  "Scale": 1.0,
  "BackgroundOpacity": 0.45,
  "TextColor": "#FFFFFF",

  "LowBatteryThreshold": 20,
  "BatteryRefreshSeconds": 30
}
```

### Suggested spots

- Keep the default `TopLeft` if you use UI Info Suite 2's top-right icons.
- `TopRight` + `OffsetY: 110` sits just under the vanilla date/clock box.

## How the battery value is read

| Platform | Source | Notes |
| --- | --- | --- |
| Windows | `GetSystemPowerStatus` (kernel32) | No WMI, no extra processes, instant. Returns `AC` on desktops. |
| macOS | `/usr/bin/pmset -g batt` | Falls back to `ioreg -rc AppleSmartBattery` if needed. |
| Linux | `/sys/class/power_supply/BAT*/capacity` | Also reads `AC*/online` for charging state. |

Reads happen on a background thread at most once per `BatteryRefreshSeconds`, so there's no frame hitch.

## Troubleshooting

**The overlay doesn't appear**
- Make sure you launched the game through SMAPI, and check the SMAPI console for errors.
- It only draws once you're in a save (not on the title screen). Press `F8` once to confirm it's enabled.

**Battery shows `AC` on a laptop**
- Some drivers don't report a battery when fully charged/plugged in. It should appear after unplugging.
- Check the SMAPI log for the line `Battery source: ...`.

**Battery is missing on macOS**
- The Steam version works normally. The Mac App Store version runs sandboxed and may block `pmset`; in that case only the clock will show.

**Text is too small/large**
- Adjust `Scale` (0.5–3.0) in `config.json` or GMCM.

## Project layout

```
DontForgetTimeAndBattery/
├─ DontForgetTimeAndBattery.csproj   # net6.0, auto-detect game path
├─ manifest.json
├─ ModEntry.cs                       # SMAPI events, toggle key, GMCM menu
├─ ModConfig.cs
├─ HudRenderer.cs                    # layout + drawing
├─ IGenericModConfigMenuApi.cs       # soft dependency interface
├─ Battery/
│  ├─ BatteryStatus.cs
│  ├─ IBatteryReader.cs
│  ├─ BatteryReaderFactory.cs
│  ├─ BatteryMonitor.cs              # background refresh + cache
│  ├─ WindowsBatteryReader.cs
│  ├─ MacBatteryReader.cs
│  └─ LinuxBatteryReader.cs
└─ README.md
```

## Notes

- This mod does not read or write save data and does not need to be installed by other players in multiplayer.
- The overlay is drawn with the game's existing HUD sprite batch during `Display.RenderedHud`, so it doesn't interfere with menus or events.
- Feel free to fork and tweak colours/placement; the code is deliberately dependency-free apart from SMAPI/MonoGame.

## Roadmap

Planned overlay themes and "more than numbers" helpers (analog clock, day/night icon,
segmented battery, bedtime countdown, break reminder) are described in
[`docs/OVERLAY-DESIGN.md`](docs/OVERLAY-DESIGN.md).

## Promo artwork

The mod needs no art assets — the clock, battery icon and dark panel are drawn entirely in code.
Finished GitHub/Nexus promo images live in [`artwork/export/`](../artwork/export/) (raw AI-generated
pixel-art backgrounds in [`artwork/source/`](../artwork/source/), with the HUD overlay and text
composited programmatically to match `HudRenderer.cs`). See [`artwork/PROMPTS.md`](../artwork/PROMPTS.md)
for the art brief and [`artwork/overlay-mock.html`](../artwork/overlay-mock.html) for the interactive HUD mock.

