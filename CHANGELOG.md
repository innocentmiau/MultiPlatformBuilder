# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.11.0] - 2026-12-28

### Added

- A **Compression** setting next to **Development Build**, with **None**, **LZ4** (fast to build, for test builds) and **LZ4HC** (smallest, slower to build, for releases). It works with and without **Development Build**. It is not passed to WebGL builds, where it makes no difference: Unity always packs the data the same way there, and the download is compressed with the Brotli or Gzip option in Player Settings.

### Changed

- Builds are now compressed with LZ4HC by default, including in projects whose settings were saved by an earlier version. Player data was never compressed on desktop before, which made builds with many uncompressed textures far larger than they had to be. Set **Compression** to **None** to build the way earlier versions did.

## [1.10.0] - 2026-09-04

### Added

- Build reports now keep the text of every error and warning Unity logged, on a new tab of the report window, named **Errors**, **Warnings** or **Log** for what that build actually logged. The messages are selectable, **Errors Only** hides the warnings and **Copy Log** puts what is shown on the clipboard. This is what a failed build was missing: every platform switch reloads the domain and Unity clears the console with it, so with **Switch Platform Per Build** on, the errors that explain a failure were wiped by the switch to the next platform or by the switch back at the end, and the report only ever kept the count. Finding out what broke meant building that platform again by hand without the package.
- Opening a report that contains a failure lands on the platform that failed with its log already showing, rather than on an empty asset table.
- A **Show Errors** button next to any failed result in the builder window, which opens the report of that run on its log.
- The one line summary beside a failed build now carries the first error as well as the count, so the common case can be read without opening the report.
- A single console error at the end of a run that had failures, logged after the last reload so it survives it, naming the platforms that failed and where the full log is.

### Changed

- `BuildReportCollector.Collect` works out whether the build succeeded and what to say about it from the report itself, instead of being told. `BuildReportCollector.Failed` takes an optional detail string, which is where the stack trace of a build that threw now goes.
- The stored log is capped at 400 messages per platform and each message at 4000 characters, with errors kept before warnings when the cap is reached. Messages below warning level are not stored, since ordinary build chatter is what would make the file large.

## [1.9.2] - 2026-08-09

### Fixed

- Buttons have room around their label instead of the text sitting against the edge, a gap between neighbours so a slip of the mouse lands on nothing, and a margin from the window border so nothing is drawn touching it.
- Buttons that carry an icon no longer clip their label. **Browse...**, **Show All**, **Reveal** and the version bump sized themselves to a width guessed before the icons existed, and now size to their content.
- The platform tabs in the build comparison follow the catalog order, Windows, Linux, macOS, WebGL then Android, rather than being sorted alphabetically into Android, Linux, WebGL, Windows.

## [1.9.1] - 2026-08-09

### Fixed

- Path comparisons now match how the file system compares. Windows and macOS treat paths case insensitively and Linux does not, so an exact comparison could read a difference in casing alone as a different folder. That could stop Clean Before Build from running, and could store an absolute Builds Root for a folder plainly inside the project, because the folder picker and `Application.dataPath` do not always agree on casing.
- Folder and file name sanitising uses a fixed set of characters instead of asking the machine it runs on. `Path.GetInvalidFileNameChars` returns only `/` on Linux against a much longer list on Windows, so the same templates gave different folder names on different machines, and a Linux build could produce a name that cannot be checked out on Windows.

### Added

- A `.gitattributes` that normalises line endings to LF, so a Windows checkout does not rewrite every file to CRLF and show the whole package as modified.
- A note in the documentation on running the package from a Windows or macOS editor, including Windows' 260 character path limit and how the default templates make it easier to reach.

## [1.9.0] - 2026-08-09

### Changed

- Reorganised the package into `Building`, `Reporting`, `Sequence` and `UI` folders under `Editor`, with one type per file named after that type. No behaviour changes.
- `BuildDataTypes.cs` and `BuildReportData.cs` held eleven types between them and are gone, their contents now live one per file.
- The two nested helper classes are now their own files, `BuildAssetAccumulator` and `BuildFolderNode`, and are `internal` rather than private.
- Asset categorisation moved out of `BuildReportCollector` into `BuildAssetCategorizer`, since both the collector and the accumulator need it.
- Existing files kept their meta GUIDs where the file name did not change.

## [1.8.0] - 2026-08-09

### Added

- Undo support in both tool windows. Every build setting, the platform checkboxes, the builds root picker, the version bump and pinning a build in the comparison are all recorded, so Ctrl+Z steps back through them.
- Undoing a setting writes the restored value back to `ProjectSettings/MultiPlatformBuilder.asset`, so the file never keeps a value that was just undone.

### Fixed

- Icon lookups that failed are now remembered as failed. Previously a name Unity does not have was asked for again on every repaint, so each fallback chain cost a native lookup per frame forever.
- Platform and asset type icons resolve once and are cached. They were rebuilding a `params` array and re-walking their fallback chain on every visible row of every repaint.
- Icon cache keys no longer interpolate a skin prefix per lookup. The whole cache is already dropped when the theme changes, so the key was both redundant and allocating a string per icon per frame.
- The report's platform and view tabs are built once per build rather than per repaint, and are rebuilt when the appearance settings change so a cached label cannot keep an icon after icons are turned off.

### Notes

- Undo steps are only recorded when a control actually changes, since the window assigns its settings on every repaint and recording unconditionally would push a step per frame.
- Sorting, searching, changing tab and navigating folders in the report are deliberately not recorded. They are ways of looking at a report rather than changes to one, and putting them on the undo stack would bury real work.
- Appearance settings under Preferences are not undoable. They live in EditorPrefs, which the undo system cannot see, the same as Unity's own preferences.

## [1.7.0] - 2026-08-08

### Added

- Icons and colour coded buttons in both windows, following the same conventions as the MeshesHub package so the two read as one family. Blue for the button a window exists for, green for anything that only looks or reveals, yellow for anything that changes something outside the window, red for anything that deletes.
- Platform icons on the platform checkboxes, the preview paths and the report's platform tabs, and asset type icons on every row of the asset table.
- An appearance panel under **Preferences > Multi-Platform Builder** with icons on or off, icon size, button colours on or off, button height, a live preview of all four button meanings and a reset. Stored in EditorPrefs so it follows the person rather than the project, with an **Appearance...** shortcut in the builder options.

### Changed

- The growth and shrink colours in the build comparison now come from the same palette as the buttons.
- The build dropdown label is shorter and the report toolbar controls narrower, so nothing is pushed off the right edge at the window's minimum width.

### Fixed

- Buttons and tabs with icons no longer stretch to enormous heights. Unity's editor icons are commonly 64 pixels and a control sizes itself to its content, so every window now draws inside an icon size scope that caps them.

## [1.6.0] - 2026-08-08

### Added

- **Android** support, shown in the platform list only while Switch platform per build is on, for the same reason as WebGL.
- **Android App Bundle (.aab)** option, shown when Android is selected. It drives Unity's own Build Settings flag, so the output path always matches what Unity is about to produce.

- **Clear** button in the build report toolbar to delete every stored report, with a confirmation.

### Fixed

- The output extension is resolved when the path is built rather than taken from a fixed value, so switching between .apk and .aab cannot leave the build failing on a mismatched path.
- The report window no longer rebuilds the type filter list, the output file role totals or the comparison platform list on every repaint. All three are cached and invalidated when the selected build or platform changes.

### Removed

- The unused `BuildSizeUtility.FormatSize(ulong)` overload, left behind when build results moved to `long` sizes.

## [1.5.0] - 2026-08-08

### Added

- **Folders** tab in the build report, a drill down through the project showing how much of the build each folder is responsible for, everything under it included.
- Breadcrumb and **Up** navigation, with folders and loose files sharing one size scale so any two rows can be compared.
- **Focus** works on folders as well as files, pinging them in the Project window.

## [1.4.0] - 2026-08-08

### Added

- **Output Files** tab in the build report, listing every file Unity wrote with its role and size, biggest first, plus a size by role breakdown. This is where the engine runtime and the compiled assemblies show up, which on a desktop build is most of the total.
- **Build Steps** tab showing how long each step of the build took, nested the way Unity ran them, with error and warning counts per step.
- The platform summary now points at Output Files for the part of the build the asset list does not cover.

### Fixed

- Failed platform entries no longer print an empty size breakdown under the failure warning.

## [1.3.0] - 2026-08-08

### Added

- **Switch platform per build (slower, accurate)** option. The editor is switched to each platform before building it, so every build is compiled with the scripting symbols of the platform it is actually for.
- **WebGL** support, shown in the platform list only while the switch option is on.
- **Switch back to \<platform\> when done** sub option, on by default, which returns the editor to the platform you started on.
- A **?** next to the switch option explaining why it exists and what it costs.
- The build queue now survives the domain reloads that platform switching causes, and keeps running even if the builder window is closed.
- **Cancel Remaining Builds** while a sequence is running.

### Changed

- The platform you are already on is built first, so a switching run performs one switch fewer.
- Folder output platforms such as WebGL build into the platform folder directly, with no executable name appended.
- Build results are kept for the session rather than only in the open window.

### Removed

- `BuildResultEntry`. `BuildRunner.BuildPlatform` now returns `BuildReportPlatformEntry`, which already carried the same data.
- `BuildPlatformCatalog.STANDALONE_PLATFORMS`, replaced by `BuildPlatformCatalog.PLATFORMS` now that the catalog is not standalone only.

### Fixed

- Cross platform builds no longer silently compile the wrong platform branches when the switch option is on. With it off the old behaviour and its caveat remain.
- The builder window no longer reparses the whole build report every repaint. Results are kept as small summaries, the full per platform reports live in a separate slot the UI never reads.
- Cancelling a run now still saves a report for the platforms that already finished.
- The platform summary in the report spells out how much of the build is assets and how much is engine runtime and compiled code, instead of showing an asset total that looked far too small next to the build total.
- Reports are written without a UTF-8 byte order mark so external tools can read them directly.

## [1.2.0] - 2026-08-08

### Added

- **Show All** button in the build report that lists every stored build and how its size changed.
- Each row is compared against the row below it, newest build first by default.
- Pin up to two builds to the top of the list to compare any two builds directly. The first pin stays as the baseline, pinning another build swaps it into the second slot.
- Comparison is per platform, with a tab for every platform found across the stored builds.
- **Open** button on each row to jump straight to that build's asset breakdown.

### Changed

- The report index now stores per platform sizes so the comparison list does not have to read every stored report. Reports written by 1.1.0 still work, their sizes are read from the full report once and then cached.

## [1.1.0] - 2026-08-08

### Added

- Build report window (**Tools > Build > Build Report**) showing what takes up space in a build.
- One tab per platform that was built, so a Linux only build shows a single tab.
- Asset table with file name, type, packed size and a **Focus** button that selects and pings the asset in the Project window.
- Sortable columns, sorted by size descending by default, plus a type filter and a search field.
- Size by type breakdown so large categories stand out at a glance.
- Reports are written after every build to `Library/MultiPlatformBuilder/BuildReports`, the last 10 builds are kept and survive editor restarts.
- **Open Report When Done** option to open the report window automatically after a build.
- **Copy List To Clipboard** button that exports the visible rows as TSV.

## [1.0.1] - 2026-07-11

### Changed

- Renamed the code namespace from `BuildTools` to `MultiPlatformBuilder`.

## [1.0.0] - 2026-07-11

### Added

- Initial release.
- Editor window (**Tools > Build > Multi-Platform Builder**) that builds selected platforms in sequence.
- Platform checkboxes limited to installed build modules (Windows, Linux, macOS).
- Versioned, organized output structure under `Builds/` with per-platform folders.
- Folder and executable name templates with `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders.
- Per-build results with total size and duration, plus a Reveal button.
- Version bump helper for the last version component.
- Settings saved per project in `ProjectSettings/MultiPlatformBuilder.asset`.
