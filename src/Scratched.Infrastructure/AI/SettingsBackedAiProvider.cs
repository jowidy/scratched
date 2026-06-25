using Scratched.Core;

namespace Scratched.Infrastructure.AI;

public sealed class SettingsBackedAiProvider : IAiProvider
{
    private readonly ISettingsStore _settingsStore;
    private readonly HttpClient _httpClient;
    private readonly ISecretStore _secretStore;

    public SettingsBackedAiProvider(ISettingsStore settingsStore, HttpClient httpClient, ISecretStore secretStore)
    {
        _settingsStore = settingsStore;
        _httpClient = httpClient;
        _secretStore = secretStore;
    }

    public ProviderKind Kind => ProviderKind.OpenAi;

    public async Task<ThreadDecision> DecideAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken)
    {
        var provider = await CreateActiveProviderAsync(cancellationToken);
        return await provider.DecideAsync(thread, policy, categories, cancellationToken);
    }

    public async Task<string> DraftReplyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<LearningNote> learning,
        string? steer,
        CancellationToken cancellationToken)
    {
        var provider = await CreateActiveProviderAsync(cancellationToken);
        return await provider.DraftReplyAsync(thread, policy, learning, steer, cancellationToken);
    }

    private async Task<IAiProvider> CreateActiveProviderAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        return settings.Provider.Kind switch
        {
            ProviderKind.Anthropic => new AnthropicProvider(_httpClient, _secretStore, settings.Provider.Model),
            _ => new OpenAiProvider(_httpClient, _secretStore, settings.Provider.Model)
        };
    }
}

