# ShotPulse

**Feel your shots.** Weapon-aware haptic feedback for Counter-Strike 2 on the Logitech MX Master 4.

ShotPulse makes your mouse buzz when you fire: a light tap for a pistol, a solid thump for a rifle, a double hit for an AWP or shotgun. It is purely for immersion. It reads no game memory, changes no game files beyond one config, and gives **no competitive advantage** (no aim assist, no recoil control, no automation, no information you don't already have).

> Unofficial fan project. Not affiliated with or endorsed by Valve or Logitech. See [Legal](docs/LEGAL.md).

## Requirements
- Windows 11 with the March 2026 (or later) update
- Logitech MX Master 4 with current firmware (update via Logi Options+)
- Counter-Strike 2 on Steam

Window-snap haptics should already work on your mouse. If they don't, ShotPulse won't either.

## Install
**Easiest (installer, no admin needed):**
1. Download `ShotPulse-Setup-x.y.z.exe` from [Releases](../../releases) and run it. It installs for your user only, needs nothing else installed, and can set up the CS2 config and start-with-Windows for you.
2. Windows SmartScreen may say "unknown publisher" because the installer is not code-signed (it is a free hobby project). Click **More info > Run anyway**, or build it yourself from source.
3. Start ShotPulse (it can also start by itself, see Settings) and play CS2. If CS2 was open during install, restart it once.

**Portable:** download `ShotPulse-vx.y.z-portable.zip`, extract it, run `install-config.ps1` once, restart CS2, run `ShotPulse.exe`. Needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## How it works
CS2's official [Game State Integration](https://developer.valvesoftware.com/wiki/Counter-Strike:_Global_Offensive_Game_State_Integration) sends JSON to `127.0.0.1:3000`. A drop in your active weapon's `ammo_clip` is treated as a shot and sent to the Windows 11 haptics API (`Windows.Devices.Haptics`). Everything stays on your PC.

| Weapon class | Strength | Pulses |
|---|---|---|
| Pistols | 60% | 1 |
| Deagle / R8 | 100% | 1 |
| SMGs | 80% | 1 |
| Rifles | 95% | 1 |
| Machine guns | 100% | 1 |
| Shotguns | 100% | 2 |
| AWP / auto-snipers | 100% | 2 |

Pulses are queued and paced to about 15 per second (so a full-auto spray never hammers the motor and no shot is dropped), and retried if Windows refuses one. Taking damage gives a lighter pulse (`--no-hurt` to disable). Tweak values in the `Strength` function in `Program.cs`.

## Settings
Click the badge (or open the window) for: run in background (badge), start with Windows, quit when CS2 closes, damage pulses, and a copy-paste Steam launch option (`"path\ShotPulse.exe" %command%`) that starts ShotPulse with CS2 and closes it when the game exits. To quit: the **Quit ShotPulse** button, right-click the badge or window, or the tray icon. The X button quits too (in background mode the X on the expanded window shrinks it to the badge first). Settings are saved in `%APPDATA%\ShotPulse\settings.json`.

## Known limitations
- MX Master 4 only (the API is device-agnostic, but this is the only mouse tested).
- Pulses can fail while the mouse is idle; you're clicking when you shoot, so this rarely matters.
- Windows only delivers haptics to an app with a window that is on screen, so ShotPulse can't run fully hidden. "Run in background" shrinks it to a tiny always-on-top badge. It needs windowed or borderless-fullscreen CS2 (not exclusive fullscreen).
- Strength is per weapon class, not per individual gun; distinct waveform patterns per gun are an idea, not a feature.

## Build
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
# installer: needs Inno Setup 6, see .github/workflows/release.yml
```

## Contributing / support
See [CONTRIBUTING.md](CONTRIBUTING.md). Bugs and ideas welcome via Issues. If you enjoy it and want to chip in, you can [sponsor the project on GitHub](https://github.com/sponsors/Husam-dev1997); it is free either way. MIT licensed.

---
*ShotPulse is an unofficial fan project, not affiliated with, endorsed by, or sponsored by Valve Corporation or Logitech. Counter-Strike, CS2, Steam, Logitech and MX Master are trademarks of their respective owners. It uses only Valve's Game State Integration and Microsoft's Windows haptics API, gives no competitive advantage, and is provided "as is" without warranty. Use at your own risk and check the rules of any league or server you play on.*
