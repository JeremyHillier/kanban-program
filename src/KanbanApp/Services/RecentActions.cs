using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace KanbanApp.Services;

// The last few things done in the app, kept in memory and written to crash.log only when it stops responding
// (FreezeWatch). Controls and windows go by their names in the code ("AddTaskButton in MainWindow"), never by what they
// show: a task's, project's or person's name must not reach the log, and neither must anything typed.
public static class RecentActions
{
    private const int Kept = 8;
    private static readonly Queue<string> _actions = new();
    private static bool _registered;

    public static void Register(Application app)
    {
        if (_registered) return;
        _registered = true;

        app.Activated += (_, _) => Add("switched to the app");
        app.Deactivated += (_, _) => Add("switched away from the app");
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) => Add($"{sender.GetType().Name} opened")));
        foreach (var type in new[] { typeof(Window), typeof(ContextMenu) })
        {
            EventManager.RegisterClassHandler(type, UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler(OnMouseDown), handledEventsToo: true);
            EventManager.RegisterClassHandler(type, UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnKeyDown), handledEventsToo: true);
        }
    }

    public static void Add(string action)
    {
        lock (_actions)
        {
            _actions.Enqueue($"{DateTime.Now:HH:mm:ss} {action}");
            while (_actions.Count > Kept) _actions.Dequeue();
        }
    }

    public static IReadOnlyList<string> Latest()
    {
        lock (_actions) return [.. _actions];
    }

    private static void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        var click = e.ClickCount > 1 ? "double-click" : $"{e.ChangedButton.ToString().ToLowerInvariant()} click";
        Add($"{click} on {Describe(e.OriginalSource as DependencyObject)} in {sender.GetType().Name}");
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (!e.IsRepeat && ShortcutName(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers) is { } keys) Add($"{keys} in {sender.GetType().Name}");
    }

    // A shortcut, or null for anything that could be typing. Ctrl+Alt together is AltGr, which types letters on many keyboards.
    internal static string? ShortcutName(Key key, ModifierKeys modifiers)
    {
        if (key is >= Key.F1 and <= Key.F24 or Key.Enter or Key.Escape) return key.ToString();
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return null;

        var control = modifiers.HasFlag(ModifierKeys.Control);
        var alt = modifiers.HasFlag(ModifierKeys.Alt);
        return control == alt ? null : $"{(control ? "Ctrl" : "Alt")}+{key}";
    }

    // The button, menu item or box that was clicked, and the nearest name the XAML gives it or what holds it.
    internal static string Describe(DependencyObject? clicked)
    {
        string? kind = null;
        for (var current = clicked; current is not null and not Window; current = ParentOf(current))
        {
            if (kind is null && current is ButtonBase or MenuItem or TextBoxBase or ComboBox or ListBoxItem or Thumb) kind = current.GetType().Name;
            if (current is FrameworkElement { Name.Length: > 0 } element && !element.Name.StartsWith("PART_", StringComparison.Ordinal))
            {
                return kind is null || ReferenceEquals(element, clicked) ? element.Name : $"{element.Name} ({kind})";
            }
        }
        return kind ?? clicked?.GetType().Name ?? "nothing";
    }

    private static DependencyObject? ParentOf(DependencyObject current) =>
        (current is Visual ? VisualTreeHelper.GetParent(current) : null) ?? LogicalTreeHelper.GetParent(current);
}
