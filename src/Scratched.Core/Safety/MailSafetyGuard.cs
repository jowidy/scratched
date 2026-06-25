namespace Scratched.Core.Safety;

public sealed class MailSafetyGuard
{
    public void EnsureArchiveRequest(string undoLabel, string? categoryLabel)
    {
        if (!ScratchedLabels.IsUndoLabel(undoLabel))
        {
            throw new InvalidOperationException("Archive operations require a Scratched undo label.");
        }

        if (categoryLabel is not null && !ScratchedLabels.IsScratchedOwned(categoryLabel))
        {
            throw new InvalidOperationException("Scratched can only apply category labels that it owns.");
        }
    }

    public void EnsureRestoreRequest(string undoLabel)
    {
        if (!ScratchedLabels.IsUndoLabel(undoLabel))
        {
            throw new InvalidOperationException("Undo operations require a Scratched undo label.");
        }
    }

    public ThreadDecision Normalize(ThreadSnapshot thread, ThreadDecision decision)
    {
        if (decision.AccountId != thread.AccountId || decision.ThreadId != thread.ThreadId)
        {
            return new ThreadDecision(
                thread.AccountId,
                thread.ThreadId,
                DecisionAction.Review,
                "Provider returned a decision for the wrong thread.",
                null,
                0);
        }

        if (thread.LastMessageFromUser && decision.Action == DecisionAction.Keep)
        {
            return decision with
            {
                Action = DecisionAction.Archive,
                Reason = "Latest message is already from the user; treated as handled unless a later run sees a new reply."
            };
        }

        if (decision.Confidence < 0.55 && decision.Action == DecisionAction.Archive)
        {
            return decision with
            {
                Action = DecisionAction.Review,
                Reason = $"Low-confidence archive blocked: {decision.Reason}"
            };
        }

        return decision;
    }
}

