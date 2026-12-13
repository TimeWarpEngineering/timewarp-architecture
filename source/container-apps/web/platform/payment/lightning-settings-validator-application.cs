#region Purpose
// FluentValidation for the Lightning block of an MppSettings section.
#endregion

#region Design
// Off (no NwcConnection) needs nothing. On needs a well-formed nostr+walletconnect string, a
// positive PriceSats, a network the lightning-charge draft names, and a sane invoice timeout, so a
// bad Lightning block fails at start (ValidateOnStart). No message includes the connection
// string: it holds the NWC secret.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class LightningSettingsValidator : AbstractValidator<LightningSettings>
{
  public LightningSettingsValidator()
  {
    When(
      lightningSettings => lightningSettings.Enabled,
      () =>
      {
        RuleFor(lightningSettings => lightningSettings.NwcConnection)
          .Must(static nwcConnection => NwcConnection.TryParse(nwcConnection, out _))
          .WithMessage("MppSettings:LightningSettings:NwcConnection must be nostr+walletconnect://<64-hex wallet pubkey>?relay=<wss URL>&secret=<64-hex secret> (value not shown).");
        RuleFor(lightningSettings => lightningSettings.PriceSats)
          .GreaterThanOrEqualTo(1)
          .WithMessage("MppSettings:LightningSettings:PriceSats must be at least 1 when NwcConnection is set.");
        RuleFor(lightningSettings => lightningSettings.Network)
          .Must(static network => LightningChargeOptions.Networks.Contains(network, StringComparer.Ordinal))
          .WithMessage("MppSettings:LightningSettings:Network must be mainnet, regtest, or signet.");
        RuleFor(lightningSettings => lightningSettings.InvoiceTimeoutSeconds).InclusiveBetween(1, 30);
      });
  }
}
