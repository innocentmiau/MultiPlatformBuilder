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

The window lists Windows, Linux, macOS, WebGL and Android, and only enables the
ones whose build module is installed. WebGL and Android are shown only when
Switch platform per build is on, see below. Selected platforms are built
one after another with the scenes enabled in Build Settings. The output paths
are resolved from three templates (parent folder, platform folder, executable
name) that support the `%VERSION%`, `%PLATFORM%` and `%PRODUCT%` placeholders.
Settings are saved per project in `ProjectSettings/MultiPlatformBuilder.asset`.

## Using Multi-Platform Builder

1. Open the window from **Tools > Build > Multi-Platform Builder**.
2. Check the platforms you want to build.
3. (Optional) Change the builds root, or adjust the folder and executable name
   templates. The preview section shows the resolved output path per platform.
4. (Optional) Set the options: development build, compression, clean the platform folder
   before building, abort the sequence on the first failure, reveal the output
   folder when done, open the build report when done, switch platform per build.
5. (Optional) Use the version section to bump the last component of the app
   version (for example `0.1.5` to `0.1.6`).
6. Click **Build Selected**.

## Compression

The Compression option decides how Unity stores the player data, and is passed to the
build together with the Development Build option, so the two can be combined freely.

- **None** adds nothing. Desktop player data is then not compressed at all, while
  Android falls back to Unity's own ZIP compression.
- **LZ4** is fast to build and meant for test builds.
- **LZ4HC** makes the smallest builds and takes longer to build, meant for releases.
  This is the default, also for settings saved before the option existed.

It is lossless. The data is decompressed in chunks as the player reads it.

WebGL ignores the option. Unity always packs the data the same way there, so the LZ4
options make no difference, and compresses the download with Brotli or Gzip on top. That
is set under **Player Settings > Publishing Settings > Compression Format**.

## Reading the results

Each result row shows the platform, success or failure, the total build size and
the duration, plus the resolved output path. The **Reveal** button opens that
build's folder in the file browser.

## Running on Windows or macOS

The package behaves the same on every editor platform. Paths are normalised to forward
slashes everywhere, which Windows accepts, and path comparisons follow the file system:
case insensitive on Windows and macOS, case sensitive on Linux.

Folder and file names are sanitised against a fixed set of characters rather than the
set the current machine happens to disallow, so the same templates produce the same
folder names on every machine and a name made on Linux can still be checked out on
Windows.

Which platforms you can build is decided by the modules installed in the Unity Hub, not
by the machine you are on. A Windows editor with the Linux and Mac modules installed
builds all three, the same as a Linux editor would.

One thing to watch on Windows: the default templates nest two folders with long names
under the builds root, and Unity's own build output goes several folders deeper again.
On a project already living in a deep path this can run into the 260 character path
limit, which surfaces as a build error from Unity rather than from this package.
Shortening the Parent Folder and Platform Folder templates, or putting the builds root
somewhere shallow, is the fix.

## Undo

Ctrl+Z steps back through changes made in the two tool windows: any build
option, the platform checkboxes, the builds root, the version bump and pinning a
build in the comparison.

A step is only recorded when a control actually changes value. The window
assigns its settings on every repaint, so recording every assignment would push
a step per frame and bury the rest of the editor's history.

Undoing a setting also writes the restored value back to
`ProjectSettings/MultiPlatformBuilder.asset`. Without that the object in memory
would go back while the file on disk kept the value that was just undone.

Two things are deliberately left out:

- **Looking at a report.** Sorting, searching, changing tab and walking into
  folders are ways of viewing a report rather than changes to one, and would
  bury real work behind a run of view changes.
- **Appearance settings.** Those live in EditorPrefs, which the undo system
  cannot see. Unity's own preferences behave the same way.

## Icons and button colours

Both windows draw Unity's own icons next to the platforms, the asset types and
the actions, and tint the buttons by what they do:

- **Blue** is the button the window exists for, such as Build Selected.
- **Green** only looks, opens or reveals, and never changes anything.
- **Yellow** changes something outside the window, such as writing a new version
  into Player Settings.
- **Red** deletes something, such as cancelling a run or clearing the reports.

The tint goes on through `GUI.backgroundColor`, which multiplies the button's
own background rather than replacing it, so it reads as a wash and the buttons
still look like the rest of the editor.

Spacing is handled in one place rather than per button. Every button drawn through the
package gets room around its label, a gap from the button next to it, and a margin from
the window border, so nothing reads as cramped and a slip of the mouse lands on nothing
rather than on the wrong button. Buttons size themselves to their content, so adding an
icon to one can never clip its text.

Breadcrumbs and sortable column headers are deliberately left untinted. They are
navigation rather than actions, and colouring them would make the colours mean
less everywhere else.

All of it is adjustable under **Preferences > Multi-Platform Builder**, reachable
from **Appearance...** in the builder options:

- **Icons** on or off, and **Icon size**.
- **Button colours** on or off.
- **Button height** for the main action buttons.
- A preview of all four meanings, and a reset to defaults.

These live in EditorPrefs rather than the project settings, since they are how
one person likes their editor rather than anything about the project, so they
follow you between projects and are never committed.

Icon size is a cap rather than a scale. Unity's editor icons come in several
native sizes, some of them 64 pixels, and an IMGUI control sizes itself to fit
its content, so an uncapped icon makes the button around it enormous. Both
windows draw inside a scope that caps every icon, which is why a missing or
oversized icon can never change a control's height.

## Switch platform per build

By default the active build target is left untouched between builds to avoid
domain reloads. That keeps a run fast, but it has a real cost: Unity defines the
built-in scripting symbols of the **active** platform only, and building another
platform does not change them. A Windows build made while the editor is on Linux
is compiled with `UNITY_STANDALONE_LINUX` defined and `UNITY_STANDALONE_WIN`
missing, so any platform specific `#if` takes the wrong branch. Assembly
definition platform constraints are resolved the same way.

For Windows against Linux this often goes unnoticed, since both define
`UNITY_STANDALONE` and most code does not branch on the specific desktop OS. It
matters as soon as something does, such as a Steamworks wrapper or a native
plugin binding guarded by `UNITY_STANDALONE_WIN`.

**Switch platform per build (slower, accurate)** turns that off. The editor is
switched to each platform before it is built, so every build is compiled with
the symbols and assets meant for it.

### How a switching run behaves

1. The platform you are already on is built first, which saves one switch.
2. The editor switches to the next platform. This recompiles scripts and
   reimports assets, and the C# domain is reloaded. The editor stays open, no
   restart is involved.
3. The queue picks itself back up after each reload and builds the next
   platform, repeating until the list is done.
4. If **Switch back to \<platform\> when done** is on, which it is by default,
   the editor returns to the platform you started on before the report opens.

The queue lives outside the builder window, so closing the window mid run does
not strand the project on the wrong platform. **Cancel Remaining Builds** stops
the sequence and restores your original platform.

### What it costs

Every switch recompiles scripts and reimports assets for the target platform,
which can take several minutes the first time for a large project. Unity caches
imported assets per platform, so subsequent switches are much faster as long as
`Library` is intact. Expect `Library` to grow.

### If scripts fail to compile after a switch

This is the case the option exists for, so it is also where per platform code
can fail to compile. If that happens the sequence pauses, because the queue only
resumes once assemblies load again. Fix the compile errors and it continues on
the next successful compile, or open the builder window and use **Cancel
Remaining Builds** to stop and go back to your original platform.

### WebGL and Android

WebGL and Android only appear in the platform list while this option is on. Both
differ from the desktop targets in scripting symbols, scripting backend and
asset formats far too much for a cross target build to produce a working result,
so offering them without switching would only ever produce broken builds.

WebGL builds into its platform folder directly rather than to a named
executable, so the Executable Name template does not apply to it.

Android writes a single file, either an `.apk` or an `.aab`. Which one depends
on Unity's App Bundle setting, surfaced here as **Android App Bundle (.aab)**
when Android is selected. The output extension follows that setting whenever the
path is resolved, because Unity refuses a build whose path does not match the
file it is about to write.

Building Android needs the Android Build Support module with its SDK, NDK and
OpenJDK sub options installed. The Unity Hub manages those, and the platform
checkbox stays disabled until they are there.

Note: platform switching is not available when Unity runs in batch mode, so this
option cannot be used from a headless command line build.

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

### Folders

The **Folders** tab answers a different question from the asset list: not which
single file is biggest, but which part of the project is heaviest.

It starts at the top and shows each folder with the total size of everything
inside it. Click a folder to go into it, use the breadcrumb or **Up** to come
back out. Following the biggest number down leads you to whatever is actually
responsible, without having to know where to look first.

This catches things a flat list hides. A folder holding fifty medium textures
can easily outweigh the single largest asset in the build, and no row in the
asset list would stand out.

Folders and the loose files in the current folder share one size scale, so the
bars can be compared with each other. **Focus** works on folders too.

### Output Files

The **Output Files** tab lists every file Unity wrote to the build folder, with
its role and size, biggest first, and a size by role breakdown above the list.

This is the other half of the picture. The asset list only covers content Unity
serialized from your project, which on a desktop build is often a small slice of
the total. The engine runtime, the compiled assemblies and the packed data files
all show up here instead, which is why the summary line points at this tab for
the difference.

### Build Steps

The **Build Steps** tab shows how long each phase of the build took, nested the
way Unity ran them, with a bar per step relative to the longest one. Errors and
warnings logged during a step are counted next to its name, and their text is on
the next tab.

This is the fastest way to see why a slow target is slow. IL2CPP based targets
such as WebGL usually spend most of the build in code generation and native
compilation rather than in anything to do with your assets.

### Errors and warnings

The last tab holds everything Unity logged while building that platform, in the
order it was logged, with an icon and the build step each message came from. It
is named **Errors**, **Warnings** or **Log** for whatever that build produced, so
a failure is visible from the tab bar without opening it. The
text is selectable, **Errors Only** hides the warnings, and **Copy Log** puts what
is currently shown on the clipboard as plain text.

This is the tab that exists because of platform switching. Every switch reloads
the domain and Unity clears the console with it, so with **Switch Platform Per
Build** on, the errors from a failed build are wiped by the switch to the next
platform, or by the switch back at the end. The console ends up empty and the
only thing left is a failure count, which used to leave building that platform
by hand as the only way to find out what went wrong.

Opening a report that has a failure in it lands on the platform that failed with
this tab already showing, and the results list in the builder window puts a
**Show Errors** button next to any build that failed. The one line summary beside
a failed result carries the first error as well, so the common case does not need
the report opening at all.

The log is capped at 400 messages per platform, since a build that goes wrong
early can log thousands and each one is stored as text. Errors are kept before
warnings when the cap is reached, so the line worth reading is never the one that
gets dropped, and the counts above the list always come from the build itself
rather than from what was kept. Messages below warning level are not stored at
all, and a single message longer than 4000 characters is cut short.

Reports made before this was added still open, their log tab says the text was
not stored and the counts beside each build step are all they have.

### A few things to keep in mind

- One source asset can serialize many objects into the build (a prefab brings
  its components, a model brings meshes). All of them are summed into that
  asset's single row, and the tooltip shows how many objects it was.
- Rows named `(built-in ...)` are objects with no source asset, such as engine
  built-in resources and generated data. They cannot be focused.
- Scripts appear as small `MonoScript` entries. The real cost of code is in the
  managed assemblies, not in these rows.
- The asset list is usually a small slice of the build. A desktop player carries
  the engine runtime and the compiled code on top, which routinely accounts for
  most of the total, so the summary line splits the two out. Only the asset part
  is itemised, since that is the part you can act on by changing import settings
  or removing content.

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
