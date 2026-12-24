# Kanban Task Board

WPF (.NET, `net10.0-windows`) desktop kanban app, SQLite-backed via `Microsoft.Data.Sqlite`. Personal project, developed from two computers with this folder synced via OneDrive and pushed to GitHub (`origin` = `JeremyHillier/kanban-program`, a public repo).

This file holds the rules. How each feature is built, and why, is in `docs/FEATURE-NOTES.md`: before changing a feature, search it for the feature's name and read its entry; after building or changing one, update its entry there, not here.

## Working across two computers

- **Git via GitHub is the source of truth, not OneDrive.** OneDrive also raw-syncs the `.git` folder since the whole project sits inside OneDrive — that's a secondary convenience, not the sync mechanism. `git pull` at the start of a session. Don't leave uncommitted work sitting around between sessions on either machine.
- **Auto-push**: the user wants every commit pushed to GitHub immediately after it's made, without asking first — standing instruction, not a one-off. Push right after each commit on both machines.
- **One version number until it is published** (the user's standing practice, 2026-12-08). Bump `<Version>` in `src\KanbanApp\KanbanApp.csproj` only when the current version is already out (`gh release view v<Version> --repo JeremyHillier/kanban-task-board-downloads`). Until then every change goes into that same unpublished version and adds its lines to that version's CHANGELOG entry. The first change after a Saturday publish bumps it: patch for fixes, minor for features.
- If you ever see a stuck `index.lock`, weird "bad object", or other git corruption, it's almost certainly OneDrive's file-level sync colliding with git's own writes to `.git` (e.g. both machines touching it near-simultaneously). Recover via `git fsck` / re-clone from GitHub if needed; don't try to hand-fix `.git` internals.
- This file and `docs/FEATURE-NOTES.md` are the persistent shared brief between sessions and machines. Claude Code loads this file at the start of every session in this repo; read the notes entry for the area you work on. Session history and Claude's memory do **not** sync between machines - only files do.
- Commit messages here are doing real work as a paper trail (e.g. `Fix the real cause of the quick-edit freeze` → `Fix the actual cause...`) — keep them descriptive; `git log` is the fastest way for a session on the other machine to re-orient.
- If a commit fails with "unable to append to .git/logs/HEAD: Invalid argument", retry with `git -c windows.appendAtomically=false commit` (same flag on push). It is the OneDrive collision above.
- Never use `git stash -u` or `git worktree` in this folder: OneDrive syncs the half-made state to the other machine. To compare against an older commit (a render, a behaviour), use a separate clone outside OneDrive.

## Build

`dotnet build` from the repository root builds `KanbanApp.slnx`: the app in `src\KanbanApp`, the classic Outlook add-in in `src\KanbanOutlookAddIn` (.NET Framework 4.8, because Outlook loads it into its own process) and the tests in `tests\KanbanApp.Tests`. No special setup beyond the SDK.

## Tests

`dotnet test tests/KanbanApp.Tests --blame-hang-timeout 5m` (xUnit, references the app project). Run it before committing; the full suite takes about 3 minutes. The hang limit makes a stuck test fail with its name instead of stalling the run (and the Saturday refactor run with it). Tests never touch the real task file: they use `new DatabaseService(path)` against a `TempFolder`. They never talk to Outlook or write the registry either: a module initializer (`NoOutlookCalls`, in `OutlookButtonSettingsTests`) swaps out `OutlookReadState.Mark`; give any new call to another program, and any new registry write, the same kind of swappable hook.

**A test must never open a modal prompt**: nothing answers it, so the run hangs for good. That means no `ShowDialog()`, no `Dialogs.*` call, and no `Close()` on a window that has unsaved changes - Settings, the task window, prompts and Imported Tasks ask "Close without saving?" first. Check the result and leave the window open, as `SettingsCardButtonsTests` does. If a test must reach code behind a prompt, add a swappable hook for the question rather than showing it. Anything needing `MainViewModel` goes in `[Collection(WpfCollection.Name)]` and wraps its body in `wpf.Run(...)`, because the view model applies its theme through `Application.Current` and WPF objects are thread-bound. Internals are visible to the test assembly (`AssemblyInfo.cs`), so pure helpers can be `internal static` rather than public.

## Changelog

`CHANGELOG.md` is embedded in the exe and its last five versions are shown to users on the What's New screen. Write entries for customers: what changed for them, in plain words, as short bullets. Implementation detail belongs in the commit message, not here. Older entries from before this rule contain developer wording; they no longer appear in What's New.

Layout (from 0.116.5): `## <version> — <date>`, a blank line, the summary as `> - ` lines (one point per line, no wrapping or bold), a blank line, then optional detail as `- ` lines. What's New shows only the `> - ` lines (`ReleaseNotes.Parse`); a version without any (everything before 0.116.5) shows its `- ` lines instead. The download page's release notes take both, with the `> ` removed (the awk line under Publishing does this).

These bullets are also published as the release notes on the public download page, so write them website-ready: professional, complete sentences a customer or prospect could read cold. Lead with "New:", "Improved:" or "Fixed:" where it helps. No first person, no slang, no mention of tests, internals, the developer or how the change was requested - only what the product now does.

## Legal documents (public): standard for this program

`Legal/EULA.txt` and `Legal/PRIVACY.txt` are public. They are shown in the program, in the installer and as web pages on the company website, which generates those pages from the two files. Treat every word as published.

- **Layout, which the website generator relies on.** Line 1 is the program name in capitals, line 2 is `END-USER LICENCE AGREEMENT` or `PRIVACY NOTE`, then a blank line, then `Last updated: <Month D, YYYY>`. Section headings are capitals on a line of their own, numbered in the licence (`2. BETA VERSIONS`), with a blank line before and after. Paragraphs are separated by blank lines and are not indented. Lettered lists use two spaces then `(a)`. Bullet lists in the privacy note use lines starting `- `. The contact block comes last and starts at the left margin with `Jeremy Hillier Consulting Inc`. No draft notes and no copyright line.
- **Licence order.** Opening paragraph, `THE MAIN POINTS` (a short summary that points at the sections), then 1. Your licence, 2. Beta versions while the program is a beta, and the remaining sections. The main points must stay in step with the sections they cite, including the section numbers.
- **Beta versions (section 2).** Betas are free of charge. Later versions may need a paid licence, announced on the download page first. Ending the beta never stops an installed version working. People should be sent to the download page, not given the installer. Feedback may be used freely. Keep this wording identical to the download page's "Beta terms, in short" box.
- **Liability is nil (owner's decision, 2026-11-07).** The exclusions name the company, Jeremy Hillier personally, and the owners, directors, officers, employees and contractors. The cap reads: "The total liability of Jeremy Hillier Consulting Inc, of Jeremy Hillier personally, and of everyone acting for either of them, for all claims arising from or related to the Software or this agreement is nil: zero Canadian dollars (CAD $0), whether or not you have paid for a licence and however the claim is made." The paragraph about consumer-protection rights that cannot be waived stays as it is. The main points say: "Our liability is nil. Neither we nor Jeremy Hillier personally are liable for lost data, lost profits or any other loss, and our total liability is CAD $0, whether or not you have paid (section N)." Do not change this without the owner's say-so.
- **Keep every claim true.** Every statement about where data is kept, internet use, updates, support and third-party components must match the code. Any change to network use or to what is stored must update `PRIVACY.txt` (and the licence if it is affected) in the same commit. The companion document is always called the Privacy Note, and the licence contains the phrase "the Privacy Note supplied with the Software" once, which the website turns into a link.
- **When either file changes.** Update `Last updated:` in that file, bump the version, add a customer-wording summary line to the CHANGELOG, build the installer as usual, and tell the user that the website's licence and privacy pages need regenerating in a website session.
- **A test pins the key wording.** A unit test reads both files from the embedded resources and checks that the licence contains "CAD $0", "Jeremy Hillier personally" and "THE MAIN POINTS", that both files start with the program name in capitals and a `Last updated:` line, and that the company name and support address match `AppInfo`.
- **Public wording everywhere.** CHANGELOG summary lines (`> - `) are published as release notes: customer wording, complete sentences, no code names or internals, no mention of the developer or of how a change was requested.
- **Standalone.** Never name any other program in this repo (code, docs, UI, legal text).

## Installers

`installer/build-installers.ps1` defaults to `-Channels Production` only, and that's the desired behavior now — the user no longer needs the Test channel installer built as a matter of course. Just run it with no `-Channels` arg. Only pass `-Channels Test` or `-Channels Production,Test` if the user explicitly asks for a Test build for some specific reason.

After building, say where the installer is and stop there. Never ask whether to install it on this PC, never offer to, and never run it: the user always installs it themselves. Do not ask to publish either: since 2026-11-27 versions are published once a week, by the Saturday refactor run (see below).

**Code signing is on** (Azure Artifact Signing since 2026-11-20; `installer/Signing.ps1`, `installer/signing.json`). Every Production build signs the exe, the Outlook add-in DLL, Setup and the uninstaller, verifies them, and stops rather than produce an unsigned installer. Never switch it off and never enter credentials: each build PC has its own `az login`. A Claude shell started before the signing tools were installed has a stale PATH, so prepend `C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin` for that run. Details, and what a second build PC needs, are under Build and Setup in `docs/FEATURE-NOTES.md`.

**Only the newest 5 installers are kept** in `installer\Output` (standing instruction): `installer\Trim-Installers.ps1` runs at the end of every build, counts per channel by version, and sends older ones to the Recycle Bin (the user's choice; restore from there or rebuild from the commit if one is ever needed).

Keep `CHANGELOG.md` newest first: Setup's What's New page depends on it (see Build and Setup in the notes).

## Publishing a release to the download page

Public download page: https://hillierconsulting.ca/kanban.html. It reads the latest release from the **public** repo `JeremyHillier/kanban-task-board-downloads` through the GitHub API, so publishing a release there is all it takes. The website itself never needs redeploying for a new version.

- **Published once a week** (the user's routine since 2026-11-27): an ordinary session builds the installer, commits and pushes, and stops there without asking. The Saturday refactor run (the scheduled task `kanban-weekly-refactor`) publishes whatever version is waiting. Publish from an ordinary session only when the user asks for it in so many words. Changes made during the week share the one unpublished version number.
- Prerequisite: the GitHub CLI. Check with `gh auth status`. If it is missing or not signed in, tell the user to run `winget install --id GitHub.cli` and then `gh auth login` (once per computer), and stop.
- Only Production channel installers are ever published, never the Test build.
- Tag is `v<Version>` from `src\KanbanApp\KanbanApp.csproj`. First check `gh release view v<Version> --repo JeremyHillier/kanban-task-board-downloads`. If that version is already released, ask before replacing its file (`gh release upload v<Version> "<installer>" --clobber --repo ...`); a real change should normally get a version bump instead.
- Release notes are that version's bullets from `CHANGELOG.md`, copied as written (customer wording, lines starting with `- `, which the page shows as a list), summary first. Write them to a temp file and pass `--notes-file`:
  `awk '/^## <Version> /{f=1;next} /^## /{if(f)exit} f && /^(> )?- /{sub(/^> /,""); sub(/\r$/,""); print}' CHANGELOG.md > <temp file>`
- Publish with:
  `gh release create v<Version> "installer/Output/Kanban Task Board-Setup-<Version>.exe" --repo JeremyHillier/kanban-task-board-downloads --title "Kanban Task Board <Version>" --notes-file <temp file> --latest`
- Never mark it `--prerelease` or `--draft` (the page only picks up the latest full release). Never push source code or anything other than the installer to that repo; the code lives in `kanban-program` (public on GitHub since 2026-10).
- Afterwards confirm with `gh release view` and tell the user it is live at https://hillierconsulting.ca/kanban.html.

## Demo video

`tools/DemoVideo` makes the short basics video. Read its README and the Demo video entry in `docs/FEATURE-NOTES.md` before using it. When the look of the app changes noticeably, re-record.

## Architecture

Standard MVVM:
- `Models/` — plain POCOs (`CardItem`, `Project`, `Goal`, `Flag`, `Person`, `SubTaskItem`, `CardLink`, `KanbanColumn`, `CustomField`, `SavedReportView` and so on).
- `ViewModels/` — `ObservableObject`/`RelayCommand` base, one VM per model, plus `MainViewModel`, which is one partial class split by concern into some forty `MainViewModel.<Concern>.cs` files (`.Cards`, `.Columns`, `.Settings`, `.SettingsSnapshot`, `.Undo`, `.Filters`, `.Sidebar` and so on).
- `Views/` — one Window per feature (XAML + code-behind). Big windows are partial classes split by concern the same way: `MainWindow` (in the project root: `MainWindow.xaml.cs` holds start-up, window size and position, the status line and undo; `.CardActions`, `.CardMenus`, `.DragDrop`, `.Keyboard`, `.Sidebar`, `.Dialogs`, `.Reminders`, `.OutlookAddTask` and others), `AddTaskWindow` (`.xaml.cs` holds the constructors, change tracking, the unsaved-changes prompt and Save; `.Schedule`, `.SubTasks`, `.Related`, `.People` and others), `TimelineWindow`, `SettingsWindow` (`.TaskFile`, `.Folders`) and `ReportBuilderWindow` (`.SavedViews`, `.Dates`, `.Statistics`). List the folder to see the current files, and put a new handler in the file for its concern rather than back in the main `.xaml.cs`. Dashboard and Report/Print logic live mostly in Views' code-behind rather than dedicated ViewModels — an inconsistency with the rest of the app, not a bug.
- `Services/` — `DatabaseService` (SQLite, schema migration via ad hoc `MigrateColumn` calls, no formal migrations table; the links between tables are foreign keys, declared in `DatabaseService.ForeignKeys.cs` and enforced on every connection, with a one-time backed-up rebuild for older files - see Conventions, Database), `AppConfig` (bootstrap JSON: DB path, pending cleanup path), `AppChannel` (`#if TEST_CHANNEL` selects Production/Test data folder + mutex), `ReportService` (three partials: `ReportService.cs` picks, sorts and groups the rows; `.Preview` draws the FixedDocument for Preview/Print; `.Pdf` is the PDFsharp export, which reads Segoe UI straight from `%Windows%\Fonts` — fragile if that font isn't installed there; all word-wrapping, including the printed Timeline's, goes through `Services/TextWrap`), `ViewModels/PriorityList` (the task file's own priorities, highest first - see Priorities under Key conventions; never spell the names out), `ImportService` (ClosedXML Excel template + import).
- `Theming/ThemeManager.cs`, `Converters/`.
- `src\KanbanOutlookAddIn` — the Add to Kanban button in classic Outlook: a plain COM add-in (no VSTO), .NET Framework 4.8, built, signed and installed by the Production build. It hands the selected emails to the app, with a note of which emails they are; the app marks them read once the task is saved, if Settings say so. See the Add to Kanban button in `docs/FEATURE-NOTES.md`.

## Rules that apply everywhere

Each has a fuller entry in `docs/FEATURE-NOTES.md`.

- **Words on screen:** "task", not "card"; "task file", not "database"; "person", not "assignee". The Timeline is called Gantt to users, while its classes, files, settings keys and `HelpSection_Timeline` keep the Timeline name.
- **Dialog footers follow Windows** (`WindowLayoutTests`): one right-aligned commit row, the main action first (`IsDefault`), Cancel or Close last (`IsCancel`). Buttons that act on the content go in a left-aligned group in the same footer, with Help leftmost. Close when nothing is pending, Cancel when unsaved edits are dropped.
- **One look across windows** (`DialogStandardTests`): footer buttons `MinWidth="96" Padding="14,6"`, the footer 12 below the content, a margin of 12, button labels in Title Case. Inputs: TextBox and ComboBox `Padding="6"`, DatePicker `Padding="4"`; buttons in a window's body `Padding="10,6"`, 8 apart. Compact rows keep smaller padding on purpose to match what sits beside them: the board's filter bar, the Imported Tasks grid, the task window's recurrence line, the Calendar and Gantt toolbars, and Clear Dates beside date boxes.
- **Where the cursor is:** a blue border means the cursor is in that box, and nothing else may be blue for another reason: mouse-over is grey. `Theming/FocusLook.cs` does it for every window; never give a box its own focus or hover colours. Every text box has a 2px border (implicit styles in App.xaml), and Windows' dashed focus line is off wherever the blue border shows (`FocusLook.DropDashedLine`, the Button and TabItem styles). A new kind of box joins in `FocusLook.Part`.
- **Keys:** access keys are a `_` in Content plus `AccessKeys.Bind(this)` after `InitializeComponent`, never WPF's own (they also fire on the bare letter). Board shortcuts live in `MainWindow.Keyboard.cs`. Every shortcut is listed in Help's Quick keys box and in its button's tooltip (`KeyboardShortcutTests`).
- **Tooltips:** one shared template and one app-wide show duration; never set `ToolTipService.ShowDuration` on a control. Say what the control does; the shortcut in parentheses ends the first sentence; no full stop on a one-sentence tooltip. Close, Cancel and OK never get one.
- **Help** opens through `HelpWindow.Open` and is never modal: never `ShowDialog()` it. A feature change updates the bullets of every screen it affects, in the same commit.
- **Windows opened with `Show()`** need a Click handler on Close: `IsCancel` only closes a window opened with `ShowDialog()`.
- **Walking up from `OriginalSource`:** a `Run` is not a `Visual`, so use `current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current)`.
- **Undo and Redo:** any new action that changes tasks calls `using var undo = RecordUndo(label, cards)` before changing anything; Redo then covers it too. A new stored task field is added to `CardViewModel.TakeValuesFrom` and `BuildCardViewModel`.
- **A new task field:** `EditableCardFields` in `DatabaseService.Cards.cs`, the `GetCards` reader, `MigrateColumn` (and raise the file format), `CardItem`/`CardViewModel`, `MainViewModel.AddCard`/`EditCard`/`PersistCard`, and `CardFieldsRoundTripTests`.
- **Settings:** every preference is specific to the task file (the user's rule, 2026-12-20): it lives in the task file's `Settings` table, so each file has its own. `config.json` (`AppConfig`) only holds what is needed before a task file opens (which file, the file list, the templates folder), and the registry only what Windows reads without the app (Start when Windows starts). Button colours moved into the file in 0.188.0. On/off values go through `GetFlag`/`SetFlag`, numbers through `GetInt`. A new Settings preference must also join `SettingsSnapshot`, or Cancel keeps it.
- **Managed lists** (projects, goals, people, flags) go through `ManagedList` and the one `ManageListWindow` (`ManagedListKind`); names are unique whatever their capitals. Never copy a Manage window for a new list.
- **Never write `Cards.Who`.** It is kept only for an old one-time migration; people are `WhoId` and `CardPeople`.
- **Speed:** keep the number of elements proportional to what is on screen. The board's lists are virtualized, and accessibility tools build a peer for every element when a second window opens.
- **Rendering windows outside the app** (to check a layout): see Testing windows outside the app in the notes. Never construct `KanbanApp.App` in a harness.

## Parked ideas (the user's, not yet built - do not start without being asked)

- **Timeline / project-management suggestions still to offer** (user said "remember the remainder and remind me later", 2026-10-23; **mention these at the start of the next session or whenever Timeline work comes up, and ask which to build**): (1) ~~drag to reschedule~~ BUILT 0.162.0; (2) progress on bars - fill each project/goal bar by the share of tasks done (finished and archived included); (3) dependencies - "B waits for A" as connector arrows, warning when a date cannot be met (the links themselves exist since 0.165.0 as Related tasks, "depends on"; only the drawing on the Timeline is missing); (4) status colours - green/amber/red bars from today vs progress vs target; (5) baseline - save the plan and later show a thin grey original bar under the current one. Built already from the same list: Timeline filters, project start/target/milestones, export (0.153.0), drag to reschedule (0.162.0).

- **Web companion for the iPhone** (branch `web-companion`, 2026-12-12; the plan is `docs/WEB-COMPANION.md` on that branch only). A Home Screen web page to add tasks and mark them done; the desktop app stays the only writer to the task file and applies what the phone queued. Nothing is built. Do not build it, and do not merge the branch into master, until the user asks; hosting, sign-in and the other open decisions in that note are theirs to make.

- **Stop Outlook asking before it opens a task link** (parked 2026-10-16, user's call: come back to it later). Outlook shows its security notice on every click of a `kanbantask://` link; it has no "don't ask again". Office has a trusted-protocol entry that should stop it: an empty key `Trusted Protocols\All Applications\kanbantask:` under `Software\Policies\Microsoft\Office\16.0\Common\Security`. **Found so far:** a normal user can only *read* `HKCU\Software\Policies` (Administrators/SYSTEM have write), so it needs a one-time UAC elevation; the same key under `HKCU\Software\Microsoft\Office\16.0\Common\Security` (user-writable) is **not honoured** (tested with a throwaway scheme: the click waited on the prompt). **Not yet verified:** that the Policies key really silences the prompt - a UAC attempt from the tool session did not go through, so the user was given a one-line `reg add` to try as administrator and has not reported back. If it works, the plan is an off-by-default Settings button (explain it first; UAC prompt; a second button to remove it), written by an elevated `reg.exe`, never silently. Machine is Microsoft 365 Home, Office 16.0, user is an administrator.

## Known rough edges

- Report / Print bypass MVVM (logic in code-behind) — inconsistent with the rest of the app, not urgent to fix but don't copy the pattern forward. The Dashboard no longer does: its numbers are `Services/DashboardData.cs` (unit-tested in `DashboardDataTests`), its drawing `Views/DashboardCharts.cs`.
- No DB migration versioning — fine at current scale, but there's no rollback story if a migration ever needs undoing.
- The Dashboard's colours were measured for colour-blind separation and contrast; re-check any change the same way (Known rough edges, in detail, in the notes).

## Conventions

How the program is laid out and built (recorded 2026-09-27). Before adding a convention, screen,
service or document, check this section and keep to it.

- **Layout:** `KanbanApp.slnx` at the root; the app in `src\KanbanApp`; the Outlook add-in in `src\KanbanOutlookAddIn`; tests in `tests\KanbanApp.Tests`;
  `installer\` with `build-installers.ps1`, the `.iss` and `Signing.ps1`; `CHANGELOG.md`, `CLAUDE.md`,
  `README.md` at the root; `docs/FEATURE-NOTES.md` for the feature notes. .NET 10, `Nullable` and `ImplicitUsings` on, no `LangVersion`. `.editorconfig`
  and `.gitattributes` set UTF-8 without BOM, CRLF, 4 spaces, no trailing whitespace.
- **Code style:** file-scoped namespaces that follow the folder; one type per file, partial classes split
  by concern with a `.Concern.cs` suffix; Allman braces; `_camelCase` private fields; primary constructors
  where they read well. Comments explain why; `//` comments throughout, `///` summaries where they help.
- **View models:** `ObservableObject` (`OnPropertyChanged`, `SetField`) and `RelayCommand` (the
  `Action<object?>` and `Action` constructors, `CanExecuteChanged` on `CommandManager.RequerySuggested`),
  one file each, in `ViewModels`.
- **App info and channel:** `Services/AppInfo` (`ProductName`, `Company`, `Website`, `DownloadPageUrl`,
  `SupportEmail` support@hillierconsulting.ca, `InfoEmail` info@hillierconsulting.ca, `Copyright` with
  the year from the clock). `Services/AppChannel` picks Test or Production at build time
  (`-p:AppChannel=Production`; plain builds are Test) with its own `%LocalAppData%\KanbanApp[.Test]\config.json`
  and data folder, and a " (Test)" suffix on screen.
- **Startup:** one mutex `KanbanTaskBoard-<Channel>`; `ShutdownMode.OnExplicitShutdown` until the board is
  showing, then `OnMainWindowClose`; a backup before the task file's structure is changed; the main
  window; What's New once per version; the update check after the window is up.
- **Messages:** never `MessageBox.Show`. `DialogMessage` (the first paragraph is the point, in bold;
  "• " bullets; a path or an error in `Detail`; buttons named for what they do, never Yes/No) shown by
  `Dialogs` in `MessageWindow`. `AskDanger` makes the main button red and Enter choose the safe one. A
  test fails if `MessageBox.Show(` returns.
- **Window buttons never leave the screen** (0.120.1; a standing rule across the user's apps, not just
  this one). Every window is laid out as a Grid of two rows: the content in a `ScrollViewer` in a `*`
  row, and the buttons (Close, Cancel, Save, OK, the default and cancel buttons) in an `Auto` row
  beneath it, so a small screen or a large font scrolls the content and never the buttons. A
  DockPanel with the buttons docked Bottom and the ScrollViewer last is the same thing. Never put
  the buttons inside the ScrollViewer, and never rely on a fixed `Height` fitting. `Theming/WindowFit`
  is the safety net: a class handler on `Window.Loaded` caps every window's `MaxHeight`/`MaxWidth` at
  the work area of the monitor it is on (WPF units, DPI-aware) and moves a window that hangs past the
  edge back in - which is exactly why the content must scroll, or it gets clipped instead.
  `WindowLayoutTests` reads every window's XAML and fails on an action button inside a
  `ScrollViewer`; `WindowFitTests` shows real windows against the work area.
- **Main screen foot:** "Version x.y.z[ (Test)]", an About link, "© <year> Jeremy Hillier Consulting Inc".
  About shows the version, channel, file paths, both email addresses and the website. Every other dialog
  carries the copyright line bottom-right, stamped by a class handler on `Window.Loaded`
  (`Theming/DialogCopyright`).
- **Help:** short bullets under headings, one idea per bullet, never a paragraph. F1 in any window, and the
  Help button at the bottom left of every working window, open Help at that window's section (`Views/HelpKey`,
  one class handler and a window-to-section map; `HelpButtonTests` reads every window).
- **Changelog:** newest first; `## <version> — <date>`; the summary as `> - ` lines (one point per line,
  no wrapping or bold, starting "New:", "Improved:" or "Fixed:" where it helps), then optional `- `
  detail. What's New shows the `> - ` lines only. The version changes only after the current one is
  published (see Working across two computers); a pure refactor ships as a "Maintenance release" line.
- **Database:** SQLite through Microsoft.Data.Sqlite; dates as `yyyy-MM-dd` text, timestamps as
  `yyyy-MM-dd HH:mm:ss`, bools as 0/1 in tables; the `FileFormat` setting stamps the newest format that
  has ever saved the file, only ever goes up, and brings a warning before a file a newer version has used
  is opened. Migrations are additive (`MigrateColumn`), with one exception: the links between tables are
  foreign keys (`DatabaseService.ForeignKeys.cs` holds the linked tables' definitions), enforced on every
  connection (`Foreign Keys=True`; the SQLite build in use has them on by default, so the upgrade
  connection says `False` explicitly), and a file from before they were declared is rebuilt once - backed
  up first, stray references tidied, checked with `PRAGMA foreign_key_check`, or left exactly as it was
  with the reason in `ForeignKeyUpgradeProblem`. Backups go through `SqliteConnection.BackupDatabase`
  into `Backups` beside the task file, newest N retained; `before-update` copies are never pruned.
  Microsoft.Data.Sqlite's default 30-second busy timeout applies everywhere. Never rewrite real data files
  to rename tables or change storage formats.
- **Installer:** Inno Setup, `{userpf}\Kanban Task Board`, `PrivilegesRequired=lowest`, one AppId per
  channel, the EULA as `LicenseFile`, signing through `Signing.ps1` once `installer\signing.json` exists;
  only Production installers are ever published.
