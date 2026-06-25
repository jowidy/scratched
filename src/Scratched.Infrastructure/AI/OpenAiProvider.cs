using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Scratched.Core;

namespace Scratched.Infrastructure.AI;

public sealed class OpenAiProvider : IAiProvider
{
    private static readonly Uri Endpoint = new("https://api.openai.com/v1/responses");
    private readonly HttpClient _httpClient;
    private readonly ISecretStore _secretStore;
    private readonly string _model;

    public OpenAiProvider(HttpClient httpClient, ISecretStore secretStore, string model = "gpt-5.4-mini")
    {
        _httpClient = httpClient;
        _secretStore = secretStore;
        _model = model;
    }

    public ProviderKind Kind => ProviderKind.OpenAi;

    public async Task<ThreadDecision> DecideAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken)
    {
        var prompt = AiPrompts.BuildDecisionPrompt(thread, policy, categories);
        var json = await PostAsync(BuildDecisionPayload(prompt), cancellationToken);
        var text = StructuredAiResponseParser.ExtractOpenAiText(json);
        return StructuredAiResponseParser.ParseDecision(thread, text);
    }

    public async Task<string> DraftReplyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<LearningNote> learning,
        string? steer,
        CancellationToken cancellationToken)
    {
        var prompt = AiPrompts.BuildDraftPrompt(thread, policy, learning, steer);
        var payload = new
        {
            model = _model,
            store = false,
            input = prompt
        };
        var json = await PostAsync(payload, cancellationToken);
        return StructuredAiResponseParser.ExtractOpenAiText(json).Trim();
    }

    private object BuildDecisionPayload(string prompt)
    {
        return new
        {
            model = _model,
            store = false,
            input = prompt,
            text = new
            {
                format = new
                {
                    type = "json_schema",
                    name = "scratched_thread_decision",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        additionalProperties = false,
                        properties = new
                        {
                            action = new { type = "string", @enum = new[] { "keep", "archive", "review" } },
                            reason = new { type = "string" },
                            category = new { type = new[] { "string", "null" } },
                            confidence = new { type = "number", minimum = 0, maximum = 1 }
                        },
                        required = new[] { "action", "reason", "category", "confidence" }
                    }
                }
            }
        };
    }

    private async Task<string> PostAsync(object payload, CancellationToken cancellationToken)
    {
        var apiKey = await _secretStore.ReadSecretAsync("openai-api-key", cancellationToken);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("OpenAI API key is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        var body = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"OpenAI request failed ({(int)response.StatusCode}): {responseBody}");
        }

        return responseBody;
    }
}

