# CS2 Haptics

Makes shots in Counter-Strike 2 vibrate a Logitech MX Master 4 (haptic mouse).

## How it works
- CS2's official Game State Integration (VAC-safe) POSTs JSON to `http://127.0.0.1:3000/`.
- A drop in the active weapon's `ammo_clip` = a shot -> haptic pulse via the Windows 11 haptics API
  (`Windows.Devices.Haptics.InputHapticsManager`). Strength scales with weapon type (see `Strength` in `Program.cs`).
- Taking damage sends a lighter pulse (`--no-hurt` disables it).
- The haptics API only works from a thread with a window, so the app shows a small status window. Keep it open.

## Requirements
Windows 11 with the March 2026+ update, MX Master 4 with current firmware (Logi Options+), .NET 10 SDK.

## Setup
1. Copy `gamestate_integration_haptics.cfg` to `<Steam>\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg\`.
2. Restart CS2 (it reads GSI configs at launch).
3. `dotnet run` in this folder, then play.

Pulses can fail while the mouse is idle; shooting means you're clicking, so this is not noticeable in-game.
