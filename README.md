# Mod Trader

A small open-source desktop app that fetches **Kenshi Steam Workshop mods** into the `mods` folder that
[Meitou](https://github.com/VlcekM/MeitouClient) (and Kenshi) load mods from, without a Steam account. It is for players whose Kenshi is not
the Steam version, for example GOG. If you own Kenshi on Steam, Meitou's launcher already does this through your Steam client: use **Sync
workshop** on its Mods page.

GPL-3.0-or-later. Mod Trader is not made by or affiliated with Valve, Lo-Fi Games or the Meitou project.

## Using it

1. Download the newest release from [Releases](https://github.com/TheIvoryDisaster/ModTrader/releases) for your system, unpack it
   and run `ModTrader`.
2. Mod Trader finds your Kenshi folder (the one Meitou's launcher uses, then Steam and GOG installs). If it shows none, press **Change
   Kenshi folder** and pick the folder that holds `data\gamedata.base`.
3. Copy a mod's link from its Steam Workshop page, paste it into the box and press **Fetch**. Several links or ids at once work too.
4. The first time, Mod Trader asks before it downloads SteamCMD, Valve's command-line Steam tool, from Valve's own server.
5. The mod lands in `Kenshi\mods\<mod name>\`. Enable it in Meitou's launcher.

The list shows every mod fetched with Mod Trader: its picture, your version, the Workshop's newest version and whether an update is
waiting. **Check for updates** asks the Workshop again, **Update** (or **Update all**) fetches the newest version and replaces the folder,
**Remove** deletes the folder and forgets the mod (a folder another mod in the list now uses is kept).

## Safety

- **No accounts or passwords.** SteamCMD logs in anonymously. Mod Trader never asks for, stores or sends any Steam login.
- **Its own SteamCMD.** It downloads SteamCMD from `steamcdn-a.akamaihd.net` (Valve) into `%LocalAppData%\ModTrader\steamcmd` and, on
  Windows, refuses to keep it unless the program carries a valid code signature from Valve. It never reads or runs another SteamCMD, so a
  SteamCMD with a saved login stays untouched.
- **Only what you ask for.** Nothing downloads in the background. Only public Kenshi Workshop items are accepted (checked with Steam's
  public Web API first).
- **Only the mods folder.** It writes only to its own folder and `Kenshi\mods\<mod name>\`. A mod's name comes from its `.mod` file and must
  be a plain folder name. A folder it did not install is replaced only after you agree. Updates are copied to a temporary folder first, so a
  failed update keeps the old version.
- **Code mods are flagged.** A mod with a DLL or a Meitou code mod manifest runs code on your computer when enabled. Mod Trader asks
  before installing one and marks it "runs code".
- **Nothing is re-hosted.** Mods come straight from Steam to your computer; this project stores and shares no one's mods.
- **Verifiable downloads.** Every release is built from this repository's source by GitHub Actions (`.github/workflows/release.yml`), with a
  `SHA256SUMS.txt` and a build provenance attestation. Check a download with
  `gh attestation verify ModTrader-<version>-win-x64.zip --repo TheIvoryDisaster/ModTrader`. The program is not code-signed, so
  Windows SmartScreen may warn the first time: choose **More info**, then **Run anyway**.

## Code signing policy

Windows releases are being set up for free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/). Until the first signed release, downloads are unsigned.

Only builds of this repository's `release` branch by `.github/workflows/release.yml` are signed, each one approved by hand.

| Role | Who |
| --- | --- |
| Committers and reviewers | [TheIvoryDisaster](https://github.com/TheIvoryDisaster) |
| Approvers | [TheIvoryDisaster](https://github.com/TheIvoryDisaster) |

Changes reach `release` only through pull requests, and everyone in these roles must use multi-factor authentication on GitHub and
SignPath.

## Privacy

Mod Trader sends no telemetry and collects nothing about you. It talks only to Valve's servers, and only for the mods you fetched: on start
and on **Check for updates** it asks Steam's public Web API about their Workshop ids; on **Fetch** and **Update** SteamCMD downloads them
anonymously; the list shows their pictures from Steam's image server; and once, on your yes, it downloads SteamCMD from Valve.

## Rules and courtesy

Workshop mods belong to their authors. Fetch mods for your own game only, don't re-upload them anywhere, and respect an author who asks for
their mod not to be used outside Steam. Whether Steam lets anonymous downloads of Kenshi's Workshop continue is Valve's choice; if it stops,
Mod Trader will say SteamCMD could not download the item.

## Files

| What | Where (Windows) | Where (Linux) |
| --- | --- | --- |
| Settings and the list of fetched mods | `%LocalAppData%\ModTrader\library.json` | `~/.local/share/ModTrader/library.json` |
| SteamCMD and its temporary downloads | `%LocalAppData%\ModTrader\steamcmd` | `~/.local/share/ModTrader/steamcmd` |

Deleting the `ModTrader` folder removes everything but the mods themselves.

## Building

Requires the .NET 10 SDK.

```powershell
dotnet test --project tests/ModTrader.Tests
dotnet run --project src/ModTrader
```

| Path | What |
| --- | --- |
| `src/ModTrader.Core` | Workshop links and the Web API, SteamCMD, finding Kenshi, installing into the mods folder, the library |
| `src/ModTrader` | The window (Avalonia) |
| `tests/ModTrader.Tests` | Tests of the core |
