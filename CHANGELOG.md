# Changelog

One changelog for both apps. Each version has a section `## [<version>] - <date>` with `### Mac` and `### Windows`;
their own headings are `####`. Earlier versions: [`macos/CHANGELOG.md`](macos/CHANGELOG.md) (up to 1.4.2) and
[`windows/CHANGELOG.md`](windows/CHANGELOG.md) (0.1.0).

## [Unreleased]

### Mac

#### Fixed

- **Refresh turns smoothly.** The refresh button in the menu turns once around its middle and ends upright, instead of wobbling and turning back.

### Windows

#### New

- **Minutes in the taskbar.** Settings, Taskbar, Style: besides Icon only, the icon next to the clock can show the minutes to the next prayer (hours from one hour on, seconds in the last minute) or the prayer time. Windows gives apps no room for text in the taskbar, so the name styles of the Mac stay in the icon's tooltip.

#### Fixed

- **Back after an update.** After installing an update the app starts again by itself, so the prayer times stay next to the clock.
- **Refresh turns.** The refresh button in the panel turns once around its middle, as on the Mac.
- **Survives an Explorer restart.** The app no longer quits when Explorer restarts while the countdown is ticking; the icon comes back with the new taskbar.

## [1.5.0] - 2026-11-29

### Mac

#### New

- **Support the developer.** A button at the bottom of the settings. It first tells you that PayPal opens in your browser; only Continue opens the donation page.

#### Changed

- **One home for Mac and Windows.** Both apps now come from one repository with one version number. Updates keep coming by themselves; your settings, sign-in and permissions stay.
- **Quit with the other settings.** Quit is now a row under General, and the version is at the bottom of the settings.

### Windows

#### New

- **Support the developer.** A button at the bottom of the settings. It first tells you that PayPal opens in your browser; only Continue opens the donation page.

#### Changed

- **One home for Mac and Windows.** Both apps now come from one repository with one version number. Updates keep coming by themselves; your settings and sign-in stay.
