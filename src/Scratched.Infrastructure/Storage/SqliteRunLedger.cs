using Microsoft.Data.Sqlite;
using Scratched.Core;

namespace Scratched.Infrastructure.Storage;

public sealed class SqliteRunLedger : IRunLedger
{
    private readonly AppPaths _paths;

    public SqliteRunLedger(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await using var connection = Open();
        await connection.OpenAsync(cancellationToken);

        await ExecuteAsync(connection, """
            create table if not exists runs (
                id text primary key,
                mode text not null,
                started_at text not null,
                finished_at text null,
                kept integer not null,
                archived integer not null,
                needs_review integer not null,
                summary text not null,
                error text null
            );
            """, cancellationToken);

        await ExecuteAsync(connection, """
            create table if not exists decisions (
                id integer primary key autoincrement,
                run_id text not null,
                account_id text not null,
                thread_id text not null,
                sender text not null,
                sender_email text not null,
                subject text not null,
                action text not null,
                reason text not null,
                category text null,
                confidence real not null,
                undo_label text not null,
                decided_at text not null
            );
            """, cancellationToken);
    }

    public async Task SaveRunAsync(RunRecord run, CancellationToken cancellationToken)
    {
        await InitializeAsync(cancellationToken);
        await using var connection = Open();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            insert into runs (id, mode, started_at, finished_at, kept, archived, needs_review, summary, error)
            values ($id, $mode, $started_at, $finished_at, $kept, $archived, $needs_review, $summary, $error)
            on conflict(id) do update set
                mode = excluded.mode,
                started_at = excluded.started_at,
                finished_at = excluded.finished_at,
                kept = excluded.kept,
                archived = excluded.archived,
                needs_review = excluded.needs_review,
                summary = excluded.summary,
                error = excluded.error;
            """;
        command.Parameters.AddWithValue("$id", run.Id);
        command.Parameters.AddWithValue("$mode", run.Mode.ToString());
        command.Parameters.AddWithValue("$started_at", run.StartedAt.ToString("O"));
        command.Parameters.AddWithValue("$finished_at", (object?)run.FinishedAt?.ToString("O") ?? DBNull.Value);
        command.Parameters.AddWithValue("$kept", run.Kept);
        command.Parameters.AddWithValue("$archived", run.Archived);
        command.Parameters.AddWithValue("$needs_review", run.NeedsReview);
        command.Parameters.AddWithValue("$summary", run.Summary);
        command.Parameters.AddWithValue("$error", (object?)run.Error ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SaveDecisionAsync(
        string runId,
        ThreadSnapshot thread,
        ThreadDecision decision,
        string undoLabel,
        CancellationToken cancellationToken)
    {
        await InitializeAsync(cancellationToken);
        await using var connection = Open();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            insert into decisions
            (run_id, account_id, thread_id, sender, sender_email, subject, action, reason, category, confidence, undo_label, decided_at)
            values
            ($run_id, $account_id, $thread_id, $sender, $sender_email, $subject, $action, $reason, $category, $confidence, $undo_label, $decided_at);
            """;
        command.Parameters.AddWithValue("$run_id", runId);
        command.Parameters.AddWithValue("$account_id", thread.AccountId);
        command.Parameters.AddWithValue("$thread_id", thread.ThreadId);
        command.Parameters.AddWithValue("$sender", thread.SenderName);
        command.Parameters.AddWithValue("$sender_email", thread.SenderEmail);
        command.Parameters.AddWithValue("$subject", thread.Subject);
        command.Parameters.AddWithValue("$action", decision.Action.ToString());
        command.Parameters.AddWithValue("$reason", decision.Reason);
        command.Parameters.AddWithValue("$category", (object?)decision.CategoryName ?? DBNull.Value);
        command.Parameters.AddWithValue("$confidence", decision.Confidence);
        command.Parameters.AddWithValue("$undo_label", undoLabel);
        command.Parameters.AddWithValue("$decided_at", DateTimeOffset.Now.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RunRecord>> GetRecentRunsAsync(int count, CancellationToken cancellationToken)
    {
        await InitializeAsync(cancellationToken);
        await using var connection = Open();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select id, mode, started_at, finished_at, kept, archived, needs_review, summary, error
            from runs
            order by started_at desc
            limit $count;
            """;
        command.Parameters.AddWithValue("$count", count);

        var runs = new List<RunRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var finished = reader.IsDBNull(3) ? (DateTimeOffset?)null : DateTimeOffset.Parse(reader.GetString(3));
            runs.Add(new RunRecord(
                reader.GetString(0),
                Enum.Parse<RunMode>(reader.GetString(1)),
                DateTimeOffset.Parse(reader.GetString(2)),
                finished,
                reader.GetInt32(4),
                reader.GetInt32(5),
                reader.GetInt32(6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8)));
        }

        return runs;
    }

    private SqliteConnection Open()
    {
        return new SqliteConnection($"Data Source={_paths.DatabasePath}");
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

