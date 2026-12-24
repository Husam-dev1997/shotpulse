# ShotPulse – project log

ShotPulse is a small Windows app that makes a Logitech MX Master 4 buzz when you fire in Counter-Strike 2, with
strength by weapon class. It reads CS2's official Game State Integration (GSI) feed on localhost and calls the
Windows 11 haptics API. It reads no game memory and gives no competitive advantage. It is a public, MIT-licensed
repo with a per-user installer and a portable zip, built by GitHub Actions.

## Architecture

- **Input:** CS2 GSI config `gamestate_integration_haptics.cfg` (installed into CS2's cfg folder by
  `install-config.ps1` or the installer) makes CS2 POST JSON to `127.0.0.1:3000`.
- **Shot detection:** a drop in the active weapon's `ammo_clip` counts as a shot; taking damage gives a lighter pulse
  (`--no-hurt` disables it).
- **Output:** `Windows.Devices.Haptics` (`InputHapticsManager` / `TrySendHapticWaveform`), target
  `net10.0-windows10.0.26100.0`. Windows only delivers haptics to an app with an on-screen window, so the app keeps a
  small always-on-top window or badge.
- **Strength:** `Strength(type, weapon)` in `Program.cs`: pistols 60 %, Deagle/R8 100 %, SMGs 80 %, rifles 95 %,
  machine guns 100 %, shotguns and AWP/auto-snipers 100 % x2.
- **Pulse queue:** pulses are queued, paced to about 15 per second, and retried if Windows refuses one.
- **Settings:** run in background (badge), start with Windows, quit when CS2 closes, damage pulses, Steam launch
  option `"path\ShotPulse.exe" %command%`; saved in `%APPDATA%\ShotPulse\settings.json`.
- **Packaging:** framework-dependent single-file `ShotPulse.exe` (~28 MB; needs the .NET 10 Desktop Runtime),
  Inno Setup per-user installer (`installer/ShotPulse.iss`, `PrivilegesRequired=lowest`, installs to
  `{localappdata}\Programs\ShotPulse`), `.github/workflows/release.yml` builds the installer and portable zip on tags.

## Timeline

- 2026-12-08 `8aacf69` First working CS2 haptics bridge for the MX Master 4; confirmed in game.
- 2026-12-08 `f074411` (v0.1.0) Open-source kit: license, docs, issue templates, config installer, release workflow.
  Repo renamed from `cs2-haptics` to `shotpulse` and made public (`376e7dc`).
- 2026-12-08 `826c3b1`, `a470dc9` FUNDING.yml and GitHub Sponsors link.
- 2026-12-08 `3f4faab` (v0.1.1) Stronger per-weapon haptics and a pulse rate limiter.
- 2026-12-08 `3c48124` Queue and retry pulses so no shot is dropped; one pulse per bullet.
- 2026-12-08 `105b6bf` Settings window, always-on-top badge background mode, Steam launch option, start with Windows.
- 2026-12-08 `21f12ae` (v0.1.2) Per-user Inno Setup installer, `ShotPulse.exe`, release builds installer + portable zip.
- 2026-12-10 `08c46a6`, `f442be6`, `6b4db56` (v0.1.3) App closes properly (X quits, Quit button and menus);
  installer closes a running app itself; taskkill path fix.

## Problems and resolutions

### Haptics call returned false in early tests
- Symptom: `TrySendHapticWaveform` returned `false` from a console app and a focused test window.
- Cause: the API routes to the device behind the thread's input focus and needs a window that handles mouse input;
  the first tests had no real mouse movement.
- Fix: a visible window that handles mouse input; user confirmed pulses with a test window.
- Status: resolved. Pulses can still fail while the mouse is idle (rare in game, since you are clicking).

### Windows SDK target not recognised
- Symptom: the `net10.0-windows10.0.28000.0` target did not build.
- Fix: target `net10.0-windows10.0.26100.0` with the newer SDK package; waveforms are `ushort` constants, not an enum.
- Status: resolved.

### Status window looked frozen
- Symptom: user thought the app froze mid-game.
- Cause: the window only updates when a GSI event arrives.
- Status: not a bug; no CS2 restart needed if the config was installed before launch.

### Haptics too weak after per-weapon scaling
- Symptom: after per-weapon strengths, pulses felt weaker (pistols 30 %, rifles 70 %).
- Fix: raised strengths and added a pulse rate limiter (~15/s) to protect the mouse motor (v0.1.1).
- Status: resolved.

### Shots dropped during sprays
- Symptom: not every shot produced a pulse.
- Fix: pulse queue with pacing and retry of refused pulses; one pulse per bullet (`3c48124`). Windows can still refuse
  some pulses, so zero failures is not guaranteed.
- Status: resolved.

### Haptics stop when the window is hidden or covered
- Symptom: pulses stopped after minimising/returning to the game; a hidden tray-only mode delivered nothing.
- Cause: Windows only delivers haptics to an app with an on-screen window; the rewrite had dropped always-on-top, so CS2
  covered it. Tests: visible window 21/24 delivered, hidden or anchor windows 0.
- Fix: always-on-top restored; "background mode" is a tiny always-on-top badge, not a hidden window (`105b6bf`).
  Needs windowed or borderless CS2, not exclusive fullscreen.
- Status: resolved; documented as a known limitation.

### Self-contained build too large
- Symptom: self-contained single-file build was 144 MB.
- Fix: framework-dependent single file (~28 MB) that needs the .NET 10 Desktop Runtime; the installer is ~37-39 MB.
- Status: resolved (decision).

### Uninstaller deletes saved settings
- Symptom: uninstalling removed `%APPDATA%\ShotPulse` settings.
- Cause: intended clean uninstall in `ShotPulse.iss`.
- Status: by design, documented in the README.

### App did not close; installer blocked by running app
- Symptom: the installed exe opened but did not close; in badge mode the only exit was a tray icon Windows 11 often
  hides; the installer refused to continue while the app ran.
- Cause: in normal mode X removed the tray icon but never quit, leaving a hidden process.
- Fix: X quits (in background mode X on the expanded window shrinks it to the badge first), Quit button and
  right-click menus; installer runs `taskkill` on ShotPulse.exe / Cs2Haptics.exe before install, upgrade and uninstall
  (`08c46a6`). An edit had turned `\t` into a tab in the taskkill path; fixed in `f442be6`. Released as v0.1.3.
- Status: resolved; install, upgrade-while-running and uninstall-while-running tested.

## Decisions

- Use only Valve's GSI and Microsoft's haptics API: no memory reading, no automation, no competitive advantage.
- Per-user installer without admin rights; not code-signed (SmartScreen warning documented).
- Framework-dependent build to keep the download small.
- Name "ShotPulse" chosen after checking there was no conflicting project; repo published publicly with GitHub Sponsors.
- Strength per weapon class rather than per gun.

## Open tasks

- [ ] Per-gun waveform patterns (listed as an idea in the README).
- [ ] Short demo videos for the launch (user deferred).
- [ ] Test with other haptic mice (only the MX Master 4 is tested).
- [ ] Consider code signing to avoid the SmartScreen warning.

## Operational notes / runbook

- Build: `dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true`.
- Release: bump the version, push a `vX.Y.Z` tag; `release.yml` builds `ShotPulse-Setup-X.Y.Z.exe` and the portable zip
  and attaches them. The workflow can be run manually without a release to test the installer first.
- The CS2 GSI config must be in CS2's cfg folder before CS2 starts; restart CS2 once after installing it.
- Run CS2 in windowed or borderless mode; keep the ShotPulse window or badge on screen.
