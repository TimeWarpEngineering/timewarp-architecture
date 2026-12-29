#region Purpose
// Selects the WebAuthn Relying Party for a ceremony from the request host, matched against
// WebAuthnOptions.AllowedRpIds — the per-request RP-ID selection at the heart of task 104-031.
#endregion

#region Design
// Pure and static (no injected state): the five identity handlers call Select as the FIRST step of
// Handle — before issuing or consuming any challenge — so a disallowed host never burns a challenge.
// The request host arrives via IRequestHostAccessor (web-server implementation); this method takes
// the already-read host string so it stays host-free and unit-testable without ASP.NET Core.
//
// Match is case-INSENSITIVE (OrdinalIgnoreCase) because DNS host names are case-insensitive, but the
// returned WebAuthnRelyingParty.Id is the ALLOWLIST entry's CANONICAL casing, not the request's — the
// RP ID that flows into ceremony options and rpIdHash verification must be the operator-approved
// spelling, never attacker-influenced casing echoed back from the Host header.
//
// FAIL-CLOSED, no host echo, no fallback: null/empty/unlisted host returns a fixed 400 problem whose
// Detail deliberately does NOT contain the requested host (no reflection of attacker-controlled input
// into the response body) and never substitutes a default RP ID. Its Type is
// PasskeyHostDefaults.HostNotAllowedProblemType so the SPA can name its own host (task 629). The allowlist is the entire trust
// boundary — a forged Host can only ever select among already-approved RP IDs.
//
// Explicit sites use only their own origins. An empty legacy subset must fail
// closed when a flat list was supplied, since an empty library list enables fallback.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class WebAuthnRelyingPartySelection
{
  public static OneOf<WebAuthnRelyingParty, SharedProblemDetails> Select(string? requestHost, WebAuthnOptions webAuthnOptions)
  {
    ArgumentNullException.ThrowIfNull(webAuthnOptions);

    if (!string.IsNullOrEmpty(requestHost))
    {
      foreach (PasskeySite passkeySite in webAuthnOptions.Sites)
      {
        string[] origins = passkeySite.ExactOrigins();
        if (origins.Any(origin => new Uri(origin).Host.Equals(requestHost, StringComparison.OrdinalIgnoreCase)))
        {
          return new WebAuthnRelyingParty(passkeySite.RpId, webAuthnOptions.RpName, origins);
        }
      }

      foreach (string allowedRpId in webAuthnOptions.AllowedRpIds)
      {
        if (string.Equals(allowedRpId, requestHost, StringComparison.OrdinalIgnoreCase))
        {
          if (webAuthnOptions.Sites.Any(passkeySite => passkeySite.RpId.Equals(allowedRpId, StringComparison.OrdinalIgnoreCase))) break;
          string[] origins = webAuthnOptions.AllowedOrigins.Where(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) && uri.Host.Equals(allowedRpId, StringComparison.OrdinalIgnoreCase)).ToArray();
          if (origins.Length == 0 && webAuthnOptions.AllowedOrigins.Count != 0) break;
          return new WebAuthnRelyingParty(allowedRpId, webAuthnOptions.RpName, origins);
        }
      }
    }

    return new SharedProblemDetails
    {
      Type = PasskeyHostDefaults.HostNotAllowedProblemType,
      Title = "Host not allowed",
      Status = 400,
      Detail = "Passkeys are not enabled for this host."
    };
  }
}
