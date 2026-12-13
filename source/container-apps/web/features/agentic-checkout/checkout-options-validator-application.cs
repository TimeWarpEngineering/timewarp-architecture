#region Purpose
// FluentValidation for CheckoutOptions bound from configuration.
#endregion

#region Design
// Disabled payment may leave the rail empty (complete answers 503). Enabled payment needs a valid
// PayTo, a network, and a facilitator, so a misconfigured deployment fails at start. The session
// limits are always checked.
// MppSettings is validated when its RpcUri is set (task 575-007). A Lightning block is refused:
// checkout totals are per session and Lightning has a fixed sats price (task 575-009).
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public sealed class CheckoutOptionsValidator : AbstractValidator<CheckoutOptions>
{
  public CheckoutOptionsValidator()
  {
    RuleFor(options => options.SessionLifetimeMinutes).InclusiveBetween(1, 1440);
    RuleFor(options => options.MaxOpenSessions).InclusiveBetween(1, 100_000);
    RuleFor(options => options.MppSettings).SetValidator(new MppSettingsValidator());
    RuleFor(options => options)
      .Must(static options => MppSettingsValidator.Resolves(options.MppSettings, options.Network, options.Asset))
      .WithMessage("CheckoutOptions:MppSettings needs an eip155 Network and a token address (USDC is known on Base and Base Sepolia).");
    RuleFor(options => options.MppSettings.LightningSettings.Enabled)
      .Equal(false)
      .WithMessage("CheckoutOptions:MppSettings:LightningSettings is not supported: checkout totals are per session and Lightning has a fixed sats price.");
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
