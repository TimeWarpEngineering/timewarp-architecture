#region Purpose
// Selects the WebAuthn relying party for the current request and records refused hosts for Admin → Setup.
#endregion

#region Design
// Task 629. Every passkey ceremony handler calls Select first, before it issues or consumes a
// challenge. It reads the public host (IRequestHostAccessor), runs the pure
// WebAuthnRelyingPartySelection.Select against WebAuthnOptions, and then:
// - refused: records the host in PasskeyHostSightings, and in Development sets the problem's
//   PasskeyHostDefaults.DevelopmentExtension so the SPA prints the setup command. The problem
//   still never carries the host (see PasskeyHostDefaults).
// - selected: tells PasskeyHostSightings the host is allowed, which clears its Setup row.
// Scoped because IRequestHostAccessor is scoped.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class PasskeyRelyingPartySelector
{
  private readonly IRequestHostAccessor RequestHostAccessor;
  private readonly IOptions<WebAuthnOptions> Options;
  private readonly PasskeyHostSightings PasskeyHostSightings;
  private readonly IHostEnvironment HostEnvironment;

  public PasskeyRelyingPartySelector
  (
    IRequestHostAccessor requestHostAccessor,
    IOptions<WebAuthnOptions> options,
    PasskeyHostSightings passkeyHostSightings,
    IHostEnvironment hostEnvironment
  )
  {
    RequestHostAccessor = requestHostAccessor;
    Options = options;
    PasskeyHostSightings = passkeyHostSightings;
    HostEnvironment = hostEnvironment;
  }

  public string? FallbackOrigin(WebAuthnRelyingParty webAuthnRelyingParty)
  {
    if (RequestHostAccessor.GetRequestHost() is not { } host || Aspire.PasskeyDomain.IsNative(host, webAuthnRelyingParty.Id)) return null;
    return webAuthnRelyingParty.Origins.FirstOrDefault(origin => Aspire.PasskeyDomain.IsNative(new Uri(origin).Host, webAuthnRelyingParty.Id));
  }

  public OneOf<WebAuthnRelyingParty, SharedProblemDetails> Select()
  {
    string? requestHost = RequestHostAccessor.GetRequestHost();
    OneOf<WebAuthnRelyingParty, SharedProblemDetails> relyingPartyResult =
      WebAuthnRelyingPartySelection.Select(requestHost, Options.Value);

    if (relyingPartyResult.IsT0)
    {
      PasskeyHostSightings.Allowed(requestHost);
      return relyingPartyResult;
    }

    PasskeyHostSightings.Refused(requestHost);
    if (HostEnvironment.IsDevelopment())
    {
      relyingPartyResult.AsT1.Extensions[PasskeyHostDefaults.DevelopmentExtension] = true;
    }

    return relyingPartyResult;
  }
}
