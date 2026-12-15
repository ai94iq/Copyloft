# Changelog

All notable changes are documented here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [SemVer](https://semver.org/).

## Contents

- [Unreleased](#unreleased)
- [0.5.2 - 2026-12-15](#052---2026-12-15)
- [0.5.1 - 2026-12-15](#051---2026-12-15)
- [0.5.0 - 2026-10-16](#050---2026-10-16)
- [0.4.1 - 2026-10-15](#041---2026-10-15)
- [0.4.0 - 2026-10-15](#040---2026-10-15)
- [0.3.3 - 2026-10-03](#033---2026-10-03)
- [0.3.2 - 2026-10-02](#032---2026-10-02)
- [0.3.1 - 2026-10-02](#031---2026-10-02)
- [0.3.0 - 2026-10-02](#030---2026-10-02)
- [0.2.0 - 2026-10-02](#020---2026-10-02)

## [Unreleased]

## [0.5.2] - 2026-12-15

### Changed
- New app and tray icon: a stack of clips with the newest in front.

### Fixed
- Delete category starts on Cancel, and Enter presses the focused button instead of deleting.
- While the Clear all confirmation is open, Enter, the arrow keys and Ctrl+1..9 no longer pick or paste a clip; Enter presses the focused button, which starts on Cancel.
- Screen readers hear each clip's text, source and pinned state, and History's group headers as headings, instead of type names.
- Clip rows work from the keyboard: Delete removes the keyboard row (with undo), Ctrl+P pins it, Shift+F10 or the menu key opens its category menu, and a right-click menu offers the same actions. The flyout footer buttons take keyboard focus.
- Settings rows no longer break their headers mid-word in a narrow window: the control moves under the header, and the accent swatches and hotkey suggestions wrap.
- Tab no longer leaves an open dialog for the page under it, and closing a dialog returns focus to the control that opened it.
- Screen readers announce the undo bar, the Copied notice, export and update status, the hotkey warning and dialog errors.
- The flyout search placeholder no longer fades to an unreadable gray while typing focus is in it, and password boxes show a label above them.
- The keyboard row in the flyout and History has an accent edge on its leading side, so it stands apart from the row under the pointer.
- Screen readers hear which category each Lock, Unlock, Rename and Delete button acts on.
- The pin button says Pin or Unpin, matching what a press does.
- The Copied notice in History reads clearly with every accent color.
- The flyout grows with the Windows text size setting instead of staying 360 by 480 with fixed type.
- A new accent color applies at once; Settings no longer asks for a restart for it.
- Error text in Dark and Black is WinUI's critical red instead of Fluent's yellow.
- With a pastel accent in Light, on toggles and the accent swatches stand out from white cards.
- At the minimum window height, History hides its description so the list keeps room for rows.

## [0.5.1] - 2026-12-15

### Changed
- Updated dependencies: Avalonia 12.2.1, .NET libraries 11.0.1, Serilog 4.4.2.

### Fixed
- On Linux (X11 and XWayland) the flyout no longer shows the windows behind it.
- Installing a release over a local build of the same version no longer leaves files missing. The MSI now treats a same-version package as a separate product instead of an upgrade, and the release workflow fails when any bundled file has a lower version than in the previous release.
- The Start menu and desktop shortcuts are plain shortcuts, so a damaged install no longer starts a repair that asks for the original MSI.

## [0.5.0] - 2026-10-16

### Changed
- ClipShelf is now Copyloft, because other clipboard apps already use the name ClipShelf. The app, its exe and bundle (`Copyloft.exe`, `Copyloft.app`, the `copyloft` command), the downloads, the data folder, the keychain entry and the winget id (`ai94iq.Copyloft`) all carry the new name, and the repository moved to github.com/ai94iq/Copyloft.
- Upgrading keeps the history, key and settings: on its first start Copyloft moves the ClipShelf data folder over, reads the database key from the ClipShelf keychain or keyring entry and copies it to its own, and replaces the ClipShelf autostart entry with its own. The MSI keeps the ClipShelf upgrade code, so it replaces a ClipShelf install. On macOS, the new app asks again for the Accessibility permission and for Keychain access.
- The .deb and .rpm replace an installed clipshelf package. On macOS, `Copyloft.app` sits next to `ClipShelf.app` rather than replacing it, so delete `ClipShelf.app` from Applications after the first Copyloft start.
- While ClipShelf is still running, Copyloft does not start: it asks for ClipShelf to be quit first, so the two never share one history.

## [0.4.1] - 2026-10-15

### Changed
- History's actions are icons with tooltips beside the search (Select, Clear all, and in select mode Copy and Cancel), as in the flyout.
- Row actions (pin, category, delete) and the flyout's footer icons use the accent color; on dark themes accent text and icons use a lighter shade so they stay readable.
- The selected accent swatch wears a ring with a clear gap instead of a check.
- Mica Alt is no longer offered (it looked the same as Mica); a saved Mica Alt shows as Mica.

### Fixed
- Hints, descriptions, counts and status lines are easier to read, most of all in Arabic, where they looked half transparent.
- Card and group edges show in the Dark theme, and the backdrop (Mica or Acrylic) now shows through the dark cards.
- Clip text keeps a gap from the row icons, and the History scroll bar no longer covers the delete icon.
- Settings buttons fit their rows with the label centered, and a successful export says so in green.
- The app icon in the title bar is sharp on scaled displays.

## [0.4.0] - 2026-10-15

### Added
- macOS: while the History or Settings window is open, ClipShelf shows its own menu next to the Apple menu (Open clipboard history, Settings with Cmd+,, Hide, Quit) and a Dock icon, like any app; closed, it lives only in the menu bar again.
- A start that fails now says why in a small window instead of closing silently: a denied or locked keyring or Keychain asks you to unlock it or allow access, and the window names the log folder.
- Linux: ClipShelf runs on Linux (X11, and Wayland through XWayland) and ships as a tarball, a `.deb` and an `.rpm`. The database key goes to the system keyring, or to a file only your user can read without one; the app starts at sign-in through an XDG autostart entry and clears history on logout when asked (ADR 0007).
- Linux, Wayland: a picked clip is copied with a hint to press Ctrl+V, and Settings and the welcome window explain binding a system shortcut to `clipshelf --toggle`.
- Linux desktops without a tray (GNOME without the AppIndicator extension) open History at launch, and the welcome window says how to reach the app.
- macOS: ClipShelf runs as a menu-bar app on macOS 15 and later (Apple Silicon and Intel) and ships as a .dmg. The key goes to the Keychain, Cmd+Shift+V opens the flyout, picks paste with the Accessibility permission (or are copied with a hint), and a LaunchAgent starts it at login (ADR 0008).
- Shortcut labels use Apple's names on a Mac (Control, Option, Shift, Cmd), and labels that named Windows now read for every OS.
- Accent color: follow the Windows accent or pick one of seven presets in Settings > Appearance. Primary actions, selection, focus and toggles use it (a restart applies the change).
- Arabic UI: pick English or العربية in Settings > Appearance > Language; the Arabic satellite, RTL layout and Arabic plural forms arrive with it (a restart applies the change).
- Browse the full history beyond the first page: the window loads older clips as you scroll, and the footer shows the total count instead of just the loaded page.
- The flyout loads older clips as you scroll too, so the whole history is reachable from the shortcut.
- Undo a deleted clip: deleting hides the row at once and the delete only lands after a few seconds, with an Undo bar in both windows.
- A shortcut that another app has taken now warns in Settings, names the shortcut that still works, and suggests alternatives.
- The Arabic UI uses the bundled Noto Sans Arabic font.
- Changing the language or the accent now offers a one-click restart, since they only take effect on a fresh start.
- A second launch can drive the running app: `ClipShelf.exe --toggle` toggles the flyout and `--history` opens the history window.

### Changed
- The app is rebuilt on Avalonia 12 in place of WinUI 3, the step that lets ClipShelf follow to Linux and macOS (ADR 0006). Features, settings and the encrypted history carry over unchanged; dialogs now open inside their window, and Mica Alt shows as Mica.
- Selected rows wear the accent consistently now: the keyboard selection and checked rows in Select mode get the same soft accent wash the flyout already uses (a click copies and lets the wash go).
- The Light theme uses a gray canvas with white content cards instead of pure white, so it's easier on the eyes and the layers read apart.
- Settings section headers use the stronger Fluent subtitle style.
- View models and services moved into a shared `ClipShelf.Presentation` project (no behavior change), and the single-instance check now uses a named pipe that also carries the launch commands.

### Fixed
- macOS: starting while the display sleeps (a locked screen) no longer crashes at launch; ClipShelf waits for the display, and any crash is now written to the log.
- macOS: the window keeps the system's own traffic-light buttons with no app name or icon in the title bar, and Settings hides the Windows-only backdrop choice and names the Mac modifier keys.
- The Settings search sits centered in the title bar, and text in search boxes is vertically centered.
- Subtext sits evenly under its title everywhere (History header, Settings cards, clip rows, empty states), a disabled search box is a light fill instead of a dark block, and the History footer buttons share one height.
- An approximate year ("c. 1447") now uses the same calendar as the dates around it, even when the culture's default calendar differs from the one in use.
- The Light theme's surfaces keep their layer relationships again (secondary a step darker, popups and the undo bar a clear step lighter than the canvas), so dialogs and the clear confirmation read apart instead of blending into the background.
- The clear confirmation dims with the framework's dark smoke and sits on a white dialog surface, instead of a light veil that washed the whole window out.
- Hover states follow the design rules again: controls keep their built-in neutral hover, and the accent stays on selection, focus, toggles and primary actions.
- The flyout's foreground hook no longer does window work inside the Win32 callback (a re-entrancy hazard that matches the app's long-standing access-violation crashes); it hands the hide to the dispatcher.
- The row category menu opens anchored to its row in the history window instead of floating mid-window.
- The history footer count and the settings status lines were nearly invisible in the Light theme; their color now follows the window's theme instead of the system theme.
- The history window confirms a copy in green instead of the same gray as the count.
- History rows work from the keyboard: arrows move through the list, Enter copies the focused clip, and Esc cancels the clear confirmation as promised.
- Clicking a clip in the history window now confirms with a brief "Copied" message instead of staying silent.
- Removing the password now says that it unlocks every locked category before it happens.
- RTL polish: start/end alignment and spacing follow the Arabic layout, and the empty-state hint text meets the contrast minimum.
- Arabic dates follow the system calendar (Umm al-Qura for ar-SA) instead of always using Gregorian.
- The first copy or flyout open after launch no longer stalls while the encrypted database key is derived; the connections are warmed at startup.
- Windows that are hidden no longer refresh their lists on every clipboard change; this removed heavy background work (and backdrop churn) while the flyout is closed.

### Security
- CSV exports neutralize text that begins with a spreadsheet formula character (`=`, `+`, `-`, `@`), so a copied snippet cannot run as a formula when the export is opened in Excel.

## [0.3.3] - 2026-10-03

### Fixed
- Errors now show in red: a failed history load, a wrong password, and a failed export or update check stand out from the normal status text.

## [0.3.2] - 2026-10-02

### Fixed
- Switching the Windows light/dark theme while ClipShelf runs now updates the tray icon at once; it used to keep the variant it picked at startup until a setting changed or the app restarted.

## [0.3.1] - 2026-10-02

### Fixed
- Capturing a clip no longer scans the whole history when trimming to the limit: with a large archive of pinned or categorized clips every copy could take seconds (7.6 s at 1 million clips); the trim now uses a partial index and costs a seek proportional to the limit (about 1 ms per copy at 1 million clips, and no more lock failures under rapid copying).

## [0.3.0] - 2026-10-02

### Added
- Rename and delete categories in Settings; deleting a category keeps its clips in the history without a category.
- The flyout is keyboard-first: the Up and Down arrows move through the clips, Enter pastes the selected one, and Ctrl+1 to Ctrl+9 paste one of the first nine.
- Settings can check GitHub for a newer release, once per run or on demand, and links straight to the download.
- A one-time welcome window on the first run explains the hotkey and that ClipShelf lives in the tray.
- Copied images are kept too: rows show a thumbnail and picking one puts the image back on the clipboard; multi-copy and export stay text-only.

## [0.2.0] - 2026-10-02

### Added
- Initial project scaffold.
- Run in the notification area: a tray icon with Settings and Exit, and the app keeps running with no window open.
- Capture copied text into a local history (up to the configured limit), ignoring the app's own copies.
- Encrypt the history database (SQLCipher) with a Windows-protected key; an existing plaintext database is encrypted on the next launch.
- Show a floating clipboard flyout with Win+Shift+V or a left-click on the tray icon: search, choose an item to paste it, pin, delete or clear all.
- Use a clipboard icon for the app, and a tray icon that matches the light or dark taskbar.
- Open a full history window from the tray menu or the flyout to browse, search, pin, delete and clear clips.
- Full app window (NavigationView) with History and Settings pages; the history list is grouped into Pinned and Recent.
- Double-click the tray icon opens the full app; this can be turned off on the Settings page.
- New app icon, and a light/dark tray icon that follows the taskbar theme.
- Theme (system/light/dark) and background (Mica, Mica Alt, Acrylic, None) settings applied live on every window.
- Tray icon style (filled or outline) and a switch to hide the tray icon; an Exit button in Settings keeps the app reachable when the tray is hidden.
- Run at Windows startup, change the global shortcut by recording a key combination, and set how many clips the history keeps; lowering the limit trims the oldest unpinned clips.
- Keep clips for 1, 7 or 30 days (or forever), and optionally clear unpinned history when you sign out or shut down.
- A placeholder in the flyout and the history page when there are no clips, with a separate message when a search finds nothing; search is disabled until there are clips.
- Export the saved clips from Settings as a JSON or CSV file.
- Select several clips in the list and copy them all at once.
- Categories: save clips into named groups from the row menu; the full history can filter by category, saved clips survive Clear, the history limit and retention, and exports include their category.
- Set a password in Settings; it is asked before exporting the history and before opening a locked category.
- Lock a category to keep its clips hidden from the history, the flyout, search and exports; unlock it with the password, and choose in Settings when locks return: on exit, on minimize or on shutdown/sign-out (a fresh password starts locked).
- Appearance: the Light theme paints pure white surfaces and there is a new full black theme; translucency stays available through the Background setting.

### Changed
- The installer shows the MIT license, an installation folder page, creates a desktop shortcut, and offers to run ClipShelf when finished; its artwork matches the app.
- Settings use grouped cards with taller rows, small section headings, and Enabled/Disabled toggles; the sidebar is an icon rail with Settings at the bottom, and the title bar holds a settings search that hides groups that do not match.
- The History page search box is a regular rounded field, and history rows no longer hover-highlight like a selection (the pin and delete buttons keep their own hover).
- Flyout monitor placement is centralized with the platform window helpers.
- The app icon is a stacked clipboard on a gradient tile, and the installer artwork uses it.
- The flyout opens next to the mouse pointer instead of the corner of the screen; with the pointer at the taskbar it still tucks into the corner.
- Database hardening: temporary storage stays in memory, SQLCipher scrubs freed memory, and a test proves the database, its sidecars and backups contain no readable clip text.
- Clip rows show readable app names: capitalized, with friendly names for common apps (Chrome, Edge, Word and others).

### Fixed
- The minimize, maximize and close buttons and the row action icons stay visible in the light theme: the window frame and caption buttons follow the theme setting, and icons take the theme's secondary color (destructive buttons still tint red on hover).
- Locking categories (for example on minimize) updates the history filter at once, and picking the locked category again asks for the password; unlocking from the filter keeps the filter applied instead of falling back to the whole list.
- The flyout no longer flashes black when it opens: it is parked off-screen instead of hidden, so Windows never re-creates its acrylic surface; it closes when you click anywhere outside it, even when it never became the active window, and it hands focus back to the app you came from when it closes.
- Tray single-click now opens the flyout without waiting for double-click detection; clipboard-list updates preserve existing rows and avoid full-list redraws. Reopening also dismisses a stale clear-confirmation overlay.
- Changing the history size no longer trims on every keystroke or spin click, and the tray icon or shortcut are only re-applied when their own settings change.
- The history footer reads "1 clip" instead of "1 clips" for a single item.
- Installing a rebuilt installer now replaces the previous installation instead of adding another entry.
