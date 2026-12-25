#region Purpose
// FluentValidation for TipOptions bound from configuration.
#endregion

#region Design
// When Enabled is false, payTo/network/price may be empty (surface is dark → 503 at runtime).
// When Enabled is true, require a valid payTo and non-empty network/price/resource/facilitator so
// ValidateOnStart fails closed in Development rather than discovering misconfig on first tip hit.
// MppSettings is validated when its RpcUri is set (task 575-007) and its Lightning block when it
// has an NWC connection (task 575-009). LightningSettings, the x402 Lightning accept (task 309), uses
// the same validator with its own section name and the invoice expiry check.
#endregion

namespace TimeWarp.Architecture.Features.Tip.Application;

public sealed class TipOptionsValidator : AbstractValidator<TipOptions>
{
  public TipOptionsValidator()
  {
    RuleFor(tipOptions => tipOptions.MppSettings).SetValidator(new MppSettingsValidator());
    RuleFor(tipOptions => tipOptions.LightningSettings).SetValidator(new LightningSettingsValidator("TipOptions:LightningSettings", checkInvoiceExpiry: true));
    RuleFor(tipOptions => tipOptions)
      .Must(static tipOptions => MppSettingsValidator.Resolves(tipOptions.MppSettings, tipOptions.Network, tipOptions.Asset))
      .WithMessage("TipOptions:MppSettings:RpcUri requires Network eip155:84532 (Base Sepolia), native USDC and TokenDecimals 6.");
    When(
      tipOptions => tipOptions.Enabled,
      () =>
      {
        RuleFor(tipOptions => tipOptions.PayTo)
          .Must(PayToValidator.IsValid)
          .WithMessage("TipOptions:PayTo must be a valid EVM receive address when enabled.");
        RuleFor(tipOptions => tipOptions.Network).NotEmpty();
        RuleFor(tipOptions => tipOptions.Price).NotEmpty();
        RuleFor(tipOptions => tipOptions.Resource).NotEmpty();
        RuleFor(tipOptions => tipOptions.FacilitatorBase).NotEmpty();
      });
  }
}
