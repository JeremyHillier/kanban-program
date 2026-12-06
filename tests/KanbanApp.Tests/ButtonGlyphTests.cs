using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// The +, -, x and tick on small buttons are drawn (Views/ButtonGlyph), because typed as characters the font put them
// below the middle of the button. These check that no button has gone back to a character, and that each drawn mark
// sits in the middle of its button, measured from the rendered pixels.
[Collection(WpfCollection.Name)]
public sealed class ButtonGlyphTests(WpfDispatcherFixture wpf)
{
    private static readonly Regex TypedSymbol =
        new("""Content\s*=\s*\x22(\+|−|×|✕|✓|✔|&#x2212;|&#x2715;|&#x2713;|&#x2714;|&#xD7;)\x22""");

    private static string AppFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "KanbanApp");
    }

    [Fact]
    public void NoButton_TypesASymbolAsItsLabel()
    {
        var sep = Path.DirectorySeparatorChar;
        var found = Directory.EnumerateFiles(AppFolder(), "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".xaml") || f.EndsWith(".cs")) && !f.Contains($"{sep}bin{sep}") && !f.Contains($"{sep}obj{sep}"))
            .SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, line, i)))
            .Where(x => TypedSymbol.IsMatch(x.line))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}")
            .ToList();

        Assert.Empty(found);
    }

    // The app's own buttons: a border round a centred content presenter, Padding inside the border.
    private static ControlTemplate PlainTemplate() => (ControlTemplate)XamlReader.Parse(
        "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
        "<Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>" +
        "<ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' Margin='{TemplateBinding Padding}'/>" +
        "</Border></ControlTemplate>");

    // Where the ink is: the middle of the box round every pixel at least a quarter dark.
    private static (double X, double Y) InkMiddle(ButtonGlyphShape shape, int width, int height, double fontSize, bool bold, Thickness padding)
    {
        var button = new Button
        {
            Template = PlainTemplate(),
            Width = width,
            Height = height,
            Padding = padding,
            FontSize = fontSize,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Foreground = Brushes.Black,
            Background = Brushes.White,
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(2),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        ButtonGlyph.SetShape(button, shape);
        button.Measure(new Size(width, height));
        button.Arrange(new Rect(0, 0, width, height));
        button.UpdateLayout();

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(button);
        var pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);

        int minX = width, minY = height, maxX = -1, maxY = -1;
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            if (255 - pixels[(y * width + x) * 4 + 2] < 64) continue;
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        Assert.True(maxX >= 0, $"{shape} drew nothing");
        return ((minX + maxX + 1) / 2.0, (minY + maxY + 1) / 2.0);
    }

    [Theory]
    [InlineData(ButtonGlyphShape.Plus, 20, 20, 12, true, 0)]   // the + beside Flags, Sub-tasks, Related tasks
    [InlineData(ButtonGlyphShape.Minus, 20, 20, 12, true, 0)]  // the - beside Project, Goal, Who
    [InlineData(ButtonGlyphShape.Cross, 26, 26, 12, false, 0)] // removing an attachment
    [InlineData(ButtonGlyphShape.Cross, 22, 22, 12, false, 0)] // removing a sub-task
    [InlineData(ButtonGlyphShape.Cross, 24, 30, 12, false, 6)] // clearing a project's dates (Padding 6,4)
    [InlineData(ButtonGlyphShape.Tick, 60, 34, 20, true, 12)]  // the green Done button (Padding 12,2)
    [InlineData(ButtonGlyphShape.Tick, 23, 21, 11, true, 0)]   // Done on a card
    public void TheMark_SitsInTheMiddleOfItsButton(ButtonGlyphShape shape, int width, int height, double fontSize, bool bold, int sidePadding) => wpf.Run(() =>
    {
        var (x, y) = InkMiddle(shape, width, height, fontSize, bold, new Thickness(sidePadding, 0, sidePadding, 0));

        Assert.True(Math.Abs(x - width / 2.0) <= 0.75, $"{shape}: across {x} in {width}");
        Assert.True(Math.Abs(y - height / 2.0) <= 0.75, $"{shape}: down {y} in {height}");
    });

    [Fact]
    public void TheMark_TakesTheButtonsColourAndSize() => wpf.Run(() =>
    {
        var button = new Button { Foreground = Brushes.White, FontSize = 20 };
        ButtonGlyph.SetShape(button, ButtonGlyphShape.Tick);
        var mark = Assert.IsType<GlyphMark>(button.Content);

        Assert.Same(Brushes.White, mark.Foreground);
        Assert.Equal(20, mark.FontSize);
        Assert.Equal(16, mark.MarkSize.Width);
    });

    [Fact]
    public void AScreenReader_HearsANameRatherThanNothing() => wpf.Run(() =>
    {
        var plain = new Button();
        var named = new Button();
        AutomationProperties.SetName(named, "Remove link to Quote");

        ButtonGlyph.SetShape(plain, ButtonGlyphShape.Plus);
        ButtonGlyph.SetShape(named, ButtonGlyphShape.Cross);

        Assert.Equal("Add", AutomationProperties.GetName(plain));
        Assert.Equal("Remove link to Quote", AutomationProperties.GetName(named));
    });
}
