# Multi-Platform Builder

Editor-only Unity tool that builds the selected platforms in sequence into a
versioned, organized folder structure under `Builds/`, with **one folder per
platform**.

- Platform checkboxes that only enable platforms whose build module is installed
- Windows, Linux, macOS, WebGL and Android
- Customizable folder-name templates with `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders
- LZ4 or LZ4HC build compression, on by default
- Per-build results with total size and duration
- Build report showing which assets take up space, with one tab per platform
- Folder drill-down to find which part of the project weighs the most
- Output file and build step breakdowns, so the whole build is accounted for
- Errors and warnings kept with the report, so a failed build can still be read after
  the platform switch clears the console
- Optional per-platform switching so every build gets the right platform code
- Icons and colour coded buttons, both switchable
- Works the same from a Windows, macOS or Linux editor
- Settings saved per project


![Main Window](Documentation~/images/builderMain.png)

## Requirements

- Unity **6.3** (`6000.3`) or newer
- Editor-only: no runtime code or dependencies
- Runs from a Windows, macOS or Linux editor. Which platforms you can build depends on
  the modules installed in the Unity Hub, not on the editor you happen to be running

## Installation (Git URL)

In Unity, open **Window > Package Manager**, click **+ > Add package from git URL**,
and paste:

```
https://github.com/innocentmiau/MultiPlatformBuilder.git
```

To pin a specific release, append the tag:

```
https://github.com/innocentmiau/MultiPlatformBuilder.git#v1.9.2
```

Alternatively, add it directly to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.andreleandrodev.multiplatformbuilder": "https://github.com/innocentmiau/MultiPlatformBuilder.git#v1.9.2"
  }
}
```

You may also costumize the tool as you see fit:
![Preferences](Documentation~/images/preferencesSettings.png)

## Usage

1. Open **Tools > Build > Multi-Platform Builder**.
2. Check the platforms you want to build.
3. Adjust the folder and executable name templates if needed, using the
   `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders. The preview shows the
   resolved output path for each selected platform.
4. Click **Build Selected** and wait for the builds to finish. Each result shows
   status, size and duration, with a **Reveal** button to open the output folder.

## Compression

**Compression** sits next to **Development Build** and decides how the player data
is stored. It is lossless, and works with development builds too.

- **None**: no LZ4 compression, which makes the largest desktop builds.
- **LZ4**: fast to build, for test builds.
- **LZ4HC**: smallest, slower to build, for releases. This is the default.

On Android, **None** means Unity's own ZIP compression, which can come out slightly
smaller than LZ4HC but is slower to load.

WebGL ignores this setting, since the LZ4 options make no difference there. The
download is compressed with Brotli or Gzip instead, under **Player Settings >
Publishing Settings > Compression Format**.

## Accurate builds and WebGL

Unity only defines the scripting symbols of the platform the editor is currently
set to, and building a different platform does not change them. A Windows build
made while the editor is on Linux is compiled with `UNITY_STANDALONE_LINUX`
defined and `UNITY_STANDALONE_WIN` missing, so platform specific code takes the
wrong branch.

**Switch platform per build (slower, accurate)** fixes that by switching the
editor to each platform before building it. The platform you are already on is
built first, and **Switch back to \<platform\> when done** returns you to it
afterwards.

WebGL only appears in the platform list while this option is on, because a
WebGL build made without switching is always broken.

The cost is time: every switch recompiles scripts and reimports assets for that
platform, which can take several minutes the first time. Unity caches imported
assets per platform, so later runs are much faster. The editor stays open the
whole time, and the queue keeps going across the reloads, even if you close the
builder window.

## Build report

Every build writes a report of what ended up inside it, so you can spot the
assets that are worth shrinking.

Open it with **Tools > Build > Build Report**, or tick **Open Report When Done**
to have it pop up after each build. The window has one tab per platform that was
built, and lists every source asset with its file name, type and packed size,
biggest first. **Focus** selects and pings the asset in the Project window.

Reports are stored under `Library/MultiPlatformBuilder/BuildReports`. The last
10 builds are kept, so they are still there after restarting the editor.

![Build Reports](Documentation~/images/buildReportMain.png)

### When a build fails

Everything Unity logged while building is kept in the report, on its own tab, with
the errors first and the full text of each one selectable so it can be copied out.

This matters because of platform switching. A switch reloads the domain and Unity
clears the console with it, so a WebGL build that fails and then switches back to
Linux leaves nothing in the console to read. Opening a report that contains a
failure lands on the platform that failed with its log already showing, and the
builder window puts a **Show Errors** button next to any failed result.

### Comparing builds

**Show All** lists every stored build with how much it grew or shrank. Each row
is compared against the row below it, so the newest build sits at the top and
reports the change since the previous one.

To compare two specific builds, pin them. The first pin stays at the top as the
baseline, and pinning another build drops it into the second slot, so you can
hold one build fixed and click through the others to compare against each.

The platform tabs are listed in the same order as the platform list in the
builder, so they read the same way in both windows.


![Builds Comparison](Documentation~/images/buildReportCompare.png)

## License

[MIT](LICENSE.md) (c) Andre Leandro
