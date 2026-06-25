using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Services;
using Scratched.Core;
using Scratched.Infrastructure.Storage;

namespace Scratched.Infrastructure.Mail;

public sealed class GmailServiceFactory
{
    private static readonly string[] Scopes =
    {
        GmailService.Scope.GmailModify,
        GmailService.Scope.GmailCompose,
        GmailService.Scope.GmailSettingsBasic
    };

    private readonly ISecretStore _secretStore;

    public GmailServiceFactory(ISecretStore secretStore)
    {
        _secretStore = secretStore;
    }

    public async Task<GmailService> CreateAsync(AccountProfile account, CancellationToken cancellationToken)
    {
        var clientJson = await _secretStore.ReadSecretAsync("google-client-secret-json", cancellationToken);
        if (string.IsNullOrWhiteSpace(clientJson))
        {
            throw new InvalidOperationException("Google OAuth desktop client JSON is not configured.");
        }

        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(clientJson));
        var secrets = GoogleClientSecrets.FromStream(stream).Secrets;
        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets,
            Scopes,
            account.Id,
            cancellationToken,
            new ProtectedGoogleDataStore(_secretStore));

        return new GmailService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "Scratched"
        });
    }
}

