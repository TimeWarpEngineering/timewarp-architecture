#region Purpose
// Decides what an inbound email is allowed to do.
#endregion

#region Design
// Pure. No subject, body, tag, header From, or profile string is an input, so none of those
// can select a disposition. Aligned DKIM pass is required before text or a named action.
// SPF-only DMARC, a gray or missing verdict, and a sender-written Authentication-Results
// header are not that pass. The adapter maps unknown, null, and processing_failed to
// Unavailable, which stays VerdictPending rather than a rejection.
// A webhook with no token is catch-all noise and is Rejected. A mailbox message with no
// token can become UntrustedText when DKIM aligns and the address is a VerifiedPrincipalEmail.
// UntrustedText is display and an in-app proposal. It is not a stage write and not a tool call.
// NamedAction is webhook-only, and only for the purpose stored with the token. The same
// facts on a mailbox scan become BrowserConfirmation, so a forwarded reply cannot run there.
// Rights changes and agent-link decisions never return NamedAction. BrowserConfirmation
// names the principal on the token row inside the app. It is not a message sent to header From.
// Anything this order does not allow is Rejected.
#endregion

namespace TimeWarp.Architecture.Mail;

public static class InboundReplyTrust
{
  public static Disposition Decide(Decision decision)
  {
    if (!decision.TransportAuthenticated)
    {
      return Disposition.Rejected;
    }

    if (decision.DkimAlignment is DkimAlignment.Missing or DkimAlignment.Unavailable)
    {
      return Disposition.VerdictPending;
    }

    if (decision.TokenState == TokenState.Invalid)
    {
      return Disposition.Rejected;
    }

    if (decision.Purpose is Purpose.RightsChange or Purpose.AgentLinkDecision)
    {
      return decision.TokenState == TokenState.Authentic
        ? Disposition.BrowserConfirmation
        : Disposition.Rejected;
    }

    if (decision.DkimAlignment != DkimAlignment.Pass)
    {
      return decision.TokenState == TokenState.Authentic
        ? Disposition.BrowserConfirmation
        : Disposition.Rejected;
    }

    if (decision.TokenState == TokenState.Absent)
    {
      if (decision.Provenance != Provenance.MailboxScan || !AddressIsVerified(decision))
      {
        return Disposition.Rejected;
      }

      return Disposition.UntrustedText;
    }

    if (!decision.RecipientBound || !AddressIsVerified(decision))
    {
      return Disposition.BrowserConfirmation;
    }

    if (decision.Purpose == Purpose.ThreadText)
    {
      return Disposition.UntrustedText;
    }

    if (decision.Purpose == Purpose.NamedAction && decision.Provenance == Provenance.Webhook)
    {
      return Disposition.NamedAction;
    }

    if (decision.Purpose == Purpose.NamedAction)
    {
      return Disposition.BrowserConfirmation;
    }

    return Disposition.Rejected;
  }

  private static bool AddressIsVerified(Decision decision) =>
    decision.VerifiedPrincipalEmail is not null
    && string.Equals(
      decision.VerifiedPrincipalEmail.AddrSpec,
      decision.AlignedFromAddrSpec,
      StringComparison.Ordinal);

  public enum Provenance
  {
    Webhook,
    MailboxScan,
  }

  public enum DkimAlignment
  {
    Missing,
    Fail,
    Gray,
    Pass,
    Unavailable,
  }

  public enum TokenState
  {
    Absent,
    Authentic,
    Invalid,
  }

  public enum Purpose
  {
    None,
    ThreadText,
    NamedAction,
    RightsChange,
    AgentLinkDecision,
  }

  public enum Disposition
  {
    Rejected,
    VerdictPending,
    BrowserConfirmation,
    UntrustedText,
    NamedAction,
  }

  public readonly record struct Decision
  {
    public required Provenance Provenance { get; init; }

    public required bool TransportAuthenticated { get; init; }

    public required DkimAlignment DkimAlignment { get; init; }

    public required TokenState TokenState { get; init; }

    public required bool RecipientBound { get; init; }

    public required Purpose Purpose { get; init; }

    public VerifiedPrincipalEmail? VerifiedPrincipalEmail { get; init; }

    public string? AlignedFromAddrSpec { get; init; }
  }
}
