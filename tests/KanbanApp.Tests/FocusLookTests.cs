using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using KanbanApp.Services;
using KanbanApp.Theming;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// The box that has the cursor is blue in every window (Theming.FocusLook): a blue border always, a pale blue inside
// when Settings ask for it, never in a large box. The mouse alone turns a border grey, never blue.
// FocusLook.Paint is called directly: a test cannot count on having the keyboard.
[Collection(WpfCollection.Name)]
public sealed class FocusLookTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose()
    {
        FocusLook.SetFill(false);
        _temp.Dispose();
    }

    private static Color Resource(string key) => ((SolidColorBrush)Application.Current.Resources[key]).Color;

    private static Color ColourOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static bool IsOwn(Border border, DependencyProperty property) => border.ReadLocalValue(property) != DependencyProperty.UnsetValue;

    // Built as the app builds it, with its template in place: shown for a moment in a window off the screen
    // that never takes the keyboard.
    private static T Built<T>(T box) where T : Control
    {
        DropFileForNewTaskTests.EnsureAppResources();
        ThemeManager.Apply(isDark: false);
        var host = new Window { Width = 320, Height = 220, ShowInTaskbar = false, ShowActivated = false, WindowStyle = WindowStyle.None, Left = -4000, Content = box };
        host.Show();
        host.UpdateLayout();
        host.Close();
        return box;
    }

    private static Border BorderOf(Control box, string name)
    {
        Control holder = box is ComboBox ? (Control)box.Template.FindName("ToggleButton", box) : box;
        return (Border)holder.Template.FindName(name, holder);
    }

    private static string Source(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine([dir!.FullName, "src", "KanbanApp", .. parts]));
    }

    [Fact]
    public void ATextBox_HasABlueBorder_WhileTheCursorIsInIt_AndItsOwnLookAfter() => wpf.Run(() =>
    {
        var box = Built(new TextBox { Text = "Quarterly report", BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2) });
        var border = BorderOf(box, "border");

        FocusLook.Paint(box, hasCursor: true, mouseOver: false);
        Assert.Equal(Resource("AccentTextBrush"), ColourOf(border.BorderBrush));
        Assert.False(IsOwn(border, Border.BackgroundProperty)); // the inside is only coloured when Settings ask for it

        FocusLook.Paint(box, hasCursor: false, mouseOver: false);
        Assert.False(IsOwn(border, Border.BorderBrushProperty));
        Assert.False(IsOwn(border, Border.BackgroundProperty));
    });

    [Fact]
    public void TheMouseAlone_TurnsATextBoxGrey_NeverBlue() => wpf.Run(() =>
    {
        var box = Built(new TextBox { BorderThickness = new Thickness(2) });
        var border = BorderOf(box, "border");

        FocusLook.Paint(box, hasCursor: false, mouseOver: true);
        Assert.Equal(Resource("CardOutlineBrush"), ColourOf(border.BorderBrush));

        // The cursor wins when the mouse is over the box as well.
        FocusLook.Paint(box, hasCursor: true, mouseOver: true);
        Assert.Equal(Resource("AccentTextBrush"), ColourOf(border.BorderBrush));
    });

    [Fact]
    public void WithTheSettingOn_TheInsideIsColouredToo_ButNeverInALargeBox() => wpf.Run(() =>
    {
        FocusLook.SetFill(true);
        var line = Built(new TextBox { BorderThickness = new Thickness(2) });
        var large = Built(new TextBox { BorderThickness = new Thickness(2), AcceptsReturn = true });
        var notes = Built(new RichTextBox());
        var shown = Built(new TextBox { BorderThickness = new Thickness(2), IsReadOnly = true });

        foreach (var box in new Control[] { line, large, notes, shown }) FocusLook.Paint(box, hasCursor: true, mouseOver: false);

        Assert.Equal(Resource("FocusFillBrush"), ColourOf(BorderOf(line, "border").Background));
        foreach (var box in new Control[] { large, notes, shown })
        {
            Assert.Equal(Resource("AccentTextBrush"), ColourOf(BorderOf(box, "border").BorderBrush)); // the border, as everywhere
            Assert.False(IsOwn(BorderOf(box, "border"), Border.BackgroundProperty));
        }
    });

    [Fact]
    public void ADropDownList_ADateBox_AndACheckBox_FollowTheSameRule() => wpf.Run(() =>
    {
        FocusLook.SetFill(true);
        var list = Built(new ComboBox { ItemsSource = new[] { "General" }, SelectedIndex = 0 });
        var date = Built(new DatePickerTextBox());
        var tick = Built(new CheckBox { Content = "Recurring" });

        foreach (var box in new Control[] { list, date, tick }) FocusLook.Paint(box, hasCursor: true, mouseOver: false);

        Assert.Equal(Resource("AccentTextBrush"), ColourOf(BorderOf(list, "ToggleBorder").BorderBrush));
        Assert.Equal(Resource("FocusFillBrush"), ColourOf(BorderOf(list, "ToggleBorder").Background));
        Assert.Equal(Resource("AccentTextBrush"), ColourOf(BorderOf(date, "DatePickerBorder").BorderBrush));
        Assert.Equal(Resource("FocusFillBrush"), ColourOf(BorderOf(date, "DatePickerBorder").Background));
        Assert.Equal(Resource("AccentTextBrush"), ColourOf(BorderOf(tick, "checkBoxBorder").BorderBrush));
        // A check box is white in both themes, so its inside is the light blue in both.
        Assert.Equal(Color.FromRgb(0xE3, 0xF0, 0xFF), ColourOf(BorderOf(tick, "checkBoxBorder").Background));

        FocusLook.SetFill(false);
        foreach (var box in new Control[] { list, date, tick }) FocusLook.Paint(box, hasCursor: true, mouseOver: false);
        Assert.False(IsOwn(BorderOf(list, "ToggleBorder"), Border.BackgroundProperty));
        Assert.False(IsOwn(BorderOf(date, "DatePickerBorder"), Border.BackgroundProperty));
        Assert.Equal(Colors.White, ColourOf(BorderOf(tick, "checkBoxBorder").Background));
    });

    [Fact]
    public void ACheckBoxUnderTheMouse_IsDarkGreyAndWhite_NotWindowsBlue() => wpf.Run(() =>
    {
        var tick = Built(new CheckBox());

        FocusLook.Paint(tick, hasCursor: false, mouseOver: true);

        Assert.Equal(Color.FromRgb(0x33, 0x33, 0x33), ColourOf(BorderOf(tick, "checkBoxBorder").BorderBrush));
        Assert.Equal(Colors.White, ColourOf(BorderOf(tick, "checkBoxBorder").Background));
    });

    [Fact]
    public void ABoxDrawnItsOwnWay_OrPartOfAnother_IsLeftAlone() => wpf.Run(() =>
    {
        var bare = Built(new TextBox { BorderThickness = new Thickness(0) }); // the typing part of a list
        var plainButton = Built(new ToggleButton());                           // not marked as a box

        FocusLook.Paint(bare, hasCursor: true, mouseOver: false);
        FocusLook.Paint(plainButton, hasCursor: true, mouseOver: false);

        Assert.False(IsOwn(BorderOf(bare, "border"), Border.BorderBrushProperty));
    });

    [Fact]
    public void InTheAppsOwnTemplates_BlueIsForTheCursor_AndTheMouseIsGrey()
    {
        var styles = Source("App.xaml");
        string Between(string from, string to)
        {
            var start = styles.IndexOf(from, StringComparison.Ordinal);
            Assert.True(start >= 0, from);
            return styles[start..styles.IndexOf(to, start, StringComparison.Ordinal)];
        }

        // The list and the date box: grey under the mouse, and no blue of their own (FocusLook adds it).
        var list = Between("<ControlTemplate TargetType=\"{x:Type ComboBox}\">", "<Style TargetType=\"{x:Type DatePickerTextBox}\">");
        Assert.Contains("TargetName=\"ToggleBorder\" Property=\"BorderBrush\" Value=\"{DynamicResource CardOutlineBrush}\"", list);
        Assert.DoesNotContain("AccentTextBrush", list);
        var date = Between("<Style TargetType=\"{x:Type DatePickerTextBox}\">", "x:Key=\"DividerStyle\"");
        Assert.Contains("TargetName=\"DatePickerBorder\" Property=\"BorderBrush\" Value=\"{DynamicResource CardOutlineBrush}\"", date);
        Assert.DoesNotContain("AccentTextBrush", date);

        // A button: blue only when Space or Enter would press it, and that rule comes after the mouse's, so it wins.
        var button = Between("<ControlTemplate TargetType=\"{x:Type Button}\">", "</ControlTemplate>");
        var mouse = button.IndexOf("<Trigger Property=\"IsMouseOver\" Value=\"True\">", StringComparison.Ordinal);
        var cursor = button.IndexOf("<Trigger Property=\"IsKeyboardFocused\" Value=\"True\">", StringComparison.Ordinal);
        Assert.True(mouse >= 0 && cursor > mouse);
        Assert.DoesNotContain("AccentTextBrush", button[mouse..cursor]);
        Assert.Contains("TargetName=\"Bd\" Property=\"BorderBrush\" Value=\"{DynamicResource AccentTextBrush}\"", button[cursor..]);
        Assert.DoesNotContain("BorderThickness", button[mouse..]); // colour only: a thicker border would move what is around it
    }

    [Fact]
    public void TheInsideColour_IsPaleBlueInTheLightTheme_AndDarkBlueInTheDarkTheme() => wpf.Run(() =>
    {
        try
        {
            ThemeManager.Apply(isDark: true);
            Assert.Equal(Color.FromRgb(0x1E, 0x3A, 0x5C), Resource("FocusFillBrush"));

            ThemeManager.Apply(isDark: false);
            Assert.Equal(Color.FromRgb(0xE3, 0xF0, 0xFF), Resource("FocusFillBrush"));
        }
        finally
        {
            ThemeManager.Apply(isDark: false);
        }
    });

    [Fact]
    public void TheSetting_IsOffAtFirst_IsKeptInTheTaskFile_AndIsTickedInSettings() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var file = _temp.File("board.db");
        var board = new MainViewModel(new DatabaseService(file));
        Assert.False(board.ShadeBoxWithCursor);
        Assert.False(FocusLook.FillOn);

        var settings = new SettingsWindow(board);
        var tick = (CheckBox)settings.FindName("ShadeBoxWithCursorCheckBox");
        Assert.False(tick.IsChecked);
        tick.IsChecked = true;

        Assert.True(board.ShadeBoxWithCursor);
        Assert.True(FocusLook.FillOn);
        Assert.True(new MainViewModel(new DatabaseService(file)).ShadeBoxWithCursor);
        // Left open: closing a changed Settings window asks first, and a test must never open a prompt.
    });

    [Fact]
    public void TheWhoList_IsMarkedAsABox_SoItIsShadedLikeTheOthers()
    {
        var window = Source("Views", "AddTaskWindow.xaml");
        var who = window[window.IndexOf("<ToggleButton x:Name=\"WhoButton\"", StringComparison.Ordinal)..];
        Assert.Contains("theming:FocusLook.IsBox=\"True\"", who[..who.IndexOf('>')]);
    }

    [Fact]
    public void EveryBox_HasTheSameBorder_LargeOnesToo() => wpf.Run(() =>
    {
        Assert.Equal(new Thickness(2), Built(new TextBox()).BorderThickness);
        Assert.Equal(new Thickness(2), Built(new TextBox { AcceptsReturn = true }).BorderThickness);
        Assert.Equal(new Thickness(2), Built(new RichTextBox()).BorderThickness); // Notes
    });

    [Fact]
    public void ABoxWithTheBlueBorder_HasNoDashedLineAsWell() => wpf.Run(() =>
    {
        var tick = Built(new CheckBox { Content = "Recurring" });
        var list = Built(new ComboBox());
        Assert.NotNull(tick.FocusVisualStyle); // Windows' dashed line, until FocusLook takes it off

        FocusLook.DropDashedLine(tick);
        FocusLook.DropDashedLine(list);

        Assert.Null(tick.FocusVisualStyle);
        Assert.Null(list.FocusVisualStyle);
        Assert.Null(Built(new Button()).FocusVisualStyle); // the Button style, whose template has the blue border
        Assert.Null(Built(new TabItem()).FocusVisualStyle);
    });

    [Fact]
    public void ADrawnItsOwnWayBox_KeepsItsDashedLine_SinceItHasNoBlueBorder() => wpf.Run(() =>
    {
        var swatch = Built(new RadioButton { Template = new ControlTemplate(typeof(RadioButton)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) } });
        FocusLook.DropDashedLine(swatch);
        Assert.NotNull(swatch.FocusVisualStyle);
    });

    // Tab runs through every button beside a date, Start's as well as Due's, and the time's.
    [Fact]
    public void TheTaskWindow_TabsThroughTheButtonsBesideEachDate()
    {
        var window = Source("Views", "AddTaskWindow.xaml");
        foreach (var click in new[] { "TodayStartDate_Click", "ClearStartDate_Click", "TodayDueDate_Click", "ClearDueDate_Click", "Meridiem_Click", "ClearDueTime_Click" })
        {
            var at = window.IndexOf($"Click=\"{click}\"", StringComparison.Ordinal);
            Assert.True(at >= 0, click);
            var tag = window[window.LastIndexOf('<', at)..window.IndexOf('>', at)];
            Assert.DoesNotContain("IsTabStop=\"False\"", tag);
        }
    }
}
