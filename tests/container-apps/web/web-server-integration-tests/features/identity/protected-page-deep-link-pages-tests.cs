#region Purpose
// Proves signed-out HTML deep links to protected pages 302 to /Login?returnUrl=… while /api stays 401
// and authenticated forbid stays 403, plus the authenticated admin pages.
#endregion

#region Design
// Real HTTP through the ASP.NET pipeline (not WebTestServerApplication.Send / mediator) — only that
// path exercises identity-session cookie OnRedirectToLogin / OnRedirectToAccessDenied. Isolated
// HttpClient per test with AllowAutoRedirect=false so Location and status are observable. Passkey
// mint via CredentialCeremonyHelpers for signed-in cases (Member default; Admin/Roles needs
// Administrator so Member proves forbid ≠ Login). Cases mirror the dual-mode matrix in
// IdentitySessionCookieChallenge Design: HTML Accept + Accept-less fallback redirect; api/admin/roles
// anonymous 401; Member session cookie authenticated; Member /Admin/Roles 403.
// Resolved the old residual (authenticated HTML SSR stack overflow): hosted prerender
// now prefers HttpContext.User (HostedIdentitySessionAuthenticationStateProvider) and
// RedirectToLogin no longer navigates during static SSR. The Ok_Page_* cases below are the
// regression tripwire — pre-183 they killed the process (exit 134) instead of returning 200.
// They also assert the body is the real page, not RedirectToLogin's static sign-in fallback,
// so a silently-anonymous prerender state fails the test rather than passing on status alone.
// Settings and Passkeys prerender facts are in
// protected-page-deep-link-settings-tests.
#endregion

namespace ProtectedPageDeepLink_;

using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
using static ProtectedPageDeepLink_.ProtectedPageDeepLinkFixture;

internal class Pages_Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  public static async Task SetupOnce() => HostGraph = await ProtectedPageDeepLinkFixture.CreateHostAsync();

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Pages_Returns_>();

  public static async Task Redirect_To_Login_Given_Signed_Out_Settings_With_Html_Accept()
  {
    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/Settings");
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    AssertRedirectToLogin(httpResponseMessage, expectedReturnUrl: "/Settings");
  }

  public static async Task Redirect_To_Login_Given_Signed_Out_Settings_Without_Accept()
  {
    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/Settings");

    AssertRedirectToLogin(httpResponseMessage, expectedReturnUrl: "/Settings");
  }

  public static async Task Unauthorized_Given_Anonymous_Api_Roles()
  {
    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.Location.ShouldBeNull();
  }

  public static async Task Ok_Authenticated_Session_Given_Passkey_Member_Cookie()
  {
    (_, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Headers.Location.ShouldBeNull();
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.Contains("\"isAuthenticated\":true", StringComparison.OrdinalIgnoreCase)
      .ShouldBeTrue($"Expected authenticated session payload, got: {json}");
  }

  public static async Task Forbidden_Not_Login_Given_Passkey_Member_Admin_Roles_Html()
  {
    (_, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/Admin/Roles");
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    httpResponseMessage.Headers.Location.ShouldBeNull(
      "Authenticated forbid must stay 403 — never redirect to Login (task 154 / task 153 loop guard).");
  }

  public static async Task Ok_Page_Given_Passkey_Member_Settings_Html()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("Passkeys");
    html.ShouldContain("data-qa=\"CreatePasskey\"");
    html.ShouldContain("data-qa=\"AddExistingPasskey\"");
    html.ShouldContain("data-qa=\"SignedInAccount\"");
    html.ShouldContain(PrincipalFingerprint.Compute(principalId));
    html.ShouldNotContain("Sign in to continue",
      customMessage: "Prerender rendered RedirectToLogin's fallback — auth state was anonymous despite a valid cookie.");
    html.ShouldNotContain("data-qa=\"AuthenticationSettings\"");
    html.ShouldNotContain("data-qa=\"AuthenticationSave\"");
    html.ShouldNotContain("data-qa=\"Microsoft365Settings\"");
    html.ShouldNotContain("data-qa=\"LinkMicrosoft365\"");
  }

  public static async Task Forbidden_Not_Login_Given_Passkey_Member_Admin_Authentication_Html()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = CreateNoRedirectClient(WebTestServerApplication);
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/Admin/Authentication");
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    httpResponseMessage.Headers.Location.ShouldBeNull(
      "Authenticated forbid must stay 403 — never redirect to Login (task 154 / task 153 loop guard).");
  }

  public static async Task Ok_Page_Given_Passkey_Administrator_Admin_Authentication_Html()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Admin/Authentication", sessionCookie);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"AuthenticationSettings\"");
    html.ShouldContain("data-qa=\"ConfigurationTenant\"");
    html.ShouldContain("Microsoft 365 sign-in policy");
    html.ShouldNotContain("data-qa=\"AddConfigurationTenant\"");
    html.ShouldNotContain("data-qa=\"SaveAuthenticationSettings\"");
    html.ShouldNotContain("Sign in to continue",
      customMessage: "Prerender rendered RedirectToLogin's fallback — auth state was anonymous despite a valid cookie.");
  }

  public static async Task Ok_Page_Given_Passkey_Administrator_Admin_Roles_Html()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Admin/Roles", sessionCookie);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"NewRole\"");
    html.ShouldContain("aria-label=\"Breadcrumb\"");
    html.ShouldContain("data-qa=\"BreadcrumbCurrent\"");
    html.ShouldNotContain("data-qa=\"BackToRoles\"");
    html.ShouldNotContain("Sign in to continue",
      customMessage: "Prerender rendered RedirectToLogin's fallback — auth state was anonymous despite a valid cookie.");
  }
}
