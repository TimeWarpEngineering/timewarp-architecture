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
    RuleFor(checkoutOptions => checkoutOptions.SessionLifetimeMinutes).InclusiveBetween(1, 1440);
    RuleFor(checkoutOptions => checkoutOptions.MaxOpenSessions).InclusiveBetween(1, 100_000);
    RuleFor(checkoutOptions => checkoutOptions.MppSettings).SetValidator(new MppSettingsValidator());
    RuleFor(checkoutOptions => checkoutOptions)
      .Must(static checkoutOptions => MppSettingsValidator.Resolves(checkoutOptions.MppSettings, checkoutOptions.Network, checkoutOptions.Asset))
      .WithMessage("CheckoutOptions:MppSettings needs an eip155 Network and a token address (USDC is known on Base and Base Sepolia).");
    RuleFor(checkoutOptions => checkoutOptions.MppSettings.LightningSettings.Enabled)
      .Equal(false)
      .WithMessage("CheckoutOptions:MppSettings:LightningSettings is not supported: checkout totals are per session and Lightning has a fixed sats price.");
    When(
      checkoutOptions => checkoutOptions.Enabled,
      () =>
      {
        RuleFor(checkoutOptions => checkoutOptions.PayTo)
          .Must(PayToValidator.IsValid)
          .WithMessage("CheckoutOptions:PayTo must be a valid EVM receive address when enabled.");
        RuleFor(checkoutOptions => checkoutOptions.Network).NotEmpty();
        RuleFor(checkoutOptions => checkoutOptions.FacilitatorBase).NotEmpty();
      });
  }
}
