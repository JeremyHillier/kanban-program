using System.Windows.Controls;
using KanbanApp.Services;
using System.Windows.Media;

namespace KanbanApp.ViewModels;

// App-level settings: theme, layout, splash, default paths, confirmation toggles, and the
// remember-last-view persistence. See MainViewModel.cs for the shared state this reads/writes.
public partial class MainViewModel
{
    private bool _isDarkMode;
    private const string ButtonColoursKey = "ButtonColours";
    private string _buttonColours = Theming.ButtonColours.Names[0];

    // The button colours chosen in Settings (Theming.ButtonColours.Names), kept in the task file. Setting it saves and
    // shows it; Settings previews a choice with ButtonColours.Apply and only sets this on Save and Close.
    public string ButtonColours
    {
        get => _buttonColours;
        set
        {
            var name = Theming.ButtonColours.Normalise(value);
            _db.SetSetting(ButtonColoursKey, name);
            Theming.ButtonColours.Apply(name);
            SetField(ref _buttonColours, name);
        }
    }

    public bool IsDarkMode
    {
        get => _isDarkMode;
        private set
        {
            if (SetField(ref _isDarkMode, value))
            {
                OnPropertyChanged(nameof(ThemeButtonLabel));
            }
        }
    }

    public string ThemeButtonLabel => IsDarkMode ? "Light Mode" : "Dark Mode";

    private bool _isButtonsOnRight;
    public bool IsButtonsOnRight
    {
        get => _isButtonsOnRight;
        set
        {
            if (SetField(ref _isButtonsOnRight, value))
            {
                OnPropertyChanged(nameof(SidebarDock));
                OnPropertyChanged(nameof(SidebarCollapseGlyph));
                OnPropertyChanged(nameof(SidebarExpandGlyph));
                OnPropertyChanged(nameof(SidebarHideAlignment));
                OnPropertyChanged(nameof(SidebarGripMargin));
            }
        }
    }

    public Dock SidebarDock => IsButtonsOnRight ? Dock.Right : Dock.Left;

    private bool _isCompactCards;
    public bool IsCompactCards
    {
        get => _isCompactCards;
        set
        {
            if (SetField(ref _isCompactCards, value))
            {
                OnPropertyChanged(nameof(IsLargeCards));
                OnPropertyChanged(nameof(CardSizeButtonLabel));
            }
        }
    }

    public bool IsLargeCards => !IsCompactCards;
    public string CardSizeButtonLabel => IsCompactCards ? "Large Cards" : "Compact Cards";

    // "Hide Future": keeps tasks off the board until their start date arrives. A view setting like
    // card size - always remembered, and not touched by Clear Filters or custom filters.
    private bool _hideFutureTasks;
    public bool HideFutureTasks
    {
        get => _hideFutureTasks;
        private set
        {
            if (SetField(ref _hideFutureTasks, value)) OnPropertyChanged(nameof(HideFutureButtonLabel));
        }
    }

    // While hiding, the button says how many, so hidden tasks are never forgotten about.
    public string HideFutureButtonLabel => HideFutureTasks ? $"Show Future ({FutureTaskCount})" : "Hide Future";

    // How many tasks the setting is hiding (or would hide) right now - shown on the button's tooltip.
    public int FutureTaskCount => Columns.SelectMany(c => c.Cards).Count(c => c.IsNotStarted && c.CompletedAt is null);

    public void ToggleHideFutureTasks()
    {
        HideFutureTasks = !HideFutureTasks;
        _db.SetFlag("HideFutureTasks", HideFutureTasks);
        ApplyFilters();
    }

    // Called on a timer: when the date rolls over while the app is open, "today" has changed for
    // overdue highlighting, the Starts line and Hide Future, so bring them up to date.
    private DateTime _lastSeenDay = DateTime.Today;

    public void RefreshIfDayChanged()
    {
        if (_lastSeenDay == DateTime.Today) return;

        _lastSeenDay = DateTime.Today;
        RefreshDashboardStats();
        ApplyFilters();
    }

    private int _columnWidth = 310;
    public int ColumnWidth
    {
        get => _columnWidth;
        set
        {
            if (SetField(ref _columnWidth, value)) NotifyColumnWidthChanged();
        }
    }

    public void SetColumnWidth(int value)
    {
        ColumnWidth = Math.Clamp(value, SmallestColumnWidth, MaxColumnWidth);
        _db.SetSetting("ColumnWidth", ColumnWidth.ToString());
    }

    // Fit to window: the task columns share the board's width evenly and follow it as the window
    // is resized or the button column is shown or hidden. Off, every column is ColumnWidth wide.
    // Either way a board too narrow for its columns scrolls sideways.
    public const double ColumnGap = 12;             // each column's right margin on the board
    // The narrowest any task column can be. A card's six quick buttons need 147px plus the column and
    // card padding and the list's scrollbar (59px), so below about 210 they wrap onto two rows - the
    // four move buttons, then Done and Delete (two groups in a WrapPanel). At 160 the move buttons
    // still fit on one row and the card's text still reads; narrower and it doesn't.
    public const int SmallestColumnWidth = 160;
    public const int MaxColumnWidth = 800;

    // Fit to window shares the board out until each column would be narrower than this, and then
    // scrolls sideways instead. 240 keeps the buttons on one row; users with a small screen can
    // lower it (Settings) as far as SmallestColumnWidth to fit more on without scrolling.
    public const int DefaultMinFittedColumnWidth = 240;

    private int _minFittedColumnWidth = DefaultMinFittedColumnWidth;
    public int MinFittedColumnWidth
    {
        get => _minFittedColumnWidth;
        private set
        {
            if (SetField(ref _minFittedColumnWidth, value)) NotifyColumnWidthChanged();
        }
    }

    public void SetMinFittedColumnWidth(int value)
    {
        MinFittedColumnWidth = Math.Clamp(value, SmallestColumnWidth, MaxColumnWidth);
        _db.SetSetting("MinFittedColumnWidth", MinFittedColumnWidth.ToString());
    }

    private bool _isFitColumnsToWindow = true;
    public bool IsFitColumnsToWindow
    {
        get => _isFitColumnsToWindow;
        private set
        {
            if (SetField(ref _isFitColumnsToWindow, value)) NotifyColumnWidthChanged();
        }
    }

    public void SetFitColumnsToWindow(bool value)
    {
        IsFitColumnsToWindow = value;
        _db.SetFlag("FitColumnsToWindow", value);
    }

    private double _boardWidth;

    // Told by the board whenever its width changes.
    public void SetBoardWidth(double width)
    {
        if (!double.IsFinite(width) || Math.Abs(width - _boardWidth) < 0.5) return;
        _boardWidth = width;
        NotifyColumnWidthChanged();
    }

    // What the board actually draws each column at. A pixel is kept back so rounding on a scaled
    // display can't tip the row over the edge and bring up a scrollbar for nothing.
    public double EffectiveColumnWidth => FittedColumnWidth(IsFitColumnsToWindow, _boardWidth, ShownColumnCount, ColumnWidth, MinFittedColumnWidth);

    internal static double FittedColumnWidth(bool fit, double boardWidth, int columnCount, int fixedWidth, int minWidth = DefaultMinFittedColumnWidth)
    {
        if (!fit || boardWidth <= 0 || columnCount == 0) return fixedWidth;
        return Math.Max(minWidth, Math.Floor((boardWidth - 1) / columnCount - ColumnGap));
    }

    // Heights of the sidebar's multi-select filter lists, adjusted by dragging the grip under each.
    // Priority and Who share a row, so they share one height.
    public const double DefaultFilterListHeight = 140;
    public const double MinFilterListHeight = 50;
    public const double MaxFilterListHeight = 600;

    private double _projectFilterListHeight = DefaultFilterListHeight;
    public double ProjectFilterListHeight
    {
        get => _projectFilterListHeight;
        set => SetField(ref _projectFilterListHeight, ClampFilterListHeight(value));
    }

    // The Goal list starts shorter: most people have few goals.
    public const double DefaultGoalListHeight = 66;
    private double _goalFilterListHeight = DefaultGoalListHeight;
    public double GoalFilterListHeight
    {
        get => _goalFilterListHeight;
        set => SetField(ref _goalFilterListHeight, ClampFilterListHeight(value));
    }

    private double _priorityWhoFilterListHeight = DefaultFilterListHeight;
    public double PriorityWhoFilterListHeight
    {
        get => _priorityWhoFilterListHeight;
        set => SetField(ref _priorityWhoFilterListHeight, ClampFilterListHeight(value));
    }

    // How the Priority/Who row's width is shared: Priority's part, between 0.25 and 0.75 (Who has the rest).
    public const double DefaultPriorityListShare = 0.5;
    private double _priorityListShare = DefaultPriorityListShare;
    public double PriorityListShare
    {
        get => _priorityListShare;
        set
        {
            var clamped = double.IsFinite(value) ? Math.Clamp(value, 0.25, 0.75) : DefaultPriorityListShare;
            if (!SetField(ref _priorityListShare, clamped)) return;
            OnPropertyChanged(nameof(PriorityListWidth));
            OnPropertyChanged(nameof(WhoListWidth));
        }
    }

    public System.Windows.GridLength PriorityListWidth => new(PriorityListShare, System.Windows.GridUnitType.Star);
    public System.Windows.GridLength WhoListWidth => new(1 - PriorityListShare, System.Windows.GridUnitType.Star);

    // No rounding here: drags arrive in fractional steps on scaled displays, and rounding each one
    // away would leave the grip stuck.
    internal static double ClampFilterListHeight(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, MinFilterListHeight, MaxFilterListHeight) : DefaultFilterListHeight;

    // Called when a drag ends (not on every mouse move), so the database isn't written per pixel.
    public void SaveFilterListHeights()
    {
        _db.SetSetting("ProjectFilterListHeight", ProjectFilterListHeight.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _db.SetSetting("PriorityWhoFilterListHeight", PriorityWhoFilterListHeight.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _db.SetSetting("GoalFilterListHeight", GoalFilterListHeight.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _db.SetSetting("PriorityListShare", PriorityListShare.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static double LoadFilterListHeight(string? stored) =>
        double.TryParse(stored, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var height)
            ? ClampFilterListHeight(height)
            : DefaultFilterListHeight;

    // A window's size as it was last left (the Timeline, Settings), stored under "<key>WindowSize" as
    // "width,height,maximized". The position isn't kept: these windows always open centred on the board.
    // The heights the user dragged the task window's Task and Notes boxes to. Each task remembers its own
    // (TaskBoxHeights:<id>); a task without its own, and a new task, uses the last heights dragged for a new
    // task (TaskBoxHeights). Null until anything has been dragged.
    public (double Task, double Notes)? TaskBoxHeightsFor(int? cardId) =>
        (cardId is { } id ? ReadBoxHeights($"TaskBoxHeights:{id}") : null) ?? ReadBoxHeights("TaskBoxHeights");

    public (double Task, double Notes)? TaskBoxHeights => TaskBoxHeightsFor(null);

    private (double Task, double Notes)? ReadBoxHeights(string key)
    {
        var parts = (_db.GetSetting(key) ?? string.Empty).Split(',');
        return parts.Length == 2
            && double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var task)
            && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var notes)
            ? (task, notes) : null;
    }

    // Dragged while editing a task: that task's own heights. Dragged on a new task: the heights new tasks start with.
    public void SaveTaskBoxHeights(int? cardId, double task, double notes) =>
        _db.SetSetting(cardId is { } id ? $"TaskBoxHeights:{id}" : "TaskBoxHeights",
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Math.Round(task)},{Math.Round(notes)}"));

    // The Next Actions box's height, remembered the same way. Kept apart from the pair above so a copy of the app from
    // before the box existed still reads the pair.
    public double? NextActionsHeightFor(int? cardId) =>
        double.TryParse((cardId is { } id ? _db.GetSetting($"NextActionsHeight:{id}") : null) ?? _db.GetSetting("NextActionsHeight"),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var height) ? height : null;

    public void SaveNextActionsHeight(int? cardId, double height) =>
        _db.SetSetting(cardId is { } id ? $"NextActionsHeight:{id}" : "NextActionsHeight",
            Math.Round(height).ToString(System.Globalization.CultureInfo.InvariantCulture));

    public void SaveTaskBoxHeights(double task, double notes) => SaveTaskBoxHeights(null, task, notes);

    // Window sizes and places belong to the task file *and* the PC (two PCs on one file may have different
    // screens): read this PC's own value first, then the one shared by every PC (what older versions saved,
    // and where a PC that has none yet starts); always write this PC's own.
    private string? WindowSetting(string name) => _db.GetSetting($"{name}:{ThisComputer}") ?? _db.GetSetting(name);

    private void SaveWindowSetting(string name, string value) => _db.SetSetting($"{name}:{ThisComputer}", value);

    public (double Width, double Height, bool Maximized)? WindowSize(string key)
    {
        var parts = (WindowSetting(key + "WindowSize") ?? string.Empty).Split(',');
        if (parts.Length != 3) return null;
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        if (!double.TryParse(parts[0], System.Globalization.NumberStyles.Float, invariant, out var width)
            || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, invariant, out var height)
            || !double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return null;
        return (width, height, parts[2] == "1");
    }

    public void SaveWindowSize(string key, double width, double height, bool maximized)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return;
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        SaveWindowSetting(key + "WindowSize", $"{width.ToString(invariant)},{height.ToString(invariant)},{(maximized ? "1" : "0")}");
    }

    // A window's size *and* position as it was last left, stored under "<key>WindowPlacement:<PC>" as
    // "left,top,width,height,maximized" (WindowSetting). The board ("Board"), Gantt, Calendar, Dashboard,
    // Task Files, Report Builder and Settings (the last two by position only) use it, so each task file opens
    // its windows where they were left on this PC, full screen included.
    public (double Left, double Top, double Width, double Height, bool Maximized)? WindowPlacement(string key)
    {
        var parts = (WindowSetting(key + "WindowPlacement") ?? string.Empty).Split(',');
        if (parts.Length != 5) return null;
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var numbers = new double[4];
        for (var i = 0; i < 4; i++)
        {
            if (!double.TryParse(parts[i], System.Globalization.NumberStyles.Float, invariant, out numbers[i]) || !double.IsFinite(numbers[i])) return null;
        }
        if (numbers[2] <= 0 || numbers[3] <= 0) return null;
        return (numbers[0], numbers[1], numbers[2], numbers[3], parts[4] == "1");
    }

    public void SaveWindowPlacement(string key, double left, double top, double width, double height, bool maximized)
    {
        if (!double.IsFinite(left) || !double.IsFinite(top) || !double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return;
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        SaveWindowSetting(key + "WindowPlacement", string.Join(',',
            left.ToString(invariant), top.ToString(invariant), width.ToString(invariant), height.ToString(invariant), maximized ? "1" : "0"));
    }

    // How the Timeline was last left: Week, Day or Month view (Week by default), Summary or Detail
    // (Summary by default), and grouped by project (default) or goal. Each is saved as soon as it is switched.
    public TimelineZoom TimelineView => TimelineScale.Parse(_db.GetSetting("TimelineView"));

    public void SaveTimelineView(TimelineZoom zoom) => _db.SetSetting("TimelineView", zoom.ToString());

    public bool TimelineSummary => _db.GetFlag("TimelineSummary", true);

    public void SaveTimelineSummary(bool summary) => _db.SetFlag("TimelineSummary", summary);

    // How many months Month view shows (one of TimelineScale.MonthChoices; 6 by default).
    public int TimelineMonths => TimelineScale.ValidMonths(_db.GetInt("TimelineMonths", TimelineScale.MonthUnits));

    public void SaveTimelineMonths(int months) => _db.SetSetting("TimelineMonths", TimelineScale.ValidMonths(months).ToString(System.Globalization.CultureInfo.InvariantCulture));

    // The paper and orientation the Timeline was last printed on (this PC's usual paper, landscape, at first).
    public PageSetup TimelinePageSetup => PageSetup.Parse(_db.GetSetting("TimelinePageSetup"), System.Globalization.RegionInfo.CurrentRegion);

    public void SaveTimelinePageSetup(PageSetup setup) => _db.SetSetting("TimelinePageSetup", setup.ToSetting());

    // The Summary rows the user has opened to show their tasks, as "P:project" or "G:goal" lines, so they are
    // still open next time.
    public HashSet<string> TimelineExpanded =>
        new((_db.GetSetting("TimelineExpanded") ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.Ordinal);

    public void SaveTimelineExpanded(IEnumerable<string> rows) => _db.SetSetting("TimelineExpanded", string.Join('\n', rows.Order(StringComparer.Ordinal)));

    // Who, priorities and flags the Timeline is limited to (everything when nothing is ticked); remembered.
    public TimelineFilter TimelineFilter => TimelineFilter.FromJson(_db.GetSetting("TimelineFilter"));

    public void SaveTimelineFilter(TimelineFilter filter) => _db.SetSetting("TimelineFilter", filter.IsEmpty ? string.Empty : filter.ToJson());

    public bool TimelineByGoal => _db.GetFlag("TimelineByGoal", false);

    public void SaveTimelineByGoal(bool byGoal) => _db.SetFlag("TimelineByGoal", byGoal);

    public bool ShowSplash { get; private set; }
    public int SplashDelayMs { get; private set; }

    public void SetShowSplash(bool value)
    {
        ShowSplash = value;
        _db.SetFlag("ShowSplash", value);
    }

    public void SetSplashDelayMs(int value)
    {
        SplashDelayMs = value;
        _db.SetSetting("SplashDelayMs", value.ToString());
    }

    public string DefaultExportPath { get; private set; } = string.Empty;
    public string DefaultImportPath { get; private set; } = string.Empty;
    public string LinkedFilesDefaultPath { get; private set; } = string.Empty;

    public void SetDefaultExportPath(string value)
    {
        DefaultExportPath = value;
        _db.SetSetting("DefaultExportPath", value);
    }

    public void SetDefaultImportPath(string value)
    {
        DefaultImportPath = value;
        _db.SetSetting("DefaultImportPath", value);
    }

    public void SetLinkedFilesDefaultPath(string value)
    {
        LinkedFilesDefaultPath = value;
        _db.SetSetting("LinkedFilesDefaultPath", value);
    }

    // Used to build a fallback email signature (Email This Task) when Outlook has no default
    // signature of its own configured. All optional - an empty one is simply left out of the block.
    public string UserName { get; private set; } = string.Empty;
    public string UserTitle { get; private set; } = string.Empty;
    public string UserEmail { get; private set; } = string.Empty;
    public string UserPhone { get; private set; } = string.Empty;

    public void SetUserName(string value)
    {
        UserName = value.Trim();
        _db.SetSetting("UserName", UserName);
    }

    public void SetUserTitle(string value)
    {
        UserTitle = value.Trim();
        _db.SetSetting("UserTitle", UserTitle);
    }

    public void SetUserEmail(string value)
    {
        UserEmail = value.Trim();
        _db.SetSetting("UserEmail", UserEmail);
    }

    public void SetUserPhone(string value)
    {
        UserPhone = value.Trim();
        _db.SetSetting("UserPhone", UserPhone);
    }

    // A backup copy of the database is written each time the app closes (see BackupService),
    // pruned down to the most recent BackupRetentionCount afterward.
    public bool AutoBackupEnabled { get; private set; } = true;
    public int BackupRetentionCount { get; private set; } = 20;

    public void SetAutoBackupEnabled(bool value)
    {
        AutoBackupEnabled = value;
        _db.SetFlag("AutoBackupEnabled", value);
    }

    public void SetBackupRetentionCount(int value)
    {
        BackupRetentionCount = Math.Clamp(value, 1, 200);
        _db.SetSetting("BackupRetentionCount", BackupRetentionCount.ToString());
    }

    // Of this PC, not the task file: read from and written to the Run key each time (WindowsStartup).
    public bool StartWithWindows => WindowsStartup.IsEnabled;

    public void SetStartWithWindows(bool value)
    {
        WindowsStartup.SetEnabled(value);
        OnPropertyChanged(nameof(StartWithWindows));
    }

    public bool StartFullScreen { get; private set; }
    public bool ConfirmDelete { get; private set; } = true;
    public bool ConfirmArchive { get; private set; } = true;
    public bool AddNoteOnComplete { get; private set; }
    public bool ShowDueReminders { get; private set; } = true;
    public bool ShowTimeAlerts { get; private set; } = true;
    public bool RememberLastView { get; private set; }
    public bool MarkOutlookEmailsRead { get; private set; } // Settings, General tab; read when a task started from Outlook is saved
    public bool ShadeBoxWithCursor { get; private set; } // Settings, General tab: a pale blue inside the box that has the cursor (Theming.FocusLook)

    public void SetStartFullScreen(bool value)
    {
        StartFullScreen = value;
        _db.SetFlag("StartFullScreen", value);
    }

    public void SetConfirmDelete(bool value)
    {
        ConfirmDelete = value;
        _db.SetFlag("ConfirmDelete", value);
    }

    public void SetShadeBoxWithCursor(bool value)
    {
        ShadeBoxWithCursor = value;
        _db.SetFlag("ShadeBoxWithCursor", value);
        Theming.FocusLook.SetFill(value);
    }

    public void SetMarkOutlookEmailsRead(bool value)
    {
        MarkOutlookEmailsRead = value;
        _db.SetFlag("MarkOutlookEmailsRead", value);
    }

    public void SetConfirmArchive(bool value)
    {
        ConfirmArchive = value;
        _db.SetFlag("ConfirmArchive", value);
    }

    public void SetAddNoteOnComplete(bool value)
    {
        AddNoteOnComplete = value;
        _db.SetFlag("AddNoteOnComplete", value);
    }

    public void SetShowDueReminders(bool value)
    {
        ShowDueReminders = value;
        _db.SetFlag("ShowDueReminders", value);
    }

    public void SetShowTimeAlerts(bool value)
    {
        ShowTimeAlerts = value;
        _db.SetFlag("ShowTimeAlerts", value);
    }

    public void SetRememberLastView(bool value)
    {
        RememberLastView = value;
        _db.SetFlag("RememberLastView", value);
    }

    // How many past releases the What's New screen lists.
    public const int WhatsNewVersionCount = 5;

    public bool ShowWhatsNew { get; private set; } = true;

    public void SetShowWhatsNew(bool value)
    {
        ShowWhatsNew = value;
        _db.SetFlag("ShowWhatsNew", value);
    }

    // True when this build differs from the one last acknowledged, i.e. the app has just been
    // updated. A brand-new install is deliberately excluded: with no cards on the board there's
    // nothing to have "updated" from, and a changelog is a poor first thing to greet someone with.
    // Some things belong to the PC, not to the task file - and two PCs can share one task file (a
    // synced folder). Those are stored under a key that carries the computer's name: when this PC
    // last checked for an update, and which version's What's New it has shown. Kept in the task
    // file all the same, so tests and self-checks never touch anything outside their own folder.
    internal string ThisComputer { get; set; } = Environment.MachineName;

    private string LastSeenVersionKey => $"LastSeenVersion:{ThisComputer}";

    // An existing user upgrading into this feature has no stored version yet but does have cards,
    // so they still get the screen the first time. A PC with nothing of its own recorded yet falls
    // back to the old shared value, so a single-PC user upgrading isn't shown the screen twice.
    public bool ShouldShowWhatsNewOnStartup()
    {
        if (!ShowWhatsNew) return false;

        var lastSeen = _db.GetSetting(LastSeenVersionKey) ?? _db.GetSetting("LastSeenVersion");
        if (string.IsNullOrEmpty(lastSeen)) return Columns.Any(c => c.Cards.Count > 0);

        return lastSeen != AppVersion;
    }

    public void MarkWhatsNewSeen()
    {
        _db.SetSetting(LastSeenVersionKey, AppVersion);
    }

    public void SaveLastViewState()
    {
        if (!RememberLastView) return;

        _db.SetSetting("LastProjectFilter", string.Join(",", ProjectFilterOptions.Where(o => o.IsSelected).Select(o => o.Name)));
        _db.SetSetting("LastPriorityFilter", string.Join(",", PriorityFilterOptions.Where(o => o.IsSelected).Select(o => o.Name)));
        _db.SetSetting("LastWhoFilter", string.Join(",", WhoFilterOptions.Where(o => o.IsSelected).Select(o => o.Name)));
        _db.SetSetting("LastProjectExclude", string.Join(",", ProjectFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name)));
        _db.SetSetting("LastPriorityExclude", string.Join(",", PriorityFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name)));
        _db.SetSetting("LastWhoExclude", string.Join(",", WhoFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name)));
        _db.SetSetting("LastGoalExclude", string.Join(",", GoalFilterList.Where(o => o.IsExcluded).Select(o => o.Name)));
        _db.SetSetting("LastGoalFilter", string.Join(",", GoalFilterList.Where(o => o.IsSelected).Select(o => o.Name)));
        _db.SetSetting("LastFlagFilter", SelectedFlagFilter);
        _db.SetSetting("LastWaitingOnFilter", SelectedWaitingOnFilter);
        _db.SetSetting("LastDueFilter", DueFilter);
        _db.SetSetting("LastDueRangeFrom", DueRangeFrom?.ToString("yyyy-MM-dd") ?? string.Empty);
        _db.SetSetting("LastDueRangeTo", DueRangeTo?.ToString("yyyy-MM-dd") ?? string.Empty);
        _db.SetSetting("LastKeywordFilter", KeywordFilter);
        _db.SetSetting("LastSortMode", string.Join(",", _sortKeys));
    }

    private static readonly Brush[] ColumnPaletteLight =
    [
        new SolidColorBrush(Color.FromRgb(0xE3, 0xE8, 0xEF)), // To Do - blue-gray
        new SolidColorBrush(Color.FromRgb(0xFF, 0xF3, 0xCD)), // In Progress - yellow
        new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0xB2)), // On Hold - orange
        new SolidColorBrush(Color.FromRgb(0xE1, 0xD5, 0xF5)), // Waiting - purple
        new SolidColorBrush(Color.FromRgb(0xD4, 0xED, 0xDA)), // Done - green
        // The columns the user adds, in the order they sit on the board
        new SolidColorBrush(Color.FromRgb(0xD3, 0xEF, 0xEC)), // teal
        new SolidColorBrush(Color.FromRgb(0xF8, 0xDA, 0xE5)), // rose
        new SolidColorBrush(Color.FromRgb(0xEC, 0xF0, 0xC2)), // lime
        new SolidColorBrush(Color.FromRgb(0xEB, 0xE2, 0xDA)), // sand
        new SolidColorBrush(Color.FromRgb(0xD6, 0xE8, 0xF7)), // sky
    ];

    private static readonly Brush[] ColumnPaletteDark =
    [
        new SolidColorBrush(Color.FromRgb(0x2A, 0x30, 0x38)), // To Do - blue-gray
        new SolidColorBrush(Color.FromRgb(0x4D, 0x42, 0x20)), // In Progress - yellow
        new SolidColorBrush(Color.FromRgb(0x4D, 0x34, 0x19)), // On Hold - orange
        new SolidColorBrush(Color.FromRgb(0x3B, 0x2F, 0x4D)), // Waiting - purple
        new SolidColorBrush(Color.FromRgb(0x20, 0x40, 0x30)), // Done - green
        new SolidColorBrush(Color.FromRgb(0x1F, 0x40, 0x3D)), // teal
        new SolidColorBrush(Color.FromRgb(0x4D, 0x2A, 0x38)), // rose
        new SolidColorBrush(Color.FromRgb(0x3F, 0x48, 0x20)), // lime
        new SolidColorBrush(Color.FromRgb(0x45, 0x39, 0x2F)), // sand
        new SolidColorBrush(Color.FromRgb(0x1F, 0x3A, 0x52)), // sky
    ];

    // The line along the top of each column in the dark theme: the column's colour, bright enough to read on the dark board.
    private static readonly Brush[] ColumnStripesDark =
    [
        new SolidColorBrush(Color.FromRgb(0x8F, 0xA3, 0xBF)), // To Do
        new SolidColorBrush(Color.FromRgb(0xE0, 0xC5, 0x6E)), // In Progress
        new SolidColorBrush(Color.FromRgb(0xE0, 0xA0, 0x60)), // On Hold
        new SolidColorBrush(Color.FromRgb(0xA9, 0x94, 0xD6)), // Waiting
        new SolidColorBrush(Color.FromRgb(0x7F, 0xBF, 0x95)), // Done
        new SolidColorBrush(Color.FromRgb(0x6F, 0xC7, 0xBC)), // teal
        new SolidColorBrush(Color.FromRgb(0xD9, 0x8A, 0xA6)), // rose
        new SolidColorBrush(Color.FromRgb(0xB8, 0xC6, 0x5E)), // lime
        new SolidColorBrush(Color.FromRgb(0xC2, 0xA8, 0x8E)), // sand
        new SolidColorBrush(Color.FromRgb(0x7F, 0xB0, 0xDC)), // sky
    ];

    public void ToggleButtonPosition()
    {
        IsButtonsOnRight = !IsButtonsOnRight;
        _db.SetSetting("ButtonPosition", IsButtonsOnRight ? "Right" : "Left");
    }

    public void ToggleTheme()
    {
        IsDarkMode = !IsDarkMode;
        _db.SetSetting("Theme", IsDarkMode ? "Dark" : "Light");
        Theming.ThemeManager.Apply(IsDarkMode);
        ApplyColumnPalette();
        foreach (var card in Columns.SelectMany(c => c.Cards)) card.RefreshColor(); // the colour's shade follows the theme
    }

    private void ApplyColumnPalette()
    {
        // A colour the user picked for the column comes first (MainViewModel.ColumnColors.cs). Otherwise:
        // By role, not by place, so Done stays green however many columns come before it. A column the user added
        // takes the next of the spare colours, in the order they sit on the board.
        var palette = IsDarkMode ? ColumnPaletteDark : ColumnPaletteLight;
        var roles = KanbanApp.Models.KanbanColumn.RoleNames.Length;
        var added = 0;
        foreach (var column in Columns)
        {
            var role = Array.IndexOf(KanbanApp.Models.KanbanColumn.RoleNames, column.Name);
            var index = role >= 0 ? role : roles + added++ % (palette.Length - roles);
            if (ChosenColumnBrushes(column) is { } chosen)
            {
                (column.Background, column.Stripe) = chosen;
            }
            else
            {
                column.Background = palette[index];
                column.Stripe = IsDarkMode ? ColumnStripesDark[index] : null;
            }
        }
        RefreshAddedMoveButtons(); // their buttons take the columns' colours
    }

    public void ToggleCardSize()
    {
        IsCompactCards = !IsCompactCards;
        _db.SetSetting("CardSize", IsCompactCards ? "Compact" : "Large");
    }
}
