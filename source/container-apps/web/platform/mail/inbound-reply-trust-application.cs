#region Purpose
// Decides what an inbound email is allowed to do.
#endregion

#region Design
// Pure. No subject, body, tag, header From, or profile string is an input, so none of those
// can select a disposition. Attribution requires aligned DKIM pass and DMARC pass. Gray, fail,
// and a sender-written Authentication-Results header are not that pass. Missing and Unavailable
// stay VerdictPending rather than a rejection. SPF-only DMARC, where DMARC passes and DKIM does
// not, is not attribution.
// The verified credential carries a principal id. A named action also requires that id to equal
// the principal stored on the token, and the stored recipient addr-spec to equal the aligned
// From. An address match with a different principal is not binding. A different verified address
// of the same principal is not binding either. There is no separate bound flag the caller can set.
// A webhook with no token is catch-all noise and is Rejected. A mailbox message with no token
// can become UntrustedText when both verdicts pass and the address is a VerifiedPrincipalEmail.
// UntrustedText is display and an in-app proposal. It is not a stage write and not a tool call.
// NamedAction is webhook-only, and only for the purpose stored with the token. The same facts
// on a mailbox scan become BrowserConfirmation, so a forwarded reply cannot run there.
// Reconcile folds every delivery of one message into one effect. Arrival order does not matter.
// NamedAction outranks UntrustedText, then BrowserConfirmation, then VerdictPending, then
// Rejected. Finalizes is true only for NamedAction and UntrustedText. The overload that takes
// the disposition already run sets Run only when the new rank is strictly higher. A consumed
// BrowserConfirmation still admits NamedAction. A consumed Rejected still admits UntrustedText.
// The higher effect runs once, and the effect already consumed does not run again. A consumed
// NamedAction does not run again. A consumed UntrustedText does not create a second proposal.
// Rights changes and agent-link decisions never return NamedAction. BrowserConfirmation names
// the principal on the token row inside the app. It is not a message sent to header From.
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

    if (decision.DkimAlignment is DkimAlignment.Missing or DkimAlignment.Unavailable
      || decision.DmarcVerdict is DmarcVerdict.Missing or DmarcVerdict.Unavailable)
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

    if (decision.DkimAlignment != DkimAlignment.Pass || decision.DmarcVerdict != DmarcVerdict.Pass)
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

    if (!TokenIsBound(decision))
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

  public static Disposition Reconcile(IReadOnlyList<Decision> deliveries)
  {
    ArgumentNullException.ThrowIfNull(deliveries);
    Disposition effectDisposition = Disposition.Rejected;
    foreach (Decision deliveryDecision in deliveries)
    {
      Disposition deliveryDisposition = Decide(deliveryDecision);
      if (Rank(deliveryDisposition) > Rank(effectDisposition))
      {
        effectDisposition = deliveryDisposition;
      }
    }

    return effectDisposition;
  }

  public static bool Finalizes(Disposition disposition) =>
    disposition is Disposition.NamedAction or Disposition.UntrustedText;

  public static ReconciledEffect Reconcile(Disposition executedDisposition, IReadOnlyList<Decision> deliveries)
  {
    Disposition reconciledDisposition = Reconcile(deliveries);
    return new ReconciledEffect
    {
      Disposition = reconciledDisposition,
      Run = Rank(reconciledDisposition) > Rank(executedDisposition),
    };
  }

  private static int Rank(Disposition disposition) => disposition switch
  {
    Disposition.NamedAction => 4,
    Disposition.UntrustedText => 3,
    Disposition.BrowserConfirmation => 2,
    Disposition.VerdictPending => 1,
    Disposition.Rejected => 0,
    _ => 0,
  };

  private static bool AddressIsVerified(Decision decision) =>
    decision.VerifiedPrincipalEmail is VerifiedPrincipalEmail verifiedPrincipalEmail
    && string.Equals(
      verifiedPrincipalEmail.AddrSpec,
      decision.AlignedFromAddrSpec,
      StringComparison.Ordinal);

  private static bool TokenIsBound(Decision decision)
  {
    if (decision.VerifiedPrincipalEmail is not VerifiedPrincipalEmail verifiedPrincipalEmail)
    {
      return false;
    }

    if (decision.TokenPrincipalId is not PrincipalId tokenPrincipalId || tokenPrincipalId.IsEmpty)
    {
      return false;
    }

    if (string.IsNullOrWhiteSpace(decision.TokenRecipientAddrSpec))
    {
      return false;
    }

    return tokenPrincipalId == verifiedPrincipalEmail.PrincipalId
      && string.Equals(
        verifiedPrincipalEmail.AddrSpec,
        decision.AlignedFromAddrSpec,
        StringComparison.Ordinal)
      && string.Equals(
        decision.TokenRecipientAddrSpec,
        decision.AlignedFromAddrSpec,
        StringComparison.Ordinal);
  }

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

  public enum DmarcVerdict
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

  public readonly record struct ReconciledEffect
  {
    public required Disposition Disposition { get; init; }

    public required bool Run { get; init; }
  }

  public readonly record struct Decision
  {
    public required Provenance Provenance { get; init; }

    public required bool TransportAuthenticated { get; init; }

    public required DkimAlignment DkimAlignment { get; init; }

    public required DmarcVerdict DmarcVerdict { get; init; }

    public required TokenState TokenState { get; init; }

    public required Purpose Purpose { get; init; }

    public PrincipalId? TokenPrincipalId { get; init; }

    public VerifiedPrincipalEmail? VerifiedPrincipalEmail { get; init; }

    public string? AlignedFromAddrSpec { get; init; }

    public string? TokenRecipientAddrSpec { get; init; }
  }
}
