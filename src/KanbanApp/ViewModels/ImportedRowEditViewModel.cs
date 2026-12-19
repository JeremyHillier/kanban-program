namespace KanbanApp.ViewModels;

public class ImportedRowEditViewModel(CardViewModel card, MainViewModel viewModel) : ObservableObject
{
    public CardViewModel Card { get; } = card;
    public int Id => Card.Id;

    public IEnumerable<ProjectViewModel> AvailableProjects =>
        viewModel.Projects.Where(p => p.IsActive || p.Id == Card.ProjectId);
    public IEnumerable<GoalViewModel> AvailableGoals =>
        viewModel.Goals.Where(g => g.IsOffered || g.Id == Card.GoalId);
    // Everyone who can be picked: the active people, and anyone the task already has.
    public IEnumerable<PersonViewModel> AvailablePeople =>
        viewModel.People.Where(p => p.IsActive || Card.IsAssignedTo(p.Id));

    private string _title = card.Title;
    public string Title
    {
        get => _title;
        set => SetField(ref _title, value);
    }

    private int _columnId = card.ColumnId;
    public int ColumnId
    {
        get => _columnId;
        set => SetField(ref _columnId, value);
    }

    private string _priority = card.Priority;
    public string Priority
    {
        get => _priority;
        set => SetField(ref _priority, value);
    }

    private int? _projectId = card.ProjectId;
    public int? ProjectId
    {
        get => _projectId;
        set => SetField(ref _projectId, value);
    }

    private int? _goalId = card.GoalId;
    public int? GoalId
    {
        get => _goalId;
        set => SetField(ref _goalId, value);
    }

    private DateTime? _dueDate = card.DueDate;
    public DateTime? DueDate
    {
        get => _dueDate;
        set => SetField(ref _dueDate, value);
    }

    // The people on the task, the lead first. Ticking someone adds them at the end; unticking the lead makes the next one
    // the lead. Nothing is written until the list is saved.
    private List<int> _peopleIds = [.. card.People.Select(p => p.Id)];
    public IReadOnlyList<int> PeopleIds => _peopleIds;

    public bool HasPerson(int personId) => _peopleIds.Contains(personId);

    public void TogglePerson(int personId)
    {
        if (!_peopleIds.Remove(personId)) _peopleIds.Add(personId);
        PeopleChanged();
    }

    public void ClearPeople()
    {
        _peopleIds = [];
        PeopleChanged();
    }

    // "Sam Lee; Priya Patel", or Unassigned.
    public string WhoText => _peopleIds.Count == 0 ? "Unassigned"
        : string.Join("; ", _peopleIds.Select(id => viewModel.People.FirstOrDefault(p => p.Id == id)?.Name).OfType<string>());

    private void PeopleChanged()
    {
        OnPropertyChanged(nameof(PeopleIds));
        OnPropertyChanged(nameof(WhoText));
    }

    // Marked with the row's Delete button: the task is deleted (it goes to Deleted Tasks) when the list is saved,
    // which leaves it out of the import. Clicking again (Keep) changes the user's mind.
    private bool _isDeleting;
    public bool IsDeleting
    {
        get => _isDeleting;
        set
        {
            if (SetField(ref _isDeleting, value)) OnPropertyChanged(nameof(DeleteLabel));
        }
    }

    public string DeleteLabel => IsDeleting ? "Keep" : "Delete";

    private bool _isImported = card.IsImported;
    public bool IsImported
    {
        get => _isImported;
        set => SetField(ref _isImported, value);
    }
}
