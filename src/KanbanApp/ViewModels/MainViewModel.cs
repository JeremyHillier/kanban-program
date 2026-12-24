using System.Collections.ObjectModel;
using System.Reflection;
using KanbanApp.Models;
using KanbanApp.Services;

namespace KanbanApp.ViewModels;

// Split across multiple files by concern (see MainViewModel.*.cs) since this class is the app's
// central view model and had grown too large to navigate as a single file. This file holds shared
// state (the collections, the constructor, Load()) and small cross-cutting helpers; everything
// else - Settings, Dashboard, Sorting, Filters, Cards, Attachments, Recurring, ArchiveDelete,
// ManagedLists, Import - lives in its own partial file.
public partial class MainViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    public string AppVersion { get; } = $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}";
    public string CopyrightText { get; } = AppInfo.Copyright;
    // "Version 0.116.5", with " (Test)" on a Test build.
    public string VersionLine => $"Version {AppVersion.TrimStart('v')}{(AppChannel.IsTest ? $" ({AppChannel.Name})" : "")}";
    public bool IsTestChannel => AppChannel.IsTest;
    public bool IsBeta => AppInfo.IsBeta;
    public string WindowTitle => string.IsNullOrEmpty(TaskFileName) ? AppChannel.DisplayName : $"{AppChannel.DisplayName} - {TaskFileName}";

    // The open task file's name on this PC's list (AppConfig), for the Task file button and the title bar.
    public string TaskFileName { get; private set; } = string.Empty;

    public void RefreshTaskFileName()
    {
        TaskFileName = AppConfig.Load().Entry(_db.DbPath)?.DisplayName ?? System.IO.Path.GetFileNameWithoutExtension(_db.DbPath);
        OnPropertyChanged(nameof(TaskFileName));
        OnPropertyChanged(nameof(WindowTitle));
    }

    public string CurrentDbPath => _db.DbPath;
    public string AttachmentsDir => DatabaseService.GetAttachmentsDir(_db.DbPath);

    public ObservableCollection<ColumnViewModel> Columns { get; } = [];
    public ObservableCollection<ProjectViewModel> Projects { get; } = [];
    public ObservableCollection<GoalViewModel> Goals { get; } = [];
    public ObservableCollection<FlagViewModel> Flags { get; } = [];
    public ObservableCollection<PersonViewModel> People { get; } = [];

    public RelayCommand MoveCardCommand { get; }

    private readonly ManagedList<Project, ProjectViewModel> _projectManager;
    private readonly ManagedList<Person, PersonViewModel> _personManager;
    private readonly ManagedList<Goal, GoalViewModel> _goalManager;
    private readonly ManagedList<Flag, FlagViewModel> _flagManager;

    public MainViewModel(DatabaseService db)
    {
        _db = db;
        RefreshTaskFileName();
        RememberLastView = _db.GetFlag("RememberLastView", false);

        _projectManager = new ManagedList<Project, ProjectViewModel>(
            Projects, _db.AddProject, _db.RenameProject, _db.DeleteProject, _db.SetProjectActive, m => new ProjectViewModel(m),
            RefreshProjectFilterOptions, () => OnPropertyChanged(nameof(ActiveProjects)),
            item => UpdateMatchingCards(c => c.ProjectId == item.Id, c => c.ProjectName = item.Name),
            (item, moveTo) => UpdateMatchingCards(c => c.ProjectId == item.Id, c => { c.ProjectId = moveTo?.Id; c.ProjectName = moveTo?.Name ?? "No Project"; }),
            item => Columns.SelectMany(c => c.Cards).Count(c => c.ProjectId == item.Id));

        _personManager = new ManagedList<Person, PersonViewModel>(
            People, _db.AddPerson, _db.RenamePerson, _db.DeletePerson, _db.SetPersonActive, m => new PersonViewModel(m),
            RefreshWhoFilterOptions, () => OnPropertyChanged(nameof(ActivePeople)),
            item => UpdateMatchingCards(c => c.IsAssignedTo(item.Id), c => c.RefreshPeople()),
            // Moved, the new person takes the old one's place; where they were both on a task, People keeps the earlier place.
            (item, moveTo) => UpdateMatchingCards(c => c.IsAssignedTo(item.Id), c => c.People = moveTo is null
                ? c.People.Where(p => p.Id != item.Id).ToList()
                : c.People.Select(p => p.Id == item.Id ? moveTo : p).ToList()),
            item => Columns.SelectMany(c => c.Cards).Count(c => c.IsAssignedTo(item.Id)));

        _goalManager = new ManagedList<Goal, GoalViewModel>(
            Goals, _db.AddGoal, _db.RenameGoal, (id, _) => _db.DeleteGoal(id), _db.SetGoalActive, m => new GoalViewModel(m),
            RefreshGoalFilterOptions, () => OnPropertyChanged(nameof(ActiveGoals)),
            item => UpdateMatchingCards(c => c.GoalId == item.Id, c => c.GoalName = item.Name),
            (item, _) => UpdateMatchingCards(c => c.GoalId == item.Id, c => { c.GoalId = null; c.GoalName = "No Goal"; }),
            item => Columns.SelectMany(c => c.Cards).Count(c => c.GoalId == item.Id));

        _flagManager = new ManagedList<Flag, FlagViewModel>(
            Flags, _db.AddFlag, _db.RenameFlag, (id, _) => _db.DeleteFlag(id), _db.SetFlagActive, m => new FlagViewModel(m),
            RefreshFlagFilterOptions, () => OnPropertyChanged(nameof(ActiveFlags)),
            _ => { }, // Flags are shared object references in each card's Flags list, so a rename needs no per-card sync.
            (item, _) => UpdateMatchingCards(c => c.Flags.Contains(item), c => c.Flags = c.Flags.Where(f => f.Id != item.Id).ToList()),
            item => Columns.SelectMany(c => c.Cards).Count(c => c.Flags.Contains(item)));

        MoveCardCommand = new RelayCommand(param =>
        {
            if (param is (CardViewModel card, ColumnViewModel targetColumn))
            {
                MoveCard(card, targetColumn);
            }
        });

        // Before Load, which applies the filters: Hide Future is part of what they hide.
        _hideFutureTasks = _db.GetFlag("HideFutureTasks", false);
        // Also before Load: every card it builds is handed the list, for its badge colour and sort position.
        Priorities = PriorityList.FromJson(_db.GetSetting(PriorityList.SettingKey));
        LoadCustomFields();
        RefreshPriorityFilterOptions();
        Load();
        LoadTaskTemplates();

        _isDarkMode = _db.GetSetting("Theme") == "Dark";
        Theming.ThemeManager.Apply(_isDarkMode);
        // Kept in the task file like the theme. A file that has none yet (from before 0.188.0) takes the colours this
        // PC used for every file until then.
        _buttonColours = Theming.ButtonColours.Normalise(_db.GetSetting(ButtonColoursKey) ?? AppConfig.Load().ButtonColours);
        Theming.ButtonColours.Apply(_buttonColours);
        ApplyColumnPalette();

        _isButtonsOnRight = _db.GetSetting("ButtonPosition") == "Right";

        _isCompactCards = _db.GetSetting("CardSize") == "Compact";
        LoadCardDisplay();
        LoadAutoCorrect();
        LoadSharing();
        LoadDictionary();
        _columnWidth = Math.Clamp(_db.GetInt("ColumnWidth", 310), SmallestColumnWidth, MaxColumnWidth);
        _minFittedColumnWidth = Math.Clamp(_db.GetInt("MinFittedColumnWidth", DefaultMinFittedColumnWidth), SmallestColumnWidth, MaxColumnWidth);
        _isFitColumnsToWindow = _db.GetFlag("FitColumnsToWindow", true);
        _showColumnsAsBlocks = _db.GetFlag("ShowColumnsAsBlocks", false);
        LoadBlocksSplit();
        _projectFilterListHeight = LoadFilterListHeight(_db.GetSetting("ProjectFilterListHeight"));
        _priorityWhoFilterListHeight = LoadFilterListHeight(_db.GetSetting("PriorityWhoFilterListHeight"));
        _goalFilterListHeight = _db.GetSetting("GoalFilterListHeight") is { } storedGoalHeight ? LoadFilterListHeight(storedGoalHeight) : DefaultGoalListHeight;
        if (double.TryParse(_db.GetSetting("PriorityListShare"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var share))
        {
            _priorityListShare = double.IsFinite(share) ? Math.Clamp(share, 0.25, 0.75) : DefaultPriorityListShare;
        }

        ShowSplash = _db.GetFlag("ShowSplash", true);
        SplashDelayMs = _db.GetInt("SplashDelayMs", 1800);

        DefaultExportPath = _db.GetSetting("DefaultExportPath") ?? string.Empty;
        DefaultImportPath = _db.GetSetting("DefaultImportPath") ?? string.Empty;
        LinkedFilesDefaultPath = _db.GetSetting("LinkedFilesDefaultPath") ?? string.Empty;

        UserName = _db.GetSetting("UserName") ?? string.Empty;
        UserTitle = _db.GetSetting("UserTitle") ?? string.Empty;
        UserEmail = _db.GetSetting("UserEmail") ?? string.Empty;
        UserPhone = _db.GetSetting("UserPhone") ?? string.Empty;

        AutoBackupEnabled = _db.GetFlag("AutoBackupEnabled", true);
        BackupRetentionCount = _db.GetInt("BackupRetentionCount", 20);

        StartFullScreen = _db.GetFlag("StartFullScreen", false);
        ConfirmDelete = _db.GetFlag("ConfirmDelete", true);
        MarkOutlookEmailsRead = _db.GetFlag("MarkOutlookEmailsRead", false);
        ShadeBoxWithCursor = _db.GetFlag("ShadeBoxWithCursor", false);
        Theming.FocusLook.SetFill(ShadeBoxWithCursor);
        ConfirmArchive = _db.GetFlag("ConfirmArchive", true);
        AddNoteOnComplete = _db.GetFlag("AddNoteOnComplete", false);
        ShowDueReminders = _db.GetFlag("ShowDueReminders", true);
        ShowTimeAlerts = _db.GetFlag("ShowTimeAlerts", true);
        QuickAddHotkeyEnabled = _db.GetFlag("QuickAddHotkeyEnabled", true);
        LoadUpdateSettings();
        LoadSidebarState();
        LoadCompactButtons();
        ShowWhatsNew = _db.GetFlag("ShowWhatsNew", true);
        LoadCustomFilters();
        LoadSavedReportViews();
    }

    public void RenameColumnDisplayName(ColumnViewModel column, string newDisplayName)
    {
        var trimmed = newDisplayName.Trim();
        if (trimmed.Length == 0 || column.DisplayName == trimmed) return;

        column.DisplayName = trimmed;
        _db.RenameColumnDisplayName(column.Id, trimmed);
        RefreshColumnLetters();
    }

    private void Load()
    {
        _goalMilestones = null; // read again from the file
        _projectMilestones = null;
        Columns.Clear();
        Projects.Clear();
        Goals.Clear();
        Flags.Clear();
        People.Clear();

        foreach (var project in _db.GetProjects())
        {
            Projects.Add(new ProjectViewModel(project));
        }

        foreach (var goal in _db.GetGoals())
        {
            Goals.Add(new GoalViewModel(goal));
        }

        foreach (var flag in _db.GetFlags())
        {
            Flags.Add(new FlagViewModel(flag));
        }

        foreach (var person in _db.GetPeople())
        {
            People.Add(new PersonViewModel(person));
        }

        var columns = _db.GetColumns();
        var cards = _db.GetCards();

        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            var columnVm = new ColumnViewModel(column, System.Windows.Media.Brushes.Transparent); // coloured below, by role
            foreach (var card in cards.Where(c => c.ColumnId == column.Id))
            {
                columnVm.Cards.Add(BuildCardViewModel(card));
            }
            Columns.Add(columnVm);
        }
        LoadHiddenColumns();
        LoadColumnColors();
        LoadOverdueHighlight();
        ApplyColumnPalette();
        NotifyColumnWidthChanged(); // it divides the board by the number of columns
        RefreshColumnLetters();
        LoadLinks();
        LoadSwimlanes();
        foreach (var property in (string[])[nameof(ToDoColumn), nameof(InProgressColumn), nameof(OnHoldColumn), nameof(WaitingColumn), nameof(DoneColumn)])
        {
            OnPropertyChanged(property); // Load builds the columns afresh
        }

        List<string>? savedProjectFilter = null;
        List<string>? savedPriorityFilter = null;
        List<string>? savedWhoFilter = null;
        List<string> savedGoalFilter = [];
        List<string> savedGoalExclude = [];
        List<string> savedProjectExclude = [];
        List<string> savedPriorityExclude = [];
        List<string> savedWhoExclude = [];

        if (RememberLastView)
        {
            savedProjectFilter = SplitFilterNames(_db.GetSetting("LastProjectFilter"));
            savedPriorityFilter = SplitFilterNames(_db.GetSetting("LastPriorityFilter"));
            savedWhoFilter = SplitFilterNames(_db.GetSetting("LastWhoFilter"));
            savedProjectExclude = SplitFilterNames(_db.GetSetting("LastProjectExclude"));
            savedPriorityExclude = SplitFilterNames(_db.GetSetting("LastPriorityExclude"));
            savedWhoExclude = SplitFilterNames(_db.GetSetting("LastWhoExclude"));
            savedGoalExclude = SplitFilterNames(_db.GetSetting("LastGoalExclude"));
            savedGoalFilter = SplitFilterNames(_db.GetSetting("LastGoalFilter")); // an older copy saved one name, or "All"
            _selectedFlagFilter = _db.GetSetting("LastFlagFilter") ?? "All";
            _selectedWaitingOnFilter = _db.GetSetting("LastWaitingOnFilter") ?? "All";
            _dueFilter = BoardDueFilter(_db.GetSetting("LastDueFilter"));
            _dueRangeFrom = DateTime.TryParse(_db.GetSetting("LastDueRangeFrom"), out var savedFrom) ? savedFrom : null;
            _dueRangeTo = DateTime.TryParse(_db.GetSetting("LastDueRangeTo"), out var savedTo) ? savedTo : null;
            _keywordFilter = _db.GetSetting("LastKeywordFilter") ?? string.Empty;
            var savedKeys = (_db.GetSetting("LastSortMode") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(token => Enum.TryParse<SortKey>(token, out var key) ? key : (SortKey?)null)
                .Where(key => key is not null)
                .Select(key => key!.Value)
                .Distinct()
                .ToList();

            if (savedKeys.Count > 0)
            {
                _sortKeys.Clear();
                _sortKeys.AddRange(savedKeys);
            }
        }

        RefreshProjectFilterOptions();
        RefreshWhoFilterOptions();
        RefreshGoalFilterOptions();
        RefreshFlagFilterOptions();
        RefreshWaitingOnFilterOptions();

        // Applied after the options lists are populated, since restoring a selection means setting
        // IsSelected on the actual FilterOptionViewModel instances, not a bare string. A saved name
        // ("All" from before multi-select existed included) that isn't an option name is dropped -
        // "All" split alone naturally selects nothing, which is exactly what it always meant.
        if (savedProjectFilter is not null) ApplySelection(ProjectFilterOptions, savedProjectFilter);
        if (savedPriorityFilter is not null) ApplySelection(PriorityFilterOptions, savedPriorityFilter);
        if (savedWhoFilter is not null) ApplySelection(WhoFilterOptions, savedWhoFilter);
        ApplySelection(GoalFilterList, savedGoalFilter);
        ApplyExclusion(GoalFilterList, savedGoalExclude);
        ApplyExclusion(ProjectFilterOptions, savedProjectExclude);
        ApplyExclusion(PriorityFilterOptions, savedPriorityExclude);
        ApplyExclusion(WhoFilterOptions, savedWhoExclude);

        ApplyFilters();
        ApplySort();
        RefreshDashboardStats();
    }

    private static List<string> SplitFilterNames(string? raw) =>
        string.IsNullOrEmpty(raw) ? [] : raw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

    private string ResolveProjectName(int? projectId)
    {
        if (projectId is null) return "No Project";
        return Projects.FirstOrDefault(p => p.Id == projectId)?.Name ?? "No Project";
    }

    private string ResolveGoalName(int? goalId)
    {
        if (goalId is null) return "No Goal";
        return Goals.FirstOrDefault(g => g.Id == goalId)?.Name ?? "No Goal";
    }

    // The task's people, lead first, as the live PersonViewModels. Anyone no longer on the list
    // (deleted) is left out.
    private List<PersonViewModel> ResolvePeople(List<int> personIds) =>
        personIds.Select(id => People.FirstOrDefault(p => p.Id == id)).OfType<PersonViewModel>().ToList();

    private List<FlagViewModel> ResolveFlags(List<int> flagIds) =>
        Flags.Where(f => flagIds.Contains(f.Id)).ToList();

    private void UpdateMatchingCards(Func<CardViewModel, bool> predicate, Action<CardViewModel> update)
    {
        foreach (var card in Columns.SelectMany(c => c.Cards).Where(predicate))
        {
            update(card);
        }
    }
}
