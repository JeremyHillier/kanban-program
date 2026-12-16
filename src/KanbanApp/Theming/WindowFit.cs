using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace KanbanApp.Theming;

// Keeps every window inside the screen it is on, so its buttons can never be pushed off the bottom
// (a small laptop screen, a large font size, or a window that was laid out on a bigger monitor).
//
// Done once as a class handler, like DialogCopyright, so every window gets it, including any added
// later: on Loaded the window's MaxHeight and MaxWidth are capped at the working area of its own
// monitor (in WPF units, so a 150% display is handled), and a window that already runs past the
// edge is moved back in. A window whose content is taller than that must put the content in a
// ScrollViewer with its buttons outside it - WindowLayoutTests checks the XAML for that.
//
// The cap follows the window: dragged (or sent with Win+Shift+arrow) to another monitor, it takes that monitor's
// size, so a window opened on a small screen can fill a bigger one. The same when the screens themselves change.
public static class WindowFit
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window) return;
        Fit(window);
        Follow(window);
    }

    // Something in the window that is sized from the screen too (the task window's scrolling form): run with the work
    // area each time the cap is set.
    private static readonly DependencyProperty OnCappedProperty = DependencyProperty.RegisterAttached(
        "OnCapped", typeof(Action<Rect>), typeof(WindowFit), new PropertyMetadata(null));

    public static void WhenCapped(Window window, Action<Rect> action) => window.SetValue(OnCappedProperty, action);

    private static readonly DependencyProperty IsFollowedProperty = DependencyProperty.RegisterAttached(
        "IsFollowed", typeof(bool), typeof(WindowFit), new PropertyMetadata(false));

    private static void Follow(Window window)
    {
        if (window.GetValue(IsFollowedProperty) is true || PresentationSource.FromVisual(window) is not HwndSource source) return;
        window.SetValue(IsFollowedProperty, true);

        var monitor = NativeMethods.MonitorFromWindow(source.Handle, NativeMethods.MonitorDefaultToNearest);
        var dragging = false;
        source.AddHook(Hook);

        IntPtr Hook(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch (message)
            {
                case NativeMethods.WmEnterSizeMove:
                    dragging = true;
                    break;
                case NativeMethods.WmExitSizeMove:
                    dragging = false;
                    Cap(window);
                    break;
                case NativeMethods.WmWindowPosChanged:
                    var now = NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
                    if (now == monitor) break;
                    monitor = now;
                    // In mid-drag the cap only grows: shrinking the window under the pointer would fight the drag.
                    // Letting go sets it exactly. Later, not here: Windows is still moving the window.
                    var loosen = dragging;
                    window.Dispatcher.BeginInvoke(() => Cap(window, growOnly: loosen && dragging));
                    break;
                case NativeMethods.WmDisplayChange: // a monitor plugged in or out, or its resolution changed
                case NativeMethods.WmDpiChanged:
                    window.Dispatcher.BeginInvoke(() => Cap(window, growOnly: dragging));
                    break;
            }
            return IntPtr.Zero;
        }
    }

    // The size limit alone, from the monitor the window is on now; where the window sits is left to the user.
    internal static void Cap(Window window, bool growOnly = false)
    {
        var area = WorkAreaOf(window);
        if (area.Width <= 0 || area.Height <= 0) return;

        var height = Math.Max(window.MinHeight, area.Height);
        var width = Math.Max(window.MinWidth, area.Width);
        window.MaxHeight = growOnly ? Math.Max(window.MaxHeight, height) : height;
        window.MaxWidth = growOnly ? Math.Max(window.MaxWidth, width) : width;
        (window.GetValue(OnCappedProperty) as Action<Rect>)?.Invoke(area);
    }

    // The window's own monitor rather than the primary one, and its work area rather than the
    // whole screen, so the taskbar never hides the bottom of a window.
    public static void Fit(Window window)
    {
        if (window.WindowState == WindowState.Maximized) return;

        var area = WorkAreaOf(window);
        if (area.Width <= 0 || area.Height <= 0) return;

        Cap(window);

        // Only once the window has a size: a SizeToContent window is measured before Loaded, so
        // ActualHeight is real here.
        var height = double.IsNaN(window.ActualHeight) ? 0 : window.ActualHeight;
        var width = double.IsNaN(window.ActualWidth) ? 0 : window.ActualWidth;
        if (height <= 0 || width <= 0) return;

        var left = window.Left;
        var top = window.Top;
        if (top + height > area.Bottom) top = area.Bottom - height;
        if (left + width > area.Right) left = area.Right - width;
        if (top < area.Top) top = area.Top;
        if (left < area.Left) left = area.Left;
        if (Math.Abs(top - window.Top) > 0.5) window.Top = top;
        if (Math.Abs(left - window.Left) > 0.5) window.Left = left;
    }

    // In WPF units. Falls back to the primary screen's work area when the window has no handle yet.
    internal static Rect WorkAreaOf(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero)
            {
                var monitor = NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
                var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
                if (monitor != IntPtr.Zero && NativeMethods.GetMonitorInfo(monitor, ref info))
                {
                    var work = info.Work;
                    var pixels = new Rect(work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top);
                    var source = PresentationSource.FromVisual(window);
                    if (source?.CompositionTarget is { } target)
                    {
                        return Rect.Transform(pixels, target.TransformFromDevice);
                    }
                    return pixels;
                }
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Not Windows as expected; use what WPF knows.
        }

        return SystemParameters.WorkArea;
    }

    private static class NativeMethods
    {
        public const uint MonitorDefaultToNearest = 2;

        public const int WmWindowPosChanged = 0x0047;
        public const int WmDisplayChange = 0x007E;
        public const int WmEnterSizeMove = 0x0231;
        public const int WmExitSizeMove = 0x0232;
        public const int WmDpiChanged = 0x02E0;

        [StructLayout(LayoutKind.Sequential)]
        public struct RectStruct { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MonitorInfo
        {
            public int Size;
            public RectStruct Monitor;
            public RectStruct Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
