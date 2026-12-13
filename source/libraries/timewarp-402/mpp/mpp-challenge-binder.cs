#region Purpose
// Computes and checks the MPP challenge id as HMAC-SHA256 over the challenge's bound auth-params.
#endregion

#region Design
// draft-httpauth-payment-01 section 5.1.2.1.1 (recommended stateless binding). The input is the
// slots joined with "|": realm, method, intent, request, expires or empty, digest or empty, then
// header only when present, then opaque or empty. id = base64url without padding of
// HMAC-SHA256(secret, UTF-8 input). Description is not bound. The spec test vectors (secret
// "test-vector-secret") are in the unit tests.
// The secret is a server binding key, not a wallet or merchant key: it signs nothing on chain
// and only proves that this server issued the echoed challenge. Hosts that run more than one
// replica pass one shared secret (FromSecret) so a challenge issued on one replica verifies on
// another; CreateEphemeral is a random per-process key for a single instance or tests.
// IsBound compares in fixed time.
#endregion

namespace TimeWarp.X402;

public sealed class MppChallengeBinder
{
  private readonly byte[] Secret;

  public MppChallengeBinder(byte[] secret)
  {
    ArgumentNullException.ThrowIfNull(secret);
    if (secret.Length < 16)
    {
      throw new ArgumentException("The challenge binding secret must be at least 16 bytes.", nameof(secret));
    }

    Secret = [.. secret];
  }

  public static MppChallengeBinder CreateEphemeral() => new(RandomNumberGenerator.GetBytes(32));

  public static MppChallengeBinder FromSecret(string secret)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(secret);
    return new MppChallengeBinder(Encoding.UTF8.GetBytes(secret));
  }

  public string ComputeId(MppChallenge mppChallenge)
  {
    ArgumentNullException.ThrowIfNull(mppChallenge);
    StringBuilder stringBuilder = new();
    stringBuilder
      .Append(mppChallenge.Realm).Append('|')
      .Append(mppChallenge.Method).Append('|')
      .Append(mppChallenge.Intent).Append('|')
      .Append(mppChallenge.Request).Append('|')
      .Append(mppChallenge.Expires ?? "").Append('|')
      .Append(mppChallenge.Digest ?? "").Append('|');
    if (mppChallenge.Header is not null)
    {
      stringBuilder.Append(mppChallenge.Header).Append('|');
    }

    stringBuilder.Append(mppChallenge.Opaque ?? "");
    byte[] mac = HMACSHA256.HashData(Secret, Encoding.UTF8.GetBytes(stringBuilder.ToString()));
    return Base64Url.EncodeToString(mac);
  }

  public MppChallenge Bind(MppChallenge mppChallenge)
  {
    ArgumentNullException.ThrowIfNull(mppChallenge);
    return mppChallenge with { Id = ComputeId(mppChallenge) };
  }

  public bool IsBound(MppChallenge mppChallenge)
  {
    ArgumentNullException.ThrowIfNull(mppChallenge);
    byte[] expected = Encoding.ASCII.GetBytes(ComputeId(mppChallenge));
    byte[] actual = Encoding.ASCII.GetBytes(mppChallenge.Id);
    return CryptographicOperations.FixedTimeEquals(expected, actual);
  }
}
