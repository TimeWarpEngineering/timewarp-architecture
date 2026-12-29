#region Purpose
// Relying Party configuration for the WebAuthn passkey ceremonies (task 104-003; per-request RP-ID
// selection added in 104-031).
#endregion

#region Design
// Compiles into web-application (namespace TimeWarp.Architecture.Features.Identity.Application,
// filename suffix -application.cs), not web-server, despite being bound from configuration at the
// host (web-server's WebServerSettings.ConfigureServices calls
// AddFluentValidatedOptions<WebAuthnOptions, WebAuthnOptionsValidator> there) — the identity handlers that consume IOptions<WebAuthnOptions>
// compile into web-application, which does NOT reference web-server (web-server -> web-infrastructure
// -> web-application is the one-way dependency chain), so the type has to live where both the
// binder (web-server, which references web-application transitively) and the consumers
// (the identity handlers, same namespace, no using needed) can see it. SampleOptions stays under
// web-server/configuration/ (Configuration namespace) precisely because nothing outside web-server
// ever consumes it — this is the one place that convention does not fit.
//
// Sites partition exact origins by permanent RP ID. A flat AllowedOrigins list would
// let an origin configured for one party satisfy another party's origin check. Legacy
// AllowedRpIds retain their own host and the empty-list localhost port fallback.
// Only listed hosts can select a party. A parent RP ID does not trust every sibling.
// The binder appends AllowedRpIds to the localhost default. Leave that default out
// of appsettings.json. Explicit sites take precedence over their own legacy ID.
// The ingress overwrites X-Forwarded-Host and the InteractiveServer self-call forwards
// it. Either header can select only an operator-configured host.
// Deriving the RP ID from an arbitrary Host would let a caller choose the trust boundary.
// The localhost default remains in production because its loopback origin is local to the
// browser and cannot be served by a remote site. Anonymous Start returns 200 or 400,
// revealing allowed names. This is acceptable because the host names are public.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public class WebAuthnOptions
{
  public List<PasskeySite> Sites { get; set; } = [];
  public List<string> AllowedRpIds { get; set; } = ["localhost"];
  public string RpName { get; set; } = "TimeWarp Architecture";
  public List<string> AllowedOrigins { get; set; } = [];
}

public sealed class PasskeySite
{
  public string Host { get; set; } = "";
  public string RpId { get; set; } = "";
  public string Origins { get; set; } = "";

  public string[] ExactOrigins() => Aspire.PasskeyDomain.Origins(Host, Origins);
}
