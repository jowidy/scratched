using System.Text.Json;
using Google.Apis.Util.Store;
using Scratched.Core;

namespace Scratched.Infrastructure.Storage;

public sealed class ProtectedGoogleDataStore : IDataStore
{
    private readonly ISecretStore _secretStore;

    public ProtectedGoogleDataStore(ISecretStore secretStore)
    {
        _secretStore = secretStore;
    }

    public Task ClearAsync()
    {
        return Task.CompletedTask;
    }

    public Task DeleteAsync<T>(string key)
    {
        return Task.CompletedTask;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _secretStore.ReadSecretAsync("google-token-" + key, CancellationToken.None);
        return value is null ? default : JsonSerializer.Deserialize<T>(value);
    }

    public Task StoreAsync<T>(string key, T value)
    {
        var json = JsonSerializer.Serialize(value);
        return _secretStore.SaveSecretAsync("google-token-" + key, json, CancellationToken.None);
    }
}

