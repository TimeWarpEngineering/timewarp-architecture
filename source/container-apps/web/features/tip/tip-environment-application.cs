#region Purpose
// Overlay timewarp-software-style TIP_* environment variables onto TipOptions after config bind.
#endregion

#region Design
// tip.js reads TIP_ENABLED === "true" (strict string — "1" / "false" / missing must not enable).
// ASP.NET options bind TipOptions:* / TipOptions__* from appsettings and env; this helper also
// accepts the software var names so local run docs can show TIP_ENABLED / TIP_PAY_TO without
// forcing operators onto the options section prefix. Applied via PostConfigure so appsettings
// remain defaults and env wins when set.
// CDP keys (TIP_FACILITATOR_URL vs CDP_API_KEY_*) stay out of this type — HasFacilitatorAuth is
// set when CDP_API_KEY_ID and CDP_API_KEY_SECRET are both present; mainnet RequiresFacilitatorAuth
// is left to config (operators set Network + RequiresFacilitatorAuth for eip155:8453).
// ApplyFromEnvironment: Applies non-null environment values. Enabled is true only when the env
// value is exactly true (case-sensitive, tip-jar hard lesson).
#endregion

namespace TimeWarp.Architecture.Features.Tip.Application;

public static class TipEnvironment
{
  public const string Enabled = "TIP_ENABLED";
  public const string PayTo = "TIP_PAY_TO";
  public const string Network = "TIP_NETWORK";
  public const string Price = "TIP_PRICE";
  public const string FacilitatorUrl = "TIP_FACILITATOR_URL";
  public const string Asset = "TIP_ASSET";
  public const string CdpApiKeyId = "CDP_API_KEY_ID";
  public const string CdpApiKeySecret = "CDP_API_KEY_SECRET";

  public static void ApplyFromEnvironment(TipOptions tipOptions, Func<string, string?>? getEnv = null)
  {
    ArgumentNullException.ThrowIfNull(tipOptions);
    getEnv ??= static name => Environment.GetEnvironmentVariable(name);

    string? enabled = getEnv(Enabled);
    if (enabled is not null)
    {
      tipOptions.Enabled = enabled == "true";
    }

    string? payTo = getEnv(PayTo);
    if (!string.IsNullOrWhiteSpace(payTo))
    {
      tipOptions.PayTo = payTo.Trim();
    }

    string? network = getEnv(Network);
    if (!string.IsNullOrWhiteSpace(network))
    {
      tipOptions.Network = network.Trim();
    }

    string? price = getEnv(Price);
    if (!string.IsNullOrWhiteSpace(price))
    {
      tipOptions.Price = price.Trim();
    }

    string? facilitator = getEnv(FacilitatorUrl);
    if (!string.IsNullOrWhiteSpace(facilitator))
    {
      tipOptions.FacilitatorBase = facilitator.Trim();
    }

    string? asset = getEnv(Asset);
    if (!string.IsNullOrWhiteSpace(asset))
    {
      tipOptions.Asset = asset.Trim();
    }

    string? cdpId = getEnv(CdpApiKeyId)?.Trim();
    string? cdpSecret = getEnv(CdpApiKeySecret)?.Trim();
    bool hasCdp = !string.IsNullOrEmpty(cdpId) && !string.IsNullOrEmpty(cdpSecret);
    tipOptions.HasFacilitatorAuth = hasCdp;

    if (hasCdp && string.IsNullOrWhiteSpace(getEnv(FacilitatorUrl)))
    {
      tipOptions.FacilitatorBase = FacilitatorUrls.CdpPlatform;
    }

    if (string.Equals(tipOptions.Network, "eip155:8453", StringComparison.Ordinal))
    {
      tipOptions.RequiresFacilitatorAuth = true;
    }
  }
}
