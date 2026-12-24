using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Settings > Board > Overdue highlight: the colour behind an overdue task's name and due date (MainViewModel.OverdueHighlight),
// the menu's colour swatches (the menu item template's icon column) and the outline on the button column's on/off buttons.
[Collection(WpfCollection.Name)]
public sealed class OverdueHighlightTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static Color ColourOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static string Source(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine([dir!.FullName, "src", "KanbanApp", .. parts]));
    }

    [Fact]
    public void TheHighlight_IsTheStandardYellow_UntilAnotherIsChosen() => wpf.Run(() =>
    {
        var board = OpenBoard();

        Assert.Equal(string.Empty, board.OverdueHighlightColor);
        Assert.Equal("Yellow", board.OverdueHighlightName);
        Assert.Equal(Color.FromRgb(0xFF, 0xF1, 0x76), ColourOf(board.OverdueHighlightBrush));
        Assert.Equal(Color.FromRgb(0x1A, 0x1A, 0x1A), ColourOf(board.OverdueHighlightTextBrush));
    });

    [Fact]
    public void AChosenColour_ShowsAtOnce_AndIsKeptInTheTaskFile() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var changed = new List<string?>();
        board.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        board.SetOverdueHighlightColor("#EF5350");

        Assert.Equal("#EF5350", board.OverdueHighlightColor);
        Assert.Equal("Red", board.OverdueHighlightName);
        Assert.Equal(Color.FromRgb(0xEF, 0x53, 0x50), ColourOf(board.OverdueHighlightBrush));
        Assert.Contains(nameof(MainViewModel.OverdueHighlightBrush), changed);
        Assert.Contains(nameof(MainViewModel.OverdueHighlightTextBrush), changed);

        var reopened = OpenBoard();
        Assert.Equal("#EF5350", reopened.OverdueHighlightColor);
        Assert.Equal(Color.FromRgb(0xEF, 0x53, 0x50), ColourOf(reopened.OverdueHighlightBrush));
    });

    [Fact]
    public void AColourOffTheList_IsCalledCustom_AndStandardPutsTheYellowBack() => wpf.Run(() =>
    {
        var board = OpenBoard();

        board.SetOverdueHighlightColor("#123456");
        Assert.Equal("Custom", board.OverdueHighlightName);

        board.SetOverdueHighlightColor(null);
        Assert.Equal(string.Empty, board.OverdueHighlightColor);
        Assert.Equal(string.Empty, OpenBoard().OverdueHighlightColor);
    });

    [Theory]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    public void ADamagedValue_MeansTheStandardYellow(string saved) => wpf.Run(() =>
    {
        new DatabaseService(_temp.File("board.db")).SetSetting("OverdueHighlightColor", saved);

        Assert.Equal(Color.FromRgb(0xFF, 0xF1, 0x76), ColourOf(OpenBoard().OverdueHighlightBrush));
    });

    [Theory]
    [InlineData(0xFFF176u, 0x1A1A1Au)] // the standard yellow keeps its dark text
    [InlineData(0xEF5350u, 0x1A1A1Au)]
    [InlineData(0x1A237Eu, 0xFFFFFFu)] // a dark colour gets white
    [InlineData(0x000000u, 0xFFFFFFu)]
    [InlineData(0xFFFFFFu, 0x1A1A1Au)]
    public void TheTextOnTheHighlight_IsDarkOrWhite_WhicheverReadsBetter(uint background, uint text)
    {
        Assert.Equal(text, MainViewModel.ReadableTextOn(background));
    }

    [Fact]
    public void CancelInSettings_PutsTheOldColourBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var opened = board.CaptureSettings();

        board.SetOverdueHighlightColor("#81D4FA");
        Assert.NotEqual(opened, board.CaptureSettings());
        board.RestoreSettings(opened);

        Assert.Equal(string.Empty, board.OverdueHighlightColor);
    });

    [Fact]
    public void Settings_ShowsTheColour_AndASampleInIt() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = OpenBoard();
        var window = new SettingsWindow(board);
        var swatch = (Border)window.FindName("OverdueHighlightSwatch");
        var sample = (TextBlock)window.FindName("OverdueHighlightSample");
        Assert.Equal(Color.FromRgb(0xFF, 0xF1, 0x76), ColourOf(swatch.Background));

        window.SetOverdueHighlight("#1A237E");

        Assert.Equal(Color.FromRgb(0x1A, 0x23, 0x7E), ColourOf(swatch.Background));
        Assert.Equal(Color.FromRgb(0x1A, 0x23, 0x7E), ColourOf(sample.Background));
        Assert.Equal(Colors.White, ColourOf(sample.Foreground));
        Assert.Equal("#1A237E", board.OverdueHighlightColor);
        // Left open: closing a changed Settings window asks first, and a test must never open a prompt.
    });

    [Fact]
    public void TheBoard_TakesTheHighlightFromTheTaskFile_NotAFixedYellow()
    {
        var board = Source("MainWindow.xaml");

        Assert.DoesNotContain("FFF176", board);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(board, @"Property=""Background"" Value=""\{Binding Data\.OverdueHighlightBrush, Source=\{StaticResource Board\}\}""").Count);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(board, @"Property=""Foreground"" Value=""\{Binding Data\.OverdueHighlightTextBrush, Source=\{StaticResource Board\}\}""").Count);
    }

    // A menu item's Icon (the colour swatches of the Colour menus) is shown: the template had no place for it before 0.189.0.
    [Fact]
    public void AMenuItemsIcon_IsShown_AndAnItemWithoutOneKeepsNoGap() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var swatch = MainWindow.ColourSwatch(Brushes.Orange);
        var withIcon = new MenuItem { Header = "Orange", Icon = swatch };
        var plain = new MenuItem { Header = "Plain" };
        var menu = new ContextMenu { Items = { withIcon, plain } };
        var host = new Window { Width = 200, Height = 100, ShowInTaskbar = false, WindowStyle = WindowStyle.None, ContextMenu = menu, Left = -4000 };
        host.Show();
        try
        {
            menu.PlacementTarget = host;
            menu.IsOpen = true;
            menu.UpdateLayout();

            var shown = (ContentPresenter)withIcon.Template.FindName("Icon", withIcon);
            Assert.Equal(Visibility.Visible, shown.Visibility);
            Assert.Same(swatch, shown.Content);
            Assert.True(swatch.ActualWidth > 0);
            Assert.Equal(Visibility.Collapsed, ((ContentPresenter)plain.Template.FindName("Icon", plain)).Visibility);
        }
        finally
        {
            menu.IsOpen = false;
            host.Close();
        }
    });

    // Every on/off button in the button column is outlined in white while it is on, the same way.
    [Theory]
    [InlineData("CardSizeButtonStyle", "IsCompactCards", "True")]
    [InlineData("SwimlaneButtonStyle", "IsSwimlanesOn", "True")]
    [InlineData("HideFutureButtonStyle", "HideFutureTasks", "True")]
    [InlineData("CardButtonsButtonStyle", "ShowCardButtons", "False")]
    public void AnOnOffButton_IsOutlinedWhileItIsOn(string style, string binding, string on)
    {
        var board = Source("MainWindow.xaml");
        var from = board.IndexOf($"<Style x:Key=\"{style}\"", StringComparison.Ordinal);
        Assert.True(from >= 0, style);
        var text = board[from..(board.IndexOf("</Style>", from, StringComparison.Ordinal))];

        Assert.Contains($"<DataTrigger Binding=\"{{Binding {binding}}}\" Value=\"{on}\">", text);
        Assert.Contains("<Setter Property=\"BorderBrush\" Value=\"White\"/>", text);
        Assert.Contains("<Setter Property=\"BorderThickness\" Value=\"3\"/>", text);
        Assert.Contains($"Style=\"{{StaticResource {style}}}\"", board); // and a button uses it
    }
}
