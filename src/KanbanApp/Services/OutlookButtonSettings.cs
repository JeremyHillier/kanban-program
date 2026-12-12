using Microsoft.Win32;

namespace KanbanApp.Services;

// Choices for the Add to Kanban button in classic Outlook that the add-in reads at each click. The add-in cannot read
// the task file, so the app copies them into the user's registry, under this build's own key, when the board opens and
// whenever they change. The add-in reads the same key (AddInLogic.SettingsKeyFor); a test keeps the two in step.
public static class OutlookButtonSettings
{
    public const string ValueName = "MarkEmailsRead";

    public static string KeyPath => $@"Software\{AppChannel.DisplayName}\Outlook";

    // Swapped by the tests (NoRegistryWrites), which must never touch the real registry.
    internal static Action<bool> WriteMarkEmailsRead = value =>
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(ValueName, value ? 1 : 0, RegistryValueKind.DWord);
    };

    // Never throws: if it cannot be written, the button simply leaves the emails as they are.
    public static void SetMarkEmailsRead(bool value)
    {
        try
        {
            WriteMarkEmailsRead(value);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
        }
    }
}
