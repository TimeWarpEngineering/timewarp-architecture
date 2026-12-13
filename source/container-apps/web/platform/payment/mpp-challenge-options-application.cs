#region Purpose
// Host configuration for the MPP challenge-binding key: section Mpp, key ChallengeSecret.
#endregion

#region Design
// Task 608. The secret is the HMAC key MppChallengeBinder signs every MPP challenge id with. One
// value shared by every replica lets a challenge issued on one replica verify on another. It is a
// secret from the deployment's secret store (Mpp__ChallengeSecret), never committed. Unset means
// an ephemeral per-process key, which MppChallengeOptionsStartupValidator allows only in
// Development or while no payment surface turns MPP on. MinimumSecretBytes counts UTF-8 bytes,
// the bytes MppChallengeBinder.FromSecret keys the HMAC with.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppChallengeOptions
{
  public const string SectionKey = "Mpp";

  public const string ChallengeSecretKey = SectionKey + ":ChallengeSecret";

  public const string ChallengeSecretEnvironmentVariable = "Mpp__ChallengeSecret";

  public const int MinimumSecretBytes = 32;

  public string? ChallengeSecret { get; set; }

  public bool HasSecret => !string.IsNullOrWhiteSpace(ChallengeSecret);

  public MppChallengeBinder CreateBinder() =>
    HasSecret ? MppChallengeBinder.FromSecret(ChallengeSecret!) : MppChallengeBinder.CreateEphemeral();
}
