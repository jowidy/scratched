using System.Net.Mail;
using System.Text;

namespace Scratched.Infrastructure.Mail;

public static class MimeComposer
{
    public static string ComposeReply(
        string from,
        string to,
        string subject,
        string body,
        string? inReplyTo = null,
        string? references = null)
    {
        using var message = new MailMessage(from, to)
        {
            Subject = NormalizeReplySubject(subject),
            Body = body.Trim() + Environment.NewLine,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };

        if (!string.IsNullOrWhiteSpace(inReplyTo))
        {
            message.Headers.Add("In-Reply-To", inReplyTo);
        }

        if (!string.IsNullOrWhiteSpace(references))
        {
            message.Headers.Add("References", references);
        }

        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            writer.WriteLine($"From: {EncodeHeader(from)}");
            writer.WriteLine($"To: {EncodeHeader(to)}");
            writer.WriteLine($"Subject: {EncodeHeader(message.Subject)}");
            writer.WriteLine("MIME-Version: 1.0");
            writer.WriteLine("Content-Type: text/plain; charset=utf-8");
            writer.WriteLine("Content-Transfer-Encoding: base64");
            if (!string.IsNullOrWhiteSpace(inReplyTo))
            {
                writer.WriteLine($"In-Reply-To: {inReplyTo}");
            }

            if (!string.IsNullOrWhiteSpace(references))
            {
                writer.WriteLine($"References: {references}");
            }

            writer.WriteLine();
            writer.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(message.Body), Base64FormattingOptions.InsertLineBreaks));
        }

        return Base64UrlEncode(stream.ToArray());
    }

    public static string NormalizeReplySubject(string subject)
    {
        if (subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase))
        {
            return subject;
        }

        return "Re: " + subject;
    }

    public static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }

    private static string EncodeHeader(string value)
    {
        return value.Any(ch => ch > 127)
            ? $"=?utf-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(value))}?="
            : value;
    }
}

