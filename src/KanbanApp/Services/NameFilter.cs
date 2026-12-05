using KanbanApp.ViewModels;

namespace KanbanApp.Services;

/// <summary>
/// How the Who and Goal name lists, and the right-click exclusions of Project, Priority, Who and Goal, decide
/// whether a task matches. The board's filter (MainViewModel.Filters) and the reports' saved filters
/// (ReportService) both ask here, so a filter saved on the board picks the same tasks in a report.
/// </summary>
internal static class NameFilter
{
    // The entry in the Who and Goal lists that stands for a task with nobody, or with no goal.
    private const string Unassigned = "Unassigned";

    /// <summary>
    /// True when the task's people are in <paramref name="names"/>. A shared task matches when any one of its
    /// people is listed; a task with nobody matches "Unassigned".
    /// </summary>
    public static bool PeopleMatch(CardViewModel card, ICollection<string> names) =>
        card.People.Count == 0 ? names.Contains(Unassigned) : card.People.Any(p => names.Contains(p.Name));

    /// <summary>
    /// True when the task's goal is in <paramref name="names"/>, by name; a task with no goal matches "Unassigned".
    /// Goes by GoalId rather than the name, so a task with no goal never matches a goal that happens to be called that.
    /// </summary>
    public static bool GoalMatches(CardViewModel card, ICollection<string> names) =>
        card.GoalId is null ? names.Contains(Unassigned) : names.Contains(card.GoalName);

    /// <summary>
    /// The right-click exclusions: true when the task has an excluded project or priority, any one excluded person
    /// (so a shared task is hidden when one of its people is), or an excluded goal. They win over the picks.
    /// </summary>
    public static bool IsExcluded(CardViewModel card, ICollection<string> projects, ICollection<string> priorities,
        ICollection<string> people, ICollection<string> goals) =>
        projects.Contains(card.ProjectName) || priorities.Contains(card.Priority)
        || (people.Count > 0 && PeopleMatch(card, people))
        || (goals.Count > 0 && GoalMatches(card, goals));
}
