using System.Text.Json;
using Scratched.Core;
using Scratched.Core.Safety;

namespace Scratched.Infrastructure.Storage;

public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly AppPaths _paths;

    public JsonSettingsStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.SettingsPath))
        {
            await SaveAsync(AppSettings.Default, cancellationToken);
            return AppSettings.Default;
        }

        await using var stream = File.OpenRead(_paths.SettingsPath);
        return await JsonSerializer.DeserializeAsync<AppSettings>(stream, Options, cancellationToken)
            ?? AppSettings.Default;
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await using var stream = File.Create(_paths.SettingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, Options, cancellationToken);
    }
}

public sealed class MarkdownPolicyStore : IPolicyStore
{
    private readonly AppPaths _paths;

    public MarkdownPolicyStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<string> LoadPolicyAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.PolicyPath))
        {
            await SavePolicyAsync(DefaultContent.Policy, cancellationToken);
            return DefaultContent.Policy;
        }

        var policy = await File.ReadAllTextAsync(_paths.PolicyPath, cancellationToken);
        return string.IsNullOrWhiteSpace(policy) ? DefaultContent.Policy : policy;
    }

    public async Task SavePolicyAsync(string policy, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await File.WriteAllTextAsync(_paths.PolicyPath, policy.Trim() + Environment.NewLine, cancellationToken);
    }
}

public sealed class JsonCategoryStore : ICategoryStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly AppPaths _paths;

    public JsonCategoryStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<IReadOnlyList<CategoryRule>> LoadCategoriesAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.CategoriesPath))
        {
            await SaveCategoriesAsync(DefaultContent.Categories, cancellationToken);
            return DefaultContent.Categories;
        }

        await using var stream = File.OpenRead(_paths.CategoriesPath);
        return await JsonSerializer.DeserializeAsync<IReadOnlyList<CategoryRule>>(stream, Options, cancellationToken)
            ?? DefaultContent.Categories;
    }

    public async Task SaveCategoriesAsync(IReadOnlyList<CategoryRule> categories, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await using var stream = File.Create(_paths.CategoriesPath);
        await JsonSerializer.SerializeAsync(stream, categories, Options, cancellationToken);
    }
}

public sealed class JsonLearningStore : ILearningStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly AppPaths _paths;

    public JsonLearningStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<IReadOnlyList<LearningNote>> LoadNotesAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.LearningPath))
        {
            return Array.Empty<LearningNote>();
        }

        await using var stream = File.OpenRead(_paths.LearningPath);
        return await JsonSerializer.DeserializeAsync<IReadOnlyList<LearningNote>>(stream, Options, cancellationToken)
            ?? Array.Empty<LearningNote>();
    }

    public async Task AddNoteAsync(LearningNote note, CancellationToken cancellationToken)
    {
        var notes = (await LoadNotesAsync(cancellationToken)).ToList();
        notes.Add(note);
        await using var stream = File.Create(_paths.LearningPath);
        await JsonSerializer.SerializeAsync(stream, notes, Options, cancellationToken);
    }
}

public sealed class JsonAccountRegistry
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly AppPaths _paths;

    public JsonAccountRegistry(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<IReadOnlyList<AccountProfile>> LoadAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.AccountsPath))
        {
            await SaveAsync(Array.Empty<AccountProfile>(), cancellationToken);
            return Array.Empty<AccountProfile>();
        }

        await using var stream = File.OpenRead(_paths.AccountsPath);
        return await JsonSerializer.DeserializeAsync<IReadOnlyList<AccountProfile>>(stream, Options, cancellationToken)
            ?? Array.Empty<AccountProfile>();
    }

    public async Task SaveAsync(IReadOnlyList<AccountProfile> accounts, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await using var stream = File.Create(_paths.AccountsPath);
        await JsonSerializer.SerializeAsync(stream, accounts, Options, cancellationToken);
    }
}

public sealed class JsonStateStore : IStateStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly AppPaths _paths;

    public JsonStateStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<ScratchedState> LoadAsync(CancellationToken cancellationToken)
    {
        _paths.Ensure();
        if (!File.Exists(_paths.StatePath))
        {
            return ScratchedState.Empty;
        }

        await using var stream = File.OpenRead(_paths.StatePath);
        return await JsonSerializer.DeserializeAsync<ScratchedState>(stream, Options, cancellationToken)
            ?? ScratchedState.Empty;
    }

    public async Task SaveAsync(ScratchedState state, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        await using var stream = File.Create(_paths.StatePath);
        await JsonSerializer.SerializeAsync(stream, state, Options, cancellationToken);
    }
}
