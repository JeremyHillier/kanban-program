namespace KanbanOutlookAddIn;

// What tells this build's add-in from the other build's. The Test and Production builds can be installed side by side,
// and Outlook then sees two add-ins. installer\KanbanTaskBoard.iss registers the same values.
internal static class Identity
{
#if TEST_CHANNEL
    public const bool IsTest = true;
    public const string Clsid = "fc90a372-1410-428c-b460-df6dca442d91";
    public const string ProgId = "KanbanTaskBoard.OutlookAddIn.Test";
    public const string ButtonLabel = "Add to Kanban (Test)";
    public const string GroupLabel = "Kanban (Test)";
#else
    public const bool IsTest = false;
    public const string Clsid = "d72d3d5a-767f-4a8f-9449-9db338e22662";
    public const string ProgId = "KanbanTaskBoard.OutlookAddIn";
    public const string ButtonLabel = "Add to Kanban";
    public const string GroupLabel = "Kanban";
#endif
}
