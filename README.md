# Nida Connect

<p align="center">
  <a href="https://github.com/joohann/Nida-Connect/releases/latest"><img src="https://img.shields.io/github/v/release/joohann/Nida-Connect?label=release" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/macOS-13%2B-blue" alt="macOS 13 or later">
  <img src="https://img.shields.io/badge/Windows-11-blue" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-lightgrey" alt="MIT license"></a>
</p>

Shows the **upcoming prayer** next to the clock, with a live countdown, on the Mac (menu bar) and on Windows 11
(notification area). It follows the **[Nida](https://github.com/joohann/Nida) integration for Home Assistant**,
or runs **standalone** with prayer times from Aladhan and sounds from the Nida library.

## Download

From the [latest release](https://github.com/joohann/Nida-Connect/releases/latest):

| | File |
| --- | --- |
| Mac (macOS 13 or later, Apple silicon and Intel) | `NidaConnect-<version>.dmg` |
| Windows 11 on Intel or AMD | `NidaConnect-<version>-setup-x64.exe` |
| Windows 11 on ARM | `NidaConnect-<version>-setup-arm64.exe` |

Both apps update themselves.

- [The Mac app](macos/README.md)
- [The Windows app](windows/README.md)

## Structure

| Path | What |
| --- | --- |
| `config.json` | Shared by both apps: `displayName` (what people see), `appName` (the technical name of the app and its folders, never changes), `version`, `repository`, and the `support` links. |
| `CHANGELOG.md` | One changelog: per version `## [<version>] - <date>`, with `### Mac` and `### Windows`. |
| `macos/` | The Mac app (Swift). `macos/config.json` holds the Mac part, `macos/appcast.xml` its update feed. |
| `windows/` | The Windows app (.NET, WinUI 3). `windows/config.json` holds the Windows part, `windows/appcast.xml` its update feed. |
| `.github/workflows/release.yml` | Builds the Windows installers for a version tag into a draft release. |
| `scripts/publish.sh` | Publishes a release once the dmg and both installers are in the draft, then pushes both feeds. |

Both apps share one version number and one GitHub release per version.

## Release

Everything that signs runs on the Mac, so the keys never leave the macOS Keychain.

1. Set `version` in `config.json`, give `CHANGELOG.md` a section `## [<version>] - <date>` with `### Mac` and
   `### Windows` (their own headings are `####`), commit, push and push the tag:

   ```sh
   git tag v<version> && git push origin v<version>
   ```

   GitHub tests the Windows logic, builds both Windows installers and puts them in a draft release.
2. Sign the Windows installers and write `windows/appcast.xml`:

   ```sh
   windows/scripts/release.sh
   ```

3. Build, sign and notarise (with a Developer ID) the dmg, write `macos/appcast.xml` and upload the dmg to the draft:

   ```sh
   macos/scripts/package.sh
   ```

4. Publish:

   ```sh
   scripts/publish.sh
   ```

   It checks that the draft holds exactly the signed files, publishes the release with the version's notes, checks
   every download in both feeds and only then commits and pushes the feeds.

## Renaming

Change `displayName` in `config.json`. `appName`, the bundle id and the Windows AppId stay, or installed apps start
over as a new app.

## Earlier versions

Before 1.5.0 the apps had their own repositories:
[Nida-Connect-OSX](https://github.com/joohann/Nida-Connect-OSX) (up to 1.4.2) and
[Nida-Connect-Windows](https://github.com/joohann/Nida-Connect-Windows) (0.1.0). Their history is in `macos/` and
`windows/`, their old changelogs in `macos/CHANGELOG.md` and `windows/CHANGELOG.md`.

## License

MIT, see [LICENSE](LICENSE).
