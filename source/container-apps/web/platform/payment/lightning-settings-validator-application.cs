#region Purpose
// FluentValidation for a Lightning block: the MPP lightning method's (MppSettings) or the x402 Lightning accept's (task 309).
#endregion

#region Design
// Off (no NwcConnection) needs nothing. On needs a well-formed nostr+walletconnect string, a
// positive PriceSats, a network the lightning-charge draft names, and a sane invoice timeout, so a
// bad Lightning block fails at start (ValidateOnStart). No message includes the connection
// string: it holds the NWC secret. SectionName prefixes the messages (MppSettings:LightningSettings
// by default; the tip's x402 block passes TipOptions:LightningSettings). InvoiceExpirySeconds is
// checked only where the x402 accept uses it (checkInvoiceExpiry).
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class LightningSettingsValidator : AbstractValidator<LightningSettings>
{
  public LightningSettingsValidator(string sectionName = "MppSettings:LightningSettings", bool checkInvoiceExpiry = false)
  {
    When(
      lightningSettings => lightningSettings.Enabled,
      () =>
      {
        RuleFor(lightningSettings => lightningSettings.NwcConnection)
          .Must(static nwcConnection => NwcConnection.TryParse(nwcConnection, out _))
          .WithMessage(sectionName + ":NwcConnection must be nostr+walletconnect://<64-hex wallet pubkey>?relay=<wss URL>&secret=<64-hex secret> (value not shown).");
        RuleFor(lightningSettings => lightningSettings.PriceSats)
          .GreaterThanOrEqualTo(1)
          .WithMessage(sectionName + ":PriceSats must be at least 1 when NwcConnection is set.");
        RuleFor(lightningSettings => lightningSettings.Network)
          .Must(static network => LightningChargeOptions.Networks.Contains(network, StringComparer.Ordinal))
          .WithMessage(sectionName + ":Network must be mainnet, regtest, or signet.");
        RuleFor(lightningSettings => lightningSettings.InvoiceTimeoutSeconds).InclusiveBetween(1, 30);
        if (checkInvoiceExpiry)
        {
          RuleFor(lightningSettings => lightningSettings.InvoiceExpirySeconds).InclusiveBetween(60, 86400);
        }
      });
  }
}
