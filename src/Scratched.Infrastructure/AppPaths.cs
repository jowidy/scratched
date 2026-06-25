namespace Scratched.Infrastructure;

public sealed class AppPaths
{
    public AppPaths(string? root = null)
    {
        Root = root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Scratched");
        Data = Path.Combine(Root, "data");
        Secrets = Path.Combine(Root, "secrets");
        Logs = Path.Combine(Root, "logs");
        Cache = Path.Combine(Root, "cache");
    }

    public string Root { get; }

    public string Data { get; }

    public string Secrets { get; }

    public string Logs { get; }

    public string Cache { get; }

    public string DatabasePath => Path.Combine(Root, "scratched.db");

    public string SettingsPath => Path.Combine(Data, "settings.json");

    public string AccountsPath => Path.Combine(Data, "accounts.json");

    public string PolicyPath => Path.Combine(Data, "policy.md");

    public string CategoriesPath => Path.Combine(Data, "categories.json");

    public string LearningPath => Path.Combine(Data, "learning.json");

    public string StatePath => Path.Combine(Data, "state.json");

    public void Ensure()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Secrets);
        Directory.CreateDirectory(Logs);
        Directory.CreateDirectory(Cache);
    }
}
