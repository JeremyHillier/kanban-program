using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KanbanApp.Theming;

namespace KanbanApp.Tests;

// The button colour choice (Settings, Board tab): every choice colours every managed key, white text keeps a contrast
// of at least 4.5:1 on every single-colour shade, Close is never touched, and a button reading a key recolours when a
// choice is applied. Choices go onto a window's or a fresh dictionary's resources, apart from the light/dark test,
// which puts Colourful back on the way out.
[Collection(WpfCollection.Name)]
public sealed class ButtonColoursTests(WpfDispatcherFixture wpf)
{
    private static double Luminance(Color c)
    {
        static double Channel(byte v)
        {
            var x = v / 255.0;
            return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static double Contrast(Color a, Color b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static string AppFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "KanbanApp");
    }

    private static string AppXaml() => File.ReadAllText(Path.Combine(AppFolder(), "App.xaml"));

    [Fact]
    public void TheChoices_AreListedInTheStandardOrder_AndEachHasFiveShades()
    {
        Assert.Equal(["Colourful", "Blue", "Slate", "Green", "Beige", "Grey", "Plum"], ButtonColours.Names);
        Assert.Equal(ButtonColours.Names.Skip(1).ToHashSet(), ButtonColours.Palettes.Keys.ToHashSet());
        Assert.All(ButtonColours.Palettes.Values, shades => Assert.Equal(5, shades.Length));
    }

    [Fact]
    public void EverySingleColourShade_IsSolid_AndKeepsWhiteTextAtLeast4Point5To1()
    {
        foreach (var name in ButtonColours.Names.Skip(1))
        {
            foreach (var (key, _, _) in ButtonColours.Keys)
            {
                var colour = ButtonColours.ColourOf(name, key);
                Assert.Equal(0xFF, colour.A); // solid: nothing of either theme's panel shows through to lower the contrast
                var contrast = Contrast(colour, Colors.White);
                Assert.True(contrast >= 4.5, $"{name} {key}: {contrast:0.00}");
            }
        }
    }

    [Fact]
    public void Colourful_IsThePanelAsTheThemeDrawsIt_AndTheThemeDefinesClose()
    {
        var app = AppXaml();

        foreach (var (key, colourful, _) in ButtonColours.Keys)
        {
            Assert.Contains("x:Key=\"" + key + "\" Color=\"#" + colourful.ToString("X8") + "\"", app);
        }
        Assert.Matches("x:Key=\"" + ButtonColours.CloseKey + "\" Color=\"#BF[0-9A-F]{6}\"", app);
        Assert.DoesNotContain(ButtonColours.Keys, k => k.Key == ButtonColours.CloseKey);
    }

    [Fact]
    public void NeighbouringGroups_TakeDifferentShades()
    {
        var shades = ButtonColours.Keys.Select(k => k.Shade).ToList();

        for (var i = 1; i < shades.Count; i++) Assert.NotEqual(shades[i - 1], shades[i]);
    }

    // A StaticResource is looked up once, so a button reading a managed key that way would never change colour.
    [Fact]
    public void NoWindowReadsAManagedKeyAsAStaticResource()
    {
        var files = Directory.EnumerateFiles(AppFolder(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"))
            .ToList();

        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (var (key, _, _) in ButtonColours.Keys)
            {
                Assert.False(text.Contains("StaticResource " + key + "}"), $"{Path.GetFileName(file)} reads {key} as a StaticResource");
            }
        }
    }

    [Fact]
    public void Apply_SetsEveryKeyInEveryChoice_AndNeverClose() => wpf.Run(() =>
    {
        foreach (var name in ButtonColours.Names)
        {
            var resources = new ResourceDictionary();

            ButtonColours.Apply(name, resources);

            Assert.Equal(ButtonColours.Keys.Length, resources.Count);
            Assert.False(resources.Contains(ButtonColours.CloseKey));
            foreach (var (key, _, _) in ButtonColours.Keys)
            {
                Assert.Equal(ButtonColours.ColourOf(name, key), ((SolidColorBrush)resources[key]).Color);
            }
        }
    });

    [Theory]
    [InlineData("plum", "Plum")]
    [InlineData(" GREY ", "Grey")]
    [InlineData("Colourful", "Colourful")]
    [InlineData(null, "Colourful")]
    [InlineData("", "Colourful")]
    [InlineData("Gray", "Colourful")]
    [InlineData("Purple", "Colourful")]
    public void AStoredName_IsMatchedIgnoringCase_AndAnythingElseIsColourful(string? stored, string expected)
    {
        Assert.Equal(expected, ButtonColours.Normalise(stored));
    }

    [Fact]
    public void AButtonReadingAKey_Recolours_WhenAChoiceIsAppliedToItsWindow() => wpf.Run(() =>
    {
        var button = new Button();
        button.SetResourceReference(Control.BackgroundProperty, "SortButtonBrush");
        var window = new Window { Content = button };

        ButtonColours.Apply(ButtonColours.Colourful, window.Resources);
        Assert.Equal(Color.FromArgb(0xBF, 0x4A, 0x5F, 0xA8), ((SolidColorBrush)button.Background).Color);

        ButtonColours.Apply("Plum", window.Resources);
        Assert.Equal(Color.FromRgb(0x6A, 0x42, 0x62), ((SolidColorBrush)button.Background).Color); // Plum's Run shade

        window.Close();
    });

    [Fact]
    public void SwitchingBetweenLightAndDark_KeepsTheChoice() => wpf.Run(() =>
    {
        var resources = Application.Current.Resources;
        try
        {
            ButtonColours.Apply("Green", resources);

            ThemeManager.Apply(true);
            ThemeManager.Apply(false);

            foreach (var (key, _, _) in ButtonColours.Keys)
            {
                Assert.Equal(ButtonColours.ColourOf("Green", key), ((SolidColorBrush)resources[key]).Color);
            }
        }
        finally
        {
            ButtonColours.Apply(ButtonColours.Colourful, resources);
        }
    });

    // Each task file keeps its own button colours; a file without a choice yet takes the one this PC used before.
    [Fact]
    public void ButtonColours_AreKeptInTheTaskFile_EachFileItsOwn() => wpf.Run(() =>
    {
        using var temp = new TempFolder();
        var first = new KanbanApp.ViewModels.MainViewModel(new KanbanApp.Services.DatabaseService(temp.File("first.db")));
        first.ButtonColours = "Plum";
        Assert.Equal("Plum", new KanbanApp.Services.DatabaseService(temp.File("first.db")).GetSetting("ButtonColours"));

        var second = new KanbanApp.ViewModels.MainViewModel(new KanbanApp.Services.DatabaseService(temp.File("second.db")));
        second.ButtonColours = "Green";
        Assert.Equal("Plum", new KanbanApp.ViewModels.MainViewModel(new KanbanApp.Services.DatabaseService(temp.File("first.db"))).ButtonColours);
        Assert.Equal("Green", new KanbanApp.ViewModels.MainViewModel(new KanbanApp.Services.DatabaseService(temp.File("second.db"))).ButtonColours);

        second.ButtonColours = "Nonsense";                          // unknown names fall back to Colourful
        Assert.Equal("Colourful", second.ButtonColours);
        ButtonColours.Apply("Colourful");
    });
}
