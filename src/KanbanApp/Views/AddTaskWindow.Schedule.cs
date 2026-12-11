using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// When: the Start and Due dates, the due time with its AM/PM buttons, and whether and how often
// the task repeats.
public partial class AddTaskWindow
{
    private void TodayDueDate_Click(object sender, RoutedEventArgs e)
    {
        DueDatePicker.SelectedDate = DateTime.Today;
    }

    private void TodayStartDate_Click(object sender, RoutedEventArgs e) => StartDatePicker.SelectedDate = DateTime.Today;

    private void ClearStartDate_Click(object sender, RoutedEventArgs e) => StartDatePicker.SelectedDate = null;

    private void ClearDueDate_Click(object sender, RoutedEventArgs e)
    {
        DueDatePicker.SelectedDate = null;
        ClearDueTime();
    }

    // Send Back: shown only for a task that someone else sent here (they are named in its tooltip).
    private void RefreshSendBackButton()
    {
        var sender = _cardToEdit is null ? null : _viewModel.SenderOf(_cardToEdit);
        SendBackButton.Visibility = sender is null ? Visibility.Collapsed : Visibility.Visible;
        if (sender is not null) SendBackButton.ToolTip = $"Email this task back to {sender.SenderLabel}, with its status. Their copy is updated when they import it.";
    }

    private void SendBack_Click(object sender, RoutedEventArgs e)
    {
        if (_cardToEdit is null) return;

        OutlookEmailHelper.SendBack(this, _cardToEdit, _viewModel);
        RefreshEmailedStamp();
    }

    // Schedule in Outlook, with the title and due date and time as they are on screen now.
    private void Schedule_Click(object sender, RoutedEventArgs e)
    {
        if (_cardToEdit is null) return;

        var title = string.IsNullOrWhiteSpace(DetailsTextBox.Text) ? _cardToEdit.Title : DetailsTextBox.Text.Trim();
        var dueDate = DueDatePicker.SelectedDate?.Date;
        DateTime? dueAt = dueDate is { } date && CurrentDueTime() is { } time ? date + TimeSpan.Parse(time) : null;

        OutlookCalendarHelper.ScheduleCard(this, _cardToEdit, _viewModel, title, dueDate, dueAt);
        RefreshScheduledStamp();
        RefreshHistoryStamp();
    }

    // "Scheduled <when> for <the appointment>" under the emailed line, with every time in its tooltip.
    private void RefreshScheduledStamp()
    {
        if (_cardToEdit is null) return;

        var history = _viewModel.GetScheduleHistory(_cardToEdit);
        ScheduledStampText.Text = MainViewModel.ScheduleStampText(history) ?? string.Empty;
        ScheduledStampText.ToolTip = history.Count == 0 ? null : MainViewModel.EmailHistoryText(history);
        ScheduledStampText.Visibility = history.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    // Takes the time off, and with it the alert; the due date stays.
    private void ClearDueTime_Click(object sender, RoutedEventArgs e) => ClearDueTime();

    private void ClearDueTime()
    {
        _chosenPm = null;
        DueTimeTextBox.Text = string.Empty;
        UpdateMeridiemButtons();
    }

    // Set only by clicking AM/PM. Null means neither has been clicked, so DueTimeParser guesses.
    private bool? _chosenPm;

    private static readonly Brush MeridiemSelectedBrush = new SolidColorBrush(Color.FromRgb(0x0B, 0x5F, 0xD9));

    private string? CurrentDueTime() => DueTimeParser.Parse(DueTimeTextBox.Text, _chosenPm);

    private void DueTimeTextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateMeridiemButtons();

    private void DueTimeTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (CurrentDueTime() is { } parsed) DueTimeTextBox.Text = DueTimeParser.Format(parsed);
    }

    // With a time already in the box it's switched in place (2:30 PM -> 2:30 AM); with the box
    // empty or unreadable, the choice is kept for whatever gets typed next.
    private void Meridiem_Click(object sender, RoutedEventArgs e)
    {
        _chosenPm = sender == PmButton;
        if (CurrentDueTime() is { } parsed)
        {
            var time = TimeSpan.Parse(parsed);
            var hour = time.Hours % 12 + (_chosenPm == true ? 12 : 0);
            DueTimeTextBox.Text = DueTimeParser.Format($"{hour:00}:{time.Minutes:00}");
        }
        UpdateMeridiemButtons();
    }

    // Highlights the half of the day the typed time will actually save as (so a guess is visible
    // while typing), falling back to the clicked button when there's no readable time yet.
    private void UpdateMeridiemButtons()
    {
        bool? pm = CurrentDueTime() is { } time ? TimeSpan.Parse(time).Hours >= 12 : _chosenPm;
        StyleMeridiemButton(AmButton, pm == false);
        StyleMeridiemButton(PmButton, pm == true);
    }

    private static void StyleMeridiemButton(Button button, bool selected)
    {
        if (selected)
        {
            button.Background = MeridiemSelectedBrush;
            button.Foreground = Brushes.White;
        }
        else
        {
            button.SetResourceReference(BackgroundProperty, "ButtonBackgroundBrush");
            button.SetResourceReference(ForegroundProperty, "PrimaryTextBrush");
        }
    }


    private void RecurringCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        RecurrenceComboBox.Visibility = RecurringCheckBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        UpdateRecurrenceRange();
    }

    private void RecurrenceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateRecurrenceRange();

    private bool IsDayRangeChosen =>
        RecurringCheckBox.IsChecked == true && (RecurrenceComboBox.SelectedItem as ComboBoxItem)?.Content as string == MonthDayRange.ChoiceName;

    // Days of each month shows its From/To line, and the count becomes a count of months.
    private void UpdateRecurrenceRange()
    {
        if (RecurrenceRangePanel is null) return; // still loading
        var range = IsDayRangeChosen;
        var every = IsEveryChosen;
        RecurrenceEveryPanel.Visibility = every ? Visibility.Visible : Visibility.Collapsed;
        if (every) RecurrenceEveryTextBox_TextChanged(RecurrenceEveryTextBox, null!);
        RecurrenceRangePanel.Visibility = range ? Visibility.Visible : Visibility.Collapsed;
        RecurrenceCountUnitText.Text = range ? "months" : "times";
        if (range && RecurrenceRangeFromTextBox.Text.Length == 0 && RecurrenceRangeToTextBox.Text.Length == 0)
        {
            RecurrenceRangeFromTextBox.Text = "1";
            RecurrenceRangeToTextBox.Text = "10";
        }
    }

    // Daily, Weekly, Monthly, Quarterly and Annually take an "every N" count.
    private bool IsEveryChosen =>
        RecurringCheckBox.IsChecked == true && RecurrenceInterval.Takes((RecurrenceComboBox.SelectedItem as ComboBoxItem)?.Content as string);

    // "day", "weeks", "year": the unit after the count, following what is chosen and what is typed.
    private void RecurrenceEveryTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (RecurrenceEveryUnitText is null || !IsEveryChosen) return;
        _ = TryReadRecurrenceEvery(out var count);
        RecurrenceEveryUnitText.Text = RecurrenceInterval.UnitName(RecurrenceInterval.UnitOf((string)((ComboBoxItem)RecurrenceComboBox.SelectedItem).Content), count);
    }

    // Blank means 1. False for 0 or anything over 99.
    private bool TryReadRecurrenceEvery(out int count)
    {
        count = 1;
        var text = RecurrenceEveryTextBox.Text.Trim();
        if (text.Length == 0) return true;
        if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var value)
            || value is < 1 or > RecurrenceInterval.Largest) return false;
        count = value;
        return true;
    }

    // What the Repeats list says now, as a task stores it: a pattern name ("Every 2 years" when it takes a count above 1),
    // or the day range in full. Null when not recurring, or the range is half typed (TryReadRecurrenceRange says why).
    private string? ChosenRecurrencePattern()
    {
        if (RecurringCheckBox.IsChecked != true) return null;
        if (IsDayRangeChosen) return TryReadRecurrenceRange(out var range) ? range!.ToString() : null;

        var pattern = (RecurrenceComboBox.SelectedItem as ComboBoxItem)?.Content as string;
        return pattern is not null && IsEveryChosen && TryReadRecurrenceEvery(out var count) ? RecurrenceInterval.Compose(pattern, count) : pattern;
    }

    private bool TryReadRecurrenceRange(out MonthDayRange? range)
    {
        range = MonthDayRange.Parse(
            $"{(RecurrenceRangeKindComboBox.SelectedIndex == 1 ? "Working days" : "Days")} {RecurrenceRangeFromTextBox.Text.Trim()}-{RecurrenceRangeToTextBox.Text.Trim()} of each month");
        return range is not null;
    }

    // Puts a stored pattern back on screen - a name from the list, or a day range.
    private void ShowRecurrencePattern(string? pattern)
    {
        var range = MonthDayRange.Parse(pattern);
        var every = RecurrenceInterval.Parse(pattern);
        var name = range is not null ? MonthDayRange.ChoiceName : every?.Pattern ?? pattern;
        RecurrenceEveryTextBox.Text = every?.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "1";
        var item = RecurrenceComboBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Content == name);
        if (item is not null) RecurrenceComboBox.SelectedItem = item;
        if (range is not null)
        {
            RecurrenceRangeKindComboBox.SelectedIndex = range.WorkingDays ? 1 : 0;
            RecurrenceRangeFromTextBox.Text = range.From.ToString(System.Globalization.CultureInfo.InvariantCulture);
            RecurrenceRangeToTextBox.Text = range.To.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        UpdateRecurrenceRange();
    }

    // The times box takes digits only; anything pasted in is still checked on save.
    private void RecurrenceCountTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsAsciiDigit);

    // Empty (or not recurring) means no end. False for anything that isn't a whole number from 1 to 999.
    private bool TryReadRecurrenceCount(out int? count)
    {
        count = null;
        var text = RecurrenceCountTextBox.Text.Trim();
        if (RecurringCheckBox.IsChecked != true || text.Length == 0) return true;

        if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var value)
            || value is < 1 or > 999) return false;

        count = value;
        return true;
    }
}
