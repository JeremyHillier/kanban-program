using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using KanbanApp.Theming;

namespace KanbanApp.Tests;

// A window's buttons must never leave the screen: the content scrolls, the buttons stay put, and
// no window is ever taller or wider than the screen it is on.
public class WindowLayoutTests
{
    private static string SourceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "KanbanApp");
    }

    // The buttons that close or act on a window - the ones that must stay reachable.
    private static bool IsActionButton(XElement button)
    {
        string? A(string name) => button.Attribute(name)?.Value;
        if (A("IsCancel") == "True" || A("IsDefault") == "True") return true;
        return A("Content") is "Close" or "Cancel" or "Save" or "Save and Close";
    }

    [Fact]
    public void NoWindowPutsItsActionButtonsInsideAScrollRegion()
    {
        var root = SourceRoot();
        var windows = Directory.EnumerateFiles(Path.Combine(root, "Views"), "*.xaml").Append(Path.Combine(root, "MainWindow.xaml"));
        var offenders = new List<string>();

        foreach (var file in windows)
        {
            var doc = XDocument.Load(file);
            if (doc.Root?.Name.LocalName != "Window") continue;

            var inScroll = doc.Descendants().Where(e => e.Name.LocalName == "ScrollViewer")
                .SelectMany(sv => sv.Descendants().Where(e => e.Name.LocalName == "Button" && IsActionButton(e)))
                .Select(b => $"{Path.GetFileName(file)}: {b.Attribute("Content")?.Value ?? "(button)"}");
            offenders.AddRange(inScroll);
        }

        Assert.True(offenders.Count == 0,
            "These buttons sit inside a ScrollViewer, so they can scroll off the screen. Put the content in the ScrollViewer and the buttons in a row beneath it:\n" +
            string.Join("\n", offenders));
    }

    // Windows puts the main action first and Cancel (or Close) last in a row of commit buttons, with
    // Enter on the main action and Esc on the way out. Every window follows that, so the button a
    // person reaches for is in the same place each time.
    [Fact]
    public void InEveryCommitRow_TheCancelOrCloseButtonComesLast()
    {
        var root = SourceRoot();
        var windows = Directory.EnumerateFiles(Path.Combine(root, "Views"), "*.xaml").Append(Path.Combine(root, "MainWindow.xaml"));
        var offenders = new List<string>();

        foreach (var file in windows)
        {
            var doc = XDocument.Load(file);
            if (doc.Root?.Name.LocalName != "Window") continue;

            foreach (var row in doc.Descendants().Where(e => e.Name.LocalName == "StackPanel"))
            {
                var buttons = row.Elements().Where(e => e.Name.LocalName == "Button").ToList();
                var escape = buttons.FirstOrDefault(b => b.Attribute("IsCancel")?.Value == "True");
                if (escape is null || buttons.Count < 2) continue;

                if (buttons[^1] != escape)
                    offenders.Add($"{Path.GetFileName(file)}: {escape.Attribute("Content")?.Value ?? escape.Attribute("x:Name")?.Value} is not the last button in its row");

                var main = buttons.FirstOrDefault(b => b.Attribute("IsDefault")?.Value == "True");
                if (main is not null && buttons.IndexOf(main) > buttons.IndexOf(escape))
                    offenders.Add($"{Path.GetFileName(file)}: the default button sits after {escape.Attribute("Content")?.Value}");
            }
        }

        Assert.True(offenders.Count == 0,
            "Commit buttons go main action first, Cancel or Close last:\n" + string.Join("\n", offenders));
    }
}

[Collection(WpfCollection.Name)]
public sealed class WindowFitTests(WpfDispatcherFixture wpf)
{
    private static Window TallWindow(double contentHeight) => new()
    {
        SizeToContent = SizeToContent.WidthAndHeight,
        WindowStartupLocation = WindowStartupLocation.Manual,
        Left = 10, Top = 10, ShowActivated = false,
        Content = new Border { Width = 300, Height = contentHeight }
    };

    [Fact]
    public void AWindowTallerThanTheScreen_IsCappedAtTheWorkArea() => wpf.Run(() =>
    {
        WindowFit.Register();
        var window = TallWindow(SystemParameters.WorkArea.Height * 3);
        try
        {
            window.Show();

            var area = WindowFit.WorkAreaOf(window);
            Assert.True(window.ActualHeight <= area.Height + 0.5, $"{window.ActualHeight} tall on a {area.Height} work area");
            Assert.True(window.Top + window.ActualHeight <= area.Bottom + 0.5, "the bottom edge is off the screen");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void AWindowPlacedPastTheBottomEdge_IsMovedBackIn() => wpf.Run(() =>
    {
        WindowFit.Register();
        var window = TallWindow(200);
        window.Top = SystemParameters.WorkArea.Bottom - 50; // most of it would hang below the taskbar
        try
        {
            window.Show();

            var area = WindowFit.WorkAreaOf(window);
            Assert.True(window.Top + window.ActualHeight <= area.Bottom + 0.5, $"top {window.Top}, height {window.ActualHeight}, work area bottom {area.Bottom}");
            Assert.True(window.Top >= area.Top - 0.5);
        }
        finally
        {
            window.Close();
        }
    });

    // The cap used to be set once, as the window opened, so a window from a small screen stayed that small on a big one.
    [Fact]
    public void TheCap_IsTakenAgain_WhenADragEnds_AndWhenTheScreensChange() => wpf.Run(() =>
    {
        WindowFit.Register();
        var window = TallWindow(200);
        var told = new List<Rect>();
        WindowFit.WhenCapped(window, told.Add);
        try
        {
            window.Show();
            var area = WindowFit.WorkAreaOf(window);
            var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;

            window.MaxHeight = window.MaxWidth = 400; // as if it had opened on a much smaller screen
            SendMessage(handle, 0x0231, 0, 0); // a drag starts ...
            SendMessage(handle, 0x0232, 0, 0); // ... and ends
            Assert.Equal((area.Width, area.Height), (window.MaxWidth, window.MaxHeight));

            window.MaxHeight = window.MaxWidth = 400;
            SendMessage(handle, 0x007E, 0, 0); // the screens changed
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            Assert.Equal((area.Width, area.Height), (window.MaxWidth, window.MaxHeight));

            Assert.Equal(3, told.Count); // opening, the drag, the screens
            Assert.All(told, a => Assert.Equal(area, a));
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void InMidDrag_TheCapOnlyGrows() => wpf.Run(() =>
    {
        var window = TallWindow(200);
        try
        {
            window.Show();
            var area = WindowFit.WorkAreaOf(window);
            (window.MaxWidth, window.MaxHeight) = (area.Width + 500, 400);

            WindowFit.Cap(window, growOnly: true);

            Assert.Equal((area.Width + 500, area.Height), (window.MaxWidth, window.MaxHeight));
        }
        finally
        {
            window.Close();
        }
    });

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [Fact]
    public void AWindowThatFits_IsLeftWhereItIs() => wpf.Run(() =>
    {
        WindowFit.Register();
        var window = TallWindow(200);
        window.Left = 40; window.Top = 60;
        try
        {
            window.Show();
            Assert.Equal(40, window.Left);
            Assert.Equal(60, window.Top);
        }
        finally
        {
            window.Close();
        }
    });
}
