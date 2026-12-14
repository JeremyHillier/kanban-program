using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KanbanApp.Views;

// Search, above the topic list: typing keeps only the topics whose heading or text has every word typed, hides the
// rest of the text, and highlights the lines with a word in them. Empty shows everything again.
public partial class HelpWindow
{
    // The text's elements, one list per topic: the direct children of ContentPanel from one heading up to the next
    // (the Overview is everything before the first heading). Built once, with the topic list.
    private readonly List<List<UIElement>> _sections = [];
    private readonly List<string> _sectionText = [];

    internal int SectionCount => _sections.Count;

    internal IReadOnlyList<string> ShownTopicTitles => [.. _shown.Select(i => _topics[i].Title)];

    private void BuildSections()
    {
        _sections.Add([]);
        foreach (UIElement child in ContentPanel.Children)
        {
            if (child is TextBlock heading && _topics.Skip(1).Any(t => ReferenceEquals(t.Target, heading))) _sections.Add([]);
            _sections[^1].Add(child);
        }
        foreach (var section in _sections)
            _sectionText.Add(string.Join("\n", section.SelectMany(TextsIn)));
    }

    // Every piece of text inside an element: a bullet's text, or each TextBlock's.
    private static IEnumerable<string> TextsIn(DependencyObject element)
    {
        switch (element)
        {
            case BulletItem bullet:
                yield return bullet.Text;
                yield break;
            case TextBlock block:
                yield return block.Text;
                yield break;
        }
        foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
            foreach (var text in TextsIn(child)) yield return text;
    }

    // The words of a search, whatever the spacing.
    internal static string[] SearchWords(string? query) =>
        (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    // True when the text has every word, in any order and any capitals.
    internal static bool HasAllWords(string text, IReadOnlyList<string> words) =>
        words.All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));

    private static bool HasAnyWord(string text, IReadOnlyList<string> words) =>
        words.Any(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch(SearchBox.Text);

    private void ApplySearch(string? query)
    {
        var words = SearchWords(query);
        _shown.Clear();
        for (var i = 0; i < _sections.Count; i++)
        {
            var match = words.Length == 0 || HasAllWords(_topics[i].Title + "\n" + _sectionText[i], words);
            if (match) _shown.Add(i);
            foreach (var element in _sections[i])
            {
                element.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                Highlight(element, match ? words : []);
            }
        }

        SearchCountText.Text = words.Length == 0 ? ""
            : _shown.Count == 0 ? "No topic has those words."
            : _shown.Count == 1 ? "1 topic found." : $"{_shown.Count} topics found.";
        SearchCountText.Visibility = words.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        _syncingTopics = true;
        TopicList.ItemsSource = _shown.Select(i => _topics[i].Title).ToList();
        TopicList.SelectedIndex = _shown.Count > 0 ? 0 : -1;
        _syncingTopics = false;
        ContentScrollViewer.ScrollToTop();
    }

    // Marks each line that has one of the words; no words clears the marks.
    private static void Highlight(DependencyObject element, IReadOnlyList<string> words)
    {
        switch (element)
        {
            case BulletItem bullet:
                Mark(bullet, words.Count > 0 && HasAnyWord(bullet.Text, words));
                return;
            case TextBlock block:
                Mark(block, words.Count > 0 && HasAnyWord(block.Text, words));
                return;
        }
        foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>()) Highlight(child, words);
    }

    // A see-through amber, like a highlighter pen: light enough to read through on the light and the dark theme.
    private static readonly System.Windows.Media.Brush SearchHitBrush = Frozen(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0x66, 0xFF, 0xC8, 0x3D)));

    private static System.Windows.Media.Brush Frozen(System.Windows.Media.Brush brush)
    {
        brush.Freeze();
        return brush;
    }

    private static void Mark(FrameworkElement line, bool marked)
    {
        var property = line is Control ? Control.BackgroundProperty : TextBlock.BackgroundProperty;
        if (marked) line.SetValue(property, SearchHitBrush);
        else line.ClearValue(property);
    }

    internal static bool IsMarked(FrameworkElement line) =>
        line.ReadLocalValue(line is Control ? Control.BackgroundProperty : TextBlock.BackgroundProperty) != DependencyProperty.UnsetValue;

    // Esc in a box with words clears it; in an empty box it closes Help as usual.
    private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || SearchBox.Text.Length == 0) return;
        SearchBox.Clear();
        e.Handled = true;
    }

    // Ctrl+F, anywhere in Help, goes to the box (on the How it works tab).
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control) return;
        Tabs.SelectedIndex = 0;
        SearchBox.Focus();
        SearchBox.SelectAll();
        e.Handled = true;
    }
}
