#region Purpose
// Bind a mailbox to a principal after the signed-in user enters a mailed code in the app.
#endregion

#region Design
// The host supplies the current session principal on both calls. Neither the candidate address
// nor a reply token is proof. Only the configured outbound sender receives the random code.
// Each request replaces the principal’s previous challenge. Codes expire after 15 minutes.
// Confirmation consumes the challenge and appends the ceremony in the same inbox transaction.
// Address buckets use the trust policy's canonical hash. A shared address needs a token to
// disambiguate its principal. Inbox delivery and effect queries never enumerate these rows.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed class PrincipalEmailVerification
{
  private readonly InboxStore InboxStore;
  private readonly IEmailSender EmailSender;
  private readonly TimeProvider TimeProvider;

  internal PrincipalEmailVerification(InboxStore inboxStore, IEmailSender emailSender, TimeProvider timeProvider)
  {
    InboxStore = inboxStore;
    EmailSender = emailSender;
    TimeProvider = timeProvider;
  }

  public async Task<bool> RequestAsync(PrincipalId principalId, string addrSpec, CancellationToken cancellationToken = default)
  {
    if (principalId.IsEmpty)
    {
      throw new ArgumentException("A signed-in principal is required.", nameof(principalId));
    }

    string code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    EmailMessage emailMessage = new(addrSpec, "Confirm your email address",
      $"Enter this code in the app within 15 minutes to confirm your email address:\n{code}", MailCategory.Transactional);
    EmailSendResult emailSendResult = await EmailSender.SendAsync(emailMessage, cancellationToken).ConfigureAwait(false);
    if (emailSendResult.EmailSendStatus != EmailSendStatus.Accepted)
    {
      return false;
    }

    Challenge challenge = new(addrSpec, SHA256.HashData(Encoding.UTF8.GetBytes(code)), TimeProvider.GetUtcNow().AddMinutes(15));
    return InboxStore.Commit(inboxRows =>
    {
      inboxRows.Write(ChallengeKey(principalId), challenge);
      return true;
    });
  }

  public bool Confirm(PrincipalId principalId, string code)
  {
    if (principalId.IsEmpty || code is not { Length: 32 })
    {
      return false;
    }

    return InboxStore.Commit(inboxRows =>
    {
      string key = ChallengeKey(principalId);
      DateTimeOffset now = TimeProvider.GetUtcNow();
      if (inboxRows.Read<Challenge>(key) is not Challenge challenge || challenge.ExpiresAt <= now ||
          !CryptographicOperations.FixedTimeEquals(challenge.Digest, SHA256.HashData(Encoding.UTF8.GetBytes(code))))
      {
        return false;
      }

      string bucket = CeremonyKey(challenge.AddrSpec);
      Ceremony[] ceremonies = inboxRows.Read<Ceremony[]>(bucket) ?? [];
      Ceremony ceremony = new(principalId, challenge.AddrSpec, now, Guid.NewGuid().ToString("N"));
      inboxRows.Write<Ceremony[]>(bucket, [.. ceremonies, ceremony]);
      inboxRows.Write(key, challenge with { Digest = [], ExpiresAt = now });
      return true;
    });
  }

  internal static VerifiedPrincipalEmail? Resolve(IInboxRows inboxRows, Decision decision)
  {
    if (decision.AlignedFromAddrSpec is not string address ||
        inboxRows.Read<Ceremony[]>(CeremonyKey(address)) is not { Length: > 0 } ceremonies)
    {
      return null;
    }

    Ceremony? ceremony = decision.TokenState == TokenState.Authentic
      ? ceremonies.LastOrDefault(storedCeremony => storedCeremony.PrincipalId == decision.TokenPrincipalId)
      : ceremonies.All(storedCeremony => storedCeremony.PrincipalId == ceremonies[0].PrincipalId) ? ceremonies[^1] : null;
    return ceremony is null ? null : VerifiedPrincipalEmail.VerificationBoundary.Issue(
      ceremony.PrincipalId, ceremony.AddrSpec, ceremony.VerifiedAt, ceremony.CeremonyId);
  }

  private static string ChallengeKey(PrincipalId principalId) => "challenge:" + principalId.Value.ToString("N");
  private static string CeremonyKey(string address) => "ceremonies:" + RecipientHash(address);

  private sealed record Challenge(string AddrSpec, byte[] Digest, DateTimeOffset ExpiresAt);
  private sealed record Ceremony(PrincipalId PrincipalId, string AddrSpec, DateTimeOffset VerifiedAt, string CeremonyId);
}
