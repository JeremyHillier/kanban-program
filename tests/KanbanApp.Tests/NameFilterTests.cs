using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// The Who and Goal list rules and the right-click exclusions, shared by the board's filter and the reports.
public sealed class NameFilterTests
{
    private static readonly PersonViewModel Sam = new(new Person { Id = 1, Name = "Sam" });
    private static readonly PersonViewModel Pat = new(new Person { Id = 2, Name = "Pat" });

    private static CardViewModel Card(PersonViewModel[]? people = null, int? goalId = null, string goalName = "", string project = "Website", string priority = "Normal")
    {
        var card = new CardViewModel(new CardItem { Title = "T", Priority = priority, GoalId = goalId }) { ProjectName = project, GoalName = goalName };
        if (people is not null) card.People = people;
        return card;
    }

    [Fact]
    public void ASharedTask_MatchesWhenAnyOneOfItsPeopleIsListed_AndNobodyMatchesUnassigned()
    {
        Assert.True(NameFilter.PeopleMatch(Card([Sam, Pat]), ["Pat"]));
        Assert.False(NameFilter.PeopleMatch(Card([Sam, Pat]), ["Kim", "Unassigned"]));
        Assert.True(NameFilter.PeopleMatch(Card(), ["Unassigned"]));
        Assert.False(NameFilter.PeopleMatch(Card(), ["Sam"]));
    }

    [Fact]
    public void ATaskWithNoGoal_MatchesUnassigned_EvenIfItsGoalNameSaysOtherwise()
    {
        Assert.True(NameFilter.GoalMatches(Card(goalId: 5, goalName: "Grow"), ["Grow"]));
        Assert.False(NameFilter.GoalMatches(Card(goalId: 5, goalName: "Grow"), ["Unassigned"]));
        Assert.True(NameFilter.GoalMatches(Card(goalName: "Grow"), ["Unassigned"]));
        Assert.False(NameFilter.GoalMatches(Card(goalName: "Grow"), ["Grow"]));
    }

    [Fact]
    public void AnyOneExclusion_HidesTheTask_AndNoExclusionsHideNothing()
    {
        var card = Card([Sam, Pat], goalId: 5, goalName: "Grow", project: "Website", priority: "High");

        Assert.False(NameFilter.IsExcluded(card, [], [], [], []));
        Assert.True(NameFilter.IsExcluded(card, ["Website"], [], [], []));
        Assert.True(NameFilter.IsExcluded(card, [], ["High"], [], []));
        Assert.True(NameFilter.IsExcluded(card, [], [], ["Pat"], []));
        Assert.True(NameFilter.IsExcluded(card, [], [], [], ["Grow"]));
        Assert.False(NameFilter.IsExcluded(card, ["Admin"], ["Low"], ["Unassigned"], ["Unassigned"]));
        Assert.True(NameFilter.IsExcluded(Card(), [], [], ["Unassigned"], []));
        Assert.True(NameFilter.IsExcluded(Card(), [], [], [], ["Unassigned"]));
    }
}
