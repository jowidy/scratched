namespace Scratched.Core.Engine;

public sealed class InboxClassifier : IInboxClassifier
{
    private readonly IAiProvider _provider;

    public InboxClassifier(IAiProvider provider)
    {
        _provider = provider;
    }

    public async Task<ThreadDecision> ClassifyAsync(
        ThreadSnapshot thread,
        string policy,
        IReadOnlyList<CategoryRule> categories,
        CancellationToken cancellationToken)
    {
        if (thread.LastMessageFromUser)
        {
            return new ThreadDecision(
                thread.AccountId,
                thread.ThreadId,
                DecisionAction.Archive,
                "The latest message appears to be from the user, so the ball is no longer in their court.",
                null,
                0.88);
        }

        var decision = await _provider.DecideAsync(thread, policy, categories, cancellationToken);
        if (string.IsNullOrWhiteSpace(decision.Reason))
        {
            return decision with
            {
                Action = DecisionAction.Review,
                Reason = "Provider returned no reason; kept for review.",
                Confidence = 0
            };
        }

        return decision;
    }
}

