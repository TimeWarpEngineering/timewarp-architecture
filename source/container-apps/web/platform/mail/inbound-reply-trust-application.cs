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
// the principal stored on the token, and the stored recipient hash to equal RecipientHash of the
// aligned From. That hash is 64 lowercase hex characters: SHA-256 of the UTF-8 canonical
// addr-spec. The local-part stays as written and the domain is lowercased. Dots, plus tags, and
// punycode are left alone. Decide compares the 32 digest bytes. A raw addr-spec in the hash
// column does not bind. An address match with a different principal is not binding. A different
// verified address of the same principal is not binding either. There is no separate bound flag.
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

  public static string RecipientHash(string addrSpec)
  {
    ArgumentNullException.ThrowIfNull(addrSpec);
    string? canonicalAddrSpec = CanonicalAddrSpec(addrSpec);
    if (canonicalAddrSpec is null)
    {
      return "";
    }

    return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalAddrSpec)));
  }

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
    && AddrSpecsMatch(verifiedPrincipalEmail.AddrSpec, decision.AlignedFromAddrSpec);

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

    return tokenPrincipalId == verifiedPrincipalEmail.PrincipalId
      && AddrSpecsMatch(verifiedPrincipalEmail.AddrSpec, decision.AlignedFromAddrSpec)
      && RecipientHashMatches(decision.TokenRecipientHash, decision.AlignedFromAddrSpec);
  }

  private static bool AddrSpecsMatch(string? leftAddrSpec, string? rightAddrSpec)
  {
    string? canonicalLeft = CanonicalAddrSpec(leftAddrSpec);
    return canonicalLeft is not null
      && string.Equals(canonicalLeft, CanonicalAddrSpec(rightAddrSpec), StringComparison.Ordinal);
  }

  private static bool RecipientHashMatches(string? storedHash, string? alignedFromAddrSpec)
  {
    if (storedHash is not string persistedHash || !IsSha256Hex(persistedHash) || alignedFromAddrSpec is null)
    {
      return false;
    }

    string computedHash = RecipientHash(alignedFromAddrSpec);
    if (!IsSha256Hex(computedHash))
    {
      return false;
    }

    return CryptographicOperations.FixedTimeEquals(
      Convert.FromHexString(persistedHash),
      Convert.FromHexString(computedHash));
  }

  private static bool IsSha256Hex(string? value)
  {
    if (value is null || value.Length != 64)
    {
      return false;
    }

    foreach (char character in value)
    {
      if (character is not ((>= '0' and <= '9') or (>= 'a' and <= 'f') or (>= 'A' and <= 'F')))
      {
        return false;
      }
    }

    return true;
  }

  private static string? CanonicalAddrSpec(string? addrSpec)
  {
    if (string.IsNullOrEmpty(addrSpec))
    {
      return null;
    }

    int at = addrSpec.IndexOf('@', StringComparison.Ordinal);
    if (at <= 0 || at != addrSpec.LastIndexOf('@', StringComparison.Ordinal) || at == addrSpec.Length - 1)
    {
      return null;
    }

    return addrSpec[..at] + "@" + addrSpec[(at + 1)..].ToLowerInvariant();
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

    public string? TokenRecipientHash { get; init; }
  }
}
