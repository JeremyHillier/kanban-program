using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KanbanApp.Services;

// The standard Windows colour picker (comdlg32 ChooseColor), for a colour outside the fixed set: a column's colour in
// Settings. The custom colours the user mixes there are kept while the app runs.
public static class ColourPicker
{
    private static readonly int[] CustomColours = Enumerable.Repeat(0xFFFFFF, 16).ToArray();

    // The colour picked, as 0xRRGGBB, or null when the user cancelled.
    public static uint? Pick(Window owner, uint? start)
    {
        var custom = Marshal.AllocCoTaskMem(CustomColours.Length * sizeof(int));
        try
        {
            Marshal.Copy(CustomColours, 0, custom, CustomColours.Length);
            var info = new ChooseColorInfo
            {
                StructSize = Marshal.SizeOf<ChooseColorInfo>(),
                Owner = new WindowInteropHelper(owner).Handle,
                Rgb = start is { } rgb ? ToColorRef(rgb) : 0,
                CustomColors = custom,
                Flags = RgbInit | FullOpen | AnyColor
            };
            if (!ChooseColorW(ref info)) return null;
            Marshal.Copy(custom, CustomColours, 0, CustomColours.Length);
            return FromColorRef(info.Rgb);
        }
        finally
        {
            Marshal.FreeCoTaskMem(custom);
        }
    }

    // Windows keeps a colour as 0x00BBGGRR; the app as 0xRRGGBB.
    internal static int ToColorRef(uint rgb) => (int)(((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF));

    internal static uint FromColorRef(int colorRef) => (uint)(((colorRef & 0xFF) << 16) | (colorRef & 0xFF00) | ((colorRef >> 16) & 0xFF));

    private const int RgbInit = 0x1, FullOpen = 0x2, AnyColor = 0x100;

    [StructLayout(LayoutKind.Sequential)]
    private struct ChooseColorInfo
    {
        public int StructSize;
        public IntPtr Owner;
        public IntPtr Instance;
        public int Rgb;
        public IntPtr CustomColors;
        public int Flags;
        public IntPtr CustData;
        public IntPtr Hook;
        public IntPtr TemplateName;
    }

    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChooseColorW(ref ChooseColorInfo info);
}
