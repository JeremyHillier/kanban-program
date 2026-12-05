using System.Windows;
using System.Windows.Media;

namespace KanbanApp.Theming;

// The colours of the buttons in the main screen's button panel, chosen in Settings (Board tab) and kept on each PC in
// config.json (AppConfig.ButtonColours), not in the task file.
//
// Colourful is the panel as App.xaml draws it: each group of buttons its own colour at three-quarter strength. Each
// other choice gives every group one of five shades of a single colour, drawn solid: at three-quarter strength the
// panel showing through would take white text below a contrast of 4.5:1 (ButtonColoursTests checks every shade).
//
// Apply sets every key it manages, Colourful included, so it can always go back. Close (CloseButtonBrush) is not
// managed and keeps its colour in every choice. ThemeManager never sets these keys, so switching between light and
// dark keeps the choice. Every button that uses one of these keys reads it as a DynamicResource.
public static class ButtonColours
{
    public const string Colourful = "Colourful";

    // In the order the Settings drop-down lists them.
    public static readonly string[] Names = [Colourful, "Blue", "Slate", "Green", "Beige", "Grey", "Plum"];

    // The five shades of each single-colour choice, in this order.
    public enum Shade { Settings, Help, Run, Save, New }

    public static readonly IReadOnlyDictionary<string, uint[]> Palettes = new Dictionary<string, uint[]>
    {
        ["Blue"] = [0x4F6F94, 0x2F6DAE, 0x2B6A9E, 0x1F5A8E, 0x4A6E98],
        ["Slate"] = [0x4C6178, 0x4F6A85, 0x44586D, 0x36475A, 0x56697D],
        ["Green"] = [0x4F7756, 0x3B7D4B, 0x33704A, 0x2A5F3C, 0x4E7A5A],
        ["Beige"] = [0x7A6A4C, 0x866D43, 0x7A6140, 0x665034, 0x82705A],
        ["Grey"] = [0x5E646B, 0x666E76, 0x525960, 0x43494F, 0x646B72],
        ["Plum"] = [0x6E5068, 0x7A4A70, 0x6A4262, 0x573552, 0x7B5A74],
    };

    // Each key Apply manages, top of the panel to bottom: its Colourful colour (App.xaml has the same) and the shade
    // it takes in the other choices. Groups next to each other take different shades.
    public static readonly (string Key, uint Colourful, Shade Shade)[] Keys =
    [
        ("SortButtonBrush", 0xBF4A5FA8, Shade.Run),
        ("NewTaskButtonBrush", 0xBF3F8F5E, Shade.Save),
        ("ToolButtonBrush", 0xBF5B6B7D, Shade.Settings),
        ("FilterButtonBrush", 0xBF2A7F86, Shade.Help),
        ("ClearFiltersButtonBrush", 0xBF46505E, Shade.New),
        ("ManageButtonBrush", 0xBF3E6E9E, Shade.Settings),
        ("ReportButtonBrush", 0xBF6856AD, Shade.New),
        ("RemindersButtonBrush", 0xBFB7545E, Shade.Help),
        ("ArchiveButtonBrush", 0xBFB57A2E, Shade.Run),
        ("HelpButtonBrush", 0xBF2AA4BE, Shade.Help),
        ("UpdateButtonBrush", 0xBF3E9E5A, Shade.Save),
        ("ReviewButtonBrush", 0xBF8A6D2F, Shade.Run),
    ];

    // Close keeps its colour in every choice; Apply never touches it.
    public const string CloseKey = "CloseButtonBrush";

    // A stored name as one of Names, ignoring case; anything else (or nothing) is Colourful.
    public static string Normalise(string? name) =>
        Names.FirstOrDefault(n => string.Equals(n, name?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Colourful;

    // The colour a key takes in a choice.
    public static Color ColourOf(string? name, string key)
    {
        var chosen = Normalise(name);
        var (_, colourful, shade) = Keys.Single(k => k.Key == key);
        var argb = chosen == Colourful ? colourful : 0xFF000000 | Palettes[chosen][(int)shade];
        return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
    }

    // Recolours the panel: the whole program by default, or one window's resources (the tests do that).
    public static void Apply(string? name, ResourceDictionary? resources = null)
    {
        resources ??= Application.Current.Resources;
        foreach (var (key, _, _) in Keys)
        {
            var brush = new SolidColorBrush(ColourOf(name, key));
            brush.Freeze();
            resources[key] = brush;
        }
    }
}
