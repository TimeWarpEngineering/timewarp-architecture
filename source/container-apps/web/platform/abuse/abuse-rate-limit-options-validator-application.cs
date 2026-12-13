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
    RuleFor(options => options.PrincipalRegistrationSlidingWindowLimitOptions).NotNull();
    RuleFor(options => options.PaymentChallengeSlidingWindowLimitOptions).NotNull();
    RuleFor(options => options.EntraTenantLookupSlidingWindowLimitOptions).NotNull();
    RuleFor(options => options.PrincipalRegistrationSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(options => options.PaymentChallengeSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(options => options.EntraTenantLookupSlidingWindowLimitOptions).SetValidator(new SlidingWindowLimitOptionsValidator());
    RuleFor(options => options.LightningInvoiceLimitOptions).NotNull();
    RuleFor(options => options.LightningInvoiceLimitOptions).SetValidator(new LightningInvoiceLimitOptionsValidator());
  }
}

internal sealed class LightningInvoiceLimitOptionsValidator : AbstractValidator<LightningInvoiceLimitOptions>
{
  public LightningInvoiceLimitOptionsValidator()
  {
    RuleFor(options => options.PermitLimit).GreaterThan(0);
    RuleFor(options => options.WindowSeconds).GreaterThan(0);
    RuleFor(options => options.SegmentsPerWindow).GreaterThan(0);
    RuleFor(options => options.ConcurrencyLimit).GreaterThan(0);
  }
}

internal sealed class SlidingWindowLimitOptionsValidator : AbstractValidator<SlidingWindowLimitOptions>
{
  public SlidingWindowLimitOptionsValidator()
  {
    RuleFor(options => options.PermitLimit).GreaterThan(0);
    RuleFor(options => options.WindowSeconds).GreaterThan(0);
    RuleFor(options => options.SegmentsPerWindow).GreaterThan(0);
  }
}
