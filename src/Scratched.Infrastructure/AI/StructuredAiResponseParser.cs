using System.Text.Json;
using Scratched.Core;

namespace Scratched.Infrastructure.AI;

public static class StructuredAiResponseParser
{
    public static ThreadDecision ParseDecision(ThreadSnapshot thread, string json)
    {
        var candidate = ExtractJsonObject(json);
        using var document = JsonDocument.Parse(candidate);
        var root = document.RootElement;

        var actionText = GetString(root, "action") ?? "review";
        var action = actionText.Trim().ToLowerInvariant() switch
        {
            "keep" => DecisionAction.Keep,
            "archive" => DecisionAction.Archive,
            "set_aside" => DecisionAction.Archive,
            "review" => DecisionAction.Review,
            _ => DecisionAction.Review
        };

        var confidence = GetDouble(root, "confidence") ?? 0.5;
        confidence = Math.Clamp(confidence, 0, 1);

        return new ThreadDecision(
            thread.AccountId,
            thread.ThreadId,
            action,
            GetString(root, "reason") ?? "No reason supplied.",
            EmptyToNull(GetString(root, "category")),
            confidence);
    }

    public static string ExtractOpenAiText(string responseJson)
    {
        using var document = JsonDocument.Parse(responseJson);
        if (document.RootElement.TryGetProperty("output_text", out var outputText))
        {
            return outputText.GetString() ?? string.Empty;
        }

        foreach (var text in EnumerateTextNodes(document.RootElement))
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return responseJson;
    }

    public static string ExtractAnthropicText(string responseJson)
    {
        using var document = JsonDocument.Parse(responseJson);
        if (document.RootElement.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in content.EnumerateArray())
            {
                if (item.TryGetProperty("text", out var text))
                {
                    return text.GetString() ?? string.Empty;
                }
            }
        }

        return responseJson;
    }

    private static IEnumerable<string> EnumerateTextNodes(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Name is "text" or "output_text" && property.Value.ValueKind == JsonValueKind.String)
                {
                    yield return property.Value.GetString() ?? string.Empty;
                }

                foreach (var child in EnumerateTextNodes(property.Value))
                {
                    yield return child;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var childElement in element.EnumerateArray())
            {
                foreach (var child in EnumerateTextNodes(childElement))
                {
                    yield return child;
                }
            }
        }
    }

    private static string ExtractJsonObject(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
        {
            return trimmed;
        }

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        if (start >= 0 && end > start)
        {
            return trimmed[start..(end + 1)];
        }

        throw new JsonException("No JSON object was found in the provider response.");
    }

    private static string? GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static double? GetDouble(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var value))
        {
            return value;
        }

        return property.ValueKind == JsonValueKind.String && double.TryParse(property.GetString(), out var parsed)
            ? parsed
            : null;
    }

    private static string? EmptyToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

