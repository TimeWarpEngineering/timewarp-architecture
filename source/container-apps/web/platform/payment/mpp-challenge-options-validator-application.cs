#region Purpose
// Startup guard for Mpp:ChallengeSecret: required outside Development when any payment surface turns MPP on, and at least 32 bytes whenever set.
#endregion

#region Design
// Task 608, the same atomic-config posture as task 600's AI:* set: a deployment that offers MPP
// and has no shared secret would issue challenges that fail on every other replica, so it stops at
// boot with a message that names the key instead of failing payments later. MPP is on when the
// MppSettings of TipOptions, MeteredCapabilityOptions, or CheckoutOptions has an RpcUri or a
// Lightning NWC connection (MppSettings.Enabled). Development keeps the ephemeral key so a laptop
// and the in-proc test hosts (EnvironmentName Development) need no secret. A configured secret
// shorter than MinimumSecretBytes fails in every environment: a short HMAC key is a weak binding
// whatever the environment. Messages never echo the value.
// Check is the rule; the IValidateOptions adapter reads the three surface options when the host
// validates on start, so their own validation runs first.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppChallengeOptionsStartupValidator : IValidateOptions<MppChallengeOptions>
{
  public const string MissingSecretMessage =
    MppChallengeOptions.ChallengeSecretKey + " is required outside Development when MPP is on "
    + "(an MppSettings RpcUri or Lightning NWC connection on TipOptions, MeteredCapabilityOptions, or CheckoutOptions). "
    + "Set " + MppChallengeOptions.ChallengeSecretEnvironmentVariable
    + " to a random secret of at least 32 bytes, the same value on every replica.";

  public const string ShortSecretMessage =
    MppChallengeOptions.ChallengeSecretKey + " must be at least 32 bytes (UTF-8); the value is not shown. "
    + "Set " + MppChallengeOptions.ChallengeSecretEnvironmentVariable
    + " to a random secret of at least 32 bytes, the same value on every replica.";

  private readonly bool IsDevelopment;
  private readonly Func<bool> MppEnabled;

  public MppChallengeOptionsStartupValidator(bool isDevelopment, Func<bool> mppEnabled)
  {
    IsDevelopment = isDevelopment;
    MppEnabled = mppEnabled ?? throw new ArgumentNullException(nameof(mppEnabled));
  }

  public static string? Check(MppChallengeOptions mppChallengeOptions, bool isDevelopment, bool mppEnabled)
  {
    ArgumentNullException.ThrowIfNull(mppChallengeOptions);
    if (mppChallengeOptions.HasSecret)
    {
      return Encoding.UTF8.GetByteCount(mppChallengeOptions.ChallengeSecret!) < MppChallengeOptions.MinimumSecretBytes
        ? ShortSecretMessage
        : null;
    }

    return !isDevelopment && mppEnabled ? MissingSecretMessage : null;
  }

  public static bool AnySurfaceEnabled(params MppSettings[] mppSettings)
  {
    ArgumentNullException.ThrowIfNull(mppSettings);
    return mppSettings.Any(static mppSettings => mppSettings?.Enabled == true);
  }

  public ValidateOptionsResult Validate(string? name, MppChallengeOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    string? failure = Check(options, IsDevelopment, !options.HasSecret && !IsDevelopment && MppEnabled());
    return failure is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failure);
  }
}
