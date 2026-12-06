using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace KanbanApp.Views;

public enum ButtonGlyphShape { None, Plus, Minus, Cross, Tick }

// The +, -, x and tick on small buttons, drawn as lines rather than typed as characters. A font puts those
// characters on its maths line, which is below the middle of the line, so on a 20-pixel button they sat one
// to six pixels low. Drawn, they sit exactly in the middle at any size.
//
// A button sets views:ButtonGlyph.Shape="Plus" (or ButtonGlyph.SetShape in code) instead of a typed character. The
// mark takes the button's own Foreground, FontSize and FontWeight, so themes, button colours, disabled buttons
// and bold buttons work as they did with the character.
public static class ButtonGlyph
{
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.RegisterAttached(
        "Shape", typeof(ButtonGlyphShape), typeof(ButtonGlyph), new PropertyMetadata(ButtonGlyphShape.None, OnShapeChanged));

    public static ButtonGlyphShape GetShape(DependencyObject element) => (ButtonGlyphShape)element.GetValue(ShapeProperty);

    public static void SetShape(DependencyObject element, ButtonGlyphShape value) => element.SetValue(ShapeProperty, value);

    private static void OnShapeChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not ContentControl button) return;

        var shape = (ButtonGlyphShape)e.NewValue;
        button.Content = shape == ButtonGlyphShape.None ? null : new GlyphMark { Shape = shape };

        // A screen reader used to read the character out; now the button needs a name of its own. One set
        // explicitly (here or later in XAML) wins, and the tooltip is still read as its help text.
        if (shape != ButtonGlyphShape.None && string.IsNullOrEmpty(AutomationProperties.GetName(button)))
            AutomationProperties.SetName(button, NameOf(shape));
    }

    internal static string NameOf(ButtonGlyphShape shape) => shape switch
    {
        ButtonGlyphShape.Plus => "Add",
        ButtonGlyphShape.Minus => "Clear",
        ButtonGlyphShape.Cross => "Remove",
        ButtonGlyphShape.Tick => "Done",
        _ => string.Empty
    };
}

// The drawn mark itself. Its size comes from the inherited font size, so it is as big as the character was.
public sealed class GlyphMark : FrameworkElement
{
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape), typeof(ButtonGlyphShape), typeof(GlyphMark),
        new FrameworkPropertyMetadata(ButtonGlyphShape.None, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(GlyphMark),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontSize, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(GlyphMark),
        new FrameworkPropertyMetadata(FontWeights.Normal, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(GlyphMark),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public ButtonGlyphShape Shape
    {
        get => (ButtonGlyphShape)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public double FontSize => (double)GetValue(FontSizeProperty);

    public FontWeight FontWeight => (FontWeight)GetValue(FontWeightProperty);

    public Brush Foreground => (Brush)GetValue(ForegroundProperty);

    // Line weight: about what the font's own strokes were, to the nearest half pixel.
    internal double StrokeThickness
    {
        get
        {
            var weight = FontWeight.ToOpenTypeWeight() >= 600 ? 0.15 : 0.11;
            return Math.Max(1, Math.Round(FontSize * weight * 2) / 2);
        }
    }

    // The box the mark is drawn in. Plus, minus and cross get an even size, so on the app's even-sized buttons they centre on a whole pixel.
    internal Size MarkSize => Shape switch
    {
        ButtonGlyphShape.Plus or ButtonGlyphShape.Minus => Square(Math.Max(4, Math.Round(FontSize * 0.67 / 2) * 2)),
        ButtonGlyphShape.Cross => Square(Math.Max(4, Math.Round(FontSize * 0.6 / 2) * 2)),
        ButtonGlyphShape.Tick => new Size(Math.Max(6, Math.Round(FontSize * 0.8)), Math.Max(4, Math.Round(FontSize * 0.58))),
        _ => new Size(0, 0)
    };

    private static Size Square(double side) => new(side, side);

    protected override Size MeasureOverride(Size availableSize) => MarkSize;

    protected override void OnRender(DrawingContext dc)
    {
        if (Shape == ButtonGlyphShape.None) return;

        var t = StrokeThickness;
        var pen = new Pen(Foreground, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var (w, h) = (RenderSize.Width, RenderSize.Height);
        var i = t / 2; // round line ends reach exactly to the edge of the box
        var (cx, cy) = (w / 2, h / 2);

        switch (Shape)
        {
            case ButtonGlyphShape.Plus:
                dc.PushGuidelineSet(new GuidelineSet([cx - i, cx + i], [cy - i, cy + i]));
                dc.DrawLine(pen, new Point(i, cy), new Point(w - i, cy));
                dc.DrawLine(pen, new Point(cx, i), new Point(cx, h - i));
                dc.Pop();
                break;
            case ButtonGlyphShape.Minus:
                dc.PushGuidelineSet(new GuidelineSet([], [cy - i, cy + i]));
                dc.DrawLine(pen, new Point(i, cy), new Point(w - i, cy));
                dc.Pop();
                break;
            case ButtonGlyphShape.Cross:
                dc.DrawLine(pen, new Point(i, i), new Point(w - i, h - i));
                dc.DrawLine(pen, new Point(w - i, i), new Point(i, h - i));
                break;
            case ButtonGlyphShape.Tick:
                var tick = new StreamGeometry();
                using (var g = tick.Open())
                {
                    g.BeginFigure(new Point(i, h * 0.52), false, false);
                    g.LineTo(new Point(w * 0.37, h - i), true, false);
                    g.LineTo(new Point(w - i, i), true, false);
                }
                tick.Freeze();
                dc.DrawGeometry(null, pen, tick);
                break;
        }
    }
}
