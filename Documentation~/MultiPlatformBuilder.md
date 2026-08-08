# Multi-Platform Builder

Multi-Platform Builder is an editor-only tool that builds the selected platforms
in sequence into a versioned, organized folder structure. Each build lands in its
own per-platform folder under a shared version folder, for example:

```
Builds/
  Build_v0_1_5/
    Build_v0_1_5_Windows/
      MyGame.exe
    Build_v0_1_5_Linux/
      MyGame.x86_64
```

## How it works

The window lists the standalone platforms (Windows, Linux, macOS) and only
enables the ones whose build module is installed. Selected platforms are built
one after another with the scenes enabled in Build Settings. The output paths
are resolved from three templates (parent folder, platform folder, executable
name) that support the `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders.
Settings are saved per project in `ProjectSettings/MultiPlatformBuilder.asset`.

## Using Multi-Platform Builder

1. Open the window from **Tools > Build > Multi-Platform Builder**.
2. Check the platforms you want to build.
3. (Optional) Change the builds root, or adjust the folder and executable name
   templates. The preview section shows the resolved output path per platform.
4. (Optional) Toggle the options: development build, clean the platform folder
   before building, abort the sequence on the first failure, reveal the output
   folder when done, open the build report when done.
5. (Optional) Use the version section to bump the last component of the app
   version (for example `0.1.5` to `0.1.6`).
6. Click **Build Selected**.

## Reading the results

Each result row shows the platform, success or failure, the total build size and
the duration, plus the resolved output path. The **Reveal** button opens that
build's folder in the file browser.

Note: the active build target is left untouched between builds to avoid domain
reloads, so platform specific `#if` code is compiled for the active target, not
the target being built.

## Build report

Unity hands back a `BuildReport` when a build finishes, and its `packedAssets`
list describes every object that was serialized into the player, along with the
source asset each one came from. Multi-Platform Builder reads that list right
after each build (it only stays valid until the next one runs), groups the
objects by source asset and stores the result.

### Opening the report

Open the window from **Tools > Build > Build Report**, from the **Open Build
Report** button in the builder window, or automatically after a build by
enabling **Open Report When Done**.

The build dropdown at the top picks which stored build to look at. Below it,
one tab per platform that was built, so a Linux only build shows a single tab.

### Reading the table

**Size By Type** totals the build per category (texture, mesh, audio, script and
so on), which is usually the fastest way to see where the weight is.

The table below lists one row per source asset:

- **File** - the asset file name, hover it for the full project path.
- **Type** - the category the asset was sorted into.
- **Size** - the packed size, which is what the asset actually costs in the
  build after compression settings and import settings are applied. This is not
  the size of the file on disk in the project.
- **Focus** - selects and pings the asset in the Project window.

Click a column header to sort by it, click again to flip the direction. The
default is size descending. The toolbar has a type filter and a search field,
and **Copy List To Clipboard** exports whatever the table currently shows as
tab separated values.

### A few things to keep in mind

- One source asset can serialize many objects into the build (a prefab brings
  its components, a model brings meshes). All of them are summed into that
  asset's single row, and the tooltip shows how many objects it was.
- Rows named `(built-in ...)` are objects with no source asset, such as engine
  built-in resources and generated data. They cannot be focused.
- Scripts appear as small `MonoScript` entries. The real cost of code is in the
  managed assemblies, not in these rows.

### Comparing builds

**Show All** in the toolbar switches the window to a list of every stored build
and what its size did.

The rule is the same for every row: a row is compared against the row directly
below it. With nothing pinned the list is newest first, so the top row tells you
how the latest build compares to the one before it.

Pinning is how you compare two builds that are not next to each other. A pinned
build is parked at the top of the list, in pin order. The first pin acts as the
baseline and stays put, and pinning any further build swaps it into the second
slot, so you can hold one build fixed and click through the rest to compare
against each in turn. Unpinning the baseline promotes the second pin into its
place. **Clear Pins** drops back to the plain newest first list.

Comparison is done one platform at a time, with a tab for every platform found
across the stored builds. A build that did not include the selected platform
shows `not built` and is skipped for the delta. Growth is shown in red and
shrinkage in green, since a smaller build is the better outcome.

**Open** on any row leaves the comparison and loads that build's asset
breakdown.

### Where reports are stored

Reports are written to `Library/MultiPlatformBuilder/BuildReports` as JSON, one
file per build plus an `index.json`. The last 10 builds are kept and older ones
are deleted automatically. `Library` is not version controlled but does survive
restarting the editor, so reports stay available between sessions.
