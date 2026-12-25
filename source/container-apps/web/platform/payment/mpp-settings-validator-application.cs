#region Purpose
// FluentValidation for an MppSettings block inside a payment options section.
#endregion

#region Design
// Off (no RpcUri) needs nothing. On needs an absolute http or https RPC URI, a token address
// when one is given, and sane bounds, so a bad MPP block fails at start (ValidateOnStart) rather
// than on the first paid call. The section validators also check that an enabled block resolves
// to MppOptions for the section's network (only Base Sepolia, after PostConfigure applies TIP_NETWORK).
// The Lightning block has its own validator (task 575-009); it is checked whether or not evm is on.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class MppSettingsValidator : AbstractValidator<MppSettings>
{
  public MppSettingsValidator()
  {
    RuleFor(mppSettings => mppSettings.LightningSettings).SetValidator(new LightningSettingsValidator());
    When(
      mppSettings => mppSettings.EvmEnabled,
      () =>
      {
        RuleFor(mppSettings => mppSettings.RpcUri)
          .Must(static rpcUri => rpcUri is { IsAbsoluteUri: true } && (rpcUri.Scheme == Uri.UriSchemeHttps || rpcUri.Scheme == Uri.UriSchemeHttp))
          .WithMessage("MppSettings:RpcUri must be an absolute http or https URL when set.");
        RuleFor(mppSettings => mppSettings.TokenAddress)
          .Must(static tokenAddress => string.IsNullOrWhiteSpace(tokenAddress) || EvmNetworks.IsAddress(tokenAddress.Trim()))
          .WithMessage("MppSettings:TokenAddress must be a 0x-prefixed 20-byte address when set.");
        RuleFor(mppSettings => mppSettings.TokenDecimals).InclusiveBetween(0, 18);
        RuleFor(mppSettings => mppSettings.Confirmations).InclusiveBetween(1, 100);
      });
    When(
      mppSettings => mppSettings.Enabled,
      () => RuleFor(mppSettings => mppSettings.ChallengeLifetimeSeconds).InclusiveBetween(30, 3600));
  }

  public static bool Resolves(MppSettings mppSettings, string network, string? asset) =>
    !mppSettings.EvmEnabled || mppSettings.ToEvmChargeOptions(network, asset) is not null;
}
