# Multi-Platform Builder

Editor-only Unity tool that builds the selected platforms in sequence into a
versioned, organized folder structure under `Builds/`, with **one folder per
platform**.

- Platform checkboxes that only enable platforms whose build module is installed
- Customizable folder-name templates with `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders
- Per-build results with total size and duration
- Build report showing which assets take up space, with one tab per platform
- Settings saved per project

## Requirements

- Unity **6.3** (`6000.3`) or newer
- Editor-only: no runtime code or dependencies

## Installation (Git URL)

In Unity, open **Window > Package Manager**, click **+ > Add package from git URL**,
and paste:

```
https://github.com/innocentmiau/MultiPlatformBuilder.git
```

To pin a specific release, append the tag:

```
https://github.com/innocentmiau/MultiPlatformBuilder.git#v1.1.0
```

Alternatively, add it directly to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.andreleandrodev.multiplatformbuilder": "https://github.com/innocentmiau/MultiPlatformBuilder.git#v1.1.0"
  }
}
```

## Usage

1. Open **Tools > Build > Multi-Platform Builder**.
2. Check the platforms you want to build.
3. Adjust the folder and executable name templates if needed, using the
   `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders. The preview shows the
   resolved output path for each selected platform.
4. Click **Build Selected** and wait for the builds to finish. Each result shows
   status, size and duration, with a **Reveal** button to open the output folder.

## Build report

Every build writes a report of what ended up inside it, so you can spot the
assets that are worth shrinking.

Open it with **Tools > Build > Build Report**, or tick **Open Report When Done**
to have it pop up after each build. The window has one tab per platform that was
built, and lists every source asset with its file name, type and packed size,
biggest first. **Focus** selects and pings the asset in the Project window.

Reports are stored under `Library/MultiPlatformBuilder/BuildReports`. The last
10 builds are kept, so they are still there after restarting the editor.

### Comparing builds

**Show All** lists every stored build with how much it grew or shrank. Each row
is compared against the row below it, so the newest build sits at the top and
reports the change since the previous one.

To compare two specific builds, pin them. The first pin stays at the top as the
baseline, and pinning another build drops it into the second slot, so you can
hold one build fixed and click through the others to compare against each.

## License

[MIT](LICENSE.md) (c) Andre Leandro
