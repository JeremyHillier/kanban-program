using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Picking a saved view in the Report Builder loads it (no Load button), and the task window's Today beside the start date.
[Collection(WpfCollection.Name)]
public sealed class ReportViewAndStartTodayTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static IEnumerable<DependencyObject> Everything(DependencyObject root)
    {
        yield return root;
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            foreach (var item in Everything(child)) yield return item;
        }
    }

    [Fact]
    public void PickingAView_FillsInItsChoices_AndAChangeAfterwardsIsNoticed() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = OpenBoard();
        board.SaveReportView(new SavedReportView { Name = "Weekly", Title = "My weekly report", Brief = true });
        var window = new ReportBuilderWindow(board);
        Assert.False(window.HasChangedSinceLoad);
        Assert.DoesNotContain(Everything(window).OfType<Button>(), b => b.Content as string == "_Load");

        window.SavedViewsComboBox.SelectedItem = board.SavedReportViews.Single(v => v.Name == "Weekly");

        Assert.Equal("My weekly report", window.ReportTitleTextBox.Text);
        Assert.True(window.BriefCheckBox.IsChecked);
        Assert.False(window.HasChangedSinceLoad);

        window.ReportTitleTextBox.Text = "Something else";
        Assert.True(window.HasChangedSinceLoad);
    });

    [Fact]
    public void TheStartDate_HasATodayButton_LikeTheDueDate() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var window = new AddTaskWindow(OpenBoard());
        // The button beside the start date box (its label carries an underlined letter, so it is found by its place).
        var today = ((Grid)window.StartDatePicker.Parent).Children.OfType<Button>().Single(b => Grid.GetColumn(b) == 2);
        Assert.Null(window.StartDatePicker.SelectedDate);

        today.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        Assert.Equal(DateTime.Today, window.StartDatePicker.SelectedDate);
    });

    [Fact]
    public void TheStartAndDueDateBoxes_AreTheSameWidth() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        // Shown off screen: the two labels' shared width is only settled by a real layout pass.
        var window = new AddTaskWindow(OpenBoard()) { Left = -20000, ShowActivated = false };
        window.Show();
        try
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle, () => frame.Continue = false);
            System.Windows.Threading.Dispatcher.PushFrame(frame);

            Assert.True(window.StartDatePicker.ActualWidth > 50);
            Assert.Equal(window.StartDatePicker.ActualWidth, window.DueDatePicker.ActualWidth, 1.0);
        }
        finally
        {
            window.Close();
        }
    });
}
