using System.Windows.Media;
using KanbanApp.Converters;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// A colour of the user's choosing for a column (Settings > Board > Columns), and a button column made wider by dragging.
[Collection(WpfCollection.Name)]
public sealed class ColumnColourAndWidthTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static Color ColourOf(Brush? brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static Color Rgb(uint rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    [Fact]
    public void APickedColour_ColoursTheColumn_IsKept_AndStandardPutsItBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var waiting = board.WaitingColumn!;
        var standard = waiting.Background;
        var blue = CardColors.Get("Blue")!;

        board.SetColumnColor(waiting, "Blue");

        Assert.Equal("Blue", board.ColumnColorOf(waiting));
        Assert.Equal(Rgb(blue.Light), ColourOf(waiting.Background));
        Assert.Null(waiting.Stripe);
        Assert.Equal(Rgb(blue.Light), ColourOf(OpenBoard().WaitingColumn!.Background));

        board.SetColumnColor(waiting, null);
        Assert.Null(board.ColumnColorOf(waiting));
        Assert.Same(standard, waiting.Background);
    });

    [Fact]
    public void InTheDarkTheme_TheColumnTakesTheDarkShade_WithTheLightOneAlongItsTop() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = board.ToDoColumn!;
        var teal = CardColors.Get("Teal")!;
        board.SetColumnColor(toDo, "Teal");

        board.ToggleTheme();
        try
        {
            Assert.Equal(Rgb(teal.Dark), ColourOf(toDo.Background));
            Assert.Equal(Rgb(teal.Light), ColourOf(toDo.Stripe));
        }
        finally
        {
            board.ToggleTheme();
        }
    });

    [Fact]
    public void AnAddedColumnsMoveButton_TakesItsColour() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));
        var review = board.Columns.Single(c => c.DisplayName == "Review");

        board.SetColumnColor(review, "Pink");

        Assert.Equal(Rgb(CardColors.Get("Pink")!.Light), ColourOf(board.AddedMoveButtons[0].Brush));
    });

    [Fact]
    public void TheColours_AreInTheSettingsSnapshot_SoCancelPutsThemBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var before = board.CaptureSettings();

        board.SetColumnColor(board.DoneColumn!, "Grey");
        Assert.NotEqual(before, board.CaptureSettings());

        board.SetColumnColors(before.ColumnColors);
        Assert.Null(board.ColumnColorOf(board.DoneColumn!));
        Assert.Equal(before, board.CaptureSettings());
    });

    [Fact]
    public void AnUnknownColour_OrABrokenEntry_IsLeftOut() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var id = board.ToDoColumn!.Id;

        board.SetColumnColors($"{id}=blue|x=Teal|{board.DoneColumn!.Id}=Plaid|junk");

        Assert.Equal($"{id}=Blue", board.ColumnColors);
    });

    [Fact]
    public void AnyColour_CanBeChosen_AndTheDarkThemeKeepsTheColumnDark() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = board.ToDoColumn!;

        board.SetColumnColor(toDo, "#336699");
        Assert.Equal("#336699", board.ColumnColorOf(toDo));
        Assert.Equal(Rgb(0x336699), ColourOf(toDo.Background));

        board.SetColumnColors($"{toDo.Id}=#a1b2c3|{board.DoneColumn!.Id}=#12345G");
        Assert.Equal($"{toDo.Id}=#A1B2C3", board.ColumnColors);

        board.ToggleTheme();
        try
        {
            Assert.Equal(Rgb(0xA1B2C3), ColourOf(toDo.Stripe));
            var background = ColourOf(toDo.Background);
            Assert.True(background.R < 0x60 && background.G < 0x60 && background.B < 0x60, background.ToString());
        }
        finally
        {
            board.ToggleTheme();
        }
    });

    [Fact]
    public void TheWindowsColourPicker_TakesAndGivesColoursTheWayTheAppKeepsThem()
    {
        Assert.Equal(0xFF8040, ColourPicker.ToColorRef(0x4080FF));
        Assert.Equal(0x4080FFu, ColourPicker.FromColorRef(0xFF8040));
    }

    [Fact]
    public void TheButtonColumn_CanBeWidened_NotNarrowed_AndKeepsItsWidth() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Equal(MainViewModel.SidebarWidthNormal, board.SidebarWidth);

        board.SidebarExtraWidth = -50;
        Assert.Equal(0, board.SidebarExtraWidth);

        board.SidebarExtraWidth = 120;
        Assert.Equal(MainViewModel.SidebarWidthNormal + 120, board.SidebarWidth);
        board.SetCompactButtons(true);
        Assert.Equal(MainViewModel.SidebarWidthCompact + 120, board.SidebarWidth);

        board.SidebarExtraWidth = 10_000;
        Assert.Equal(MainViewModel.MaxSidebarExtraWidth, board.SidebarExtraWidth);

        board.SidebarExtraWidth = 80.4;
        board.SaveSidebarWidth();
        Assert.Equal(80, OpenBoard().SidebarExtraWidth);
    });

    [Fact]
    public void TheListsBelowTheButtons_TakeTheExtraWidth()
    {
        var converter = new WidthPlusConverter();

        Assert.Equal(336.0, converter.Convert([300.0, 40.0], typeof(double), "-4", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(0.0, converter.Convert([0.0, 0.0], typeof(double), "-4", System.Globalization.CultureInfo.InvariantCulture));
    }
}
