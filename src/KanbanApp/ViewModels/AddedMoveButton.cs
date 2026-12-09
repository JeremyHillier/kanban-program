using System.Windows.Media;

namespace KanbanApp.ViewModels;

// One of the card template's five buttons for moving a task to a column the user added (MainViewModel.AddedMoveButtons).
// The slots are filled in board order; a slot with no column, or whose button Settings has switched off, is hidden.
public sealed class AddedMoveButton : ObservableObject
{
    private ColumnViewModel? _column;
    public ColumnViewModel? Column
    {
        get => _column;
        set => SetField(ref _column, value);
    }

    // The column's own colour: its colour in the light theme, its stripe in the dark one.
    private Brush? _brush;
    public Brush? Brush
    {
        get => _brush;
        set => SetField(ref _brush, value);
    }

    private bool _isShown;
    public bool IsShown
    {
        get => _isShown;
        set => SetField(ref _isShown, value);
    }
}
