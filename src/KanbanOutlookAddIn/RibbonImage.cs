using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace KanbanOutlookAddIn;

// The button's picture: a small board, drawn in code (three columns of cards on a blue square) so there is no image file to
// ship or lose. Outlook wants an IPictureDisp; the HBITMAP is made with a transparent background so the corners stay clear.
internal static class RibbonImage
{
    public static object? Create(int size)
    {
        using (var bitmap = Draw(size))
        {
            var description = new PictureDescription
            {
                Size = Marshal.SizeOf(typeof(PictureDescription)),
                Type = 1, // PICTYPE_BITMAP
                Bitmap = bitmap.GetHbitmap(Color.FromArgb(0)),
            };
            var iid = new Guid("00020400-0000-0000-C000-000000000046"); // IDispatch
            return OleCreatePictureIndirect(ref description, ref iid, true); // the picture owns the HBITMAP from here
        }
    }

    private static Bitmap Draw(int size)
    {
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var unit = size / 32f;
            using (var back = new SolidBrush(Color.FromArgb(47, 111, 222)))
            using (var path = Rounded(0.5f * unit, 0.5f * unit, size - unit, size - unit, 6 * unit))
            {
                g.FillPath(back, path);
            }

            // Three columns, each with its own number of cards.
            var cards = new[] { 3, 2, 1 };
            var columnWidth = 6.5f * unit;
            var gap = 1.8f * unit;
            var left = (size - (3 * columnWidth + 2 * gap)) / 2f;
            using (var card = new SolidBrush(Color.White))
            {
                for (var column = 0; column < 3; column++)
                {
                    for (var row = 0; row < cards[column]; row++)
                    {
                        var top = 6.5f * unit + row * 7.5f * unit;
                        using (var path = Rounded(left + column * (columnWidth + gap), top, columnWidth, 5.5f * unit, 1.5f * unit))
                        {
                            g.FillPath(card, path);
                        }
                    }
                }
            }
        }
        return bitmap;
    }

    private static GraphicsPath Rounded(float x, float y, float width, float height, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + width - d, y, d, d, 270, 90);
        path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
        path.AddArc(x, y + height - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // PICTDESC for a bitmap.
    [StructLayout(LayoutKind.Sequential)]
    private struct PictureDescription
    {
        public int Size;
        public int Type;
        public IntPtr Bitmap;
        public IntPtr Palette;
    }

    [DllImport("oleaut32.dll", PreserveSig = false)]
    [return: MarshalAs(UnmanagedType.IDispatch)]
    private static extern object OleCreatePictureIndirect(ref PictureDescription description, ref Guid iid, [MarshalAs(UnmanagedType.Bool)] bool own);
}
