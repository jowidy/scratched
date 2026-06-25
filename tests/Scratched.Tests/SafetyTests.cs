using System.Text.Json;
using System.Runtime.Versioning;
using Scratched.Core;
using Scratched.Core.Safety;
using Scratched.Core.Engine;
using Scratched.Infrastructure;
using Scratched.Infrastructure.AI;
using Scratched.Infrastructure.Mail;
using Scratched.Infrastructure.Storage;

namespace Scratched.Tests;

public sealed class SafetyTests
{
    [Fact]
    public void GmailQueryBuilder_AddsGraceWindowWithoutSpamOrTrash()
    {
        var query = new GmailQueryBuilder().BuildInboxQuery(7, new DateOnly(2026, 6, 25));

        Assert.Equal("in:inbox -in:trash -in:spam before:2026/06/18", query);
    }

    [Fact]
    public void ScratchedLabels_AlwaysStayUnderOwnedRoot()
    {
        var undo = ScratchedLabels.Undo(new DateTimeOffset(2026, 6, 25, 7, 0, 0, TimeSpan.Zero), "run/with:bad*chars");
        var category = ScratchedLabels.Category("Client / weird:name");

        Assert.StartsWith("Scratched/Undo/2026-06-25/", undo);
        Assert.DoesNotContain(':', undo);
        Assert.StartsWith("Scratched/Category/", category);
        Assert.True(ScratchedLabels.IsScratchedOwned(category));
    }

    [Fact]
    public void MailSafetyGuard_RejectsArchiveWithoutUndoLabel()
    {
        var guard = new MailSafetyGuard();

        Assert.Throws<InvalidOperationException>(() => guard.EnsureArchiveRequest("Inbox", null));
        Assert.Throws<InvalidOperationException>(() => guard.EnsureArchiveRequest(ScratchedLabels.Undo(DateTimeOffset.Now, "run"), "Client"));
    }

    [Fact]
    public void MailSafetyGuard_BlocksLowConfidenceArchive()
    {
        var thread = SampleThread();
        var decision = new ThreadDecision(thread.AccountId, thread.ThreadId, DecisionAction.Archive, "Maybe", null, 0.2);

        var normalized = new MailSafetyGuard().Normalize(thread, decision);

        Assert.Equal(DecisionAction.Review, normalized.Action);
    }

    [Fact]
    public void MimeComposer_NormalizesSubjectAndBase64UrlEncodes()
    {
        var raw = MimeComposer.ComposeReply("me@example.com", "you@example.com", "Proposal", "Looks good.");
        var decoded = System.Text.Encoding.ASCII.GetString(MimeComposer.Base64UrlDecode(raw));

        Assert.Contains("Subject: Re: Proposal", decoded);
        Assert.Contains("Content-Transfer-Encoding: base64", decoded);
        Assert.DoesNotContain('+', raw);
        Assert.DoesNotContain('/', raw);
    }

    [Fact]
    public void StructuredParser_ParsesProviderJsonAndClampsConfidence()
    {
        var decision = StructuredAiResponseParser.ParseDecision(
            SampleThread(),
            """{"action":"archive","reason":"Receipt only","category":"Finance","confidence":4}""");

        Assert.Equal(DecisionAction.Archive, decision.Action);
        Assert.Equal("Finance", decision.CategoryName);
        Assert.Equal(1, decision.Confidence);
    }

    [Fact]
    public void StructuredParser_FindsOpenAiNestedText()
    {
        var response = """
        {"output":[{"content":[{"type":"output_text","text":"{\"action\":\"keep\",\"reason\":\"question\",\"category\":null,\"confidence\":0.9}"}]}]}
        """;

        var text = StructuredAiResponseParser.ExtractOpenAiText(response);
        var decision = StructuredAiResponseParser.ParseDecision(SampleThread(), text);

        Assert.Equal(DecisionAction.Keep, decision.Action);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public async Task DpapiSecretStore_RoundTripsSecrets()
    {
        var root = Path.Combine(Path.GetTempPath(), "scratched-tests", Guid.NewGuid().ToString("N"));
        var store = new DpapiSecretStore(new AppPaths(root));

        await store.SaveSecretAsync("openai-api-key", "test-secret", CancellationToken.None);
        var restored = await store.ReadSecretAsync("openai-api-key", CancellationToken.None);

        Assert.Equal("test-secret", restored);
    }

    [Fact]
    public async Task SqliteRunLedger_StoresRunsAndDecisions()
    {
        var root = Path.Combine(Path.GetTempPath(), "scratched-tests", Guid.NewGuid().ToString("N"));
        var ledger = new SqliteRunLedger(new AppPaths(root));
        var run = new RunRecord("run-1", RunMode.DryRun, DateTimeOffset.Now, DateTimeOffset.Now, 1, 2, 0, "done", null);

        await ledger.SaveRunAsync(run, CancellationToken.None);
        await ledger.SaveDecisionAsync(
            "run-1",
            SampleThread(),
            new ThreadDecision("work", "thread-1", DecisionAction.Archive, "FYI", null, 0.8),
            ScratchedLabels.Undo(DateTimeOffset.Now, "run-1"),
            CancellationToken.None);

        var runs = await ledger.GetRecentRunsAsync(5, CancellationToken.None);

        Assert.Single(runs);
        Assert.Equal("done", runs[0].Summary);
    }

    [Fact]
    public async Task JsonStateStore_RoundTripsOpenLoops()
    {
        var root = Path.Combine(Path.GetTempPath(), "scratched-tests", Guid.NewGuid().ToString("N"));
        var store = new JsonStateStore(new AppPaths(root));
        var account = new AccountProfile("work", "me@example.com", "Work");
        var thread = SampleThread();
        var decision = new ThreadDecision("work", "thread-1", DecisionAction.Keep, "Needs a reply", "Clients", 0.91);
        var state = new ScratchedState(
            DateTimeOffset.Now,
            "run-1",
            new[] { new OpenLoopItem(account, thread, decision) },
            Array.Empty<UndoPoint>());

        await store.SaveAsync(state, CancellationToken.None);
        var restored = await store.LoadAsync(CancellationToken.None);

        Assert.Single(restored.OpenLoops);
        Assert.Equal("Proposal", restored.OpenLoops[0].Thread.Subject);
    }

    [Fact]
    public async Task ReplyDrafter_DoesNotCreateGmailDraftDuringGeneration()
    {
        var drafter = new ReplyDrafter(
            new FakeAiProvider("Thanks, I will review this today."),
            new FakeLearningStore(),
            new FakePolicyStore());

        var draft = await drafter.DraftAsync(
            new AccountProfile("work", "me@example.com", "Work"),
            SampleThread(),
            null,
            CancellationToken.None);

        Assert.Null(draft.ProviderDraftId);
        Assert.Equal("Thanks, I will review this today.", draft.Body);
    }

    [Fact]
    public async Task InboxSweepService_NotifiesOnlyForLiveRunsWhenEnabled()
    {
        var enabledNotification = new RecordingNotificationService();
        var enabledService = BuildSweepService(enabledNotification, AppSettings.Default with { NotifyOnRun = true });

        await enabledService.RunAsync(RunMode.DryRun, null, CancellationToken.None);
        Assert.Equal(0, enabledNotification.Count);

        await enabledService.RunAsync(RunMode.Live, null, CancellationToken.None);
        Assert.Equal(1, enabledNotification.Count);

        var disabledNotification = new RecordingNotificationService();
        var disabledService = BuildSweepService(disabledNotification, AppSettings.Default with { NotifyOnRun = false });

        await disabledService.RunAsync(RunMode.Live, null, CancellationToken.None);
        Assert.Equal(0, disabledNotification.Count);
    }

    private static ThreadSnapshot SampleThread()
    {
        return new ThreadSnapshot(
            "work",
            "thread-1",
            "Rina Shah",
            "rina@example.com",
            "Proposal",
            "Can you review?",
            DateTimeOffset.Now,
            LastMessageFromUser: false,
            RepliedBefore: true,
            Labels: Array.Empty<string>(),
            PlainText: "Can you review this proposal today?");
    }

    private static InboxSweepService BuildSweepService(INotificationService notificationService, AppSettings settings)
    {
        return new InboxSweepService(
            new FakeMailProvider(),
            new FakeClassifier(),
            new FakeRunLedger(),
            new FakePolicyStore(),
            new FakeCategoryStore(),
            new FakeSettingsStore(settings),
            notificationService,
            new FakeStateStore(),
            new MailSafetyGuard());
    }

    private sealed class FakeAiProvider : IAiProvider
    {
        private readonly string _draft;

        public FakeAiProvider(string draft)
        {
            _draft = draft;
        }

        public ProviderKind Kind => ProviderKind.OpenAi;

        public Task<ThreadDecision> DecideAsync(ThreadSnapshot thread, string policy, IReadOnlyList<CategoryRule> categories, CancellationToken cancellationToken)
        {
            return Task.FromResult(new ThreadDecision(thread.AccountId, thread.ThreadId, DecisionAction.Keep, "Fake", null, 1));
        }

        public Task<string> DraftReplyAsync(ThreadSnapshot thread, string policy, IReadOnlyList<LearningNote> learning, string? steer, CancellationToken cancellationToken)
        {
            return Task.FromResult(_draft);
        }
    }

    private sealed class FakeLearningStore : ILearningStore
    {
        public Task<IReadOnlyList<LearningNote>> LoadNotesAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<LearningNote>>(Array.Empty<LearningNote>());
        }

        public Task AddNoteAsync(LearningNote note, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakePolicyStore : IPolicyStore
    {
        public Task<string> LoadPolicyAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(DefaultContent.Policy);
        }

        public Task SavePolicyAsync(string policy, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCategoryStore : ICategoryStore
    {
        public Task<IReadOnlyList<CategoryRule>> LoadCategoriesAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(DefaultContent.Categories);
        }

        public Task SaveCategoriesAsync(IReadOnlyList<CategoryRule> categories, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSettingsStore : ISettingsStore
    {
        private readonly AppSettings _settings;

        public FakeSettingsStore(AppSettings settings)
        {
            _settings = settings;
        }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_settings);
        }

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMailProvider : IMailProvider
    {
        private readonly AccountProfile _account = new("work", "me@example.com", "Work");

        public Task<IReadOnlyList<AccountProfile>> GetAccountsAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<AccountProfile>>(new[] { _account });
        }

        public Task<IReadOnlyList<ThreadSnapshot>> GetInboxThreadsAsync(AccountProfile account, int graceDays, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<ThreadSnapshot>>(new[] { SampleThread() });
        }

        public Task ArchiveThreadAsync(AccountProfile account, ThreadSnapshot thread, string undoLabel, string? categoryLabel, CancellationToken cancellationToken)
        {
            Assert.True(ScratchedLabels.IsUndoLabel(undoLabel));
            return Task.CompletedTask;
        }

        public Task RestoreUndoLabelAsync(AccountProfile account, string undoLabel, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<UndoPoint>> GetUndoPointsAsync(AccountProfile account, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<UndoPoint>>(Array.Empty<UndoPoint>());
        }

        public Task<DraftRecord> CreateDraftAsync(AccountProfile account, string threadId, string body, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task SendDraftAsync(AccountProfile account, DraftRecord draft, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeClassifier : IInboxClassifier
    {
        public Task<ThreadDecision> ClassifyAsync(ThreadSnapshot thread, string policy, IReadOnlyList<CategoryRule> categories, CancellationToken cancellationToken)
        {
            return Task.FromResult(new ThreadDecision(thread.AccountId, thread.ThreadId, DecisionAction.Archive, "No action required.", null, 0.98));
        }
    }

    private sealed class FakeRunLedger : IRunLedger
    {
        public Task InitializeAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task SaveRunAsync(RunRecord run, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task SaveDecisionAsync(string runId, ThreadSnapshot thread, ThreadDecision decision, string undoLabel, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<RunRecord>> GetRecentRunsAsync(int count, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<RunRecord>>(Array.Empty<RunRecord>());
        }
    }

    private sealed class FakeStateStore : IStateStore
    {
        public ScratchedState? State { get; private set; }

        public Task<ScratchedState> LoadAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(State ?? ScratchedState.Empty);
        }

        public Task SaveAsync(ScratchedState state, CancellationToken cancellationToken)
        {
            State = state;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingNotificationService : INotificationService
    {
        public int Count { get; private set; }

        public Task NotifyRunCompleteAsync(RunRecord run, CancellationToken cancellationToken)
        {
            Count++;
            return Task.CompletedTask;
        }
    }
}
