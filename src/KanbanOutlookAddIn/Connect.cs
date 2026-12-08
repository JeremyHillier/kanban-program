using System;
using System.Runtime.InteropServices;

[assembly: ComVisible(false)]

namespace KanbanOutlookAddIn;

// The add-in Outlook loads. Outlook creates it from its registration (installer\KanbanTaskBoard.iss writes that), hands it
// Outlook's application object, and asks it for the ribbon XML. Starting costs nothing: Outlook switches off add-ins that
// slow its start or throw, so OnConnection only keeps the application object, and every callback catches everything.
[ComVisible(true)]
[Guid(Identity.Clsid)]
[ProgId(Identity.ProgId)]
[ClassInterface(ClassInterfaceType.AutoDispatch)] // the ribbon finds OnAddToKanban and GetImage by name, through IDispatch
public sealed class Connect : IDTExtensibility2, IRibbonExtensibility
{
    private object? _application;

    private const int VkControl = 0x11;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);

    void IDTExtensibility2.OnConnection(object application, ext_ConnectMode connectMode, object addInInst, ref Array custom) => _application = application;

    void IDTExtensibility2.OnDisconnection(ext_DisconnectMode removeMode, ref Array custom) => _application = null;

    void IDTExtensibility2.OnAddInsUpdate(ref Array custom)
    {
    }

    void IDTExtensibility2.OnStartupComplete(ref Array custom)
    {
    }

    void IDTExtensibility2.OnBeginShutdown(ref Array custom)
    {
    }

    string? IRibbonExtensibility.GetCustomUI(string ribbonId)
    {
        try
        {
            return RibbonXml.For(ribbonId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // The button, wherever it was clicked.
    public void OnAddToKanban(object control)
    {
        // Office passes no modifier keys to a ribbon callback, but this call comes straight from the click, so the key is
        // still down: Ctrl+click starts the task in the Waiting column.
        var waiting = (GetKeyState(VkControl) & 0x8000) != 0;
        try
        {
            object? context = null;
            try
            {
                context = ((dynamic)control).Context;
            }
            catch (Exception)
            {
                // The active window is used instead.
            }
            AddToKanban.Run(context, _application, waiting);
        }
        catch (Exception ex)
        {
            Messages.Tell("Add to Kanban could not finish.\n\n" + ex.Message);
        }
    }

    // The button's picture: small in the menus, large on the ribbon.
    public object? GetImage(object control)
    {
        try
        {
            var id = (string)((dynamic)control).Id;
            return RibbonImage.Create(id.IndexOf("Menu", StringComparison.Ordinal) >= 0 ? 16 : 32);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
