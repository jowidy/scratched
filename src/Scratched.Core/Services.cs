namespace Scratched.Core;

public interface IMailProvider
{
    Task<IReadOnlyList<AccountProfile>> GetAccountsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ThreadSnapshot>> GetInboxThreadsAsync(
        AccountProfile account,
        int graceDays,
        CancellationToken cancellationToken);

    Task ArchiveThreadAsync(
        AccountProfile account,
        ThreadSnapshot thread,
        string undoLabel,
        string? categoryLabel,
        CancellationToken cancellationToken);

    Task RestoreUndoLabelAsync(
        AccountProfile account,
        string undoLabel,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<UndoPoint>> GetUndoPointsAsync(
        AccountProfile account,
        CancellationToken cancellationToken);

    Task<DraftRecord> CreateDraftAsync(
        AccountProfile account,
        string threadId,
        string body,
        CancellationToken cancellationToken);

    Task SendDraftAsync(
        AccountProfile account,
        DraftRecord draft,
        CancellationToken cancellationToken);
}

public interface IAiProvider
{
    ProviderKind Kind { get; }

    Task<ThreadDecision> DecideAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken);

    Task<string> DraftReplyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<LearningNote> learning,
        string? steer,
        CancellationToken cancellationToken);
}

public interface IInboxClassifier
{
    Task<ThreadDecision> ClassifyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken);
}

public interface IReplyDrafter
{
    Task<DraftRecord> DraftAsync(
        AccountProfile account,
        ThreadSnapshot thread,
        string? steer,
        CancellationToken cancellationToken);
}

public interface IRunLedger
{
    Task InitializeAsync(CancellationToken cancellationToken);

    Task SaveRunAsync(RunRecord run, CancellationToken cancellationToken);

    Task SaveDecisionAsync(
        string runId,
        ThreadSnapshot thread,
        ThreadDecision decision,
        string undoLabel,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RunRecord>> GetRecentRunsAsync(int count, CancellationToken cancellationToken);
}

public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}

public interface IPolicyStore
{
    Task<string> LoadPolicyAsync(CancellationToken cancellationToken);

    Task SavePolicyAsync(string policy, CancellationToken cancellationToken);
}

public interface ICategoryStore
{
    Task<IReadOnlyList<CategoryRule>> LoadCategoriesAsync(CancellationToken cancellationToken);

    Task SaveCategoriesAsync(IReadOnlyList<CategoryRule> categories, CancellationToken cancellationToken);
}

public interface ILearningStore
{
    Task<IReadOnlyList<LearningNote>> LoadNotesAsync(CancellationToken cancellationToken);

    Task AddNoteAsync(LearningNote note, CancellationToken cancellationToken);
}

public interface IStateStore
{
    Task<ScratchedState> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(ScratchedState state, CancellationToken cancellationToken);
}

public interface ISecretStore
{
    Task SaveSecretAsync(string name, string value, CancellationToken cancellationToken);

    Task<string?> ReadSecretAsync(string name, CancellationToken cancellationToken);

    Task<bool> HasSecretAsync(string name, CancellationToken cancellationToken);
}

public interface IScheduler
{
    Task InstallAsync(AppSettings settings, CancellationToken cancellationToken);

    Task RemoveAsync(CancellationToken cancellationToken);
}

public interface INotificationService
{
    Task NotifyRunCompleteAsync(RunRecord run, CancellationToken cancellationToken);
}
