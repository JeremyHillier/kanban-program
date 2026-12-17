using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.Views;
using KanbanApp.ViewModels;

namespace KanbanApp;

public partial class App : Application
{
    // Never read, and deliberately so: this holds the single-instance mutex alive for the life of
    // the process. Dropping it because it "looks unused" would let the GC collect the mutex and
    // silently break the guard that stops two copies writing to the same database.
    private static Mutex? _instanceMutex;
    private static bool _crashPromptOpen; // see DispatcherUnhandledException below
    private static readonly CrashLog _crashLog = new(); // one entry per burst of the same error (Services/CrashLog)
    private string _dbPath = string.Empty; // the open task file, for the crash log

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Nothing ends the app until it says so. A message or the splash may be the first window up,
        // and WPF would otherwise make it the main window and close the app with it.
        // OnMainWindowClose is set once the board is showing.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Tooltips stay up long enough to read a few lines; WPF's own 5 seconds hides the longer ones
        // mid-sentence. One value for every control, so none needs its own.
        ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(20000));

        if (e.Args.Length > 1 && e.Args[0] == "--seed-data-folder")
        {
            SeedDataFolder(e.Args[1]);
            Shutdown();
            return;
        }

        // A task link clicked in Outlook or an email: Windows starts this copy with the link as its argument.
        var taskLink = e.Args.FirstOrDefault(TaskLinks.IsLink) ?? e.Args.FirstOrDefault(TaskFileType.IsOpenableFile); // a link, or an emailed task file or an export that was opened

        // The emails saved by the Add to Kanban button in classic Outlook, to be made into one task (Services/AddTaskRequest).
        var addTaskPaths = taskLink is null ? AddTaskRequest.FromArguments(e.Args) : [];
        var addTaskWaiting = addTaskPaths.Count > 0 && AddTaskRequest.WaitingFromArguments(e.Args); // Ctrl was held: the task starts in Waiting

        _instanceMutex = new Mutex(true, $"KanbanTaskBoard-{AppChannel.Name}", out var createdNew);
        if (!createdNew)
        {
            if (taskLink is not null && TaskLinkForwarder.TrySend(taskLink))
            {
                Shutdown(); // the open copy has it
                return;
            }

            if (addTaskPaths.Count > 0)
            {
                // The open copy may still be starting, so this waits for it. Every path goes separately and the open copy gathers them.
                if (TaskLinkForwarder.TrySendAll(addTaskPaths.Select(path => AddTaskRequest.Message(path, addTaskWaiting)).ToList(), AddTaskRequest.WaitForOpenCopy))
                {
                    Shutdown();
                    return;
                }
                AddTaskRequest.Discard(addTaskPaths);
            }

            Dialogs.Tell(null, "Already Open", $"{AppChannel.DisplayName} is already open.\n\nLook for it on the taskbar.");
            Shutdown();
            return;
        }

        // Must run before any window loads - it works by class handler, so it only affects windows
        // whose Loaded fires after this point.
        Theming.DialogBand.Register(); // the title band on every dialog; before the copyright line, which goes round it
        Theming.DialogCopyright.Register();
        Theming.WindowFit.Register(); // every window stays inside its screen, buttons and all
        Theming.WindowReveal.Register(); // no white box while a window draws itself
        Views.HelpKey.Register(); // F1 opens Help from any window, at the section about it
        Views.AccessKeys.Register(); // Alt+underlined letter presses a button, in every window

        TaskLinks.Register(); // so a link to a task opens this copy
        TaskFileType.Register(); // and so does an emailed task file

        var config = AppConfig.Load();
        Theming.ButtonColours.Apply(config.ButtonColours); // this PC's button colours, before the main window opens
        var startPath = config.FileToOpenAtStartup;
        config.SwitchTo(startPath); // the open file, and when it was opened
        config.Save();

        var db = new DatabaseService(startPath);
        _dbPath = db.DbPath;
        WatchForFreezes();
        if (db.IsFromNewerApp && !ConfirmOpenNewerTaskFile(db))
        {
            Shutdown();
            return;
        }

        GiveEveryTaskAnId(db);

        if (db.ForeignKeyUpgradeProblem is { } upgradeProblem)
        {
            Dialogs.Tell(null, "Task File Not Updated", upgradeProblem, DialogTone.Warning);
        }

        CleanUpOldDbFileAfterMove(db.DbPath);

        DispatcherUnhandledException += (_, ex) =>
        {
            var inARow = LogCrash(_dbPath, ex.Exception);
            ex.Handled = true;

            // A layout error repeats on every frame and leaves the board frozen. When the board is shown as blocks, the
            // blocks are set aside until the app restarts and the board is drawn as ordinary columns, so it can be used.
            if (CrashLog.IsLayoutError(ex.Exception) && inARow == 5 && MainWindow is MainWindow board && board.DataContext is MainViewModel { IsBlocksOn: true } boardModel)
            {
                board.Dispatcher.BeginInvoke(() =>
                {
                    boardModel.SetAsideBlocksForThisSession();
                    board.ShowStatus("The board could not be drawn as blocks, so it is shown as columns until the app is restarted");
                }, DispatcherPriority.Background);
            }

            // One fault can arrive as a burst of the same error. While the prompt is open the rest are only logged,
            // so it is answered once rather than once for each.
            if (_crashPromptOpen) return;
            _crashPromptOpen = true;
            const string text = "Something went wrong, but the app is still open and your tasks are safe.\n\n"
                                + "Would you like to email a problem report? You see the email before anything is sent.";
            bool report;
            try
            {
                report = Dialogs.Confirm(null, new DialogMessage("Something Went Wrong", text)
                {
                    Tone = DialogTone.Warning, Detail = ex.Exception.Message, Yes = "Email a Report", No = "Not Now",
                });
            }
            catch (Exception)
            {
                // The app's own window may be what is failing: the plain Windows message box still asks.
                report = MessageBox.Show(text + "\n\n" + ex.Exception.Message, "Something Went Wrong",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
            }
            finally
            {
                _crashPromptOpen = false;
            }
            if (!report) return;

            try
            {
                ProblemReport.Compose(MainWindow is { IsLoaded: true } owner ? owner : null, _dbPath);
            }
            catch (Exception reportEx)
            {
                // Never let the report itself raise another unexpected-error prompt.
                LogCrash(_dbPath, reportEx);
            }
        };

        var showSplash = db.GetFlag("ShowSplash", true);
        var splashDelayMs = db.GetInt("SplashDelayMs", 1800);

        if (!showSplash)
        {
            ShowBoard(db, taskLink, addTaskPaths, addTaskWaiting);
            return;
        }

        var splash = new SplashWindow();
        splash.Show();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(splashDelayMs) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();

            ShowBoard(db, taskLink, addTaskPaths, addTaskWaiting);

            splash.Close();
        };
        timer.Start();
    }

    // The board becomes the main window, and closing it from now on ends the app.
    private void ShowBoard(DatabaseService db, string? taskLink, IReadOnlyList<string> addTaskPaths, bool addTaskWaiting)
    {
        var main = new MainWindow(db);
        MainWindow = main;
        main.ShowBoard(); // full screen if it was left so in this file on this PC, or Settings says to start that way
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        OpenLinkWhenReady(main, taskLink, addTaskPaths, addTaskWaiting);
    }

    // Another task file in place of the open one, without restarting: the board window is closed and a new
    // one built on the new file. The old window's Closing runs as usual (its backup, its view state), and it
    // closes first so its hot key and link hooks are released before the new window takes them.
    internal bool SwitchTaskFile(string path, MainWindow? current)
    {
        if (current is not null && AppConfig.ArePathsEqual(path, current.Db.DbPath)) return false;

        DatabaseService db;
        try
        {
            db = new DatabaseService(path);
        }
        catch (Exception ex)
        {
            Dialogs.Tell(current, "File Not Opened", "The task file could not be opened, so the app keeps the one it has.", DialogTone.Error, ex.Message);
            return false;
        }
        if (db.IsFromNewerApp && !ConfirmOpenNewerTaskFile(db)) return false;
        GiveEveryTaskAnId(db);
        if (db.ForeignKeyUpgradeProblem is { } upgradeProblem) Dialogs.Tell(current, "Task File Not Updated", upgradeProblem, DialogTone.Warning);

        var config = AppConfig.Load();
        config.SwitchTo(path);
        config.Save();
        _dbPath = db.DbPath;

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        HelpWindow.CloseOpen();
        current?.Close();
        var main = new MainWindow(db);
        MainWindow = main;
        main.ShowBoard(); // the new file's own layout: where its board was, and full screen if it was left so
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        return true;
    }

    // The link that started this copy opens its task once the board is up and idle; so do the emails that Outlook's
    // Add to Kanban button started it with, which open the New Task window.
    private static void OpenLinkWhenReady(MainWindow main, string? taskLink, IReadOnlyList<string> addTaskPaths, bool addTaskWaiting)
    {
        if (taskLink is null && addTaskPaths.Count == 0) return;
        main.Dispatcher.BeginInvoke(() =>
        {
            if (taskLink is not null) main.OpenFromOutside(taskLink);
            foreach (var path in addTaskPaths) main.QueueAddTaskFromOutlook(path, addTaskWaiting);
        }, DispatcherPriority.ApplicationIdle);
    }

    // A task file from before every task had a permanent ID is given them all, once, after a backup
    // (the ID is what a link to a task is made of). With no backup the IDs are simply made as they are
    // needed, so nothing is changed that could not be put back.
    private static void GiveEveryTaskAnId(DatabaseService db)
    {
        try
        {
            if (db.CountTasksWithoutId() == 0) return;

            BackupService.CreateBackupBeforeUpdate(db.DbPath);
            db.EnsureEveryTaskHasAnId();
        }
        catch
        {
            // Not worth stopping the app for: a task gets its ID the first time one is asked of it.
        }
    }

    // A newer copy of the app has used this task file (another PC, or a downgrade). This copy
    // doesn't know about whatever that one stores, so it says so before anything is edited. The
    // safe answer, closing, is the default.
    private static bool ConfirmOpenNewerTaskFile(DatabaseService db) =>
        Dialogs.Confirm(null, DialogMessage.AskDanger("Newer Task File",
            NewerTaskFileMessage(db.NewerAppVersion, DatabaseService.RunningAppVersion), "Open It Anyway", "Close the App"));

    internal static string NewerTaskFileMessage(string? newerVersion, string thisVersion) =>
        $"This task file was last used by a newer version of the app{(string.IsNullOrWhiteSpace(newerVersion) ? "" : $" ({newerVersion} or later)")}.\n\n" +
        $"This PC is running version {thisVersion}. If you carry on, tasks you change here can lose details that only the newer version knows about.\n\n" +
        "It is safer to close now and update this PC first, from the download page. Open the task file anyway?";

    private static string VersionForLog => $"{ProblemReport.AppVersion} ({AppChannel.DisplayName})";

    // A freeze raises no error, so it is watched for from outside the window thread (Services/FreezeWatch). Not under a
    // debugger, where every breakpoint would be one.
    private void WatchForFreezes()
    {
        if (System.Diagnostics.Debugger.IsAttached) return;
        RecentActions.Register(this);
        new FreezeWatch(Dispatcher, () => VersionForLog, text => CrashLog.Append(ProblemReport.CrashLogPath(_dbPath), text)).Start();
    }

    // Writes the error to crash.log (once per burst of the same error, with the app version) and says how many times in a
    // row it has now come.
    private static int LogCrash(string dbPath, Exception ex)
    {
        var (text, inARow) = _crashLog.Record(ex, DateTime.Now, VersionForLog);
        if (text is not null) CrashLog.Append(ProblemReport.CrashLogPath(dbPath), text);
        return inARow;
    }

    private static void SeedDataFolder(string dataFolder)
    {
        if (AppConfig.ConfigFileExists()) return; // Never touch an existing configuration (e.g. on an upgrade).

        new AppConfig { DbPath = Path.Combine(dataFolder, "kanban.db") }.Save();
    }

    private static void CleanUpOldDbFileAfterMove(string currentDbPath)
    {
        var config = AppConfig.Load();
        if (string.IsNullOrEmpty(config.PendingCleanupPath)) return;

        if (string.Equals(Path.GetFullPath(config.PendingCleanupPath), Path.GetFullPath(currentDbPath), StringComparison.OrdinalIgnoreCase))
        {
            // Safety guard: never delete the file that's actively in use.
            config.PendingCleanupPath = null;
            config.Save();
            return;
        }

        try
        {
            if (File.Exists(config.PendingCleanupPath))
            {
                File.Delete(config.PendingCleanupPath);
            }

            var oldAttachmentsDir = DatabaseService.GetAttachmentsDir(config.PendingCleanupPath);
            var currentAttachmentsDir = DatabaseService.GetAttachmentsDir(currentDbPath);
            if (!string.Equals(Path.GetFullPath(oldAttachmentsDir), Path.GetFullPath(currentAttachmentsDir), StringComparison.OrdinalIgnoreCase)
                && Directory.Exists(oldAttachmentsDir))
            {
                Directory.Delete(oldAttachmentsDir, recursive: true);
            }

            config.PendingCleanupPath = null;
            config.Save();
        }
        catch
        {
            // Leave PendingCleanupPath set so cleanup is retried on the next startup.
        }
    }
}
