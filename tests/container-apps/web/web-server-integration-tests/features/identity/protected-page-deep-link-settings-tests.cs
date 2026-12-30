#region Purpose
// Proves the Settings and Passkeys prerender facts: Microsoft 365 offered flag, Link / Unlink / Revoke
// availability and hints follow the server flags.
#endregion

#region Design
// Real HTTP through the ASP.NET pipeline: an isolated no-redirect HttpClient per test fetches the
// prerendered page with a passkey session cookie (minted via CredentialCeremonyHelpers), and the
// assertions read the rendered button tags.
// Settings prerender fetches credentials so Link remains available when an EntraAccount is
// linked, Unlink is disabled (with hint) when it is the last active credential, and Unlink is
// enabled when a passkey remains.
// The passkey row action is Revoke and it is disabled (with the RevokePasskeyHint text)
// when the row is the last active credential of ANY kind — an agent key on the same principal
// re-enables it even though the page lists only passkeys (same count as RevokeCredential.Handler).
// Pinned on Settings (Member) and on the Developer-gated /Passkeys demo page.
// Link, Unlink and Revoke follow the server's GetCredentials availability flags (no client
// predicate), so these prerender facts prove the real handler's flags reach the rendered buttons end to end.
// Settings prerender shows "Signed in · TimeWarp account · <fingerprint>" — the hosted
// auth-state provider derives the fingerprint claim from the cookie principal (no HTTP loopback).
// The redirect, forbid and Ok_Page_* tripwire cases are in
// protected-page-deep-link-pages-tests.
#endregion

namespace ProtectedPageDeepLink_;

using EntraAuthenticationOptions = TimeWarp.Architecture.Features.Identity.Application.EntraAuthenticationOptions;
using static ProtectedPageDeepLink_.ProtectedPageDeepLinkFixture;

internal class Settings_Returns_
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
  internal static void Register() => RegisterTests<Settings_Returns_>();

  public static async Task Settings_Microsoft365_Section_Should_Follow_Server_Offered_Flag()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    HttpResponseMessage hiddenHttpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
    string hiddenHtml = await hiddenHttpResponseMessage.Content.ReadAsStringAsync();
    hiddenHtml.ShouldNotContain("data-qa=\"Microsoft365Settings\"");
    hiddenHtml.ShouldNotContain("data-qa=\"LinkMicrosoft365\"");

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    EntraAuthenticationOptions entraAuthenticationOptions =
      asyncServiceScope.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    ISiteSettingsStore siteSettingsStore = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings? siteSettings = await siteSettingsStore.GetAsync();
    siteSettings.ShouldNotBeNull();
    string previousClientId = entraAuthenticationOptions.ClientId;
    bool previousSignIn = siteSettings!.EntraSignInEnabled;
    bool previousBootstrap = siteSettings.EntraAllowBootstrap;
    PasskeyPromptMode previousPasskeyPromptMode = siteSettings.PasskeyPromptMode;
    entraAuthenticationOptions.ClientId = "00000000-0000-0000-0000-000000000001";
    siteSettings.ReplacePolicy(true, previousBootstrap, previousPasskeyPromptMode);
    await siteSettingsStore.UpdateAsync(siteSettings);
    try
    {
      HttpResponseMessage shownHttpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
      string shownHtml = await shownHttpResponseMessage.Content.ReadAsStringAsync();
      shownHtml.ShouldContain("data-qa=\"Microsoft365Settings\"");
      shownHtml.ShouldContain("data-qa=\"LinkMicrosoft365\"");
    }
    finally
    {
      entraAuthenticationOptions.ClientId = previousClientId;
      SiteSettings? restoreSiteSettings = await siteSettingsStore.GetAsync();
      restoreSiteSettings.ShouldNotBeNull();
      restoreSiteSettings!.ReplacePolicy(previousSignIn, previousBootstrap, previousPasskeyPromptMode);
      await siteSettingsStore.UpdateAsync(restoreSiteSettings);
    }
  }

  public static async Task Settings_Merge_Preview_Can_Reload_And_Refusals_Explain_Recovery()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);
    IParkedEntraClaimsStore parkedEntraClaimsStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IParkedEntraClaimsStore>();
    Guid tenantId = Guid.NewGuid();
    string issuer = System.Text.Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(tenantId));
    string proof = parkedEntraClaimsStore.Park(new ParkedEntraClaims(
      new EntraIdTokenClaims(tenantId, Guid.NewGuid(), issuer, null, "other@example.test"), "/Settings")
    {
      CallerPrincipalId = principalId,
      OwnerPrincipalId = PrincipalId.New()
    });
    for (int visit = 0; visit < 2; visit++)
    {
      string html = await (await GetPageHtml(WebTestServerApplication, "/Settings?link=merge",
        $"{sessionCookie}; {EntraChoiceCookie.CookieName}={proof}")).Content.ReadAsStringAsync();
      html.ShouldContain("Merge accounts?");
      html.ShouldContain("other@example.test");
      html.ShouldContain(PrincipalFingerprint.Compute(principalId));
      html.ShouldContain(proof);
    }

    foreach (string reason in new[] { "locked", "expired", "alreadylinked" })
    {
      string html = await (await GetPageHtml(WebTestServerApplication, "/Settings?link=" + reason, sessionCookie)).Content.ReadAsStringAsync();
      html.ShouldContain(EntraLinkResult.Message(reason)!);
      html.ShouldNotContain(proof);
    }
  }

  public static async Task Settings_Linked_Entra_With_Passkey_Should_Keep_Link_And_Enable_Unlink()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);
    const string accountHint = "alex@example.test";
    await using IAsyncDisposable offeredAsyncDisposable = await EnableMicrosoft365OfferedAsync(WebTestServerApplication);
    Guid tenantId = await AddEntraAccountAsync(WebTestServerApplication, principalId, accountHint);
    Guid otherTenantId = await AddEntraAccountAsync(WebTestServerApplication, principalId, "other@example.test");

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"Microsoft365Settings\"");
    html.ShouldContain("data-qa=\"Microsoft365AccountLabel\"");
    html.ShouldContain(accountHint);
    html.ShouldContain(">" + accountHint + "<");
    html.ShouldContain("other@example.test");
    html.ShouldContain("Domain unknown");
    foreach (Guid id in new[] { tenantId, otherTenantId })
    {
      int position = html.IndexOf($">{id:D}</small>", StringComparison.Ordinal);
      position.ShouldBeGreaterThan(0);
      html[html.LastIndexOf('<', position, StringComparison.Ordinal)..position].ShouldStartWith("<small");
    }

    html.ShouldContain("data-qa=\"LinkMicrosoft365\"");
    html.ShouldContain("data-qa=\"Unlink\"");
    FindTagContaining(html, "data-qa=\"Unlink\"").ShouldNotContain("disabled");
    html.ShouldNotContain("data-qa=\"UnlinkMicrosoft365Hint\"");
  }

  public static async Task Settings_Entra_Only_Should_Disable_Unlink_With_Hint()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);
    const string accountHint = "alex@example.test";
    await using IAsyncDisposable offeredAsyncDisposable = await EnableMicrosoft365OfferedAsync(WebTestServerApplication);
    await AddEntraAccountAsync(WebTestServerApplication, principalId, accountHint);
    await RevokePasskeysAsync(WebTestServerApplication, principalId);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"Microsoft365Settings\"");
    html.ShouldContain(accountHint);
    html.ShouldContain("data-qa=\"LinkMicrosoft365\"");
    html.ShouldContain("data-qa=\"Unlink\"");
    FindTagContaining(html, "data-qa=\"Unlink\"").ShouldContain("disabled");
    html.ShouldContain("data-qa=\"UnlinkMicrosoft365Hint\"");
    html.ShouldContain("Add another sign-in method first");
  }

  public static async Task Settings_Single_Passkey_Should_Disable_Revoke_With_Hint()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"RevokePasskey\"");
    html.ShouldNotContain("data-qa=\"DeletePasskey\"");
    FindTagContaining(html, "data-qa=\"RevokePasskey\"").ShouldContain("disabled");
    html.ShouldContain("data-qa=\"RevokePasskeyHint\"");
    html.ShouldContain(LastCredentialHint);
  }

  public static async Task Settings_Passkey_Plus_Agent_Key_Should_Enable_Revoke()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.MemberRoleId]);
    await AddAgentKeyAsync(WebTestServerApplication, principalId, "ganda");

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Settings", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"RevokePasskey\"");
    FindTagContaining(html, "data-qa=\"RevokePasskey\"").ShouldNotContain("disabled");
    html.ShouldNotContain("data-qa=\"RevokePasskeyHint\"");
    html.ShouldNotContain(LastCredentialHint);
  }

  public static async Task Passkeys_Page_Single_Passkey_Should_Disable_Revoke_With_Hint()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.DeveloperRoleId]);

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Passkeys", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    html.ShouldContain("data-qa=\"RevokePasskey\"");
    FindTagContaining(html, "data-qa=\"RevokePasskey\"").ShouldContain("disabled");
    html.ShouldContain("data-qa=\"RevokePasskeyHint\"");
    html.ShouldContain(LastCredentialHint);
  }

  public static async Task Passkeys_Page_Passkey_Plus_Agent_Key_Should_Enable_Revoke()
  {
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, [RoleIds.DeveloperRoleId]);
    await AddAgentKeyAsync(WebTestServerApplication, principalId, "ganda");

    HttpResponseMessage httpResponseMessage = await GetPageHtml(WebTestServerApplication, "/Passkeys", sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();
    FindTagContaining(html, "data-qa=\"RevokePasskey\"").ShouldNotContain("disabled");
    html.ShouldNotContain("data-qa=\"RevokePasskeyHint\"");
  }
}
