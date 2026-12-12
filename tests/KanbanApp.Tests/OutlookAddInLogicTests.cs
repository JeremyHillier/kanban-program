using System.IO;
using KanbanApp.Services;
using KanbanOutlookAddIn;

namespace KanbanApp.Tests;

// The Add to Kanban button's rules that need no Outlook (src/KanbanOutlookAddIn/AddInLogic.cs, compiled into these tests).
// Outlook itself cannot be driven from a test: the button is tried by hand.
public sealed class OutlookAddInLogicTests
{
    [Theory]
    [InlineData("Quote for the deck", "Quote for the deck")]
    [InlineData("RE: Quote: v2 / final?", "RE_ Quote_ v2 _ final_")]
    [InlineData("  lots   of    space  ", "lots of space")]
    [InlineData("Tabs\tand\r\nlines", "Tabs and lines")]
    [InlineData("Ends with dots...", "Ends with dots")]
    [InlineData("...", "Email")]
    [InlineData("", "Email")]
    [InlineData(null, "Email")]
    [InlineData("CON", "_CON")]
    [InlineData("nul.report", "_nul.report")]
    [InlineData("COM1", "_COM1")]
    [InlineData("COM10", "COM10")]
    [InlineData("Console", "Console")]
    public void ASubject_BecomesASafeFileName(string? subject, string expected)
    {
        Assert.Equal(expected, AddInLogic.SafeFileName(subject, 80));
    }

    [Fact]
    public void ALongSubject_IsCut_WithoutATrailingSpaceOrHalfAnEmoji()
    {
        Assert.Equal("aaaa bbbb", AddInLogic.SafeFileName("aaaa bbbb cccc", 9 + 1)); // cut after "b ", then the space goes
        Assert.Equal("aaaa", AddInLogic.SafeFileName("aaaa bbbb", 5));
        Assert.Equal("ab", AddInLogic.SafeFileName("ab\U0001F600cd", 3)); // the emoji is two characters, so it is dropped whole
    }

    [Fact]
    public void TwoEmailsWithTheSameSubject_GetDifferentNames()
    {
        var used = new HashSet<string>();
        string Next()
        {
            var name = AddInLogic.UniqueFileName("Quote", ".msg", used.Contains);
            used.Add(name);
            return name;
        }

        Assert.Equal(["Quote.msg", "Quote (2).msg", "Quote (3).msg"], new[] { Next(), Next(), Next() });
    }

    [Fact]
    public void TheNameLeavesRoomInTheFolderPath()
    {
        var folder = @"C:\Users\someone\AppData\Local\Temp\Kanban Task Board (Test) Outlook\20261206-091533-ab12cd";
        var room = AddInLogic.MaxNameLength(folder);

        Assert.InRange(room, 16, 80);
        Assert.True(folder.Length + 1 + room + 4 + 5 <= 260);
        Assert.Equal(16, AddInLogic.MaxNameLength(new string('x', 400)));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\Kanban Task Board\\KanbanApp.exe\" \"%1\"", "C:\\Program Files\\Kanban Task Board\\KanbanApp.exe")]
    [InlineData("\"C:\\Apps\\KanbanApp.exe\"", "C:\\Apps\\KanbanApp.exe")]
    [InlineData("C:\\Apps\\KanbanApp.exe %1", "C:\\Apps\\KanbanApp.exe")]
    [InlineData("C:\\Program Files\\Kanban Task Board\\KanbanApp.exe \"%1\"", "C:\\Program Files\\Kanban Task Board\\KanbanApp.exe")]
    [InlineData("  \"C:\\X\\KanbanApp.EXE\" \"%1\"  ", "C:\\X\\KanbanApp.EXE")]
    [InlineData("\"C:\\Apps\\KanbanApp.exe", null)]
    [InlineData("\"C:\\Apps\\readme.txt\" \"%1\"", null)]
    [InlineData("notepad", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void TheProgram_IsFoundInTheLinkCommand(string? command, string? expected)
    {
        Assert.Equal(expected, AddInLogic.ExePathFromCommand(command));
    }

    // The real command the app registers (TaskLinks.CommandFor) is read back to its exe path.
    [Fact]
    public void TheAppsOwnLinkCommand_IsReadBack()
    {
        Assert.Equal(@"C:\Program Files\Kanban Task Board\KanbanApp.exe",
            AddInLogic.ExePathFromCommand(TaskLinks.CommandFor(@"C:\Program Files\Kanban Task Board\KanbanApp.exe")));
    }

    [Theory]
    [InlineData(43, true)]  // email
    [InlineData(53, true)]  // meeting request
    [InlineData(54, true)]  // meeting cancellation
    [InlineData(55, true)]  // meeting responses
    [InlineData(56, true)]
    [InlineData(57, true)]
    [InlineData(26, true)]  // appointment
    [InlineData(40, false)] // contact
    [InlineData(48, false)] // task
    [InlineData(46, false)] // report
    [InlineData(2, false)]  // a folder
    [InlineData(0, false)]
    public void OnlyMail_MeetingRequests_AndAppointments_AreTaken(int outlookClass, bool taken)
    {
        Assert.Equal(taken, AddInLogic.IsAcceptedItemClass(outlookClass));
    }

    [Fact]
    public void EveryEmailGoesOnOneCommandLine_EachQuoted()
    {
        Assert.Equal("--add-task-from \"C:\\T\\a b\\One.msg\" --add-task-from \"C:\\T\\a b\\Two.msg\"",
            AddInLogic.BuildArguments([@"C:\T\a b\One.msg", @"C:\T\a b\Two.msg"]));
    }

    [Fact]
    public void ABatchFolder_IsOlderThanADayBeforeItIsTidiedAway()
    {
        var now = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);

        Assert.False(AddInLogic.IsStale(now.AddHours(-23), now));
        Assert.True(AddInLogic.IsStale(now.AddHours(-25), now));
        Assert.Equal("20261206-091533-ab12cd", AddInLogic.BatchFolderName(new DateTime(2026, 12, 6, 9, 15, 33), "ab12cd"));
    }

    [Fact]
    public void TheRibbonXml_IsWellFormed_ForTheTwoRibbonsAndNothingElse()
    {
        foreach (var ribbon in new[] { "Microsoft.Outlook.Explorer", "Microsoft.Outlook.Mail.Read" })
        {
            var document = System.Xml.Linq.XDocument.Parse(RibbonXml.For(ribbon)!);
            var buttons = document.Descendants().Where(e => e.Name.LocalName == "button").ToList();

            Assert.NotEmpty(buttons);
            Assert.All(buttons, b =>
            {
                Assert.Equal("OnAddToKanban", (string?)b.Attribute("onAction"));
                Assert.Equal("GetImage", (string?)b.Attribute("getImage"));
                Assert.Equal(Identity.ButtonLabel, (string?)b.Attribute("label"));
            });
            Assert.Equal(buttons.Count, buttons.Select(b => (string?)b.Attribute("id")).Distinct().Count());
        }

        var explorer = RibbonXml.For("Microsoft.Outlook.Explorer")!;
        Assert.Contains("idMso=\"TabMail\"", explorer);
        Assert.Contains("idMso=\"ContextMenuMailItem\"", explorer);
        Assert.Contains("idMso=\"ContextMenuMultipleItems\"", explorer);
        Assert.Contains("idMso=\"TabReadMessage\"", RibbonXml.For("Microsoft.Outlook.Mail.Read")!);
        Assert.Null(RibbonXml.For("Microsoft.Outlook.Mail.Compose"));
        Assert.Null(RibbonXml.For(null));
    }

    // Setup registers the add-in by these names; if the add-in's own copy of them drifted, Outlook would load nothing.
    [Fact]
    public void SetupRegistersTheNamesTheAddInIsBuiltWith()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        var setup = File.ReadAllText(Path.Combine(dir!.FullName, "installer", "KanbanTaskBoard.iss"));

        // These tests are built without the Test channel, so they hold the Production names.
        Assert.Contains($"#define AddInClsid \"{Identity.Clsid}\"", setup);
        Assert.Contains($"#define AddInProgId \"{Identity.ProgId}\"", setup);
        Assert.Contains($"#define AddInLabel \"{Identity.ButtonLabel}\"", setup);
        Assert.Contains("#define AddInClass \"KanbanOutlookAddIn.Connect\"", setup);
        Assert.Contains(@"Root: HKCU; Subkey: ""Software\{#MyAppName}""; Flags: uninsdeletekey dontcreatekey", setup); // the app's copy of its button choices
    }

    // Setup's Outlook box is an ordinary check box on a page of its own, ticked every time Setup runs, and every add-in entry
    // follows it. Not Inno Setup's [Tasks] list: its check box was clipped at 150% display scaling, and checkedonce kept an
    // unticked box unticked in every later Setup.
    [Fact]
    public void SetupsOutlookBox_IsTickedEveryRun_AndEveryAddInEntryFollowsIt()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        var setup = File.ReadAllLines(Path.Combine(dir!.FullName, "installer", "KanbanTaskBoard.iss"));

        Assert.DoesNotContain(setup, line => line.Trim() == "[Tasks]" || line.Contains("checkedonce") || line.Contains("WizardIsTaskSelected"));
        Assert.Contains(setup, line => line.Trim() == "OutlookCheck.Checked := True;");
        var addInEntries = setup.Where(line => !line.TrimStart().StartsWith(';')
            && (line.Contains("{#AddInClsid}") || line.Contains("{#AddInProgId}") || line.Contains("{#AddInAssembly}.dll"))
            && (line.StartsWith("Root:") || line.StartsWith("Source:"))).ToList();
        Assert.True(addInEntries.Count >= 20, $"{addInEntries.Count} add-in entries");
        Assert.All(addInEntries, line => Assert.Contains("Check: WantOutlookButton", line));
    }

    // The add-in and the app each spell these out, since they cannot share code across .NET Framework and .NET 10.
    [Fact]
    public void ACtrlClick_PutsTheWaitingMarkFirst_AndTheTooltipSaysSo()
    {
        Assert.Equal(@"--waiting --add-task-from ""C:\T\One.msg""", AddInLogic.BuildArguments([@"C:\T\One.msg"], waiting: true));
        Assert.Contains("Hold Ctrl and click", RibbonXml.For("Microsoft.Outlook.Explorer"));
        Assert.Contains("Hold Ctrl and click", RibbonXml.For("Microsoft.Outlook.Mail.Read"));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(null, false)]
    [InlineData("1", false)]
    public void MarkingRead_IsOnOnlyForANonZeroNumber(object? value, bool on)
    {
        Assert.Equal(on, AddInLogic.IsOn(value));
    }

    [Theory]
    [InlineData(43, true)]  // email
    [InlineData(53, true)]  // meeting request
    [InlineData(57, true)]  // meeting cancellation
    [InlineData(26, false)] // appointment: no read state
    public void OnlyEmailsAndMeetingRequests_AreMarkedRead(int outlookClass, bool marked)
    {
        Assert.Equal(marked, AddInLogic.HasReadState(outlookClass));
    }

    [Fact]
    public void TheAddInAndTheApp_AgreeOnTheNamesTheyShare()
    {
        Assert.Equal(AddInLogic.HandOverFolderName(AppChannel.IsTest), Path.GetFileName(AddTaskRequest.HandOverFolder));
        Assert.Equal(AddInLogic.LinkSchemeFor(AppChannel.IsTest), TaskLinks.Scheme);
        Assert.Equal(AddInLogic.AddTaskArgument, AddTaskRequest.Argument);
        Assert.Equal(AddInLogic.WaitingArgument, AddTaskRequest.WaitingArgument);
        Assert.Equal(AddInLogic.SettingsKeyFor(AppChannel.IsTest), OutlookButtonSettings.KeyPath);
        Assert.Equal(AddInLogic.MarkEmailsReadValue, OutlookButtonSettings.ValueName);
    }
}
