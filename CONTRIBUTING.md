# Contributing

Thanks for helping! This is a small hobby project, so keep it simple.

## Ground rules
- **No competitive advantage.** PRs that add aim assist, recoil compensation, automation, wallhack-style info, or anything that reads/modifies game memory will be closed. ShotPulse stays an immersion tool using only Game State Integration.
- Be kind. See the [Code of Conduct](https://www.contributor-covenant.org/version/2/1/code_of_conduct/).

## Good first contributions
- Testing on other haptic mice/trackpads and reporting results
- Tuning per-weapon strength (`Strength` in `Program.cs`)
- Other events (kills, bomb planted, flashbangs) with sensible, subtle feedback
- Docs and translations

## Workflow
1. Open an issue first for anything bigger than a small fix.
2. Fork, branch, `dotnet build` (needs .NET 10 SDK, Windows 11).
3. Keep changes small and focused; describe what you felt/tested on which mouse.
4. Open a PR. Don't commit `bin/` or `obj/`.
