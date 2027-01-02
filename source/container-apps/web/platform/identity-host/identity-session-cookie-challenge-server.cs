#region Purpose
// Classifies identity-session cookie challenges: HTML/page deep links 302 to Login; /api stays 401.
#endregion

#region Design
// Task 154 SSOT for dual-mode cookie challenge (server-side HTML redirect — not SPA-shell serve).
// Root cause: OnRedirectToLogin was unconditional 401, so signed-out address-bar hits to [Authorize]
// pages never reached the SPA or task-153 RedirectToLogin. Cookie events already own the response;
// shell-serve would require dropping page [Authorize] metadata (blast radius). Strategy:
//   | Request class | Unauthenticated challenge | Authenticated forbid        |
//   | /api/…        | 401                       | 403                         |
//   | Non-API       | 302 → /Login?returnUrl=…  | 403 (never Login — no loop) |
// ShouldRedirectToLogin is path-only today: hard-stop if path starts with /api (contract seam
// must not HTML-redirect); every other path redirects. Sec-Fetch-Dest / Accept are not consulted
// because bare curl smoke and address-bar hits must both redirect; finer content negotiation is
// reserved if a non-api surface ever needs 401 instead of Login. BuildLoginRedirectTarget uses
// lowercase returnUrl (LoginPage SupplyParameterFromQuery) and path+query only
// (PathBase+Path+QueryString — never absolute origin; GetSafeReturnUrl open-redirect guard stays
// the client SSOT for post-sign-in). Forbid always stays 403 in Program cookie events —
// insufficient policy is not "sign in again."
// ShouldRedirectToLogin: Whether an unauthenticated challenge should 302 to Login instead of returning 401.
// ShouldRedirectToLogin: Path-only: contract seam never HTML-redirects; every other unauthenticated
// challenge goes to Login (address bar, Accept-less curl, document navigation).
#endregion

namespace TimeWarp.Architecture.Configuration;

public static class IdentitySessionCookieChallenge
{
  public const string LoginPath = "/Login";

  public const string ReturnUrlQueryParameter = "returnUrl";

  public static bool ShouldRedirectToLogin(HttpRequest httpRequest)
  {
    ArgumentNullException.ThrowIfNull(httpRequest);

    return !httpRequest.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
  }

  public static string BuildLoginRedirectTarget(HttpRequest httpRequest)
  {
    ArgumentNullException.ThrowIfNull(httpRequest);

    string returnUrl = $"{httpRequest.PathBase}{httpRequest.Path}{httpRequest.QueryString}";
    return $"{httpRequest.PathBase}{LoginPath}?{ReturnUrlQueryParameter}={Uri.EscapeDataString(returnUrl)}";
  }
}
