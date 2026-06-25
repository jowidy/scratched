using System.Text;
using System.Text.Json;
using Scratched.Core;

namespace Scratched.Infrastructure.AI;

public sealed class AnthropicProvider : IAiProvider
{
    private static readonly Uri Endpoint = new("https://api.anthropic.com/v1/messages");
    private readonly HttpClient _httpClient;
    private readonly ISecretStore _secretStore;
    private readonly string _model;

    public AnthropicProvider(HttpClient httpClient, ISecretStore secretStore, string model = "claude-sonnet-4-5")
    {
        _httpClient = httpClient;
        _secretStore = secretStore;
        _model = model;
    }

    public ProviderKind Kind => ProviderKind.Anthropic;

    public async Task<ThreadDecision> DecideAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken)
    {
        var prompt = AiPrompts.BuildDecisionPrompt(thread, policy, categories);
        var json = await PostAsync(prompt + "\nReturn JSON only.", cancellationToken);
        return StructuredAiResponseParser.ParseDecision(thread, StructuredAiResponseParser.ExtractAnthropicText(json));
    }

    public async Task<string> DraftReplyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<LearningNote> learning,
        string? steer,
        CancellationToken cancellationToken)
    {
        var prompt = AiPrompts.BuildDraftPrompt(thread, policy, learning, steer);
        var json = await PostAsync(prompt, cancellationToken);
        return StructuredAiResponseParser.ExtractAnthropicText(json).Trim();
    }

    private async Task<string> PostAsync(string prompt, CancellationToken cancellationToken)
    {
        var apiKey = await _secretStore.ReadSecretAsync("anthropic-api-key", cancellationToken);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Anthropic API key is not configured.");
        }

        var payload = new
        {
            model = _model,
            max_tokens = 1200,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Anthropic request failed ({(int)response.StatusCode}): {responseBody}");
        }

        return responseBody;
    }
}

