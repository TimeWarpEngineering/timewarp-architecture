#region Purpose
// SPA AuthenticationStateProvider for the default non-mock path: first-party identity-session
// (passkey cookie) via GetCurrentSession — no Entra/MSAL required.
#endregion

#region Design
// RFC 219 D10: when Authentication:UseMock is off, the SPA always uses identity-session
// (Entra is a BFF named-scheme challenge, not a WASM MSAL session). Still needs an
// AuthenticationStateProvider for CascadingAuthenticationState / AuthorizeView.
// Reads GET api/identity/session (cookie ambient auth) and projects:
//   - PrincipalId → NameIdentifier + PrincipalIdClaimType (timewarp:principal_id)
//   - Response.RoleIds → ClaimTypes.Role (diagnostics / developer Claims page; task 147-004 D4)
//   - Response.Permissions → PermissionIds.ClaimType claims (task 182-003) so SPA policies
//     registered via AddPermissionClaimPolicies can AuthorizeView without an evaluator in WASM
//   - Response.AccountFingerprint → AccountFingerprintClaimType (task 253) so Settings can show
//     "Signed in · TimeWarp account · <fingerprint>", matching the passkey's stored user name
// An unavailable session has no privileges but remains distinguishable from a signed-out response.
// Empty RoleIds falls back to Member so a malformed/legacy payload still gets the product default.
// NotifySessionChanged lets Login / passkey ceremony refresh Blazor auth state after cookie set.
// AuthenticationType matches AuthenticationSchemeNames.IdentitySession so hosted
// PermissionRequirementHandler can pass the scheme into IPermissionEvaluator when this principal
// is used (WASM claim policies do not need the scheme).
//
// Task 183: not sealed — web-server registers HostedIdentitySessionAuthenticationStateProvider
// which prefers HttpContext.User during prerender (SPA HttpClient self-call cannot forward the
// identity-session cookie). Pure WASM still uses this type via IdentitySessionAuthenticationRegistration.
// A ceremony waits for the cookie read before publishing. With a completed task the listener
// resets synchronously before the handler writes the new principal's outcome and credential.
// NotifySessionChanged: this type notifies subscribers. It does not subscribe to itself.
#endregion

namespace TimeWarp.Architecture.Services;

public class IdentitySessionAuthenticationStateProvider : AuthenticationStateProvider
{
  internal sealed class UnavailableAuthenticationState() : AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

  private const string AuthenticationType = "identity-session";

  public const string PrincipalIdClaimType = "timewarp:principal_id";

  public const string AccountFingerprintClaimType = "timewarp:account_fingerprint";

  private readonly IWebServerApiService ApiServiceWebServerApiService;

  public IdentitySessionAuthenticationStateProvider(IWebServerApiService webServerApiService)
  {
    ApiServiceWebServerApiService = webServerApiService;
  }

  public override async Task<AuthenticationState> GetAuthenticationStateAsync()
  {
    try
    {
      OneOf<GetCurrentSession.Response, FileResponse, SharedProblemDetails> result =
        await ApiServiceWebServerApiService.GetResponse<GetCurrentSession.Response>(
          new GetCurrentSession.Query(),
          CancellationToken.None);

      if (!result.IsT0)
      {
        return new UnavailableAuthenticationState();
      }

      if (result.AsT0.IsAuthenticated && result.AsT0.PrincipalId is { } principalId)
      {
        GetCurrentSession.Response sessionResponse = result.AsT0;
        string principalIdValue = principalId.ToString();
        List<Claim> claims =
        [
          new(ClaimTypes.NameIdentifier, principalIdValue),
          new(PrincipalIdClaimType, principalIdValue),
        ];

        IEnumerable<RoleId> roleIds = sessionResponse.RoleIds is { Count: > 0 }
          ? sessionResponse.RoleIds
          : [RoleIds.MemberRoleId];
        foreach (RoleId roleId in roleIds)
        {
          claims.Add(new Claim(ClaimTypes.Role, roleId.ToString()));
        }

        if (sessionResponse.AccountFingerprint is { } accountFingerprint)
        {
          claims.Add(new Claim(AccountFingerprintClaimType, accountFingerprint));
        }

        foreach (string permissionId in sessionResponse.Permissions)
        {
          claims.Add(new Claim(PermissionIds.ClaimType, permissionId));
        }

        ClaimsIdentity claimsIdentity = new(claims, AuthenticationType);
        return new AuthenticationState(new ClaimsPrincipal(claimsIdentity));
      }
    }
    catch
    {
      return new UnavailableAuthenticationState();
    }

    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
  }

  public void NotifySessionChanged() => NotifyAuthenticationStateChanged(ReadSession());

  internal async Task NotifyCeremonyCompletedAsync()
  {
    AuthenticationState authenticationState = await ReadSession();
    NotifyAuthenticationStateChanged(Task.FromResult(authenticationState));
  }

  private Task<AuthenticationState> ReadSession()
  {
#pragma warning disable BL0013
    return GetAuthenticationStateAsync();
#pragma warning restore BL0013
  }
}
