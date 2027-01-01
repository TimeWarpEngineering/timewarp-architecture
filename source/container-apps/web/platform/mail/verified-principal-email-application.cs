#region Purpose
// An email address a verification ceremony has bound to one principal.
#endregion

#region Design
// The credential constructor is private. VerificationBoundary.Issue is the only constructor
// path. Issue is internal to the assembly that compiles this type. The verification ceremony
// is the only production caller and compiles in that same assembly. Profile.SetEmail stores
// an unverified string and must not call Issue. Issue rejects an empty principal, a blank
// address, a blank ceremony id, and a default timestamp. The value it returns carries that
// principal id and that addr-spec. Inbound reply trust accepts only this type, so a caller
// cannot pass a bool or that profile field, and cannot claim the address belongs to a
// different principal.
#endregion

namespace TimeWarp.Architecture.Mail;

public sealed class VerifiedPrincipalEmail
{
  private VerifiedPrincipalEmail(PrincipalId principalId, string addrSpec)
  {
    PrincipalId = principalId;
    AddrSpec = addrSpec;
  }

  public PrincipalId PrincipalId { get; }

  public string AddrSpec { get; }

  public static class VerificationBoundary
  {
    internal static VerifiedPrincipalEmail Issue(
      PrincipalId principalId,
      string addrSpec,
      DateTimeOffset verifiedAt,
      string ceremonyId)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(addrSpec);
      ArgumentException.ThrowIfNullOrWhiteSpace(ceremonyId);
      if (principalId.IsEmpty)
      {
        throw new ArgumentException("A verification ceremony needs a principal.", nameof(principalId));
      }

      if (verifiedAt == default)
      {
        throw new ArgumentException("A verification ceremony needs a timestamp.", nameof(verifiedAt));
      }

      return new VerifiedPrincipalEmail(principalId, addrSpec);
    }
  }
}
