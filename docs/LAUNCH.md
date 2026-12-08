# Launch and growth plan

Goal: a small, trusted enthusiast tool, not a business. Under-promise and let people try it.

## Before you publish (1-2 evenings)
- [ ] Pick the name (see NAMES.md) and rename the repo.
- [ ] Record a 20-second clip: shots in game with a visible cue of the buzz (screen recording plus a phone shot of the mouse, or the status window counter). This is your best marketing.
- [ ] Ask one or two friends with an MX Master 4 to test a clean install from the zip. Fix what breaks.
- [ ] Add a repo description, topics (`counter-strike-2`, `haptics`, `logitech`, `mx-master-4`, `game-state-integration`, `windows`), and a screenshot.
- [ ] Turn on Discussions. Add Sponsors or Ko-fi only if you want (optional).
- [ ] Make the repo public: `gh repo edit --visibility public --accept-visibility-change-consequences`

## Releasing
1. Fill in `.github/RELEASE_TEMPLATE.md` for the version.
2. Tag and push: `git tag v0.1.0` then `git push origin v0.1.0`. The workflow in `.github/workflows/release.yml` builds `ShotPulse-v0.1.0.zip` and creates the GitHub Release.
3. The workflow is untested on GitHub's runners. If it fails, build locally with `dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true` and attach the zip with `gh release create`.
4. Mark early versions as **pre-release** until a few people confirm they work.

## Finding the first users
Post once, honestly, where it fits, and answer every comment.
- **Reddit** (read each sub's self-promotion rules first; some require flair or ban links): the Logitech and MX Master subs, r/LogitechG, r/MouseReview, r/CounterStrike, r/GlobalOffensive (only if its rules allow tools), r/Windows11, r/opensource, r/csharp.
- **Discord:** CS2 modding and GSI developer communities, mouse-enthusiast servers with a showcase channel, Windows-Insider communities. Ask a moderator before posting links.
- **Elsewhere:** Hacker News "Show HN" (works best with a short video), Steam community guides, Logitech's community forums (read their rules), a short YouTube/Shorts demo.
- Title idea: *"I made my MX Master 4 buzz with every shot in CS2 (free, open source, immersion only)"*.
- First line of every post: what it does, that it's free, and that it is **not a cheat** and uses only official GSI.

## Realistic growth
| Stage | Goal | What to do |
|---|---|---|
| Weeks 0-2 | 5-20 users, a working install | Fix install bugs fast; answer every issue within a day or two. |
| Months 1-2 | 50-200 stars is a good outcome | One post per community, no spam; share the demo clip. |
| Months 3-6 | Trusted | Small steady releases, a changelog, a FAQ built from real questions. |
| Later | Niche utility | Maybe more events (kills, bomb), a settings file, other haptic mice; accept contributors. |

Expect modest numbers: the audience is people who own an MX Master 4 and play CS2. That's fine.

## Trust habits
- Open source, no telemetry, no network beyond localhost, and say so loudly.
- Never promise "VAC safe" as a guarantee; state what it does and doesn't touch.
- Be honest about what doesn't work yet (README "Known limitations").
- Credit contributors in release notes; reply politely to criticism.
- If Valve or Logitech ever ask for a change, comply promptly.
