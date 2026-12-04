# Changelog

One changelog for both apps. Each version has a section `## [<version>] - <date>` with `### Mac` and `### Windows`;
their own headings are `####`. Earlier versions: [`macos/CHANGELOG.md`](macos/CHANGELOG.md) (up to 1.4.2) and
[`windows/CHANGELOG.md`](windows/CHANGELOG.md) (0.1.0).

## [1.7.0] - 2026-12-05

### Mac

#### Changed

- **No changes on the Mac.** This version only brings changes to the Windows app; both apps keep the same version number.

### Windows

#### New

- **Own update window.** Updates now show in a window in the app's own style, in light and dark mode and in your language: the new version with its notes, then the download with a progress bar. Skip a version, install it later, or install and restart at once.
- **Safer updates.** Besides the installer, the update list itself is now signed and checked, and the app picks the installer that fits your PC (Intel/AMD or ARM).
- **Check now shows the result.** In Settings, Check now says when you already have the newest version, or when checking did not work.

## [1.6.2] - 2026-12-04

### Mac

#### Changed

- **No changes on the Mac.** This version only brings a fix for the Windows app; both apps keep the same version number.

### Windows

#### Fixed

- **Dark title bars.** In dark mode the title bars of Settings, Connect and Setup are dark too, instead of light above dark content.

## [1.6.1] - 2026-12-04

### Mac

#### Changed

- **No changes on the Mac.** This version only brings fixes for the Windows app; both apps keep the same version number.

### Windows

#### Fixed

- **Tidy update window.** The update window shows only the notes of the new version, in the Windows font, instead of the whole release page.
- **Nida icon in the update window.** The update window has the Nida icon in its title bar and on the taskbar instead of a gear.

## [1.6.0] - 2026-11-29

### Mac

#### Fixed

- **Refresh turns smoothly.** The refresh button in the menu turns once around its middle and ends upright, instead of wobbling and turning back.

### Windows

#### New

- **The time in the taskbar.** Settings, Taskbar, Style has the Mac's five styles: Icon only, Prayer time, Compact, With name and Precise. The label sits in the taskbar left of the icons, like the clock: the prayer's name over its time or countdown, orange and red at the pre-adhans and gold at the adhan. A click opens the panel. If Windows does not allow the label, the icon shows the minutes or the time instead.

#### Fixed

- **Back after an update.** After installing an update the app starts again by itself, so the prayer times stay next to the clock.
- **Refresh turns.** The refresh button in the panel turns once around its middle, as on the Mac.
- **Survives an Explorer restart.** The app no longer quits when Explorer restarts while the countdown is ticking; the icon and the label come back with the new taskbar.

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
