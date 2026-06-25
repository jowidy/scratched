namespace Scratched.Core;

public enum DecisionAction
{
    Keep,
    Archive,
    Review
}

public enum ProviderKind
{
    OpenAi,
    Anthropic
}

public enum RunMode
{
    DryRun,
    Live
}

public sealed record AccountProfile(
    string Id,
    string Email,
    string DisplayName,
    bool Enabled = true);

public sealed record ThreadSnapshot(
    string AccountId,
    string ThreadId,
    string SenderName,
    string SenderEmail,
    string Subject,
    string Snippet,
    DateTimeOffset ReceivedAt,
    bool LastMessageFromUser,
    bool RepliedBefore,
    IReadOnlyList<string> Labels,
    string PlainText);

public sealed record ThreadDecision(
    string AccountId,
    string ThreadId,
    DecisionAction Action,
    string Reason,
    string? CategoryName,
    double Confidence)
{
    public bool ShouldArchive => Action == DecisionAction.Archive;
}

public sealed record UndoPoint(
    string AccountId,
    string LabelName,
    DateOnly Date,
    int ThreadCount,
    string RunId);

public sealed record RunRecord(
    string Id,
    RunMode Mode,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int Kept,
    int Archived,
    int NeedsReview,
    string Summary,
    string? Error);

public sealed record CategoryRule(
    string Name,
    string Description,
    string HexColor,
    string Prefix);

public sealed record ProviderConfig(
    ProviderKind Kind,
    string Model,
    bool Enabled);

public sealed record DraftRecord(
    string AccountId,
    string ThreadId,
    string? ProviderDraftId,
    string ToEmail,
    string Subject,
    string Body,
    string OriginalBody,
    DateTimeOffset CreatedAt);

public sealed record LearningNote(
    string Id,
    string Source,
    string Text,
    DateTimeOffset CreatedAt,
    bool Rejected = false);

public sealed record AppSettings(
    int GraceDays,
    int ScheduleHour,
    int ScheduleMinute,
    IReadOnlyList<DayOfWeek> ScheduleDays,
    bool NotifyOnRun,
    ProviderConfig Provider,
    int RecentlyArchivedDays)
{
    public static AppSettings Default => new(
        GraceDays: 0,
        ScheduleHour: 7,
        ScheduleMinute: 0,
        ScheduleDays: new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        },
        NotifyOnRun: true,
        Provider: new ProviderConfig(ProviderKind.OpenAi, "gpt-5.4-mini", true),
        RecentlyArchivedDays: 30);
}

public sealed record RunProgress(
    string RunId,
    string Message,
    int Completed,
    int Total);

public sealed record OpenLoopItem(
    AccountProfile Account,
    ThreadSnapshot Thread,
    ThreadDecision Decision);

public sealed record ScratchedState(
    DateTimeOffset UpdatedAt,
    string? LastRunId,
    IReadOnlyList<OpenLoopItem> OpenLoops,
    IReadOnlyList<UndoPoint> UndoPoints)
{
    public static ScratchedState Empty => new(
        DateTimeOffset.MinValue,
        null,
        Array.Empty<OpenLoopItem>(),
        Array.Empty<UndoPoint>());
}
