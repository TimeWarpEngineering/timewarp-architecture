#region Purpose
// An email address a verification ceremony has bound to a principal.
#endregion

#region Design
// Profile.SetEmail stores an unverified string and must not call Issue. Inbound reply trust
// accepts only this type, so a caller cannot pass a bool or that profile field.
// Issue requires a ceremony whose address matches and whose id and timestamp are present.
// The ceremony is the record a verification store writes. This type does not send mail,
// read a profile, or decide that a stored profile address is verified.
#endregion

namespace TimeWarp.Architecture.Mail;

public sealed class VerifiedPrincipalEmail
{
  private VerifiedPrincipalEmail(string addrSpec)
  {
    AddrSpec = addrSpec;
  }

  public string AddrSpec { get; }

  public static VerifiedPrincipalEmail Issue(string addrSpec, Ceremony ceremony)
  {
    ArgumentNullException.ThrowIfNull(ceremony);
    ArgumentException.ThrowIfNullOrWhiteSpace(addrSpec);
    if (!string.Equals(addrSpec, ceremony.AddrSpec, StringComparison.Ordinal))
    {
      throw new ArgumentException("The ceremony is for a different address.", nameof(addrSpec));
    }

    return new VerifiedPrincipalEmail(addrSpec);
  }

  public sealed class Ceremony
  {
    public Ceremony(string addrSpec, DateTimeOffset verifiedAt, string ceremonyId)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(addrSpec);
      ArgumentException.ThrowIfNullOrWhiteSpace(ceremonyId);
      if (verifiedAt == default)
      {
        throw new ArgumentException("A verification ceremony needs a timestamp.", nameof(verifiedAt));
      }

      AddrSpec = addrSpec;
      VerifiedAt = verifiedAt;
      CeremonyId = ceremonyId;
    }

    public string AddrSpec { get; }

    public DateTimeOffset VerifiedAt { get; }

    public string CeremonyId { get; }
  }
}
