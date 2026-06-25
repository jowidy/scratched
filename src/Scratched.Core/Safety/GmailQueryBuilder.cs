namespace Scratched.Core.Safety;

public sealed class GmailQueryBuilder
{
    public string BuildInboxQuery(int graceDays, DateOnly? today = null)
    {
        if (graceDays < 0 || graceDays > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(graceDays), "Grace days must be between 0 and 90.");
        }

        var query = "in:inbox -in:trash -in:spam";
        if (graceDays == 0)
        {
            return query;
        }

        var anchor = today ?? DateOnly.FromDateTime(DateTime.Today);
        var before = anchor.AddDays(-graceDays).ToString("yyyy/MM/dd");
        return $"{query} before:{before}";
    }
}

