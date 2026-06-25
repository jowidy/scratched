namespace Scratched.Core.Engine;

public sealed class ReplyDrafter : IReplyDrafter
{
    private readonly IAiProvider _provider;
    private readonly ILearningStore _learningStore;
    private readonly IPolicyStore _policyStore;

    public ReplyDrafter(
        IAiProvider provider,
        ILearningStore learningStore,
        IPolicyStore policyStore)
    {
        _provider = provider;
        _learningStore = learningStore;
        _policyStore = policyStore;
    }

    public async Task<DraftRecord> DraftAsync(
        AccountProfile account,
        ThreadSnapshot thread,
        string? steer,
        CancellationToken cancellationToken)
    {
        var policy = await _policyStore.LoadPolicyAsync(cancellationToken);
        var notes = await _learningStore.LoadNotesAsync(cancellationToken);
        var body = await _provider.DraftReplyAsync(thread, policy, notes, steer, cancellationToken);

        return new DraftRecord(
            account.Id,
            thread.ThreadId,
            null,
            thread.SenderEmail,
            thread.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase)
                ? thread.Subject
                : "Re: " + thread.Subject.TrimStart(),
            body,
            body,
            DateTimeOffset.Now);
    }
}
