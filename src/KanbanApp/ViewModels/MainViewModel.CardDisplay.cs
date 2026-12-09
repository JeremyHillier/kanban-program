namespace KanbanApp.ViewModels;

// What a card shows besides its text: the buttons on it, which the user can switch off (the
// Hide Buttons button in the button column, Alt+U), and the lesser details, which a narrow column
// leaves off by itself so what is left still reads. A view choice like Compact Cards, so it is not
// in the Settings snapshot; everything it hides is still on the card's right-click menu.
public partial class MainViewModel
{
    // Narrower than this, a column's cards drop their side buttons and the goal, flags, attachments
    // and Updated lines; it is also about where the card's buttons start to need two rows.
    public const double NarrowColumnWidth = 210;

    // In blocks only Done is drawn at a column's width; the blocks are wider.
    public bool IsNarrowColumns => (IsBlocksOn ? BlocksDoneWidth : EffectiveColumnWidth) < NarrowColumnWidth;

    // The goal, flags, attachments and Updated lines.
    public bool ShowCardExtras => !IsNarrowColumns;

    private bool _showCardButtons = true;

    // The move, Done and Delete buttons along the foot of each card.
    public bool ShowCardButtons
    {
        get => _showCardButtons;
        private set
        {
            if (SetField(ref _showCardButtons, value))
            {
                OnPropertyChanged(nameof(ShowCardSideButtons));
                OnPropertyChanged(nameof(ShowCardFootButtons));
                OnPropertyChanged(nameof(CardButtonsButtonLabel));
            }
        }
    }

    // The flag, email and calendar buttons down a card's right side.
    public bool ShowCardSideButtons => ShowCardButtons && !IsNarrowColumns;

    // The move, Done and Delete row: on unless Hide Buttons is on, or Settings has every one of its buttons unticked,
    // the added columns' move buttons included.
    public bool ShowCardFootButtons => ShowCardButtons && (CardParts.AnyFootButton || AddedMoveButtonCount > 0);

    public string CardButtonsButtonLabel => ShowCardButtons ? "Hide Buttons" : "Show Buttons";

    public void ToggleCardButtons()
    {
        ShowCardButtons = !ShowCardButtons;
        _db.SetFlag("ShowCardButtons", ShowCardButtons);
    }

    private void LoadCardDisplay()
    {
        _showCardButtons = _db.GetFlag("ShowCardButtons", true);
        CardParts = CardPartsShown.Parse(_db.GetSetting(HiddenCardPartsKey));
    }

    // Which details large cards show and which buttons cards have (Settings > Large cards show and Card buttons).
    // Hide Buttons takes every button off whatever is ticked there. Unlike Hide Buttons this is a preference set in
    // Settings, so it is in the Settings snapshot and Cancel puts it back.
    private const string HiddenCardPartsKey = "HiddenCardParts";
    private CardPartsShown _cardParts = CardPartsShown.All;

    public CardPartsShown CardParts
    {
        get => _cardParts;
        private set
        {
            if (!SetField(ref _cardParts, value)) return;
            OnPropertyChanged(nameof(ShowCardFootButtons));
            RefreshAddedMoveButtons();
        }
    }

    // A move button for each column the user added, after the four standard ones: five slots, the most a board can add,
    // filled in board order. Each can be switched off in Settings > Card buttons like the others.
    public IReadOnlyList<AddedMoveButton> AddedMoveButtons { get; } =
        [.. Enumerable.Range(0, KanbanApp.Models.KanbanColumn.MaxColumns - KanbanApp.Models.KanbanColumn.RoleNames.Length).Select(_ => new AddedMoveButton())];

    // How many of them a card shows now (CardButtonPlacementConverter counts them into the foot row).
    public int AddedMoveButtonCount => AddedMoveButtons.Count(button => button.IsShown);

    public void SetMoveButtonShown(ColumnViewModel column, bool shown) => SetHiddenCardParts(CardParts.WithMoveTo(column.Name, shown).Serialize());

    // Runs when the columns, their letters or colours, or the ticked buttons change.
    private void RefreshAddedMoveButtons()
    {
        if (Columns is not { } columns) return;
        var added = columns.Where(c => c.IsCustom).ToList();
        for (var i = 0; i < AddedMoveButtons.Count; i++)
        {
            var slot = AddedMoveButtons[i];
            var column = i < added.Count ? added[i] : null;
            slot.Column = column;
            slot.Brush = column is null ? null : IsDarkMode ? column.Stripe ?? column.Background : column.Background;
            slot.IsShown = column is not null && CardParts.ShowsMoveTo(column.Name);
        }
        OnPropertyChanged(nameof(AddedMoveButtonCount));
        OnPropertyChanged(nameof(ShowCardFootButtons));
    }

    // The parts switched off, as saved ("Goal,Updated"); empty when everything shows.
    public string HiddenCardParts => CardParts.Serialize();

    public void SetCardPartShown(CardPart part, bool shown) => SetHiddenCardParts(CardParts.With(part, shown).Serialize());

    public void SetHiddenCardParts(string hidden)
    {
        var parts = CardPartsShown.Parse(hidden);
        if (parts.Serialize() == CardParts.Serialize()) return;
        CardParts = parts;
        _db.SetSetting(HiddenCardPartsKey, parts.Serialize());
    }

    private void NotifyColumnWidthChanged()
    {
        OnPropertyChanged(nameof(EffectiveColumnWidth));
        OnPropertyChanged(nameof(ColumnTemplateWidth));
        OnPropertyChanged(nameof(BlocksDoneWidth));
        OnPropertyChanged(nameof(BlocksDoneSlotWidth));
        OnPropertyChanged(nameof(BlocksWidth));
        OnPropertyChanged(nameof(LaneRuleWidth));
        OnPropertyChanged(nameof(IsNarrowColumns));
        OnPropertyChanged(nameof(ShowCardExtras));
        OnPropertyChanged(nameof(ShowCardSideButtons));
    }
}
