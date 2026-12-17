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
    RuleFor(options => options.MppSettings).SetValidator(new MppSettingsValidator());
    RuleFor(options => options.LightningSettings).SetValidator(new LightningSettingsValidator("TipOptions:LightningSettings", checkInvoiceExpiry: true));
    RuleFor(options => options)
      .Must(static options => MppSettingsValidator.Resolves(options.MppSettings, options.Network, options.Asset))
      .WithMessage("TipOptions:MppSettings needs an eip155 Network and a token address (USDC is known on Base and Base Sepolia).");
    When(
      options => options.Enabled,
      () =>
      {
        RuleFor(options => options.PayTo)
          .Must(PayToValidator.IsValid)
          .WithMessage("TipOptions:PayTo must be a valid EVM receive address when enabled.");
        RuleFor(options => options.Network).NotEmpty();
        RuleFor(options => options.Price).NotEmpty();
        RuleFor(options => options.Resource).NotEmpty();
        RuleFor(options => options.FacilitatorBase).NotEmpty();
      });
  }
}
