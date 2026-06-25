using Scratched.Core.Safety;

namespace Scratched.Core.Engine;

public sealed class InboxSweepService
{
    private readonly IMailProvider _mailProvider;
    private readonly IInboxClassifier _classifier;
    private readonly IRunLedger _ledger;
    private readonly IPolicyStore _policyStore;
    private readonly ICategoryStore _categoryStore;
    private readonly ISettingsStore _settingsStore;
    private readonly INotificationService _notificationService;
    private readonly IStateStore _stateStore;
    private readonly MailSafetyGuard _guard;

    public InboxSweepService(
        IMailProvider mailProvider,
        IInboxClassifier classifier,
        IRunLedger ledger,
        IPolicyStore policyStore,
        ICategoryStore categoryStore,
        ISettingsStore settingsStore,
        INotificationService notificationService,
        IStateStore stateStore,
        MailSafetyGuard guard)
    {
        _mailProvider = mailProvider;
        _classifier = classifier;
        _ledger = ledger;
        _policyStore = policyStore;
        _categoryStore = categoryStore;
        _settingsStore = settingsStore;
        _notificationService = notificationService;
        _stateStore = stateStore;
        _guard = guard;
    }

    public async Task<RunRecord> RunAsync(
        RunMode mode,
        IProgress<RunProgress>? progress,
        CancellationToken cancellationToken)
    {
        await _ledger.InitializeAsync(cancellationToken);

        var startedAt = DateTimeOffset.Now;
        var runId = ScratchedLabels.BuildRunId(startedAt);
        var run = new RunRecord(runId, mode, startedAt, null, 0, 0, 0, "Starting", null);
        await _ledger.SaveRunAsync(run, cancellationToken);

        var policy = await _policyStore.LoadPolicyAsync(cancellationToken);
        var categories = await _categoryStore.LoadCategoriesAsync(cancellationToken);
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var accounts = await _mailProvider.GetAccountsAsync(cancellationToken);
        var enabledAccounts = accounts.Where(account => account.Enabled).ToArray();

        var kept = 0;
        var archived = 0;
        var review = 0;
        var processed = 0;
        var allThreads = new List<(AccountProfile Account, ThreadSnapshot Thread)>();
        var openLoops = new List<OpenLoopItem>();
        var undoPoints = new List<UndoPoint>();

        foreach (var account in enabledAccounts)
        {
            var threads = await _mailProvider.GetInboxThreadsAsync(account, settings.GraceDays, cancellationToken);
            allThreads.AddRange(threads.Select(thread => (account, thread)));
        }

        foreach (var (account, thread) in allThreads)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new RunProgress(runId, $"Reading {thread.Subject}", processed, allThreads.Count));

            var decision = await _classifier.ClassifyAsync(thread, policy, categories, cancellationToken);
            decision = _guard.Normalize(thread, decision);

            var undoLabel = ScratchedLabels.Undo(startedAt, runId);
            var categoryLabel = decision.CategoryName is null ? null : ScratchedLabels.Category(decision.CategoryName);

            if (decision.Action == DecisionAction.Archive)
            {
                _guard.EnsureArchiveRequest(undoLabel, categoryLabel);
                if (mode == RunMode.Live)
                {
                    await _mailProvider.ArchiveThreadAsync(account, thread, undoLabel, categoryLabel, cancellationToken);
                }

                archived++;
            }
            else if (decision.Action == DecisionAction.Keep)
            {
                kept++;
                openLoops.Add(new OpenLoopItem(account, thread, decision));
            }
            else
            {
                review++;
                openLoops.Add(new OpenLoopItem(account, thread, decision));
            }

            await _ledger.SaveDecisionAsync(runId, thread, decision, undoLabel, cancellationToken);
            processed++;
        }

        foreach (var account in enabledAccounts)
        {
            try
            {
                undoPoints.AddRange(await _mailProvider.GetUndoPointsAsync(account, cancellationToken));
            }
            catch
            {
                // State refresh must not fail a completed sweep just because undo metadata is unavailable.
            }
        }

        var summary = mode == RunMode.DryRun
            ? $"Dry run: {kept} kept, {archived} would be set aside, {review} need review"
            : $"{kept} kept, {archived} set aside, {review} need review";

        run = run with
        {
            FinishedAt = DateTimeOffset.Now,
            Kept = kept,
            Archived = archived,
            NeedsReview = review,
            Summary = summary
        };
        await _ledger.SaveRunAsync(run, cancellationToken);
        await _stateStore.SaveAsync(new ScratchedState(DateTimeOffset.Now, runId, openLoops, undoPoints), cancellationToken);

        if (settings.NotifyOnRun && mode == RunMode.Live)
        {
            await _notificationService.NotifyRunCompleteAsync(run, cancellationToken);
        }

        progress?.Report(new RunProgress(runId, summary, processed, allThreads.Count));
        return run;
    }
}
