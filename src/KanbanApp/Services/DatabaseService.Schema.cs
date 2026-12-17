using KanbanApp.Models;
using Microsoft.Data.Sqlite;

namespace KanbanApp.Services;

// Table creation, column migrations, one-time data backfills, and default-row seeding - run once
// per DatabaseService construction (i.e. once per app startup) via Initialize().
public partial class DatabaseService
{
    private void Initialize()
    {
        // Without enforcement, explicitly: the SQLite build in use switches it on by default, the
        // upgrade below has to rebuild tables, which SQLite only allows with the constraints off, and
        // the file may hold stray references until then.
        using var connection = new SqliteConnection(PlainConnectionString + ";Foreign Keys=False");
        connection.Open();

        _isExistingFile = TableExists(connection, "Cards");
        var upgrade = BeginForeignKeyUpgrade(connection);
        _backedUpBeforeUpdate = upgrade.BackupPath is not null || upgrade.ProblemText is not null;

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS Columns (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    SortOrder INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Projects (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    SortOrder INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Goals (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    SortOrder INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Flags (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    SortOrder INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS CardHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    CardId INTEGER NOT NULL,
                    CardTitle TEXT NOT NULL,
                    EventType TEXT NOT NULL,
                    Details TEXT NOT NULL,
                    Timestamp TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Settings (
                    Key TEXT PRIMARY KEY,
                    Value TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS People (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    SortOrder INTEGER NOT NULL,
                    IsActive INTEGER NOT NULL DEFAULT 1
                );
                """;
            cmd.ExecuteNonQuery();
        }

        // The tables that link to others, each with its constraints (DatabaseService.ForeignKeys.cs).
        // A table already there is left for the MigrateColumn calls and the upgrade below.
        foreach (var table in LinkedTables) Execute(connection, table.CreateSql(table.Name, ifNotExists: true));

        MigrateColumn(connection, "Cards", "ProjectId", "INTEGER NULL");
        MigrateColumn(connection, "Cards", "IsArchived", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "Priority", "TEXT NOT NULL DEFAULT 'Normal'");
        MigrateColumn(connection, "Cards", "DueDate", "TEXT NULL");
        MigrateColumn(connection, "Cards", "Who", "TEXT NULL");
        MigrateColumn(connection, "Cards", "LastUpdated", "TEXT NULL");
        MigrateColumn(connection, "Cards", "IsRecurring", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "RecurrencePattern", "TEXT NULL");
        MigrateColumn(connection, "Cards", "GoalId", "INTEGER NULL");
        MigrateColumn(connection, "Cards", "IsDeleted", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "Notes", "TEXT NULL");
        MigrateColumn(connection, "Cards", "IsImported", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "WhoId", "INTEGER NULL");
        MigrateColumn(connection, "Cards", "ForceEditOnComplete", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "NextOccurrenceSpawned", "INTEGER NOT NULL DEFAULT 0");
        MigrateColumn(connection, "Cards", "WebsiteUrl", "TEXT NULL");
        MigrateColumn(connection, "Cards", "DueTime", "TEXT NULL");
        MigrateColumn(connection, "Cards", "StartDate", "TEXT NULL");
        MigrateColumn(connection, "Cards", "WaitingOn", "TEXT NULL");
        MigrateColumn(connection, "Cards", "RecurrencesLeft", "INTEGER NULL");
        EnsureTaskTemplatesTable(connection);
        EnsureSharedTasksTable(connection);
        EnsureMilestoneTables(connection);
        EnsureRichNotesTable(connection);
        MigrateColumn(connection, "Cards", "CompletedAt", "TEXT NULL");
        MigrateColumn(connection, "Cards", "ShareId", "TEXT NULL");
        MigrateColumn(connection, "Cards", "Color", "TEXT NULL");
        MigrateColumn(connection, "Cards", "CustomValues", "TEXT NULL");
        MigrateColumn(connection, "Cards", "NeedsReview", "INTEGER NOT NULL DEFAULT 0"); // a Quick Add task not yet reviewed (0.172.0)
        MigrateColumn(connection, "Cards", "SubTasksPickOne", "INTEGER NOT NULL DEFAULT 0"); // sub-tasks are choices (0.174.0)
        MigrateColumn(connection, "Cards", "NextActions", "TEXT NULL"); // what to do next (0.186.0)
        MigrateColumn(connection, "Projects", "IsActive", "INTEGER NOT NULL DEFAULT 1");
        MigrateColumn(connection, "Goals", "IsActive", "INTEGER NOT NULL DEFAULT 1");
        MigrateColumn(connection, "Goals", "TargetDate", "TEXT NULL");
        MigrateColumn(connection, "Goals", "StartDate", "TEXT NULL");
        MigrateColumn(connection, "Goals", "CompletedDate", "TEXT NULL");
        MigrateColumn(connection, "Projects", "TargetDate", "TEXT NULL");
        MigrateColumn(connection, "Projects", "StartDate", "TEXT NULL");
        MigrateColumn(connection, "Flags", "IsActive", "INTEGER NOT NULL DEFAULT 1");
        MigrateColumn(connection, "Columns", "DisplayName", "TEXT");
        MigrateColumn(connection, "People", "Email", "TEXT NULL");
        MigrateColumn(connection, "CardHistory", "Computer", "TEXT NULL"); // which PC made the change (task history)

        using (var backfillCmd = connection.CreateCommand())
        {
            backfillCmd.CommandText = "UPDATE Columns SET DisplayName = Name WHERE DisplayName IS NULL;";
            backfillCmd.ExecuteNonQuery();
        }

        // CardHistory gains a row on every add, edit, move and archive, and the archived/deleted
        // lists, reports that include archived tasks, and the CompletedAt backfill below all look up
        // "the latest event of type X for this card" once per card. Without an index each lookup
        // scanned the whole table, so those screens slowed quadratically - about 16 s at 6,000
        // archived tasks. Created before the backfills so they use it too.
        using (var indexCmd = connection.CreateCommand())
        {
            indexCmd.CommandText = "CREATE INDEX IF NOT EXISTS IX_CardHistory_Card_Event_Time ON CardHistory (CardId, EventType, Timestamp);";
            indexCmd.ExecuteNonQuery();
        }

        // A recurring card sitting in Done (or already archived) must have already spawned its
        // next occurrence under the old always-spawn logic, even though NextOccurrenceSpawned - a
        // brand new column - backfilled to 0 for every pre-existing row. Without this, reactivating
        // one of those older completed recurring tasks and marking it Done again would still spawn
        // a duplicate, since nothing recorded that its first spawn already happened. Safe to run
        // every startup: once a row is flagged, this predicate no longer matches it.
        using (var recurringBackfillCmd = connection.CreateCommand())
        {
            recurringBackfillCmd.CommandText = """
                UPDATE Cards SET NextOccurrenceSpawned = 1
                WHERE IsRecurring = 1 AND NextOccurrenceSpawned = 0
                  AND (IsArchived = 1 OR ColumnId = (SELECT Id FROM Columns WHERE Name = 'Done' LIMIT 1));
                """;
            recurringBackfillCmd.ExecuteNonQuery();
        }

        // Tasks completed before CompletedAt existed: take the latest time the history log shows
        // them arriving in Done (moved there, or created there), then the archive time, then
        // LastUpdated as a last resort. Archiving doesn't change a card's column, so the Done-column
        // test covers archived tasks too. Safe to run every startup: new code always sets
        // CompletedAt on the way into Done, so only never-backfilled rows still match.
        using (var completedBackfillCmd = connection.CreateCommand())
        {
            completedBackfillCmd.CommandText = """
                UPDATE Cards SET CompletedAt = COALESCE(
                    (SELECT MAX(h.Timestamp) FROM CardHistory h WHERE h.CardId = Cards.Id
                        AND ((h.EventType = 'Moved' AND h.Details LIKE '% to Done') OR (h.EventType = 'Created' AND h.Details = 'Added to Done'))),
                    (SELECT MAX(h.Timestamp) FROM CardHistory h WHERE h.CardId = Cards.Id AND h.EventType = 'Archived'),
                    LastUpdated)
                WHERE CompletedAt IS NULL
                  AND ColumnId = (SELECT Id FROM Columns WHERE Name = 'Done' LIMIT 1);
                """;
            completedBackfillCmd.ExecuteNonQuery();
        }

        BackfillPeopleFromLegacyWho(connection);
        BackfillCardPeople(connection); // after the line above: it reads the WhoId that one fills in

        // Every table now exists with every column, which the rebuild in here relies on.
        FinishForeignKeyUpgrade(connection, upgrade);
        _connectionString = ForeignKeysEnforced ? PlainConnectionString + ";Foreign Keys=True" : PlainConnectionString;

        using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = "SELECT COUNT(*) FROM Columns;";
            var count = (long)checkCmd.ExecuteScalar()!;
            if (count == 0)
            {
                foreach (var name in new[] { "To Do", "In Progress", "On Hold", "Waiting", "Done" })
                {
                    AddColumn(name, connection);
                }
            }
        }

        using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = "SELECT COUNT(*) FROM Projects;";
            var count = (long)checkCmd.ExecuteScalar()!;
            if (count == 0)
            {
                AddProject("General", connection);
            }
        }
    }

    private bool _isExistingFile;       // the file held tasks' tables before this session opened it
    private bool _backedUpBeforeUpdate; // this opening already made (or could not make) its copy

    // Before the first column an update adds to a file that already holds tasks: one copy in Backups, kept for good,
    // whatever the automatic backup setting says. A copy that can't be made does not stop the app opening: adding a
    // column changes nothing already stored, and the app can't read the file without it.
    private void BackUpBeforeFirstNewColumn()
    {
        if (!_isExistingFile || _backedUpBeforeUpdate) return;
        _backedUpBeforeUpdate = true;
        try
        {
            BackupService.CreateBackupBeforeUpdate(DbPath);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or SqliteException)
        {
        }
    }

    private void BackfillPeopleFromLegacyWho(SqliteConnection connection)
    {
        using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = "SELECT COUNT(*) FROM People;";
            var count = (long)checkCmd.ExecuteScalar()!;
            if (count > 0) return; // Already migrated, or people have already been added through the app.
        }

        var distinctNames = new List<string>();
        using (var selectCmd = connection.CreateCommand())
        {
            selectCmd.CommandText = "SELECT DISTINCT Who FROM Cards WHERE Who IS NOT NULL AND TRIM(Who) != '' ORDER BY Who;";
            using var reader = selectCmd.ExecuteReader();
            while (reader.Read())
            {
                distinctNames.Add(reader.GetString(0).Trim());
            }
        }

        foreach (var name in distinctNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var person = AddPerson(name, connection);

            using var updateCmd = connection.CreateCommand();
            updateCmd.CommandText = "UPDATE Cards SET WhoId = $whoId WHERE Who = $who COLLATE NOCASE;";
            updateCmd.Parameters.AddWithValue("$whoId", person.Id);
            updateCmd.Parameters.AddWithValue("$who", name);
            updateCmd.ExecuteNonQuery();
        }
    }

    private KanbanColumn AddColumn(string name, SqliteConnection connection)
    {
        using var maxCmd = connection.CreateCommand();
        maxCmd.CommandText = "SELECT COALESCE(MAX(SortOrder), -1) + 1 FROM Columns;";
        var sortOrder = (long)maxCmd.ExecuteScalar()!;

        using var insertCmd = connection.CreateCommand();
        insertCmd.CommandText = """
            INSERT INTO Columns (Name, DisplayName, SortOrder) VALUES ($name, $name, $sortOrder);
            SELECT last_insert_rowid();
            """;
        insertCmd.Parameters.AddWithValue("$name", name);
        insertCmd.Parameters.AddWithValue("$sortOrder", sortOrder);
        var id = (long)insertCmd.ExecuteScalar()!;

        return new KanbanColumn { Id = (int)id, Name = name, DisplayName = name, SortOrder = (int)sortOrder };
    }
}
