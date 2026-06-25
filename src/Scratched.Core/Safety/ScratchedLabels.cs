using System.Text.RegularExpressions;

namespace Scratched.Core.Safety;

public static partial class ScratchedLabels
{
    public const string Root = "Scratched";
    public const string InboxLabelId = "INBOX";
    public const string TrashLabelId = "TRASH";

    public static string BuildRunId(DateTimeOffset timestamp)
    {
        return timestamp.UtcDateTime.ToString("yyyyMMdd-HHmmss");
    }

    public static string Undo(DateTimeOffset timestamp, string runId)
    {
        var safeRunId = SafeSegment(runId);
        return $"{Root}/Undo/{timestamp:yyyy-MM-dd}/{safeRunId}";
    }

    public static string Category(string categoryName)
    {
        return $"{Root}/Category/{SafeSegment(categoryName)}";
    }

    public static string RecentlyArchived => $"{Root}/Recently Set Aside";

    public static bool IsScratchedOwned(string labelName)
    {
        return labelName.Equals(Root, StringComparison.OrdinalIgnoreCase)
            || labelName.StartsWith($"{Root}/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsUndoLabel(string labelName)
    {
        return labelName.StartsWith($"{Root}/Undo/", StringComparison.OrdinalIgnoreCase);
    }

    public static string SafeSegment(string value)
    {
        var cleaned = InvalidLabelChars().Replace(value.Trim(), " ");
        cleaned = Whitespace().Replace(cleaned, " ").Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return "Uncategorized";
        }

        return cleaned.Length <= 64 ? cleaned : cleaned[..64].Trim();
    }

    [GeneratedRegex(@"[/\\:*?""<>|]+")]
    private static partial Regex InvalidLabelChars();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

