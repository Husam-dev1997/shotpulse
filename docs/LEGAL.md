# Legal and safety notes

*Not legal advice; a plain-language checklist from a developer's point of view.*

## Valve / VAC
- ShotPulse uses **Game State Integration (GSI)**, a feature Valve documents and ships for third parties (overlays, lighting, stream tools). The only change to your game folder is one `.cfg` file in `csgo/cfg`.
- It does **not** read or write game memory, inject DLLs, hook the process, or modify game files. VAC targets those techniques.
- GSI exposes only data the game already gives your own client about your own player.
- No tool can honestly promise "VAC-proof". Say: "uses only officially supported GSI; no known issues; use at your own risk".
- Third-party leagues and anti-cheat (FACEIT, ESL, tournaments) have their own rules, and this project has not verified them. Tell users to check before using it in organised play.
- Keep it fair-play: haptics only, no information or automation advantage. State that in the README and enforce it in CONTRIBUTING.

## Logitech
- ShotPulse uses **Microsoft's Windows haptics API**, not a Logitech SDK, so it needs no Logitech licence or agreement.
- Don't use Logitech logos, product photos or branding. Say "works with the MX Master 4" in plain text only.
- Don't advise flashing firmware or touching Logi software internals.

## Trademarks
Counter-Strike, CS2, Valve, Steam, Logitech, MX Master and Windows belong to their owners. Use them only to say what the tool is compatible with, in plain text, never in the project name, logo or domain.

## Recommended disclaimer (README / website footer)
> ShotPulse is an unofficial fan project. It is not affiliated with, endorsed by, or sponsored by Valve Corporation or Logitech. Counter-Strike, CS2, Steam, Logitech and MX Master are trademarks of their respective owners. ShotPulse uses only Valve's Game State Integration and Microsoft's Windows haptics API, gives no competitive advantage, and is provided "as is" without warranty. Use at your own risk, and check the rules of any league or server you play on.

## Other housekeeping
- Licence: **MIT** (simple, permissive, standard for small utilities).
- Privacy: it only listens on `127.0.0.1` and sends nothing anywhere. Say so.
- Donations: GitHub Sponsors or Ko-fi are fine. Keep it an optional thank-you, never a paywall, and don't gate features.
