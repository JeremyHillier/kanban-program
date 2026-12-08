using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace KanbanApp.Theming;

// The title band across the top of every dialog: the window's title in capitals, white on the program's blue, with a gold
// line beneath it, inset by the same 12 as the dialog's contents.
//
// Added around each dialog's own content when it loads, as the copyright line is, so no dialog draws a band of its own and
// a new dialog gets one without doing anything. Title says more than the window's title where a dialog needs it ("Import
// Tasks from Excel" on Import Tasks); Note puts a short line at the band's right, such as the version on Help. Words puts
// a quieter line after the title, past a thin divider: the task window shows the task's own words there. Only its first
// line shows, trimmed with "..." when it runs out of room; the whole text is the tooltip. Nothing shows while it is blank.
public static class DialogBand
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.RegisterAttached("Title", typeof(string), typeof(DialogBand), new PropertyMetadata(null));

    public static void SetTitle(DependencyObject element, string? value) => element.SetValue(TitleProperty, value);
    public static string? GetTitle(DependencyObject element) => (string?)element.GetValue(TitleProperty);

    public static readonly DependencyProperty NoteProperty =
        DependencyProperty.RegisterAttached("Note", typeof(string), typeof(DialogBand), new PropertyMetadata(null));

    public static void SetNote(DependencyObject element, string? value) => element.SetValue(NoteProperty, value);
    public static string? GetNote(DependencyObject element) => (string?)element.GetValue(NoteProperty);

    public static readonly DependencyProperty WordsProperty =
        DependencyProperty.RegisterAttached("Words", typeof(string), typeof(DialogBand), new PropertyMetadata(null));

    public static void SetWords(DependencyObject element, string? value) => element.SetValue(WordsProperty, value);
    public static string? GetWords(DependencyObject element) => (string?)element.GetValue(WordsProperty);

    // Set once a window has its band, so a window shown a second time is not given another.
    private static readonly DependencyProperty AddedProperty =
        DependencyProperty.RegisterAttached("Added", typeof(bool), typeof(DialogBand), new PropertyMetadata(false));

    // The board, the splash and Quick Add are not dialogs: the board has its own header, the other two no title bar.
    private static readonly HashSet<string> ExcludedWindows = ["MainWindow", "SplashWindow", "QuickAddWindow"];

    // The band's measurements, kept together so the tests can hold them.
    internal static readonly Thickness BandMargin = new(12, 12, 12, 0);
    internal static readonly Thickness BandPadding = new(16, 10, 16, 10);
    internal static readonly Thickness RuleThickness = new(0, 0, 0, 2);
    internal const double CornerSize = 4;
    internal const double TitleSize = 17;
    internal const double WordsSize = 13;
    internal static readonly Color WordsColour = Color.FromRgb(0xC3, 0xD1, 0xE3);
    internal static readonly Color DividerColour = Color.FromRgb(0x7F, 0x98, 0xB8);

    public static void Register()
    {
        // Loaded is a direct event: this runs for the window itself, never for a child's Loaded passing through.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));
    }

    internal static bool Wants(Window window) =>
        window.WindowStyle != WindowStyle.None && !ExcludedWindows.Contains(window.GetType().Name);

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Window window && Wants(window)) Add(window);
    }

    // Moves the window's content under a new band. The content itself is not touched, so any layout works.
    internal static void Add(Window window)
    {
        if ((bool)window.GetValue(AddedProperty) || window.Content is not UIElement content) return;
        window.SetValue(AddedProperty, true);

        var band = Build(window);
        DockPanel.SetDock(band, Dock.Top);
        var host = new DockPanel { LastChildFill = true };
        window.Content = null; // an element can only have one parent
        host.Children.Add(band);
        host.Children.Add(content);
        window.Content = host;

        // A window sized to its content grows by the band now, so anything that places it on the screen next sees its real height.
        if (window.SizeToContent != SizeToContent.Manual) window.UpdateLayout();
    }

    internal static Border Build(Window window)
    {
        var title = new TextBlock
        {
            Name = "BandTitle",
            Foreground = Brushes.White,
            FontSize = TitleSize,
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        // DialogBand.Title when the window sets one, else its own Title; either is followed if it changes.
        var text = new MultiBinding { Converter = CapitalsOfFirst.Instance };
        text.Bindings.Add(new Binding { Source = window, Path = new PropertyPath(TitleProperty) });
        text.Bindings.Add(new Binding { Source = window, Path = new PropertyPath(Window.TitleProperty) });
        title.SetBinding(TextBlock.TextProperty, text);

        // The note gives way before the title does: it is the one trimmed first.
        var note = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF5)),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        note.SetBinding(TextBlock.TextProperty, new Binding { Source = window, Path = new PropertyPath(NoteProperty) });
        DockPanel.SetDock(note, Dock.Right);

        // The window's words, quieter than the title: smaller, regular weight, a pale blue. They give way before the title.
        var words = new TextBlock
        {
            Name = "BandWords",
            Foreground = new SolidColorBrush(WordsColour),
            FontSize = WordsSize,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0), // sits on the title's baseline rather than its middle
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        words.SetBinding(TextBlock.TextProperty, new Binding { Source = window, Path = new PropertyPath(WordsProperty), Converter = FirstLine.Instance });
        words.SetBinding(FrameworkElement.ToolTipProperty, new Binding { Source = window, Path = new PropertyPath(WordsProperty), Converter = WholeText.Instance });
        words.SetBinding(UIElement.VisibilityProperty, new Binding { Source = window, Path = new PropertyPath(WordsProperty), Converter = ShownWhenAny.Instance });

        var divider = new Border
        {
            Name = "BandDivider",
            Width = 1,
            Height = 14,
            Margin = new Thickness(12, 2, 12, 0),
            Background = new SolidColorBrush(DividerColour),
            VerticalAlignment = VerticalAlignment.Center,
        };
        divider.SetBinding(UIElement.VisibilityProperty, new Binding { Source = window, Path = new PropertyPath(WordsProperty), Converter = ShownWhenAny.Instance });
        DockPanel.SetDock(title, Dock.Left);
        DockPanel.SetDock(divider, Dock.Left);

        var row = new DockPanel { LastChildFill = true };
        row.Children.Add(note);
        row.Children.Add(title);
        row.Children.Add(divider);
        row.Children.Add(words);

        var band = new Border
        {
            Child = row,
            CornerRadius = new CornerRadius(CornerSize),
            Padding = BandPadding,
            Margin = BandMargin,
            BorderThickness = RuleThickness,
            SnapsToDevicePixels = true,
        };
        // Resource references, so the band follows a switch between the light and dark themes.
        band.SetResourceReference(Border.BackgroundProperty, "DialogBandBrush");
        band.SetResourceReference(Border.BorderBrushProperty, "DialogBandRuleBrush");
        return band;
    }

    // A part of the band by its name (BandTitle, BandDivider, BandWords), for the tests.
    internal static T Part<T>(Border band, string name) where T : FrameworkElement =>
        ((DockPanel)band.Child).Children.OfType<T>().Single(e => e.Name == name);

    // The first line of the words that has any text, its spaces run together: a task's text can run to several lines.
    internal static string FirstLineOf(string? words) =>
        (words ?? string.Empty).Split('\n').Select(line => string.Join(' ', line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .FirstOrDefault(line => line.Length > 0) ?? string.Empty;

    private sealed class FirstLine : IValueConverter
    {
        public static readonly FirstLine Instance = new();
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => FirstLineOf(value as string);
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    // The whole text as the tooltip, or none when there is nothing to show.
    private sealed class WholeText : IValueConverter
    {
        public static readonly WholeText Instance = new();
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is string text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    private sealed class ShownWhenAny : IValueConverter
    {
        public static readonly ShownWhenAny Instance = new();
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            FirstLineOf(value as string).Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    // The first of the values that has any text, in capitals.
    private sealed class CapitalsOfFirst : IMultiValueConverter
    {
        public static readonly CapitalsOfFirst Instance = new();

        public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
            (values.OfType<string>().FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty).ToUpper(culture);

        public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
