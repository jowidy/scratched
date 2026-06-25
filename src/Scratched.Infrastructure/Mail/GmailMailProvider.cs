using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Scratched.Core;
using Scratched.Core.Safety;
using Scratched.Infrastructure.Storage;
using GmailThread = Google.Apis.Gmail.v1.Data.Thread;

namespace Scratched.Infrastructure.Mail;

public sealed partial class GmailMailProvider : IMailProvider
{
    private readonly JsonAccountRegistry _accountRegistry;
    private readonly GmailServiceFactory _serviceFactory;
    private readonly GmailQueryBuilder _queryBuilder;
    private readonly MailSafetyGuard _guard;

    public GmailMailProvider(
        JsonAccountRegistry accountRegistry,
        GmailServiceFactory serviceFactory,
        GmailQueryBuilder queryBuilder,
        MailSafetyGuard guard)
    {
        _accountRegistry = accountRegistry;
        _serviceFactory = serviceFactory;
        _queryBuilder = queryBuilder;
        _guard = guard;
    }

    public Task<IReadOnlyList<AccountProfile>> GetAccountsAsync(CancellationToken cancellationToken)
    {
        return _accountRegistry.LoadAsync(cancellationToken);
    }

    public async Task<string> GetProfileEmailAsync(AccountProfile account, CancellationToken cancellationToken)
    {
        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var profile = await service.Users.GetProfile("me").ExecuteAsync(cancellationToken);
        return profile.EmailAddress ?? account.Email;
    }

    public async Task<IReadOnlyList<ThreadSnapshot>> GetInboxThreadsAsync(
        AccountProfile account,
        int graceDays,
        CancellationToken cancellationToken)
    {
        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var list = service.Users.Threads.List("me");
        list.Q = _queryBuilder.BuildInboxQuery(graceDays);
        list.IncludeSpamTrash = false;
        list.MaxResults = 100;

        var response = await list.ExecuteAsync(cancellationToken);
        var threads = response.Threads ?? Array.Empty<GmailThread>();
        var snapshots = new List<ThreadSnapshot>();

        foreach (var threadRef in threads.Where(thread => !string.IsNullOrWhiteSpace(thread.Id)))
        {
            var request = service.Users.Threads.Get("me", threadRef.Id);
            request.Format = UsersResource.ThreadsResource.GetRequest.FormatEnum.Full;
            var fullThread = await request.ExecuteAsync(cancellationToken);
            snapshots.Add(ToSnapshot(account, fullThread));
        }

        return snapshots;
    }

    public async Task ArchiveThreadAsync(
        AccountProfile account,
        ThreadSnapshot thread,
        string undoLabel,
        string? categoryLabel,
        CancellationToken cancellationToken)
    {
        _guard.EnsureArchiveRequest(undoLabel, categoryLabel);

        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var labelIds = new List<string> { await EnsureLabelAsync(service, undoLabel, cancellationToken) };
        if (!string.IsNullOrWhiteSpace(categoryLabel))
        {
            labelIds.Add(await EnsureLabelAsync(service, categoryLabel, cancellationToken));
        }

        var modify = new ModifyThreadRequest
        {
            AddLabelIds = labelIds,
            RemoveLabelIds = new[] { ScratchedLabels.InboxLabelId }
        };
        await service.Users.Threads.Modify(modify, "me", thread.ThreadId).ExecuteAsync(cancellationToken);
    }

    public async Task RestoreUndoLabelAsync(
        AccountProfile account,
        string undoLabel,
        CancellationToken cancellationToken)
    {
        _guard.EnsureRestoreRequest(undoLabel);

        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var undoLabelId = await EnsureLabelAsync(service, undoLabel, cancellationToken);
        var list = service.Users.Threads.List("me");
        list.Q = $"label:\"{undoLabel}\"";
        list.IncludeSpamTrash = false;
        list.MaxResults = 500;

        var response = await list.ExecuteAsync(cancellationToken);
        foreach (var thread in response.Threads ?? Array.Empty<GmailThread>())
        {
            if (string.IsNullOrWhiteSpace(thread.Id))
            {
                continue;
            }

            var modify = new ModifyThreadRequest
            {
                AddLabelIds = new[] { ScratchedLabels.InboxLabelId },
                RemoveLabelIds = new[] { undoLabelId }
            };
            await service.Users.Threads.Modify(modify, "me", thread.Id).ExecuteAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<UndoPoint>> GetUndoPointsAsync(
        AccountProfile account,
        CancellationToken cancellationToken)
    {
        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var labels = await service.Users.Labels.List("me").ExecuteAsync(cancellationToken);
        return (labels.Labels ?? Array.Empty<Label>())
            .Where(label => !string.IsNullOrWhiteSpace(label.Name) && ScratchedLabels.IsUndoLabel(label.Name))
            .Select(label => new UndoPoint(
                account.Id,
                label.Name,
                TryParseDate(label.Name, out var date) ? date : DateOnly.FromDateTime(DateTime.Today),
                Convert.ToInt32(label.ThreadsTotal ?? 0),
                label.Name.Split('/').Last()))
            .OrderByDescending(point => point.Date)
            .ToArray();
    }

    public async Task<DraftRecord> CreateDraftAsync(
        AccountProfile account,
        string threadId,
        string body,
        CancellationToken cancellationToken)
    {
        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        var request = service.Users.Threads.Get("me", threadId);
        request.Format = UsersResource.ThreadsResource.GetRequest.FormatEnum.Full;
        var thread = await request.ExecuteAsync(cancellationToken);
        var snapshot = ToSnapshot(account, thread);
        var messageId = FindHeader(thread.Messages?.LastOrDefault(), "Message-ID");
        var references = FindHeader(thread.Messages?.LastOrDefault(), "References");
        var raw = MimeComposer.ComposeReply(
            account.Email,
            snapshot.SenderEmail,
            snapshot.Subject,
            body,
            messageId,
            references);

        var draft = await service.Users.Drafts.Create(new Draft
        {
            Message = new Message
            {
                Raw = raw,
                ThreadId = threadId
            }
        }, "me").ExecuteAsync(cancellationToken);

        return new DraftRecord(
            account.Id,
            threadId,
            draft.Id,
            snapshot.SenderEmail,
            MimeComposer.NormalizeReplySubject(snapshot.Subject),
            body,
            body,
            DateTimeOffset.Now);
    }

    public async Task SendDraftAsync(AccountProfile account, DraftRecord draft, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(draft.ProviderDraftId))
        {
            throw new InvalidOperationException("Draft cannot be sent because it does not have a Gmail draft id.");
        }

        var service = await _serviceFactory.CreateAsync(account, cancellationToken);
        await service.Users.Drafts.Send(new Draft { Id = draft.ProviderDraftId }, "me").ExecuteAsync(cancellationToken);
    }

    private async Task<string> EnsureLabelAsync(GmailService service, string name, CancellationToken cancellationToken)
    {
        var labels = await service.Users.Labels.List("me").ExecuteAsync(cancellationToken);
        var existing = labels.Labels?.FirstOrDefault(label => string.Equals(label.Name, name, StringComparison.Ordinal));
        if (!string.IsNullOrWhiteSpace(existing?.Id))
        {
            return existing.Id;
        }

        var created = await service.Users.Labels.Create(new Label
        {
            Name = name,
            LabelListVisibility = "labelShow",
            MessageListVisibility = "show"
        }, "me").ExecuteAsync(cancellationToken);

        return created.Id;
    }

    private static ThreadSnapshot ToSnapshot(AccountProfile account, GmailThread thread)
    {
        var messages = thread.Messages ?? Array.Empty<Message>();
        var latest = messages.OrderBy(message => message.InternalDate ?? 0).LastOrDefault();
        var sender = ParseAddress(FindHeader(latest, "From"));
        var subject = FindHeader(latest, "Subject") ?? "(no subject)";
        var labels = latest?.LabelIds?.ToArray() ?? Array.Empty<string>();
        var plainText = string.Join(
            Environment.NewLine + Environment.NewLine,
            messages.Select(message => ExtractPlainText(message.Payload)).Where(text => !string.IsNullOrWhiteSpace(text)));

        return new ThreadSnapshot(
            account.Id,
            thread.Id,
            sender.DisplayName,
            sender.Address,
            subject,
            latest?.Snippet ?? string.Empty,
            DateTimeOffset.FromUnixTimeMilliseconds(latest?.InternalDate ?? 0),
            IsFromAccount(latest, account.Email),
            messages.Any(message => IsFromAccount(message, account.Email)),
            labels,
            string.IsNullOrWhiteSpace(plainText) ? latest?.Snippet ?? string.Empty : plainText);
    }

    private static bool IsFromAccount(Message? message, string email)
    {
        var from = ParseAddress(FindHeader(message, "From")).Address;
        return string.Equals(from, email, StringComparison.OrdinalIgnoreCase);
    }

    private static MailAddress ParseAddress(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new MailAddress("unknown@example.invalid", "Unknown sender");
        }

        try
        {
            return new MailAddress(value);
        }
        catch
        {
            var email = EmailRegex().Match(value).Value;
            return string.IsNullOrWhiteSpace(email)
                ? new MailAddress("unknown@example.invalid", value)
                : new MailAddress(email, value.Replace(email, string.Empty).Trim(' ', '<', '>', '"'));
        }
    }

    private static string? FindHeader(Message? message, string name)
    {
        return message?.Payload?.Headers?
            .FirstOrDefault(header => string.Equals(header.Name, name, StringComparison.OrdinalIgnoreCase))
            ?.Value;
    }

    private static string ExtractPlainText(MessagePart? part)
    {
        if (part is null)
        {
            return string.Empty;
        }

        if (string.Equals(part.MimeType, "text/plain", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(part.Body?.Data))
        {
            return Encoding.UTF8.GetString(MimeComposer.Base64UrlDecode(part.Body.Data));
        }

        var child = part.Parts ?? Array.Empty<MessagePart>();
        return string.Join(Environment.NewLine, child.Select(ExtractPlainText));
    }

    private static bool TryParseDate(string labelName, out DateOnly date)
    {
        var pieces = labelName.Split('/');
        if (pieces.Length >= 3 && DateOnly.TryParse(pieces[2], out date))
        {
            return true;
        }

        date = default;
        return false;
    }

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();
}
