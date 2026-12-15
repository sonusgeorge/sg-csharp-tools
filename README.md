# SG Tools 2.0 (C#)

Revit add-ins written in C# against the Revit API. Each tool here is a rebuild of one I first made in pyRevit, in [sg-pyrevit-tools](https://github.com/sonusgeorge/sg-pyrevit-tools). Building the same tool twice is how I'm learning what pyRevit does for you and what a compiled add-in has to do for itself.

## Install

1. Download `SGToolsSetup-<version>.exe` from the [latest release](https://github.com/sonusgeorge/sg-csharp-tools/releases/latest).
2. Close Revit, then run the installer. It installs for your Windows user only, so it doesn't ask for administrator rights, and it adds SG Tools to every Revit from 2024 to 2027 it finds on the computer.
3. Start Revit and choose **Always Load** when it asks about SG Tools. The **SG Tools 2.0** tab appears on the ribbon.

Two warnings to expect, because neither the installer nor the add-in is signed with a paid code-signing certificate:

- Windows may show "Windows protected your PC" when you run the installer. Click **More info**, then **Run anyway**.
- Revit asks whether to load an add-in from an unknown publisher. Choose **Always Load**.

To remove it, go to **Settings → Apps → Installed apps → SG Tools 2.0 → Uninstall**. If you install a new version of Revit later, run the installer again.

## Tools

### View Number + Title

**Ribbon:** SG Tools 2.0 tab, Sheets panel

**The problem.** Revit won't let two views on a sheet share a Detail Number. To put the views on a sheet in order you have to park one view on a throwaway number, renumber the next, and come back to the first.

**What the tool does.** Pick a view on the sheet and type its new number. If another view already has that number, the two swap, and the tool handles the temporary number itself. The same box also changes the view's Title on Sheet.

It behaves the same as the pyRevit version; the [recording there](https://github.com/sonusgeorge/sg-pyrevit-tools#view-number--title) shows it in use.

**How to use it**

1. Open a sheet and click **View Number + Title**.
2. Click a view on the sheet.
3. Type the new number, the new title, or both. A notice tells you before you apply if the number belongs to another view and the two will swap.
4. Press Enter to apply. The tool goes straight back to waiting for the next view.
5. Press Esc when you're done.

Each change is one undo step. A legend has no Detail Number, so for a legend only the title can be changed.

While it waits for a click, a teal banner at the top of the drawing area says what to do. The pyRevit version uses the same banner.

**Tested in:** Revit 2024 and Revit 2027, in full. Written to be compatible with Revit 2025 and 2026: it builds for both, but I haven't run it in them yet.

### Auto Number Views

**Ribbon:** SG Tools 2.0 tab, Sheets panel

**The problem.** Once views have been moved around a sheet, their Detail Numbers no longer follow the layout. Putting them back in order by hand means renumbering every view, one at a time, around Revit's rule that two views can't share a number.

**What the tool does.** Numbers every view on the open sheet 1, 2, 3… by where it sits, in one go. You choose the reading order:

- **Columns first:** each column top to bottom, columns left to right.
- **Rows first:** each row left to right, rows top to bottom.

Views don't have to be lined up exactly: a view joins a column (or row) when its centre falls within the first view of that column.

It behaves the same as the pyRevit version; the [section there](https://github.com/sonusgeorge/sg-pyrevit-tools#auto-number-views) shows the window.

**How to use it**

1. Open a sheet and click **Auto Number Views**.
2. Click **Columns first** or **Rows first**. Your last choice is highlighted, so Enter picks it.
3. A teal banner at the top of the drawing area says how many views were numbered, and closes by itself.

All the changes are one undo step. Legends and schedules are skipped, and numbering always starts at 1. If the views are already in order, the tool says so and changes nothing. The last choice is kept in `%APPDATA%\SG Tools\auto-number-views.txt`, which uninstalling removes.

**Tested in:** Revit 2024 and Revit 2027, in full. Written to be compatible with Revit 2025 and 2026: it builds for both, but I haven't run it in them yet.

### Move to View

**Ribbon:** SG Tools 2.0 tab, Sheets panel

**The problem.** While annotating a sheet, it's easy to draw a text note or a detail line on the sheet itself instead of inside the view. It looks right until the view is moved: then the annotation stays behind. Fixing it by hand means cutting it, activating the view, pasting it aligned and checking the position, and a line drawn at paper size has to be redrawn at the view's scale.

**What the tool does.** It moves text notes and detail lines from the sheet into the view you click, in the same place on the paper and at the same printed size. From then on they move with the view.

It behaves the same as the pyRevit version; the [section there](https://github.com/sonusgeorge/sg-pyrevit-tools#move-to-view) describes it in more detail.

**How to use it**

1. Open the sheet and select the annotations. Or click **Move to View** first, select them, and click **Finish**.
2. Click the view to move them into.
3. A teal banner at the top of the drawing area says how many were moved, then closes by itself.

All the changes are one undo step.

**Good to know**

- Only text notes and detail lines (including arcs, circles and splines) drawn on the sheet itself can be picked. Dimensions, tags and revision clouds aren't moved.
- It works with plan, section, elevation, detail and drafting views, also when the viewport is rotated on the sheet. Legends, 3D views and views with a split crop region are refused with a message.
- You always click the target view yourself. Viewports can overlap, so the tool doesn't guess.
- If an annotation lies outside the view's box on the sheet, the tool asks before moving it, because inside the view the crop region may hide it.
- Text notes keep their type, formatting and leaders, and lines keep their line style. A 10 mm line on the sheet becomes a 1000 mm line in a 1:100 view, so it still prints 10 mm long.

**Tested in:** Revit 2027, in full. Written to be compatible with Revit 2024, 2025 and 2026: it builds for all three, but I haven't run it in them yet.

## The same tool, two ways

| | pyRevit | C# |
|---|---|---|
| How Revit runs it | pyRevit reads the script on every click | The code is compiled into a `.dll` that Revit loads at startup |
| Trying a change | Edit and click again | Close Revit, build, reopen |
| Ribbon tab and buttons | Folder names | Code in `App.cs` |
| Button picture | A file named `icon.png` | A picture packed into the `.dll` and loaded in code |
| Telling Revit it exists | Done by pyRevit | A hand-written `.addin` manifest |
| Transactions | `with revit.Transaction(...)` | `Start`, `Commit` and `RollBack` written out |
| The box | XAML file loaded by a Python class | The same XAML, compiled together with a C# class |
| Mistakes in names or types | Found when the line runs | Most are found when building |
| Several Revit versions | The same script runs in every version | One `.dll` per Revit version, each built from the same code |
| Remembering a choice | `script.get_config()` | A one-line text file in `AppData`, read and written by the tool |
| A message that closes by itself | `forms.show_balloon` | The teal banner, closed by a timer |

## How the project is laid out

```
SGTools/
  SGTools.csproj      project settings: which Revit, its .NET version, the Revit API packages, the copy-to-Revit step
  SGTools.addin       the manifest Revit reads at startup
  App.cs              runs at startup; builds the tab, panels and buttons
  Icons.cs            loads button pictures out of the dll
  Commands/           one class per tool, the selection filters, and Viewports.cs, the viewport code the tools share
  Dialogs/            windows: a .xaml layout plus its .xaml.cs logic
  Styles/             the shared SG Tools colours and styles
  Resources/          button pictures
installer/
  SGTools.iss         the Inno Setup script that builds the installer
```

## Build from source

You need the .NET 10 SDK. Revit itself isn't needed to build: the Revit API files come from NuGet (the `Nice3point.Revit.Api` packages), in the version that matches each Revit.

1. Clone this repository.
2. Close Revit.
3. In a terminal, go into the `SGTools` folder and build for your Revit version:

   | Revit | Command | .NET |
   |---|---|---|
   | 2027 | `dotnet build` | .NET 10 |
   | 2026 | `dotnet build -p:RevitVersion=2026` | .NET 8 |
   | 2025 | `dotnet build -p:RevitVersion=2025` | .NET 8 |
   | 2024 | `dotnet build -p:RevitVersion=2024` | .NET Framework 4.8 |

   The build goes to `bin\Debug\<version>`. If that Revit is installed, it is also copied into `%APPDATA%\Autodesk\Revit\Addins\<version>`; if not, the build says so with a warning.
4. Start Revit. When it warns about an unsigned add-in, choose **Always Load**. The **SG Tools 2.0** tab appears on the ribbon.

To build every version in one go (PowerShell):

```powershell
foreach ($v in 2024, 2025, 2026, 2027) { dotnet build -p:RevitVersion=$v }
```

To check that the code compiles while Revit is open, add `-p:SkipRevitCopy=true`, which skips the copy into Revit's folder. You can also open `SGTools/SGTools.csproj` in Visual Studio and build from there; it builds for Revit 2027.

### Building the installer

You also need [Inno Setup 6](https://jrsoftware.org/isinfo.php). The version number is set once, in `SGTools.csproj`; the installer reads it from the dll.

1. In the `SGTools` folder, make Release builds of all four versions:

   ```powershell
   foreach ($v in 2024, 2025, 2026, 2027) { dotnet build -c Release -p:RevitVersion=$v -p:SkipRevitCopy=true }
   ```

2. In the repository folder, compile the installer (the path is where winget installs Inno Setup for one user):

   ```powershell
   & "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\SGTools.iss
   ```

   The result is `installer\Output\SGToolsSetup-<version>.exe`, which goes on GitHub Releases rather than in the repository.

## What building it taught

- A Revit add-in is two things: a `.dll` with the code, and a small `.addin` manifest that tells Revit where the `.dll` is and which class to run.
- An add-in registers either as a command, which is one action under External Tools, or as an application, which runs at startup and can build its own ribbon tab.
- C# has to be compiled before Revit can use it, and a running Revit keeps the `.dll` locked, so every change means closing Revit first.
- C# makes you state the type of everything. A general element has to be cast, as in `(Viewport)doc.GetElement(...)`, before it can be used as a viewport.
- A window is one class split over two files, the XAML layout and the C# logic, joined by the word `partial`.
- pyRevit quietly does a lot: it loads the Revit API, opens and closes transactions, builds the ribbon from folders and makes Revit the owner of every window. In C# each of those has to be written out.
- The project file can be written by hand in about thirty lines: the .NET version, the two Revit API files, WPF, and a step that copies the add-in into Revit's folder after every build.
- The compiler catches a missing or misspelled name before Revit ever runs the code, but not a name written inside text. A styles file saved under the wrong name built fine and only failed when the window opened.
- C#'s `??` only replaces `null`. Python's `or` also treats an empty string as missing, so the C# version needs `string.IsNullOrEmpty` to do the same job.
- Two different classes can share a name. .NET and Revit both have an `OperationCanceledException`, so catching Esc needs Revit's full name, or the tool would catch the wrong one and crash.
- Code can subscribe to Revit's own events. Listening for `ThemeChanged` lets the button swap to its dark-theme picture the moment the theme changes.
- A window shown with `Show()` doesn't wait, unlike `ShowDialog()`, so the banner stays up while Revit waits for a click. Closing it in a `finally` block means it disappears however the tool ends.
- The window only receives text, never Revit objects. The command does all the Revit work, so each file has one job.

### Building for several Revit versions

- A `.dll` fits one Revit and one .NET: Revit 2024 runs on .NET Framework 4.8, 2025 and 2026 on .NET 8, 2027 on .NET 10. So the project builds once per version, from the same code, choosing .NET from a single `RevitVersion` setting.
- You can build for a Revit you don't have. The API files come from NuGet in every version, so building needs no Revit at all. Running it is another matter, which is why 2025 and 2026 are "written to be compatible with", not "tested".
- Project files have their own small language: settings you name yourself, `$(Name)` to read them, and `Condition` to use a line only when a test is true.
- Don't trust a folder to tell you what's installed. pyRevit had created `Addins\2026` on a machine without Revit 2026, so the copy step checks for `Revit.exe` instead.
- Older .NET means older C#. .NET Framework projects use C# 7.3, which has no `is not`; the 2024 build failed until `x is not ViewSheet` became `!(x is ViewSheet)`, which works everywhere.
- `dotnet build` hides plain messages in its short output, so a note that must be seen has to be a warning.
- A build only recompiles when a source file changed, and copying keeps the file's original time. An unchanged time in Revit's folder doesn't mean the build failed.

### Making an installer

- An installer doesn't do anything clever. It copies the same two files a build copies, into the same folders, and remembers them so they can be uninstalled.
- Debug and Release are the same code built two ways. Release builds, which the installer uses, get their own folders so they never mix with the test builds.
- Write the version number once. The installer reads it out of the dll, so the project file is the only place it changes.
- Installing into the user's own folders (`AppData`) needs no administrator rights.
- Inno Setup has its own short script, and anything beyond plain settings is written in Pascal: `begin` and `end` instead of braces, `:=` to set a value, `=` to compare, and functions must come before the code that uses them.
- Test what happens when things go wrong rather than guessing. With Revit open, the installer failed with "Access is denied" and the uninstaller left the dll behind, so both now check whether Revit is running and ask the user to close it.
- An installer's ID must never change. A new installer with the same ID replaces the old install; a different ID would leave two copies.

### Adding a second tool: Auto Number Views

- A second button is the moment for a helper. `AddButton` takes the parts that differ (name, text, command, picture, tooltip, help link), so each new tool is one call in `App.cs`. The theme swap now loops over a `Dictionary` of every button and its picture name instead of one stored button.
- Code shared by two tools moves into its own class. Reading and setting a Detail Number now lives in `Viewports.cs`, used by both commands, as `viewports.py` is in pyRevit. Moving it meant testing the first tool again.
- C# sorts with LINQ: `views.OrderBy(v => Centre(v, "x"))` is pyRevit's `sorted(views, key=lambda v: centre(v, "x"))`. A method can return two values at once as a tuple, `(double low, double high)`.
- A plain Revit `TaskDialog` with two command links was enough to make the logic work. The teal window came afterwards, as a separate step.
- pyRevit remembers settings and shows balloons for you. C# has neither built in, and Revit has no official balloon for add-ins, so the tool keeps the last choice in a small text file and reuses the teal banner, closed after three seconds by a `DispatcherTimer`. A window opened with `Show()` stays up after the command has finished.
- An empty `catch` usually hides a mistake. Here it is on purpose: if the remembered choice can't be read or saved, the tool carries on with the default, and a comment says why.
- The compiler names the line where it got confused, not always the line with the mistake. "`}` expected" came from a replacement that had swallowed the end of the method above it, and "already defined in this scope" from an old line left behind under its replacement.

### Rebuilding a third tool: Move to View

- A finished, fully tested pyRevit tool ports almost line for line. The fixes its stress test found (drafting views, rotated viewports, plans above level 0) came across with it, so they didn't have to be found again.
- The sheet-to-model conversion went into the shared `Viewports.cs`, because a later tool (Change Scale) needs the same conversion.
- Before writing any code, every Revit API member the tool uses was looked up in the API reference files of all four versions. A member can look missing when it lives on a parent class: a text note's `Coord` belongs to `TextElement`, and a detail line's `GeometryCurve` to `CurveElement`.
- C# needs a few small extras that Python does not: two `is` checks instead of `isinstance` with a list of types, a counting loop instead of `zip`, `1.0 / scale` instead of `1 / scale` (whole numbers divide to 0), and `.First()` to take the one id `CopyElements` returns.
- `annotation is TextNote note` checks the type and names the result in one step.
- `Transaction.Commit()` returns a status. The tool checks it, because Revit can refuse a change without raising an error.

## How these tools are made

I plan each tool and decide how it should behave, and an AI assistant (Claude) helps with the code: it explains each piece, and I type it in myself, one small piece at a time, building and testing in Revit as I go. I don't move on until I can explain what every part does. The first C# version of View Number + Title was written by the assistant; I then rebuilt it from a blank folder this way, starting with the project file and a Hello button. Auto Number Views was built this way from the start: the logic in three rounds, then the window, the remembered choice, the banner and the tooltip, each tested in Revit before the next. From Move to View on, the assistant writes the code files itself, one file at a time, and explains each piece in plain language before the next; I ask about anything unclear and run every build and test in Revit. The steps are adapted from Erik Frits's PROCESS framework for pyRevit tools.

## Licence

MIT. See [LICENSE](LICENSE).
