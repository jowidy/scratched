using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Scratched.Core;

namespace Scratched.Infrastructure.Storage;

[SupportedOSPlatform("windows")]
public sealed class DpapiSecretStore : ISecretStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Scratched.local.secret.v1");
    private readonly AppPaths _paths;

    public DpapiSecretStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task SaveSecretAsync(string name, string value, CancellationToken cancellationToken)
    {
        _paths.Ensure();
        var plain = Encoding.UTF8.GetBytes(value);
        var protectedBytes = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
        var file = PathFor(name);
        await File.WriteAllBytesAsync(file, protectedBytes, cancellationToken);
    }

    public async Task<string?> ReadSecretAsync(string name, CancellationToken cancellationToken)
    {
        var file = PathFor(name);
        if (!File.Exists(file))
        {
            return null;
        }

        var protectedBytes = await File.ReadAllBytesAsync(file, cancellationToken);
        var plain = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plain);
    }

    public Task<bool> HasSecretAsync(string name, CancellationToken cancellationToken)
    {
        return Task.FromResult(File.Exists(PathFor(name)));
    }

    private string PathFor(string name)
    {
        var safe = string.Concat(name.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
        return Path.Combine(_paths.Secrets, safe + ".bin");
    }
}

