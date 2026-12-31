#region Purpose
// The three classes of outbound mail.
#endregion

#region Design
// Transactional mail carries no unsubscribe header. Announcement and Lifecycle do, and
// NonTransactionalSendGuard refuses them before transport when no one-click path exists.
// The upgraded message uses this enum. A second category type would let a send skip the guard.
#endregion

namespace TimeWarp.Architecture.Mail;

public enum MailCategory
{
  Transactional,
  Announcement,
  Lifecycle,
}
