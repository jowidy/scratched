namespace Scratched.Core.Safety;

public static class DefaultContent
{
    public const string Policy = """
    Keep a thread only when it is still an open loop for me.

    Keep mail when a real person is waiting for my reply or decision, a direct question addressed to me is unanswered, a payment or account issue needs action, a legal or contractual matter is live, or an explicit deadline has a real consequence.

    Set aside newsletters, receipts, confirmations, automated notifications, cold outreach, FYI-only updates, and any thread where the latest meaningful message is already from me.

    When uncertain, keep the thread for review.
    """;

    public static IReadOnlyList<CategoryRule> Categories { get; } = new[]
    {
        new CategoryRule("Clients", "Client requests, approvals, proposals, and project decisions.", "#46D9FF", "CL"),
        new CategoryRule("Finance", "Payments, failed charges, invoices, tax, statements, and account notices.", "#FFCF4A", "FI"),
        new CategoryRule("Legal", "Contracts, disputes, compliance, signatures, and formal notices.", "#FF647C", "LG"),
        new CategoryRule("Operations", "Internal logistics, access, scheduling, delivery, and blockers.", "#8BFFB0", "OP"),
        new CategoryRule("Personal", "Personal correspondence that genuinely needs attention.", "#B69CFF", "PR")
    };
}

