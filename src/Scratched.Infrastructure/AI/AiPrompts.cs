using System.Text;
using Scratched.Core;

namespace Scratched.Infrastructure.AI;

public static class AiPrompts
{
    public static string BuildDecisionPrompt(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories)
    {
        var builder = new StringBuilder();
        builder.AppendLine("You are Scratched, a local Windows inbox safety agent.");
        builder.AppendLine("Classify exactly one Gmail thread. Use the user's policy. When uncertain, choose review.");
        builder.AppendLine("Return only JSON with: action (keep|archive|review), reason, category, confidence.");
        builder.AppendLine();
        builder.AppendLine("Policy:");
        builder.AppendLine(policy);
        builder.AppendLine();
        builder.AppendLine("Categories:");
        foreach (var category in categories)
        {
            builder.AppendLine($"- {category.Name}: {category.Description}");
        }

        builder.AppendLine();
        builder.AppendLine("Thread:");
        builder.AppendLine($"From: {thread.SenderName} <{thread.SenderEmail}>");
        builder.AppendLine($"Subject: {thread.Subject}");
        builder.AppendLine($"Received: {thread.ReceivedAt:O}");
        builder.AppendLine($"Last message from user: {thread.LastMessageFromUser}");
        builder.AppendLine($"User replied before: {thread.RepliedBefore}");
        builder.AppendLine("Body:");
        builder.AppendLine(TrimForPrompt(thread.PlainText, 12000));
        return builder.ToString();
    }

    public static string BuildDraftPrompt(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<LearningNote> learning,
        string? steer)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Draft a concise, useful reply. Do not send it. Do not invent facts.");
        builder.AppendLine("The user will review and edit before anything is sent.");
        builder.AppendLine();
        builder.AppendLine("Policy/context:");
        builder.AppendLine(policy);
        if (!string.IsNullOrWhiteSpace(steer))
        {
            builder.AppendLine();
            builder.AppendLine("User steering:");
            builder.AppendLine(steer);
        }

        var activeLearning = learning.Where(note => !note.Rejected).TakeLast(20).ToArray();
        if (activeLearning.Length > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Voice notes:");
            foreach (var note in activeLearning)
            {
                builder.AppendLine("- " + note.Text);
            }
        }

        builder.AppendLine();
        builder.AppendLine("Thread:");
        builder.AppendLine($"From: {thread.SenderName} <{thread.SenderEmail}>");
        builder.AppendLine($"Subject: {thread.Subject}");
        builder.AppendLine(TrimForPrompt(thread.PlainText, 14000));
        return builder.ToString();
    }

    private static string TrimForPrompt(string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return text;
        }

        return text[..maxChars] + "\n[trimmed]";
    }
}

