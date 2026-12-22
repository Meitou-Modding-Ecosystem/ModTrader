# Agent instructions

Mod Trader: a desktop app (C#, .NET 10, Avalonia) that fetches Kenshi Steam Workshop items with an anonymous SteamCMD into the Kenshi `mods`
folder Meitou loads from. Not a Meitou mod: no engine submodule, no `meitou.json`. GPL-3.0-or-later. `CLAUDE.md` is canonical; keep
`AGENTS.md` identical.

## Branches and PRs

- Work on your own branch, open a PR into `beta`, merge it yourself once CI is green. Never push to `beta`, `main` or `release`.
- `beta` -> `main` -> `release` are promotion PRs, opened only when the repo owner asks. A push to `release` publishes the GitHub release
  `modtrader-v<version>` (`release.yml`), so bump `<Version>` in `Directory.Build.props` (the only place it lives) in any PR that changes
  what users get.
- One piece of work per PR, with a description that says what changed and why. Add tests with every change to `ModTrader.Core`.

## Rules that keep it safe

- Never ask for, store or pass a Steam login: SteamCMD runs only with `+login anonymous`.
- Use only the app's own SteamCMD, downloaded from Valve on the user's yes; never read, copy or run another (a user's may hold a saved login).
  Don't bundle SteamCMD in the repo or the releases.
- Write only to the app's folder and `mods/<name>/`, where `<name>` passes `ModInstaller.IsSafeName`. Replace a folder the library does not
  own only after the user agrees; ask before installing an item that runs code.
- Download only what the user asked for, never in the background or in bulk; never re-host or cache other authors' mods.

## Docs

- `README.md` is the user guide; keep it in step with what the window does. Short facts and instructions, no progress notes.
