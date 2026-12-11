#region Purpose
// FluentValidation for CheckoutOptions bound from configuration.
#endregion

#region Design
// Disabled payment may leave the rail empty (complete answers 503). Enabled payment needs a valid
// PayTo, a network, and a facilitator, so a misconfigured deployment fails at start. The session
// limits are always checked.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public sealed class CheckoutOptionsValidator : AbstractValidator<CheckoutOptions>
{
  public CheckoutOptionsValidator()
  {
    RuleFor(options => options.SessionLifetimeMinutes).InclusiveBetween(1, 1440);
    RuleFor(options => options.MaxOpenSessions).InclusiveBetween(1, 100_000);
    When(
      options => options.Enabled,
      () =>
      {
        RuleFor(options => options.PayTo)
          .Must(PayToValidator.IsValid)
          .WithMessage("CheckoutOptions:PayTo must be a valid EVM receive address when enabled.");
        RuleFor(options => options.Network).NotEmpty();
        RuleFor(options => options.FacilitatorBase).NotEmpty();
      });
  }
}
