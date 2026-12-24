using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace KanbanApp.Theming;

// Where the cursor is, shown the same way in every window: the box that takes the typing has a blue border
// (AccentTextBrush), and blue means nothing else. A box the mouse is only passing over gets a darker grey border.
// Settings > General > Typing can add a pale blue inside as well (FillOn); Notes and the other large boxes never get it.
//
// Done once by class handler, not in each box's markup: most text boxes set their own border colour, which beats any
// style, and Windows' own templates for text boxes and check boxes paint their own blues for both states. So the
// colours are put on the template's border itself while the state lasts, and taken off again after. Colour only,
// never thickness, so nothing moves. Buttons get their blue border from the Button template in App.xaml.
// Windows' dashed line round a box with the cursor is taken off wherever the blue border shows instead.
public static class FocusLook
{
    private static readonly Brush TickFill = Frozen(0xE3, 0xF0, 0xFF);  // a check box is white in both themes, so its fill is the light one
    private static readonly Brush TickHover = Frozen(0x33, 0x33, 0x33);

    // The Settings choice: a pale blue inside the box that has the cursor, as well as its blue border.
    public static bool FillOn { get; private set; }

    public static void SetFill(bool on) => FillOn = on;

    // Marks a drop-down made from a button (the task window's Who) as a box, so it is shaded like the others.
    public static readonly DependencyProperty IsBoxProperty =
        DependencyProperty.RegisterAttached("IsBox", typeof(bool), typeof(FocusLook), new PropertyMetadata(false));

    public static bool GetIsBox(DependencyObject element) => (bool)element.GetValue(IsBoxProperty);

    public static void SetIsBox(DependencyObject element, bool value) => element.SetValue(IsBoxProperty, value);

    public static void Register()
    {
        foreach (var type in new[] { typeof(TextBoxBase), typeof(ComboBox), typeof(ToggleButton) })
        {
            EventManager.RegisterClassHandler(type, Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(Changed), true);
            EventManager.RegisterClassHandler(type, Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(Changed), true);
            EventManager.RegisterClassHandler(type, UIElement.MouseEnterEvent, new MouseEventHandler(Changed), true);
            EventManager.RegisterClassHandler(type, UIElement.MouseLeaveEvent, new MouseEventHandler(Changed), true);
            EventManager.RegisterClassHandler(type, FrameworkElement.LoadedEvent, new RoutedEventHandler(Loaded), true);
        }
    }

    // A box that shows the cursor with its blue border has no dashed line round it as well.
    private static void Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Control box) DropDashedLine(box);
    }

    internal static void DropDashedLine(Control box)
    {
        if (!SystemParameters.HighContrast && Part(box) is not null) box.FocusVisualStyle = null;
    }

    private static void Changed(object sender, RoutedEventArgs e)
    {
        if (sender is Control box) Paint(box, box is ComboBox ? box.IsKeyboardFocusWithin : box.IsKeyboardFocused, box.IsMouseOver);
    }

    private enum Kind { Text, Date, List, Tick, ButtonBox }

    // Shows the box as it should look with or without the cursor and the mouse. Also the way in for tests,
    // which cannot count on having the keyboard.
    internal static void Paint(Control box, bool hasCursor, bool mouseOver)
    {
        if (SystemParameters.HighContrast || Part(box) is not var (border, kind)) return; // Windows' own colours are left alone there

        if (hasCursor)
        {
            border.SetResourceReference(Border.BorderBrushProperty, "AccentTextBrush");
            if (FillOn && TakesFill(box)) Fill(border, kind);
            else Unfilled(border, kind);
        }
        else if (mouseOver && kind is Kind.Text or Kind.Tick)
        {
            // The other kinds have their mouse-over look in their own templates.
            if (kind == Kind.Tick) border.BorderBrush = TickHover;
            else border.SetResourceReference(Border.BorderBrushProperty, "CardOutlineBrush");
            Unfilled(border, kind);
        }
        else
        {
            border.ClearValue(Border.BorderBrushProperty);
            border.ClearValue(Border.BackgroundProperty);
        }
    }

    // Notes, Next Actions and the other boxes of several lines stay white: a whole large box in blue is a lot of colour.
    // Nor is a box shaded that only shows text.
    internal static bool TakesFill(Control box) => box switch
    {
        RichTextBox => false,
        TextBox text => !text.AcceptsReturn && !text.IsReadOnly,
        _ => true
    };

    private static void Fill(Border border, Kind kind)
    {
        if (kind == Kind.Tick) border.Background = TickFill;
        else border.SetResourceReference(Border.BackgroundProperty, "FocusFillBrush");
    }

    // Windows' check box turns pale blue under the mouse; white keeps blue for the cursor alone.
    private static void Unfilled(Border border, Kind kind)
    {
        if (kind == Kind.Tick) border.Background = Brushes.White;
        else border.ClearValue(Border.BackgroundProperty);
    }

    // The border that shows a box's state, by the name it has in the box's template. A template without one
    // (another Windows theme, a box drawn its own way) is left as it is.
    private static (Border Border, Kind Kind)? Part(Control box)
    {
        (string? name, Kind kind) = box switch
        {
            DatePickerTextBox => ("DatePickerBorder", Kind.Date),
            // A box with no border of its own is part of another (the typing part of a list).
            TextBoxBase => (box.BorderThickness == default ? null : "border", Kind.Text),
            ComboBox => ("ToggleBorder", Kind.List),
            CheckBox => ("checkBoxBorder", Kind.Tick),
            RadioButton => ("radioButtonBorder", Kind.Tick),
            ToggleButton when GetIsBox(box) => ("Bd", Kind.ButtonBox),
            _ => (null, Kind.Text)
        };
        if (name is null) return null;

        // A list's border is inside the button that fills it.
        Control? holder = box is ComboBox ? box.Template?.FindName("ToggleButton", box) as Control : box;
        return holder?.Template?.FindName(name, holder) is Border border ? (border, kind) : null;
    }

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
