using System.Windows.Media;

namespace KanbanApp.ViewModels;

// The colour an overdue task's name and due date are highlighted in on the board (Settings, Board tab). Kept in the
// task file, like every preference: nothing saved means the standard yellow. The text on it is dark or white,
// whichever reads better against the colour chosen.
public partial class MainViewModel
{
    private const string OverdueHighlightKey = "OverdueHighlightColor";

    public const uint StandardOverdueHighlight = 0xFFF176;

    public sealed record OverdueHighlightChoice(string Name, uint Rgb);

    // The colours Settings offers by name; any other comes from the Windows colour picker. The first is the standard one.
    public static readonly IReadOnlyList<OverdueHighlightChoice> OverdueHighlightChoices =
    [
        new("Yellow", StandardOverdueHighlight),
        new("Orange", 0xFFB74D),
        new("Red", 0xEF5350),
        new("Pink", 0xF48FB1),
        new("Green", 0xAED581),
        new("Blue", 0x81D4FA),
    ];

    private uint _overdueHighlight = StandardOverdueHighlight;

    // As saved and as the Settings snapshot keeps it: "" for the standard yellow, otherwise "#RRGGBB".
    public string OverdueHighlightColor => _overdueHighlight == StandardOverdueHighlight ? string.Empty : $"#{_overdueHighlight:X6}";

    public uint OverdueHighlightRgb => _overdueHighlight;

    // What Settings calls the colour: a listed name, or "Custom".
    public string OverdueHighlightName => OverdueHighlightChoices.FirstOrDefault(c => c.Rgb == _overdueHighlight)?.Name ?? "Custom";

    public Brush OverdueHighlightBrush { get; private set; } = Shade(StandardOverdueHighlight);

    public Brush OverdueHighlightTextBrush { get; private set; } = Shade(ReadableTextOn(StandardOverdueHighlight));

    // Anything that is not "#RRGGBB" (nothing, or a damaged value) means the standard yellow.
    public void SetOverdueHighlightColor(string? value)
    {
        var rgb = CustomRgb(value?.Trim()) ?? StandardOverdueHighlight;
        if (rgb == _overdueHighlight) return;

        ShowOverdueHighlight(rgb);
        _db.SetSetting(OverdueHighlightKey, OverdueHighlightColor);
    }

    private void LoadOverdueHighlight() => ShowOverdueHighlight(CustomRgb(_db.GetSetting(OverdueHighlightKey)?.Trim()) ?? StandardOverdueHighlight);

    private void ShowOverdueHighlight(uint rgb)
    {
        _overdueHighlight = rgb;
        OverdueHighlightBrush = Shade(rgb);
        OverdueHighlightTextBrush = Shade(ReadableTextOn(rgb));
        OnPropertyChanged(nameof(OverdueHighlightColor));
        OnPropertyChanged(nameof(OverdueHighlightRgb));
        OnPropertyChanged(nameof(OverdueHighlightName));
        OnPropertyChanged(nameof(OverdueHighlightBrush));
        OnPropertyChanged(nameof(OverdueHighlightTextBrush));
    }

    private const uint DarkText = 0x1A1A1A, LightText = 0xFFFFFF;

    // The dark text the highlight has always had, or white where white stands out more (a dark colour).
    internal static uint ReadableTextOn(uint background)
    {
        var colour = Luminance(background);
        var withDark = (colour + 0.05) / (Luminance(DarkText) + 0.05);
        var withLight = (Luminance(LightText) + 0.05) / (colour + 0.05);
        return withDark >= withLight ? DarkText : LightText;
    }

    // Relative luminance as the Web Content Accessibility Guidelines define it, 0 (black) to 1 (white).
    private static double Luminance(uint rgb)
    {
        static double Channel(uint value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel((rgb >> 16) & 0xFF) + 0.7152 * Channel((rgb >> 8) & 0xFF) + 0.0722 * Channel(rgb & 0xFF);
    }
}
