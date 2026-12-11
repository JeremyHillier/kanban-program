using System.Windows.Media;
using KanbanApp.Models;

namespace KanbanApp.ViewModels;

// A colour of the user's choosing for any column (Settings > Board > Columns): one of the colours a task card can be
// given (Models/CardColors), or any colour at all ("#336699", from the Windows colour picker). A card colour is its
// light shade in the light theme; in the dark theme its dark shade, with the light one as the line along the column's
// top. Any other colour is itself in the light theme; in the dark theme it is the top line, over a dark blend of it.
// A column with none keeps its standard colour (ApplyColumnPalette). Kept in the task file by column id
// ("3=Blue|7=#336699") and in the Settings snapshot, so Cancel puts it back.
public partial class MainViewModel
{
    private const string ColumnColorsKey = "ColumnColors";
    private Dictionary<int, string> _columnColors = [];

    public string ColumnColors => FormatColumnColors(_columnColors);

    // The colour's key ("Blue") or value ("#336699"), or null for the standard colour.
    public string? ColumnColorOf(ColumnViewModel column) => _columnColors.GetValueOrDefault(column.Id);

    public void SetColumnColor(ColumnViewModel column, string? key)
    {
        var colors = new Dictionary<int, string>(_columnColors);
        if (NormalColumnColor(key) is { } value) colors[column.Id] = value;
        else colors.Remove(column.Id);
        SetColumnColors(FormatColumnColors(colors));
    }

    public void SetColumnColors(string? saved)
    {
        var colors = ParseColumnColors(saved);
        if (FormatColumnColors(colors) == ColumnColors) return;
        _columnColors = colors;
        _db.SetSetting(ColumnColorsKey, ColumnColors);
        ApplyColumnPalette();
    }

    private void LoadColumnColors() => _columnColors = ParseColumnColors(_db.GetSetting(ColumnColorsKey));

    private static string FormatColumnColors(Dictionary<int, string> colors) =>
        string.Join("|", colors.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}"));

    // A colour no longer in the set, or a pair that can't be read, is left out.
    private static Dictionary<int, string> ParseColumnColors(string? saved)
    {
        var colors = new Dictionary<int, string>();
        foreach (var pair in (saved ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var at = pair.IndexOf('=');
            if (at > 0 && int.TryParse(pair[..at], out var id) && NormalColumnColor(pair[(at + 1)..]) is { } value) colors[id] = value;
        }
        return colors;
    }

    // A card colour's key as the set spells it, or "#RRGGBB" in capitals; null for anything else.
    private static string? NormalColumnColor(string? value)
    {
        if (CardColors.Get(value) is { } entry) return entry.Key;
        return CustomRgb(value) is { } rgb ? $"#{rgb:X6}" : null;
    }

    // "#336699" as 0x336699; null when it is not a colour written that way.
    internal static uint? CustomRgb(string? value) =>
        value is { Length: 7 } && value[0] == '#' && uint.TryParse(value.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var rgb) ? rgb : null;

    // A chosen colour's brushes for the theme showing now: the column's background, and the dark theme's top line.
    private (Brush Background, Brush? Stripe)? ChosenColumnBrushes(ColumnViewModel column)
    {
        var value = ColumnColorOf(column);
        if (CardColors.Get(value) is { } entry) return IsDarkMode ? (Shade(entry.Dark), Shade(entry.Light)) : (Shade(entry.Light), null);
        if (CustomRgb(value) is { } rgb) return IsDarkMode ? (Shade(DarkBlend(rgb)), Shade(rgb)) : (Shade(rgb), null);
        return null;
    }

    // Three parts in ten of the colour over the dark board, so the dark theme's columns stay dark whatever was picked.
    private static uint DarkBlend(uint rgb)
    {
        static uint Mix(uint channel) => (uint)Math.Round(channel * 0.3 + 0x1E * 0.7);
        return (Mix((rgb >> 16) & 0xFF) << 16) | (Mix((rgb >> 8) & 0xFF) << 8) | Mix(rgb & 0xFF);
    }

    internal static SolidColorBrush Shade(uint rgb)
    {
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }
}
