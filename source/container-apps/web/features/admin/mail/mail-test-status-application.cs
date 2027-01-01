#region Purpose
// Keep only the most recent test timestamp and outcome across administrator sessions.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail.Application;

public sealed class MailTestStatus
{
  public TimeWarp.Architecture.Features.Admin.Mail.SendTestMail.Response? LastResponse { get; set; }
}
