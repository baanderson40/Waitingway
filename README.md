# Waitingway

<img src="images/icon.png" alt="Waitingway icon" width="96" align="right">

Because something is always almost ready.

[![Latest version](https://img.shields.io/github/v/release/baanderson40/Waitingway?style=for-the-badge&label=Latest%20version&color=8F46C8)](https://github.com/baanderson40/Waitingway/releases/latest)
[![Total downloads](https://img.shields.io/github/downloads/baanderson40/Waitingway/total?style=for-the-badge&label=Total%20downloads&color=8F46C8)](https://github.com/baanderson40/Waitingway/releases)
[![Last release](https://img.shields.io/github/release-date/baanderson40/Waitingway?style=for-the-badge&label=Last%20release&color=8F46C8)](https://github.com/baanderson40/Waitingway/releases/latest)

Waitingway displays useful FFXIV timers in the server info bar.

## Features

- **Ocean Fishing:** registration opens every even UTC hour and lasts 15 minutes. The timer uses the exact half-open interval `[HH:00:00, HH:15:00)`. Tooltip times are converted to your computer's local time zone.
- **Deployables:** tracks all AutoRetainer-known airships and submersibles with a return timestamp. Ready vessels are shown first, otherwise the next return countdown.
- **Retainer ventures:** tracks every active venture reported by AutoRetainer.
- **Custom timers:** daily timers using local computer time or Eorzea time (an Eorzea day lasts 70 real-world minutes). The Custom Timers entry shows the nearest enabled timer and shows `Now` for one real minute at its target.
- **Notifications:** custom timer completion can print to chat, show a Dalamud toast, and/or open a dismissible popup window. Each option is enabled independently, and each fires once per timer occurrence.

## Installation

1. In game, open `/xlsettings` → **Experimental**.
2. Under **Custom Plugin Repositories**, add:

   ```
   https://raw.githubusercontent.com/baanderson40/dalamud_plugins/main/repo.json
   ```

3. Save, then install **Waitingway** from `/xlplugins`.

## Requirements

- [AutoRetainer](https://github.com/PunishXIV/AutoRetainer) is optional. It is read through IPC for the deployables and retainer entries, which hide when AutoRetainer is unavailable or has no matching data.

## Usage

| Command | Description |
|---|---|
| `/waitingway` | Open settings. |
| `/waitingway toggle` | Toggle the Ocean Fishing entry. |
| `/waitingway toggle deployables` | Toggle the deployables entry. |
| `/waitingway toggle retainers` | Toggle the retainer ventures entry. |

Clicking a server bar entry also opens settings.

## Configuration

Settings control which entries are shown, compact server bar text, custom timers (name, `H:mm`/`HH:mm` time, Local or Eorzea clock, enabled), and the completion notification options.

## Building from source

See the [build guide](https://github.com/baanderson40/dalamud_plugins/blob/main/BUILDING.md).

```powershell
dotnet build .\Waitingway\Waitingway.csproj -c Release -p:Platform=x64
dotnet run --project .\Waitingway.Tests\Waitingway.Tests.csproj
```

## Support

Report issues on [GitHub Issues](https://github.com/baanderson40/Waitingway/issues).

This plugin is independent and is not affiliated with any Discord server, including [Puni.sh](https://discord.com/channels/1001823907193552978/1001831016773730314), [Combat Reborn](https://discord.com/channels/1064448004498653245/1246635621506617375), and [XIVLauncher & Dalamud](https://discord.com/channels/581875019861328007/585958820061249537).

Please don’t ask questions about this plugin or request support on Discord. Use [GitHub Issues](https://github.com/baanderson40/Waitingway/issues) instead.

## License

AGPL-3.0-or-later. See [LICENSE.md](LICENSE.md).
