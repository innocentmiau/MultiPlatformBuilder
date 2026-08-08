# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
