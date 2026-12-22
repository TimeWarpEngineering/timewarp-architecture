#region Purpose
// FluentValidation for MeteredCapabilityOptions bound from configuration.
#endregion

#region Design
// When Enabled is false, payTo/network/price may be empty (surface is dark → 503 at runtime).
// When Enabled is true, require a valid payTo and non-empty network/price/resource/facilitator so
// ValidateOnStart fails closed in Development rather than discovering misconfig on first 402 path.
// MppSettings is validated when its RpcUri is set (task 575-007) and its Lightning block when it
// has an NWC connection (task 575-009).
#endregion

namespace TimeWarp.Architecture.Features.MeteredCapability.Application;

public sealed class MeteredCapabilityOptionsValidator : AbstractValidator<MeteredCapabilityOptions>
{
  public MeteredCapabilityOptionsValidator()
  {
    RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.MppSettings).SetValidator(new MppSettingsValidator());
    RuleFor(meteredCapabilityOptions => meteredCapabilityOptions)
      .Must(static meteredCapabilityOptions => MppSettingsValidator.Resolves(meteredCapabilityOptions.MppSettings, meteredCapabilityOptions.Network, meteredCapabilityOptions.Asset))
      .WithMessage("MeteredCapabilityOptions:MppSettings needs an eip155 Network and a token address (USDC is known on Base and Base Sepolia).");
    When(
      meteredCapabilityOptions => meteredCapabilityOptions.Enabled,
      () =>
      {
        RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.PayTo)
          .Must(PayToValidator.IsValid)
          .WithMessage("MeteredCapability:PayTo must be a valid EVM receive address when enabled.");
        RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.Network).NotEmpty();
        RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.Price).NotEmpty();
        RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.Resource).NotEmpty();
        RuleFor(meteredCapabilityOptions => meteredCapabilityOptions.FacilitatorBase).NotEmpty();
      });
  }
}
