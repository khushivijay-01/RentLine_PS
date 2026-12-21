using RentLine.Services.Interfaces;

namespace UnitTests;

public sealed class FakeEmailSender : IEmailSender
{
    public List<SentEmail> Sent { get; } = [];
    public bool ShouldSucceed { get; set; } = true;

    public bool Send(string recipientEmail, string subject, string body)
    {
        Sent.Add(new SentEmail(recipientEmail, subject, body));
        return ShouldSucceed;
    }

    public string LastToken()
    {
        var body = Sent[^1].Body;
        return CodeAfter("verification code is ");
    }

    public string LastInviteCode()
    {
        return CodeAfter("invitation code is ");
    }

    private string CodeAfter(string marker)
    {
        var body = Sent[^1].Body;
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = body.IndexOf('.', start);
        return body[start..end];
    }
}

public sealed record SentEmail(string RecipientEmail, string Subject, string Body);
