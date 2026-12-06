using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KanbanOutlookAddIn;

// The plain messages the button shows. A click that cannot do its job says why in words; it never throws into Outlook.
internal static class Messages
{
    public static void Tell(string text)
    {
        try
        {
            MessageBox.Show(new Owner(GetForegroundWindow()), text, Identity.ButtonLabel, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception)
        {
            // Nothing more can be done, and nothing must reach Outlook.
        }
    }

    // Outlook's own window in front, so the message is not left behind it.
    private sealed class Owner : IWin32Window
    {
        public Owner(IntPtr handle) => Handle = handle;
        public IntPtr Handle { get; }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}
