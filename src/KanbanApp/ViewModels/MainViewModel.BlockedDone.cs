using KanbanApp.Models;

namespace KanbanApp.ViewModels;

// A task blocked by a related task (it depends on one that is still open) can't be finished. Every way to Done goes through
// MoveCard, which refuses it and raises DoneRefused so the board can say why. Finishing the task it waits on, or removing
// the link, lets it through.
public partial class MainViewModel
{
    public event Action<CardViewModel>? DoneRefused;

    internal static bool RefusesDone(CardViewModel card, ColumnViewModel targetColumn) => targetColumn.Name == "Done" && card.IsBlocked;

    // The open tasks a task waits on, by title.
    public IReadOnlyList<string> OpenTasksBlocking(int cardId) =>
        RelatedTasksOf(cardId).Where(r => r.Type == RelationType.DependsOn && r.OnBoard && r.Status != "Done").Select(r => r.Title).ToList();

    // "A", "A" and "B", or "A", "B" and "C".
    internal static string QuoteTitles(IReadOnlyList<string> titles)
    {
        var quoted = titles.Select(t => $"\"{t}\"").ToList();
        return quoted.Count <= 1 ? string.Concat(quoted) : string.Join(", ", quoted.Take(quoted.Count - 1)) + " and " + quoted[^1];
    }

    // What the board says when finishing was refused: which task, and what it waits on.
    public string DoneRefusedMessage(IReadOnlyList<CardViewModel> cards)
    {
        if (cards.Count == 1)
        {
            var waiting = OpenTasksBlocking(cards[0].Id);
            return $"\"{cards[0].Title}\" can't be marked Done yet. It is waiting on {QuoteTitles(waiting)}.\n\n"
                + $"Finish {(waiting.Count == 1 ? "that task" : "those tasks")} first, or remove the link under Related tasks in the task window.";
        }
        var lines = cards.Select(c => $"\u2022 \"{c.Title}\" is waiting on {QuoteTitles(OpenTasksBlocking(c.Id))}");
        return $"{cards.Count} tasks can't be marked Done yet:\n\n{string.Join("\n", lines)}\n\n"
            + "Finish the tasks they wait on first, or remove the links under Related tasks. The other tasks were moved.";
    }
}
