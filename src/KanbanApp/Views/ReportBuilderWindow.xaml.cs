using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using Microsoft.Win32;

namespace KanbanApp.Views;

public partial class ReportBuilderWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly List<CheckBox> _columnCheckBoxes = [];
    private readonly List<CheckBox> _customFilterCheckBoxes = [];
    private readonly List<CheckBox> _customFieldCheckBoxes = [];
    // Independent of the board's own Project/Priority/Who selection - fresh FilterOptionViewModel
    // instances carrying just the option names, so checking one here never touches the board's filter.
    private readonly List<FilterOptionViewModel> _projectOptions = [];
    private readonly List<FilterOptionViewModel> _priorityOptions = [];
    private readonly List<FilterOptionViewModel> _whoOptions = [];
    private bool _initializing = true;

    public ReportBuilderWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        AccessKeys.Bind(this);
        _viewModel = viewModel;
        MaxHeight = SystemParameters.WorkArea.Height * 0.95; // each tab scrolls, so a short screen still reaches everything
        WindowPlacementMemory.Attach(this, viewModel, "ReportBuilder"); // where it was left, and its size, in this task file on this PC

        foreach (var column in _viewModel.Columns)
        {
            var checkBox = new CheckBox
            {
                Content = column.DisplayName,
                Tag = column.Name,
                // Done is left unchecked by default - most reports are about what's still open,
                // and completed work already has its own Archive Done workflow.
                IsChecked = column.Name != "Done",
                Margin = new Thickness(0, 0, 16, 6),
                Foreground = (System.Windows.Media.Brush)FindResource("PrimaryTextBrush")
            };
            _columnCheckBoxes.Add(checkBox);
            ColumnsPanel.Children.Add(checkBox);
        }

        _projectOptions.AddRange(_viewModel.ProjectFilterOptions.Select(o => new FilterOptionViewModel(o.Name)));
        _priorityOptions.AddRange(_viewModel.PriorityFilterOptions.Select(o => new FilterOptionViewModel(o.Name)));
        _whoOptions.AddRange(_viewModel.WhoFilterOptions.Select(o => new FilterOptionViewModel(o.Name)));
        ProjectFilterListBox.ItemsSource = _projectOptions;
        PriorityFilterListBox.ItemsSource = _priorityOptions;
        WhoFilterListBox.ItemsSource = _whoOptions;

        GoalFilterComboBox.ItemsSource = _viewModel.GoalFilterOptions;
        FlagFilterComboBox.ItemsSource = _viewModel.FlagFilterOptions;
        DueFilterComboBox.ItemsSource = ReportService.ReportDueOptions(_viewModel.DueFilterOptions);

        foreach (var filter in _viewModel.CustomFilters.Where(f => f.IsDefined))
        {
            var checkBox = new CheckBox
            {
                Content = filter.Name,
                Tag = filter,
                Margin = new Thickness(0, 0, 16, 6),
                Foreground = (System.Windows.Media.Brush)FindResource("PrimaryTextBrush")
            };
            _customFilterCheckBoxes.Add(checkBox);
            CustomFiltersPanel.Children.Add(checkBox);
        }

        // The task file's custom fields that are on: each can be shown under every task, and one can be searched.
        CustomFilterFieldComboBox.Items.Add(new ComboBoxItem { Content = "(none)" });
        foreach (var field in _viewModel.ActiveCustomFields)
        {
            var checkBox = new CheckBox
            {
                Content = field.Name,
                Tag = field,
                Margin = new Thickness(0, 0, 16, 6),
                Foreground = (System.Windows.Media.Brush)FindResource("PrimaryTextBrush")
            };
            _customFieldCheckBoxes.Add(checkBox);
            CustomFieldsIncludePanel.Children.Add(checkBox);
            CustomFilterFieldComboBox.Items.Add(new ComboBoxItem { Content = field.Name, Tag = field });
        }

        SavedViewsComboBox.ItemsSource = _viewModel.SavedReportViews;
        SetUpStatisticsOptions();

        ResetFields();

        _initializing = false;
        UpdateSortLevelAvailability();
        ShowOptionsForReportType();
        RememberLoadedFields();
    }

    // Shared by the constructor and the Reset button, so both restore exactly the same defaults.
    private void ResetFields()
    {
        TaskListRadio.IsChecked = true;
        ReportTitleTextBox.Text = TaskListTitle;
        ResetStatisticsOptions();

        foreach (var checkBox in _columnCheckBoxes) checkBox.IsChecked = (string)checkBox.Tag != "Done";

        TitleSearchTextBox.Text = string.Empty;
        foreach (var box in _customFieldCheckBoxes) box.IsChecked = false;
        CustomFilterFieldComboBox.SelectedIndex = 0;
        CustomFilterTextBox.Text = string.Empty;
        foreach (var option in _projectOptions) option.IsSelected = false;
        foreach (var option in _priorityOptions) option.IsSelected = false;
        foreach (var option in _whoOptions) option.IsSelected = false;
        GoalFilterComboBox.SelectedIndex = 0;
        FlagFilterComboBox.SelectedIndex = 0;
        DueFilterComboBox.SelectedIndex = 0;

        DueFromDatePicker.SelectedDate = null;
        DueToDatePicker.SelectedDate = null;
        IncludeNoDueDateCheckBox.IsChecked = false;

        foreach (var checkBox in _customFilterCheckBoxes) checkBox.IsChecked = false;

        GroupByComboBox.SelectedIndex = 0;
        SortLevel1ComboBox.SelectedIndex = 0;
        SortLevel2ComboBox.SelectedIndex = 0;
        SortLevel3ComboBox.SelectedIndex = 0;

        BoardOnlyRadio.IsChecked = true;
        PortraitRadio.IsChecked = true;
        ArchivedFromDatePicker.SelectedDate = null;
        ArchivedToDatePicker.SelectedDate = null;

        BriefCheckBox.IsChecked = false;
        IncludeNotesCheckBox.IsChecked = true;
        IncludeSubTasksCheckBox.IsChecked = true;
        IncludeSubTaskSummaryCheckBox.IsChecked = false;
        SubTaskSummaryOnlyCheckBox.IsChecked = false;
        IncludeEmailedCheckBox.IsChecked = false;
        EmailedOnlyCheckBox.IsChecked = false;

        UpdateSortLevelAvailability();
        ShowOptionsForReportType();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        ResetFields();
        _loadedViewName = null; // a fresh start is a new view, not an edit of the last one loaded
        SelectViewQuietly(null); // so picking the same view again loads it
        RememberLoadedFields();
    }

    private void Help_Click(object sender, RoutedEventArgs e)
    {
        HelpWindow.Open(_viewModel, "HelpSection_ReportBuilder");
    }

    private void GroupByComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSortLevelAvailability();

    private void SortLevelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSortLevelAvailability();

    // Sort level ComboBoxItems are declared statically in XAML (not via ItemsSource), so their
    // containers exist immediately - no need to wait on ItemContainerGenerator. "Gray out" is done
    // via IsEnabled rather than removing the item, so an already-picked level stays visible and
    // selectable while the user changes the other two.
    private void UpdateSortLevelAvailability()
    {
        if (_initializing) return;

        var groupBy = GetGroupBy();
        var groupByLabel = groupBy switch { "Status" => "Category", "None" => null, _ => groupBy };

        var combos = new[] { SortLevel1ComboBox, SortLevel2ComboBox, SortLevel3ComboBox };
        for (var i = 0; i < combos.Length; i++)
        {
            var combo = combos[i];
            var selectedTag = (string)((ComboBoxItem)combo.SelectedItem).Tag;
            var usedElsewhere = combos.Where((_, idx) => idx != i).Select(c => (string)((ComboBoxItem)c.SelectedItem).Tag)
                .Concat([groupByLabel])
                .Where(v => v is not null && v != "None")
                .ToHashSet();

            foreach (ComboBoxItem item in combo.Items)
            {
                var value = (string)item.Tag;
                item.IsEnabled = value == "None" || value == selectedTag || !usedElsewhere.Contains(value);
            }
        }
    }

    private HashSet<string> GetIncludedColumns() =>
        _columnCheckBoxes.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToHashSet();

    private string GetGroupBy() => (string)((ComboBoxItem)GroupByComboBox.SelectedItem).Tag;

    // Short: just each task, its priority and when it is due.
    private bool IsBrief => BriefCheckBox.IsChecked == true;

    private string GetReportTitle() =>
        !string.IsNullOrWhiteSpace(ReportTitleTextBox.Text) ? ReportTitleTextBox.Text.Trim() : IsStatistics ? StatisticsTitle : TaskListTitle;

    private ReportArchiveScope GetArchiveScope() =>
        ArchivedOnlyRadio.IsChecked == true ? ReportArchiveScope.ArchivedOnly
        : BoardAndArchivedRadio.IsChecked == true ? ReportArchiveScope.BoardAndArchived
        : ReportArchiveScope.BoardOnly;

    // Summarizes every filter/scope/sort choice the report was built with, so a printed or saved
    // report is self-describing without the reader having to remember what was picked in this
    // window. Only non-default selections are mentioned, to keep the common case (few or no
    // filters) short.
    // Just the sub-task summary, without the list of tasks; it needs the summary itself to be ticked.
    private bool IsSubTaskSummaryOnly => IncludeSubTaskSummaryCheckBox.IsChecked == true && SubTaskSummaryOnlyCheckBox.IsChecked == true;

    // The title search as typed, without the spaces round it.
    private string TitleSearch => TitleSearchTextBox.Text.Trim();

    private List<CustomFieldDef> SelectedCustomFields => _customFieldCheckBoxes.Where(c => c.IsChecked == true).Select(c => (CustomFieldDef)c.Tag).ToList();

    private CustomFieldDef? SelectedCustomFilterField => (CustomFilterFieldComboBox.SelectedItem as ComboBoxItem)?.Tag as CustomFieldDef;

    private void SelectCustomFilterField(int slot) =>
        CustomFilterFieldComboBox.SelectedItem = CustomFilterFieldComboBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as CustomFieldDef)?.Slot == slot)
            ?? CustomFilterFieldComboBox.Items[0];

    private string GetParameterSummary()
    {
        var parts = new List<string>();

        var includedCount = _columnCheckBoxes.Count(c => c.IsChecked == true);
        if (includedCount < _columnCheckBoxes.Count)
        {
            var names = _columnCheckBoxes.Where(c => c.IsChecked == true).Select(c => c.Content.ToString());
            parts.Add($"Columns: {string.Join(", ", names)}");
        }

        var unionFilters = _customFilterCheckBoxes.Where(c => c.IsChecked == true).Select(c => (CustomFilter)c.Tag).ToList();
        if (unionFilters.Count > 0)
        {
            parts.Add($"Custom filters (any of): {string.Join(", ", unionFilters.Select(f => f.Name))}");
        }
        else
        {
            var filterParts = new List<string>();
            void AddIfAnySelected(string label, List<FilterOptionViewModel> options)
            {
                var selected = options.Where(o => o.IsSelected).Select(o => o.Name).ToList();
                if (selected.Count > 0) filterParts.Add($"{label}: {string.Join(", ", selected)}");
            }
            void AddIfSet(string label, ComboBox combo) { if ((string)combo.SelectedItem != "All") filterParts.Add($"{label}: {combo.SelectedItem}"); }
            AddIfAnySelected("Project", _projectOptions);
            AddIfAnySelected("Priority", _priorityOptions);
            AddIfAnySelected("Who", _whoOptions);
            AddIfSet("Goal", GoalFilterComboBox);
            AddIfSet("Flag", FlagFilterComboBox);
            AddIfSet("Due", DueFilterComboBox);
            if (filterParts.Count > 0) parts.Add("Filters: " + string.Join(", ", filterParts));
        }

        if (TitleSearch.Length > 0) parts.Add($"Title contains: \"{TitleSearch}\"");
        if (SelectedCustomFilterField is { } filterField && !string.IsNullOrWhiteSpace(CustomFilterTextBox.Text))
            parts.Add($"{filterField.Name} contains: \"{CustomFilterTextBox.Text.Trim()}\"");

        if (DueFromDatePicker.SelectedDate is not null || DueToDatePicker.SelectedDate is not null || IncludeNoDueDateCheckBox.IsChecked == true)
        {
            var from = DueFromDatePicker.SelectedDate?.ToString("MMM d, yyyy") ?? "any";
            var to = DueToDatePicker.SelectedDate?.ToString("MMM d, yyyy") ?? "any";
            var noDue = IncludeNoDueDateCheckBox.IsChecked == true ? " + tasks with no due date" : "";
            parts.Add($"Due date range: {from} to {to}{noDue}");
        }

        if (IsSubTaskSummaryOnly) parts.Add("Sub-task summary only");

        var sortLevels = new[] { SortLevel1ComboBox, SortLevel2ComboBox, SortLevel3ComboBox }
            .Select(c => (string)((ComboBoxItem)c.SelectedItem).Tag)
            .Where(v => v != "None")
            .ToList();
        if (sortLevels.Count > 0) parts.Add("Sort order: " + string.Join(" then ", sortLevels));

        var groupBy = GetGroupBy();
        if (groupBy != "None") parts.Add($"Grouped by: {ReportRunner.GroupLabel(groupBy)}");
        if (IsBrief) parts.Add(ReportRunner.ShortLabel);
        if (EmailedOnlyCheckBox.IsChecked == true) parts.Add("Emailed tasks only");

        var scope = GetArchiveScope();
        if (scope != ReportArchiveScope.BoardOnly)
        {
            var scopeText = scope == ReportArchiveScope.ArchivedOnly ? "Archived only" : "Board tasks + archived";
            if (ArchivedFromDatePicker.SelectedDate is not null || ArchivedToDatePicker.SelectedDate is not null)
            {
                var aFrom = ArchivedFromDatePicker.SelectedDate?.ToString("MMM d, yyyy") ?? "any";
                var aTo = ArchivedToDatePicker.SelectedDate?.ToString("MMM d, yyyy") ?? "any";
                scopeText += $" (archived {aFrom} to {aTo})";
            }
            parts.Add($"Scope: {scopeText}");
        }

        return parts.Count == 0 ? "No filters applied" : "Parameters: " + string.Join("   |   ", parts);
    }

    private List<Models.ReportRow> BuildRows()
    {
        var scope = GetArchiveScope();
        var unionFilters = _customFilterCheckBoxes.Where(c => c.IsChecked == true).Select(c => (CustomFilter)c.Tag).ToList();

        return ReportService.BuildRows(
            _viewModel.Columns,
            GetIncludedColumns(),
            _projectOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
            _priorityOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
            _whoOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
            (string)GoalFilterComboBox.SelectedItem,
            (string)FlagFilterComboBox.SelectedItem,
            (string)DueFilterComboBox.SelectedItem,
            DueFromDatePicker.SelectedDate,
            DueToDatePicker.SelectedDate,
            IncludeNoDueDateCheckBox.IsChecked == true,
            unionFilters.Count > 0 ? unionFilters : null,
            (string)((ComboBoxItem)SortLevel1ComboBox.SelectedItem).Tag,
            (string)((ComboBoxItem)SortLevel2ComboBox.SelectedItem).Tag,
            (string)((ComboBoxItem)SortLevel3ComboBox.SelectedItem).Tag,
            scope,
            scope == ReportArchiveScope.BoardOnly ? null : _viewModel.GetArchivedReportRows(),
            ArchivedFromDatePicker.SelectedDate,
            ArchivedToDatePicker.SelectedDate,
            _viewModel.GetEmailHistory,
            EmailedOnlyCheckBox.IsChecked == true,
            titleSearch: TitleSearch, includeCustomFields: SelectedCustomFields, customFilterField: SelectedCustomFilterField, customFilterText: CustomFilterTextBox.Text,
            firstDayOfWeek: _viewModel.FirstDayOfWeek, brief: IsBrief);
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        if (IsStatistics)
        {
            if (!StatisticsHaveASection()) return;
            new ReportPreviewWindow(ReportRunner.BuildDocument(_viewModel, CaptureCurrentAsView(GetReportTitle()), DateTime.Today)) { Owner = this }.ShowDialog();
            return;
        }

        var title = GetReportTitle();
        var rows = BuildRows();
        var document = ReportService.BuildFixedDocument(
            title, rows, GetGroupBy(), IncludeNotesCheckBox.IsChecked == true && !IsBrief, IncludeSubTasksCheckBox.IsChecked == true && !IsBrief,
            IncludeSubTaskSummaryCheckBox.IsChecked == true, LandscapeRadio.IsChecked == true, GetParameterSummary(),
            includeEmailed: IncludeEmailedCheckBox.IsChecked == true && !IsBrief, subTaskSummaryOnly: IsSubTaskSummaryOnly);

        new ReportPreviewWindow(document) { Owner = this }.ShowDialog();
    }

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        var title = GetReportTitle();
        if (IsStatistics && !StatisticsHaveASection()) return;

        var filePath = ReportPdfLocation.Choose(this, _viewModel.DefaultExportPath, title);
        if (filePath is null) return;

        WritePdf(title, filePath);
        Dialogs.Tell(this, "Report Saved", "The report was saved as a PDF.", detail: filePath);
    }

    // The report as it is set up now, as a PDF attached to a new email.
    private void Email_Click(object sender, RoutedEventArgs e)
    {
        var title = GetReportTitle();
        if (IsStatistics && !StatisticsHaveASection()) return;

        ReportEmail.Send(this, title, filePath => WritePdf(title, filePath));
    }

    private void WritePdf(string title, string filePath)
    {
        if (IsStatistics)
        {
            ReportRunner.SavePdf(_viewModel, CaptureCurrentAsView(title), DateTime.Today, filePath);
            return;
        }

        ReportService.SavePdf(title, BuildRows(), GetGroupBy(), IncludeNotesCheckBox.IsChecked == true && !IsBrief, IncludeSubTasksCheckBox.IsChecked == true && !IsBrief, filePath,
            IncludeSubTaskSummaryCheckBox.IsChecked == true, LandscapeRadio.IsChecked == true, GetParameterSummary(),
            includeEmailed: IncludeEmailedCheckBox.IsChecked == true && !IsBrief, subTaskSummaryOnly: IsSubTaskSummaryOnly);
    }
}
