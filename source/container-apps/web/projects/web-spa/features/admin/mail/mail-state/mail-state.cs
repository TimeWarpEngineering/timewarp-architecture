#region Purpose
// Hold the latest administrator delivery snapshot and any request error.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

[StateAccess]
public sealed partial class MailState : State<MailState>
{
  public ReadMail.Response? SummaryResponse { get; private set; }
  public string? Error { get; private set; }

  public override void Initialize()
  {
    SummaryResponse = null;
    Error = null;
  }
}
