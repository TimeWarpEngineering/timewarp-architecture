#region Purpose
// Port for sending one email. Feedback tests fake it; the host registers the sender Mail:Sender selects.
#endregion

#region Design
// Outbound only. Receiving a reply is not this port. No credentials and no provider SDK.
// DevelopmentEmailSender (Mail:Sender "Development") logs and,
// when Mail:PickupDirectory is set, writes a file; otherwise UnconfiguredEmailSender throws.
// A provider package replaces this registration after MailModule. This assembly does not reference
// a vendor. A send may throw; callers that have already committed work treat that throw as
// best-effort. Feedback awaits SendAsync and then returns true, so a refusal that does not throw
// is reported as sent.
#endregion

namespace TimeWarp.Architecture.Mail;

public interface IEmailSender
{
  Task SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default);
}
