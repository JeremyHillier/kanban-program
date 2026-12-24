using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

public partial class MainWindow : Window
{
    private Point _dragStartPoint;
    private readonly DatabaseService _db;

    private readonly TimeAlertTracker _timeAlerts = new();
    private readonly DispatcherTimer _dueTimeTimer = new() { Interval = TimeSpan.FromSeconds(15) };

    public MainWindow(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        var mainViewModel = new MainViewModel(db);
        DataContext = mainViewModel;
        mainViewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.IsSwimlanesOn)) ApplyBoardScroll(); };
        mainViewModel.DoneRefused += QueueDoneRefused; // a task waiting on an open task can't be finished: say why
        ApplyBoardScroll();

        // Anything whose time had already passed before the app opened is left to the startup
        // reminder list rather than also popping a time alert on the first tick.
        _timeAlerts.MarkAnnounced(mainViewModel.GetCardsPastDueTime());
        _dueTimeTimer.Tick += DueTimeTimer_Tick;
        _dueTimeTimer.Start();

        RestoreWindowBounds();
        InitializeSetupCloseRequest();
        InitializeTaskLinkReceiver();
        Closing += (_, _) =>
        {
            _dueTimeTimer.Stop();
            SaveWindowBounds();
            var viewModel = DataContext as MainViewModel;
            viewModel?.SaveLastViewState();
            viewModel?.ForgetRedo(); // erases the new tasks whose creation was undone and never redone

            if (viewModel is { AutoBackupEnabled: true })
            {
                BackupService.CreateBackup(_db.DbPath, viewModel.BackupRetentionCount);
            }
        };
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;

        // Both of these are deferred for the same reason: showing a modal dialog synchronously here
        // would block before the splash screen (still on screen at this point) gets a chance to
        // close. Queued in order, so What's New is dealt with before the reminder list appears.
        if (viewModel.ShouldShowWhatsNewOnStartup())
        {
            Dispatcher.BeginInvoke(() => ShowWhatsNew(viewModel), DispatcherPriority.ApplicationIdle);
        }

        CheckForUpdatesOnStartup(viewModel);

        if (!viewModel.ShowDueReminders) return;

        var dueCards = viewModel.GetDueReminders();
        if (dueCards.Count == 0) return;

        Dispatcher.BeginInvoke(() => ShowReminders(dueCards, viewModel), DispatcherPriority.ApplicationIdle);
    }

    // Where this task file's board was last left on this PC ("Board" placement, MainViewModel.WindowPlacement),
    // or, for a file from before that was kept, the four size and position settings every PC shared.
    private bool _openMaximized;

    private void RestoreWindowBounds()
    {
        var viewModel = (MainViewModel)DataContext;
        var placement = viewModel.WindowPlacement(BoardPlacementKey) ?? LegacyBounds();
        if (placement is not { } p) return;

        Width = Math.Clamp(p.Width, MinWidth, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(p.Height, MinHeight, SystemParameters.VirtualScreenHeight);
        if (WindowPlacementMemory.IsOnAScreen(p.Left, p.Top, Width))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = p.Left;
            Top = p.Top;
        }
        _openMaximized = p.Maximized;
    }

    private (double Left, double Top, double Width, double Height, bool Maximized)? LegacyBounds()
    {
        double Read(string key, double fallback) =>
            double.TryParse(_db.GetSetting(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : fallback;

        if (_db.GetSetting("WindowWidth") is null) return null;
        return (Read("WindowLeft", double.NaN), Read("WindowTop", double.NaN), Read("WindowWidth", Width), Read("WindowHeight", Height), false);
    }

    private const string BoardPlacementKey = "Board";

    // Shows the board and, after it is up (so un-maximizing returns to the remembered size), maximizes it when it
    // was left full screen in this task file on this PC, or when Settings says always start full screen.
    public void ShowBoard()
    {
        Show();
        if (_openMaximized || (DataContext as MainViewModel)?.StartFullScreen == true) WindowState = WindowState.Maximized;
    }

    private void SaveWindowBounds()
    {
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        (DataContext as MainViewModel)?.SaveWindowPlacement(BoardPlacementKey, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            WindowState == WindowState.Maximized);
    }

    // Fit to Window shares the board's width among the task columns, so the board reports it
    // whenever it changes (window resized, button column shown or hidden, buttons moved sides).
    private void BoardScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged) PassBoardWidth();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private DispatcherTimer? _statusMessageTimer;

    // Deferred like every other board change made from a click, and says what it took back, since
    // the card that changed may be scrolled out of view or in another column.
    private void UndoLastAction()
    {
        if (DataContext is not MainViewModel viewModel || !viewModel.CanUndo) return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (viewModel.Undo() is not { } undone) return;

            ShowStatusMessage($"Undid: {undone}");
        }), DispatcherPriority.Background);
    }

    // Does again what Undo last took back (Ctrl+Y, or Redo under Undo).
    private void RedoLastAction()
    {
        if (DataContext is not MainViewModel viewModel || !viewModel.CanRedo) return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (viewModel.Redo() is not { } redone) return;

            ShowStatusMessage($"Redid: {redone}");
        }), DispatcherPriority.Background);
    }

    // For App, which tells the user when it has drawn the board as columns after a layout error.
    internal void ShowStatus(string message) => ShowStatusMessage(message);

    // The short line at the foot of the board ("Undid: ...", "Added: ..."), gone after a few seconds.
    private void ShowStatusMessage(string message)
    {
        if (DataContext is not MainViewModel viewModel) return;

        viewModel.StatusMessage = message;
        _statusMessageTimer?.Stop();
        _statusMessageTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _statusMessageTimer.Tick += (timer, _) =>
        {
            ((DispatcherTimer)timer!).Stop();
            viewModel.StatusMessage = string.Empty;
        };
        _statusMessageTimer.Start();
    }

    // The banner's filter line is centred under the title. It may be as wide as the gap between the
    // counts on the left and their mirror image on the right; past that it trims with "..." and the
    // tooltip has the whole of it.
    private void HeaderGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not FrameworkElement header) return;
        FilterSummaryPill.MaxWidth = Math.Max(160, header.ActualWidth - 2 * (HeaderStats.ActualWidth + 16));
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if (DataContext is not MainViewModel viewModel) return;

        var dialog = new DashboardWindow(viewModel) { Owner = this };
        dialog.ShowDialog();
    }

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
    }
}
