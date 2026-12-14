using System.Windows;
using System.Windows.Controls;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Search above Help's topic list: only the topics with every word stay, the rest of the text is hidden, and the
// lines with a word are highlighted. The window is never shown or closed, so no prompt can wait on a test.
[Collection(WpfCollection.Name)]
public sealed class HelpSearchTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private HelpWindow OpenHelp()
    {
        DropFileForNewTaskTests.EnsureAppResources();
        return new HelpWindow(new MainViewModel(new DatabaseService(_temp.File("board.db"))));
    }

    private static List<BulletItem> Bullets(HelpWindow help) => help.ContentPanel.Children.OfType<BulletItem>().ToList();

    [Fact]
    public void Words_MatchInAnyOrder_AndAnyCapitals()
    {
        var words = HelpWindow.SearchWords("  LICENCE   one ");
        Assert.Equal(["LICENCE", "one"], words);
        Assert.True(HelpWindow.HasAllWords("One licence covers one person", words));
        Assert.False(HelpWindow.HasAllWords("The licence is in About", words));
        Assert.Empty(HelpWindow.SearchWords("   "));
    }

    [Fact]
    public void EveryTopic_HasItsOwnStretchOfText() => wpf.Run(() =>
    {
        var help = OpenHelp();
        Assert.Equal(help.TopicTitles.Count, help.SectionCount);
        Assert.Equal(help.TopicTitles, help.ShownTopicTitles);
    });

    [Fact]
    public void Searching_KeepsOnlyTheTopicsWithEveryWord_AndHighlightsTheirLines() => wpf.Run(() =>
    {
        var help = OpenHelp();
        var updatesHeading = help.ContentPanel.Children.OfType<TextBlock>().Single(t => t.Text == "Updates");

        help.SearchBox.Text = "licence person";

        Assert.Equal(["Privacy, licence and support"], help.ShownTopicTitles);
        Assert.Equal(Visibility.Collapsed, updatesHeading.Visibility);
        Assert.Equal("1 topic found.", help.SearchCountText.Text);
        var licenceLine = Bullets(help).Single(b => b.Text.StartsWith("One licence covers one person"));
        Assert.Equal(Visibility.Visible, licenceLine.Visibility);
        Assert.True(HelpWindow.IsMarked(licenceLine));
        Assert.False(HelpWindow.IsMarked(Bullets(help).Single(b => b.Text.StartsWith("For general questions"))));

        help.SearchBox.Text = "";

        Assert.Equal(help.TopicTitles, help.ShownTopicTitles);
        Assert.Equal(Visibility.Visible, updatesHeading.Visibility);
        Assert.False(HelpWindow.IsMarked(licenceLine));
        Assert.Equal(Visibility.Collapsed, help.SearchCountText.Visibility);
    });

    [Fact]
    public void ASearchWithNoMatch_SaysSo_AndOpeningATopicClearsIt() => wpf.Run(() =>
    {
        var help = OpenHelp();

        help.SearchBox.Text = "zzqx";
        Assert.Empty(help.ShownTopicTitles);
        Assert.Equal("No topic has those words.", help.SearchCountText.Text);
        Assert.All(help.ContentPanel.Children.OfType<UIElement>(), e => Assert.Equal(Visibility.Collapsed, e.Visibility));

        HelpWindow.Open(new MainViewModel(new DatabaseService(_temp.File("other.db"))), "HelpSection_Settings");
        try
        {
            var shared = HelpWindow.Current!;
            shared.SearchBox.Text = "zzqx";
            HelpWindow.Open(new MainViewModel(new DatabaseService(_temp.File("other.db"))), "HelpSection_Settings");
            Assert.Equal("", shared.SearchBox.Text);
            Assert.Equal(shared.TopicTitles, shared.ShownTopicTitles);
        }
        finally
        {
            HelpWindow.CloseOpen();
        }
    });
}
