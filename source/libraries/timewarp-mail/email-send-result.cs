#region Purpose
// A completed send or policy refusal. Transport failures propagate as exceptions.
#endregion

namespace TimeWarp.Mail;

public enum EmailSendStatus
{
  Accepted,
  Fenced,
  Suppressed,
}

public sealed record EmailSendResult(EmailSendStatus EmailSendStatus, string? MessageId);
