#region Purpose
// Refuse Announcement and Lifecycle mail that has no one-click unsubscribe path.
#endregion

#region Design
// Call RequireUnsubscribePath before a live sender writes to the network. Transactional mail
// always passes. Announcement and Lifecycle pass only when the application endpoint can sign a
// token (HTTPS public origin and the durable postgres data-protection ring) or the adapter has
// verified that the provider accepts the one-click POST. Either missing prerequisite, with no
// verified provider path, throws. An allowlist is not an input, so a memory-backed host that
// would otherwise deliver an allowlisted recipient still refuses. The refusal throws so a caller
// that treats a non-throwing send as success cannot report the mail as sent.
#endregion

namespace TimeWarp.Architecture.Mail;

public static class NonTransactionalSendGuard
{
  public static void RequireUnsubscribePath(
    MailCategory mailCategory,
    bool durableKeyRing,
    bool httpsPublicOrigin,
    bool providerManagedUnsubscribe)
  {
    if (mailCategory == MailCategory.Transactional)
    {
      return;
    }

    if ((durableKeyRing && httpsPublicOrigin) || providerManagedUnsubscribe)
    {
      return;
    }

    throw new InvalidOperationException(
      "Announcement and Lifecycle mail require a working unsubscribe endpoint or verified provider-managed unsubscribe handling.");
  }
}
