using System.Security;

namespace KanbanOutlookAddIn;

// The button's places in classic Outlook: the Home tab of the mail view, the right-click menu on one email and on several,
// and the ribbon of an email opened in its own window. Outlook asks for each ribbon by its id and takes null for the rest.
internal static class RibbonXml
{
    private const string Namespace = "http://schemas.microsoft.com/office/2009/07/customui";

    private const string Tip = "Starts a new Kanban task from the selected email. The email is attached to the task and the task is named after its subject. Nothing is sent anywhere. Hold Ctrl and click to start the task in Waiting.";

    public static string? For(string? ribbonId)
    {
        switch (ribbonId)
        {
            case "Microsoft.Outlook.Explorer":
                return Wrap(
                    Ribbon("TabMail", "KanbanHomeButton") +
                    "<contextMenus>" +
                    "<contextMenu idMso=\"ContextMenuMailItem\">" + Button("KanbanMenuMail", large: false) + "</contextMenu>" +
                    "<contextMenu idMso=\"ContextMenuMultipleItems\">" + Button("KanbanMenuMultiple", large: false) + "</contextMenu>" +
                    "</contextMenus>");

            case "Microsoft.Outlook.Mail.Read":
                return Wrap(Ribbon("TabReadMessage", "KanbanReadButton"));

            default:
                return null;
        }
    }

    private static string Wrap(string inside) => "<customUI xmlns=\"" + Namespace + "\">" + inside + "</customUI>";

    private static string Ribbon(string tab, string buttonId) =>
        "<ribbon><tabs><tab idMso=\"" + tab + "\"><group id=\"" + buttonId + "Group\" label=\"" + SecurityElement.Escape(Identity.GroupLabel) + "\">" +
        Button(buttonId, large: true) + "</group></tab></tabs></ribbon>";

    // GetImage draws the picture (RibbonImage); the size comes from "Menu" in the id.
    private static string Button(string id, bool large) =>
        "<button id=\"" + id + "\" label=\"" + SecurityElement.Escape(Identity.ButtonLabel) + "\"" + (large ? " size=\"large\"" : string.Empty) +
        " getImage=\"GetImage\" onAction=\"OnAddToKanban\" screentip=\"" + SecurityElement.Escape(Identity.ButtonLabel) + "\" supertip=\"" + SecurityElement.Escape(Tip) + "\"/>";
}
