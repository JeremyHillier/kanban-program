using KanbanApp.Models;

namespace KanbanApp.Services;

// A card's full lifecycle: read (with its flags/sub-tasks/attachments joined in), create, edit,
// reorder, move between columns, archive/reactivate, soft-delete/reactivate, and permanent delete.
public partial class DatabaseService
{
    // onlyIds narrows the result to those tasks (still only ones on the board) - used by Undo to
    // rebuild just the cards it restored.
    public List<CardItem> GetCards(bool archivedOnly = false, IReadOnlyCollection<int>? onlyIds = null)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        var archivedAtColumn = archivedOnly
            ? ", (SELECT MAX(h.Timestamp) FROM CardHistory h WHERE h.CardId = Cards.Id AND h.EventType = 'Archived')"
            : "";
        var idFilter = onlyIds is null ? "" : $" AND Id IN ({string.Join(",", onlyIds.DefaultIfEmpty(-1))})";
        cmd.CommandText = $"""
            SELECT Id, ColumnId, Title, SortOrder, ProjectId, Priority, DueDate, WhoId, LastUpdated, IsRecurring, RecurrencePattern, GoalId, Notes, IsImported, ForceEditOnComplete, NextOccurrenceSpawned, WebsiteUrl, DueTime, CompletedAt, StartDate, WaitingOn, RecurrencesLeft, ShareId, Color, CustomValues, NeedsReview, SubTasksPickOne, NextActions{archivedAtColumn}
            FROM Cards WHERE IsArchived = {(archivedOnly ? 1 : 0)} AND IsDeleted = 0{idFilter} ORDER BY SortOrder;
            """;

        var result = new List<CardItem>();
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                result.Add(new CardItem
                {
                    Id = reader.GetInt32(0),
                    ColumnId = reader.GetInt32(1),
                    Title = reader.GetString(2),
                    SortOrder = reader.GetInt32(3),
                    ProjectId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    Priority = reader.GetString(5),
                    DueDate = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                    WhoId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    LastUpdated = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
                    IsRecurring = reader.GetInt32(9) != 0,
                    RecurrencePattern = reader.IsDBNull(10) ? null : reader.GetString(10),
                    GoalId = reader.IsDBNull(11) ? null : reader.GetInt32(11),
                    Notes = reader.IsDBNull(12) ? null : reader.GetString(12),
                    IsImported = reader.GetInt32(13) != 0,
                    ForceEditOnComplete = reader.GetInt32(14) != 0,
                    NextOccurrenceSpawned = reader.GetInt32(15) != 0,
                    WebsiteUrl = reader.IsDBNull(16) ? null : reader.GetString(16),
                    DueTime = reader.IsDBNull(17) ? null : reader.GetString(17),
                    CompletedAt = reader.IsDBNull(18) ? null : DateTime.Parse(reader.GetString(18)),
                    StartDate = reader.IsDBNull(19) ? null : DateTime.Parse(reader.GetString(19)),
                    WaitingOn = reader.IsDBNull(20) ? null : reader.GetString(20),
                    RecurrencesLeft = reader.IsDBNull(21) ? null : reader.GetInt32(21),
                    ShareId = reader.IsDBNull(22) ? null : reader.GetString(22),
                    Color = reader.IsDBNull(23) ? null : reader.GetString(23),
                    CustomValues = CustomFieldRules.ParseValues(reader.IsDBNull(24) ? null : reader.GetString(24)),
                    NeedsReview = reader.GetInt32(25) != 0,
                    SubTasksPickOne = reader.GetInt32(26) != 0,
                    NextActions = reader.IsDBNull(27) ? null : reader.GetString(27),
                    ArchivedAt = archivedOnly && !reader.IsDBNull(28) ? DateTime.Parse(reader.GetString(28)) : null
                });
            }
        }

        using (var flagCmd = connection.CreateCommand())
        {
            flagCmd.CommandText = "SELECT CardId, FlagId FROM CardFlags;";
            using var reader = flagCmd.ExecuteReader();
            var byCard = result.ToDictionary(c => c.Id);
            while (reader.Read())
            {
                var cardId = reader.GetInt32(0);
                if (byCard.TryGetValue(cardId, out var card))
                {
                    card.FlagIds.Add(reader.GetInt32(1));
                }
            }
        }

        using (var subCmd = connection.CreateCommand())
        {
            subCmd.CommandText = "SELECT Id, CardId, Title, IsDone, SortOrder FROM SubTasks ORDER BY CardId, SortOrder;";
            using var reader = subCmd.ExecuteReader();
            var byCard = result.ToDictionary(c => c.Id);
            while (reader.Read())
            {
                var cardId = reader.GetInt32(1);
                if (byCard.TryGetValue(cardId, out var card))
                {
                    card.SubTasks.Add(new SubTaskItem
                    {
                        Id = reader.GetInt32(0),
                        CardId = cardId,
                        Title = reader.GetString(2),
                        IsDone = reader.GetInt32(3) != 0,
                        SortOrder = reader.GetInt32(4)
                    });
                }
            }
        }

        using (var attCmd = connection.CreateCommand())
        {
            attCmd.CommandText = "SELECT Id, CardId, FilePath, DisplayName, AddedDate FROM CardAttachments ORDER BY CardId, Id;";
            using var reader = attCmd.ExecuteReader();
            var byCard = result.ToDictionary(c => c.Id);
            while (reader.Read())
            {
                var cardId = reader.GetInt32(1);
                if (byCard.TryGetValue(cardId, out var card))
                {
                    card.Attachments.Add(new CardAttachment
                    {
                        Id = reader.GetInt32(0),
                        CardId = cardId,
                        FilePath = reader.GetString(2),
                        DisplayName = reader.GetString(3),
                        AddedDate = DateTime.Parse(reader.GetString(4))
                    });
                }
            }
        }

        LoadCardPeople(connection, result);

        return result;
    }

    public CardItem AddCard(int columnId, string title, int? projectId, string columnName, string priority, DateTime? dueDate, int? whoId,
        bool isRecurring, string? recurrencePattern, int? goalId, string? notes = null, bool isImported = false, bool forceEditOnComplete = false,
        string? websiteUrl = null, string? dueTime = null, DateTime? startDate = null, string? waitingOn = null, int? recurrencesLeft = null,
        IReadOnlyDictionary<int, string>? customValues = null, bool subTasksPickOne = false, string? nextActions = null)
    {
        var fields = new EditableCardFields(title, projectId, priority, dueDate, whoId, isRecurring, recurrencePattern, goalId, notes,
            forceEditOnComplete, websiteUrl, dueTime, startDate, waitingOn, recurrencesLeft, CustomFieldRules.SerializeValues(customValues), subTasksPickOne, nextActions);
        using var connection = OpenConnection();

        using var maxCmd = connection.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(SortOrder), -1) + 1 FROM Cards WHERE ColumnId = $columnId;";
        maxCmd.Parameters.AddWithValue("$columnId", columnId);
        var sortOrder = (long)maxCmd.ExecuteScalar()!;

        var shareId = Guid.NewGuid().ToString("N");
        var now = NowStamp();
        var completedAt = columnName == "Done" ? now : null; // created straight into Done counts as completed

        // Where the task starts out, then everything the user can edit.
        (string Column, object Value)[] placement =
        [
            ("ColumnId", columnId), ("SortOrder", sortOrder), ("LastUpdated", now),
            ("IsImported", isImported ? 1 : 0), ("CompletedAt", (object?)completedAt ?? DBNull.Value),
            ("ShareId", shareId) // every task has a permanent ID from the start: a link to it, and its identity when shared
        ];
        var columns = placement.Concat(fields.Columns()).ToList();

        using var insertCmd = connection.CreateCommand();
        insertCmd.CommandText = $"INSERT INTO Cards ({string.Join(", ", columns.Select(c => c.Column))}) " +
                                $"VALUES ({string.Join(", ", columns.Select(c => "$" + c.Column))}); SELECT last_insert_rowid();";
        foreach (var (column, value) in columns) insertCmd.Parameters.AddWithValue("$" + column, value);
        var id = (long)insertCmd.ExecuteScalar()!;

        LogHistory(connection, (int)id, title, "Created", $"Added to {columnName}");
        RaiseFileFormat(ShareIdFileFormat); // older copies know nothing of the ID, so they warn before opening this file
        if (fields.CustomValues is not null) RaiseFileFormat(CustomFieldsFileFormat); // older copies would not know the values
        if (subTasksPickOne) RaiseFileFormat(PickOneFileFormat); // older copies would show the choices as a checklist
        if (nextActions is not null) RaiseFileFormat(NextActionsFileFormat); // older copies would not show them

        var card = new CardItem
        {
            Id = (int)id, ColumnId = columnId, SortOrder = (int)sortOrder, LastUpdated = DateTime.Parse(now), IsImported = isImported, ShareId = shareId,
            CompletedAt = completedAt is null ? null : DateTime.Parse(completedAt)
        };
        fields.CopyTo(card);
        return card;
    }

    // The card's background colour (a CardColors key, or null for none). Older copies of the app do not know the
    // column, so the file is stamped as newer only once a colour has been set.
    public void SetCardColor(int cardId, string? color)
    {
        using (var connection = OpenConnection())
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "UPDATE Cards SET Color = $color WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$color", (object?)color ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        if (color is not null) RaiseFileFormat(CardColorFileFormat);
    }

    public void SetCardImported(int cardId, bool isImported)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Cards SET IsImported = $isImported WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$isImported", isImported ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", cardId);
        cmd.ExecuteNonQuery();
    }

    public DateTime UpdateCard(int cardId, string title, int? projectId, string priority, DateTime? dueDate, int? whoId,
        bool isRecurring, string? recurrencePattern, int? goalId, string? notes = null, bool forceEditOnComplete = false,
        string? websiteUrl = null, string? dueTime = null, DateTime? startDate = null, string? waitingOn = null, int? recurrencesLeft = null,
        IReadOnlyDictionary<int, string>? customValues = null, bool subTasksPickOne = false, string? nextActions = null)
    {
        var fields = new EditableCardFields(title, projectId, priority, dueDate, whoId, isRecurring, recurrencePattern, goalId, notes,
            forceEditOnComplete, websiteUrl, dueTime, startDate, waitingOn, recurrencesLeft, CustomFieldRules.SerializeValues(customValues), subTasksPickOne, nextActions);
        var customNames = GetCustomFieldNames(); // before the connection below writes: a history line names the field that changed
        using var connection = OpenConnection();
        var now = NowStamp();
        var before = ReadEditable(connection, cardId);

        // The row and its history line go in one transaction: one commit (one disk sync) instead of two,
        // and the file never holds a change without the line that describes it.
        using var transaction = connection.BeginTransaction();
        using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = transaction;
            var columns = fields.Columns().Append(("LastUpdated", now)).ToList();
            cmd.CommandText = $"UPDATE Cards SET {string.Join(", ", columns.Select(c => $"{c.Column} = ${c.Column}"))} WHERE Id = $id;";
            foreach (var (column, value) in columns) cmd.Parameters.AddWithValue("$" + column, value);
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        if (before is not null) LogChanges(connection, cardId, title, DescribeChanges(connection, before, fields, customNames));
        transaction.Commit();
        if (fields.CustomValues is not null) RaiseFileFormat(CustomFieldsFileFormat); // older copies would not know the values
        if (subTasksPickOne) RaiseFileFormat(PickOneFileFormat);
        if (nextActions is not null) RaiseFileFormat(NextActionsFileFormat);
        return DateTime.Parse(now);
    }

    // The task fields that both adding a task and saving an edit write. Every such column is listed
    // once, here: the INSERT, the UPDATE and the task AddCard hands back are all built from it, so a
    // new column can't be saved by one and forgotten by the other. (GetCards reads them back.)
    private sealed record EditableCardFields(string Title, int? ProjectId, string Priority, DateTime? DueDate, int? WhoId,
        bool IsRecurring, string? RecurrencePattern, int? GoalId, string? Notes, bool ForceEditOnComplete,
        string? WebsiteUrl, string? DueTime, DateTime? StartDate, string? WaitingOn, int? RecurrencesLeft, string? CustomValues = null,
        bool SubTasksPickOne = false, string? NextActions = null)
    {
        public (string Column, object Value)[] Columns() =>
        [
            ("Title", Title), ("ProjectId", Db(ProjectId)), ("Priority", Priority), ("DueDate", Db(DueDate?.ToString("yyyy-MM-dd"))),
            ("WhoId", Db(WhoId)), ("IsRecurring", IsRecurring ? 1 : 0), ("RecurrencePattern", Db(RecurrencePattern)),
            ("GoalId", Db(GoalId)), ("Notes", Db(Notes)), ("ForceEditOnComplete", ForceEditOnComplete ? 1 : 0),
            ("WebsiteUrl", Db(WebsiteUrl)), ("DueTime", Db(DueTime)), ("StartDate", Db(StartDate?.ToString("yyyy-MM-dd"))),
            ("WaitingOn", Db(WaitingOn)), ("RecurrencesLeft", Db(RecurrencesLeft)), ("CustomValues", Db(CustomValues)),
            ("SubTasksPickOne", SubTasksPickOne ? 1 : 0), ("NextActions", Db(NextActions)),
        ];

        public void CopyTo(CardItem card)
        {
            card.Title = Title; card.ProjectId = ProjectId; card.Priority = Priority; card.DueDate = DueDate; card.WhoId = WhoId;
            card.IsRecurring = IsRecurring; card.RecurrencePattern = RecurrencePattern; card.GoalId = GoalId; card.Notes = Notes;
            card.ForceEditOnComplete = ForceEditOnComplete; card.WebsiteUrl = WebsiteUrl; card.DueTime = DueTime;
            card.StartDate = StartDate; card.WaitingOn = WaitingOn; card.RecurrencesLeft = RecurrencesLeft;
            card.CustomValues = CustomFieldRules.ParseValues(CustomValues);
            card.SubTasksPickOne = SubTasksPickOne;
            card.NextActions = NextActions;
        }

        private static object Db(object? value) => value ?? DBNull.Value;
    }

    public void UpdateSortOrders(IEnumerable<(int CardId, int SortOrder)> updates)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "UPDATE Cards SET SortOrder = $sortOrder WHERE Id = $id;";
        var sortOrderParam = cmd.CreateParameter();
        sortOrderParam.ParameterName = "$sortOrder";
        cmd.Parameters.Add(sortOrderParam);
        var idParam = cmd.CreateParameter();
        idParam.ParameterName = "$id";
        cmd.Parameters.Add(idParam);

        foreach (var (cardId, sortOrder) in updates)
        {
            sortOrderParam.Value = sortOrder;
            idParam.Value = cardId;
            cmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public DateTime MoveCard(int cardId, int newColumnId, string cardTitle, string fromColumnName, string toColumnName)
    {
        using var connection = OpenConnection();
        var now = NowStamp();

        using var maxCmd = connection.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(SortOrder), -1) + 1 FROM Cards WHERE ColumnId = $columnId;";
        maxCmd.Parameters.AddWithValue("$columnId", newColumnId);
        var sortOrder = (long)maxCmd.ExecuteScalar()!;

        // Stamped on the way into Done and cleared on the way out, so it always means "finished, and
        // still counted as finished". The caller mirrors this onto the card from the returned time.
        using var updateCmd = connection.CreateCommand();
        updateCmd.CommandText = "UPDATE Cards SET ColumnId = $columnId, SortOrder = $sortOrder, LastUpdated = $lastUpdated, CompletedAt = $completedAt WHERE Id = $id;";
        updateCmd.Parameters.AddWithValue("$columnId", newColumnId);
        updateCmd.Parameters.AddWithValue("$sortOrder", sortOrder);
        updateCmd.Parameters.AddWithValue("$lastUpdated", now);
        updateCmd.Parameters.AddWithValue("$completedAt", toColumnName == "Done" ? now : DBNull.Value);
        updateCmd.Parameters.AddWithValue("$id", cardId);
        updateCmd.ExecuteNonQuery();

        LogHistory(connection, cardId, cardTitle, "Moved", $"Moved from {fromColumnName} to {toColumnName}");
        return DateTime.Parse(now);
    }

    public void DeleteCard(int cardId, string cardTitle, string columnName)
    {
        using var connection = OpenConnection();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "UPDATE Cards SET IsDeleted = 1, LastUpdated = $lastUpdated WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$lastUpdated", NowStamp());
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        LogHistory(connection, cardId, cardTitle, "Deleted", $"Deleted from {columnName}");
    }

    public DateTime ReactivateCard(int cardId, string cardTitle)
    {
        using var connection = OpenConnection();
        var now = NowStamp();

        using var toDoCmd = connection.CreateCommand();
        toDoCmd.CommandText = "SELECT Id FROM Columns WHERE Name = 'To Do' LIMIT 1;";
        var toDoColumnId = (long)toDoCmd.ExecuteScalar()!;

        using var maxCmd = connection.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(SortOrder), -1) + 1 FROM Cards WHERE ColumnId = $columnId;";
        maxCmd.Parameters.AddWithValue("$columnId", toDoColumnId);
        var sortOrder = (long)maxCmd.ExecuteScalar()!;

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """
                UPDATE Cards SET IsArchived = 0, IsDeleted = 0, ColumnId = $columnId, SortOrder = $sortOrder, LastUpdated = $lastUpdated,
                    CompletedAt = NULL
                WHERE Id = $id;
                """;
            cmd.Parameters.AddWithValue("$columnId", toDoColumnId);
            cmd.Parameters.AddWithValue("$sortOrder", sortOrder);
            cmd.Parameters.AddWithValue("$lastUpdated", now);
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        LogHistory(connection, cardId, cardTitle, "Reactivated", "Moved to To Do");
        return DateTime.Parse(now);
    }

    // Recorded the moment a recurring card spawns its next occurrence, so that reactivating this
    // same card later (e.g. from Archive) and marking it Done again can't spawn a duplicate.
    public void MarkNextOccurrenceSpawned(int cardId)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Cards SET NextOccurrenceSpawned = 1 WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", cardId);
        cmd.ExecuteNonQuery();
    }

    public void ArchiveCard(int cardId, string cardTitle, string columnName)
    {
        using var connection = OpenConnection();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "UPDATE Cards SET IsArchived = 1, LastUpdated = $lastUpdated WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$lastUpdated", NowStamp());
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        LogHistory(connection, cardId, cardTitle, "Archived", $"Archived from {columnName}");
    }

    public List<ArchivedCardInfo> GetArchivedCards()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT c.Id, c.Title, col.Name, COALESCE(p.Name, 'No Project'),
                (SELECT MAX(h.Timestamp) FROM CardHistory h WHERE h.CardId = c.Id AND h.EventType = 'Archived'),
                c.CompletedAt
            FROM Cards c
            JOIN Columns col ON col.Id = c.ColumnId
            LEFT JOIN Projects p ON p.Id = c.ProjectId
            WHERE c.IsArchived = 1 AND c.IsDeleted = 0
            ORDER BY c.Id DESC;
            """;

        var result = new List<ArchivedCardInfo>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new ArchivedCardInfo
            {
                Id = reader.GetInt32(0),
                Title = reader.GetString(1),
                ColumnName = reader.GetString(2),
                ProjectName = reader.GetString(3),
                ArchivedAt = reader.IsDBNull(4) ? "Unknown" : reader.GetString(4),
                CompletedAt = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5))
            });
        }
        return result;
    }

    // Irreversibly removes a card and its child rows (flags, sub-tasks, attachments) - only ever
    // called from the Archived/Deleted list views, where the card is already off the live board.
    // CardHistory rows are left in place as an audit trail; nothing else references them by CardId.
    public void PermanentlyDeleteCard(int cardId, string cardTitle, string sourceListName)
    {
        using var connection = OpenConnection();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """
                DELETE FROM CardFlags WHERE CardId = $id;
                DELETE FROM CardPeople WHERE CardId = $id;
                DELETE FROM SubTasks WHERE CardId = $id;
                DELETE FROM CardAttachments WHERE CardId = $id;
                DELETE FROM Cards WHERE Id = $id;
                """;
            cmd.Parameters.AddWithValue("$id", cardId);
            cmd.ExecuteNonQuery();
        }

        LogHistory(connection, cardId, cardTitle, "PermanentlyDeleted", $"Permanently deleted from {sourceListName}");
    }

    public List<DeletedCardInfo> GetDeletedCards()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT c.Id, c.Title, col.Name, COALESCE(p.Name, 'No Project'),
                (SELECT MAX(h.Timestamp) FROM CardHistory h WHERE h.CardId = c.Id AND h.EventType = 'Deleted')
            FROM Cards c
            JOIN Columns col ON col.Id = c.ColumnId
            LEFT JOIN Projects p ON p.Id = c.ProjectId
            WHERE c.IsDeleted = 1
            ORDER BY c.Id DESC;
            """;

        var result = new List<DeletedCardInfo>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new DeletedCardInfo
            {
                Id = reader.GetInt32(0),
                Title = reader.GetString(1),
                ColumnName = reader.GetString(2),
                ProjectName = reader.GetString(3),
                DeletedAt = reader.IsDBNull(4) ? "Unknown" : reader.GetString(4)
            });
        }
        return result;
    }
}
