#region Purpose
// Startup-time FluentValidation guard for AbuseRateLimitOptions configuration binding.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in web-server's
// WebServerSettings.ConfigureServices — misconfiguration crashes at boot rather than silent no-op or
// ArgumentOutOfRangeException inside the rate-limiter factory on first request.
// Public so web-server can pass the type as AddFluentValidatedOptions's generic argument
// (same accessibility rationale as WebAuthnOptionsValidator).
// Enabled=false still validates nested numbers so a later enable does not surprise operators.
#endregion

namespace TimeWarp.Architecture.Abuse;

public sealed class AbuseRateLimitOptionsValidator : AbstractValidator<AbuseRateLimitOptions>
{
  public AbuseRateLimitOptionsValidator()
  {
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions).NotNull();
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions).NotNull();
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions).NotNull();
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.LightningInvoiceLimitOptions).NotNull();
    RuleFor(abuseRateLimitOptions => abuseRateLimitOptions.LightningInvoiceLimitOptions).SetValidator(new LightningInvoiceLimitOptionsValidator());
  }
}

internal sealed class LightningInvoiceLimitOptionsValidator : AbstractValidator<LightningInvoiceLimitOptions>
{
  public LightningInvoiceLimitOptionsValidator()
  {
    RuleFor(lightningInvoiceLimitOptions => lightningInvoiceLimitOptions.PermitLimit).GreaterThan(0);
    RuleFor(lightningInvoiceLimitOptions => lightningInvoiceLimitOptions.WindowSeconds).GreaterThan(0);
    RuleFor(lightningInvoiceLimitOptions => lightningInvoiceLimitOptions.SegmentsPerWindow).GreaterThan(0);
    RuleFor(lightningInvoiceLimitOptions => lightningInvoiceLimitOptions.ConcurrencyLimit).GreaterThan(0);
  }
}

internal sealed class SlidingWindowLimitOptionsValidator : AbstractValidator<SlidingWindowLimitOptions>
{
  public SlidingWindowLimitOptionsValidator()
  {
    RuleFor(slidingWindowLimitOptions => slidingWindowLimitOptions.PermitLimit).GreaterThan(0);
    RuleFor(slidingWindowLimitOptions => slidingWindowLimitOptions.WindowSeconds).GreaterThan(0);
    RuleFor(slidingWindowLimitOptions => slidingWindowLimitOptions.SegmentsPerWindow).GreaterThan(0);
  }
}
