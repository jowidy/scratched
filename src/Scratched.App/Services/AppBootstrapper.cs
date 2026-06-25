using System.IO;
using System.Net.Http;
using Scratched.Core;
using Scratched.Core.Engine;
using Scratched.Core.Safety;
using Scratched.Infrastructure;
using Scratched.Infrastructure.AI;
using Scratched.Infrastructure.Mail;
using Scratched.Infrastructure.Scheduling;
using Scratched.Infrastructure.Storage;

namespace Scratched.App.Services;

public sealed class AppBootstrapper
{
    public AppBootstrapper()
    {
        Paths = new AppPaths();
        Paths.Ensure();

        SecretStore = new DpapiSecretStore(Paths);
        SettingsStore = new JsonSettingsStore(Paths);
        PolicyStore = new MarkdownPolicyStore(Paths);
        CategoryStore = new JsonCategoryStore(Paths);
        LearningStore = new JsonLearningStore(Paths);
        StateStore = new JsonStateStore(Paths);
        AccountRegistry = new JsonAccountRegistry(Paths);
        RunLedger = new SqliteRunLedger(Paths);
        Guard = new MailSafetyGuard();
        GmailProvider = new GmailMailProvider(
            AccountRegistry,
            new GmailServiceFactory(SecretStore),
            new GmailQueryBuilder(),
            Guard);
        MailProvider = GmailProvider;
        AiProvider = new SettingsBackedAiProvider(SettingsStore, new HttpClient(), SecretStore);
        Classifier = new InboxClassifier(AiProvider);
        ReplyDrafter = new ReplyDrafter(AiProvider, LearningStore, PolicyStore);
        NotificationService = new WindowsNotificationService();
        SweepService = new InboxSweepService(
            MailProvider,
            Classifier,
            RunLedger,
            PolicyStore,
            CategoryStore,
            SettingsStore,
            NotificationService,
            StateStore,
            Guard);

        var exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Scratched.exe");
        Scheduler = new WindowsTaskScheduler(exe);
    }

    public AppPaths Paths { get; }

    public ISecretStore SecretStore { get; }

    public ISettingsStore SettingsStore { get; }

    public IPolicyStore PolicyStore { get; }

    public ICategoryStore CategoryStore { get; }

    public ILearningStore LearningStore { get; }

    public IStateStore StateStore { get; }

    public JsonAccountRegistry AccountRegistry { get; }

    public IRunLedger RunLedger { get; }

    public MailSafetyGuard Guard { get; }

    public IMailProvider MailProvider { get; }

    public GmailMailProvider GmailProvider { get; }

    public IAiProvider AiProvider { get; }

    public IInboxClassifier Classifier { get; }

    public IReplyDrafter ReplyDrafter { get; }

    public INotificationService NotificationService { get; }

    public InboxSweepService SweepService { get; }

    public IScheduler Scheduler { get; }

    public async Task SmokeTestAsync()
    {
        await RunLedger.InitializeAsync(CancellationToken.None);
        await SettingsStore.LoadAsync(CancellationToken.None);
        await PolicyStore.LoadPolicyAsync(CancellationToken.None);
        await CategoryStore.LoadCategoriesAsync(CancellationToken.None);
        await SecretStore.SaveSecretAsync("smoke-test", "ok", CancellationToken.None);
        var secret = await SecretStore.ReadSecretAsync("smoke-test", CancellationToken.None);
        if (secret != "ok")
        {
            throw new InvalidOperationException("DPAPI secret roundtrip failed.");
        }
    }
}
