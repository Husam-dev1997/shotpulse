# Website copy

Host as one static page plus an About section on GitHub Pages when you're ready. This is the copy.

## Hero
**ShotPulse**
Feel your shots. Weapon-aware haptic feedback for Counter-Strike 2 on the Logitech MX Master 4.
[Download] [View on GitHub]
*Free. Open source. Immersion only: no cheats, no advantage.*

## Features
- **Weapon-aware**: a light tap for pistols, a thump for rifles, a double hit for AWPs and shotguns.
- **Hit feedback**: a gentler pulse when you take damage (optional).
- **Fair play by design**: no aim assist, no recoil control, no automation. Uses only Valve's official Game State Integration.
- **Private**: runs on your PC, listens on localhost only, no telemetry, no accounts.
- **Tweakable**: strengths live in one small function; open source under MIT.

## Download
**Installer (recommended):** `ShotPulse-Setup.exe` from the latest release. Installs for your user only (no admin), nothing else needed. Windows may show an "unknown publisher" warning because it isn't code-signed; click More info > Run anyway.
**Portable:** zip + `install-config.ps1` (needs the .NET 10 Desktop Runtime).
Needs Windows 11 (March 2026+ update) and an MX Master 4 with current firmware.
Uninstall: Settings > Apps > ShotPulse (the installer also removes the CS2 config it added).

## FAQ
**Is this a cheat? Will I get VAC banned?**
It gives no advantage and doesn't touch game memory or files apart from one config. It uses Valve's documented Game State Integration. Nothing can be guaranteed, so use it at your own risk and check league rules for organised play.

**Does it work with other mice?**
Only the MX Master 4 is tested. Other Windows haptic devices might work; reports welcome.

**Why does it need a window?**
Windows only delivers haptics to apps with a window.

**Sometimes there's no buzz when the mouse is still.**
Pulses can fail while the mouse is idle. Shooting means clicking, so it rarely matters.

**Do I need Logi Options+?**
Only to update the mouse firmware. ShotPulse uses Windows' haptics, not a Logitech SDK.

**Does it send my data anywhere?**
No. It only listens on 127.0.0.1.

**Can I change the strength?**
Yes: edit the `Strength` function and rebuild, or request a settings file in Issues.

**Is it free?**
Yes. An optional sponsor link exists if you want to say thanks.

## About
ShotPulse is a side project by one developer who wanted CS2 to feel better on a haptic mouse. It's open source (MIT), made for fun, and improved by whoever wants to help. It is unofficial and not affiliated with Valve or Logitech.

Footer: use the disclaimer from `docs/LEGAL.md`.
