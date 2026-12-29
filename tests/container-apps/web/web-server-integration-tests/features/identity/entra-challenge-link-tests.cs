#region Purpose
// Integration tests for the Entra link challenge mode (attach a Microsoft 365 identity to a signed-in principal).
#endregion

#region Design
// Host and request helpers are in EntraChallengeFixture. Link of a foreign active handle merges;
// refusals return to Settings. Link asserts the last-used stamp end-to-end.
#endregion

namespace EntraChallenge_;

using static EntraChallenge_.EntraChallengeFixture;

internal class Challenge_Link_Given_
{
  private static readonly EntraTicketProcessor_.ManualClock ManualClock = new(DateTimeOffset.UtcNow);
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;
  private static IPrincipalStore? PrincipalStore;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge_Link_Given_>();

  public static async Task SetupOnce()
  {
    WebApplication = await EntraChallengeFixture.StartAsync(ManualClock);
    HttpClient = WebApplication.GetTestClient();
    PrincipalStore = WebApplication.Services.GetRequiredService<IPrincipalStore>();
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    PrincipalStore = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static async Task Link_Without_Session_Should_Return_To_Settings()
  {
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, Guid.NewGuid());
    AssertRefusal(httpResponseMessage, "sessionchanged", "Sign in to the account you want to keep");
  }

  public static async Task Link_Untrusted_Tenant_Returns_To_Settings()
  {
    PrincipalStore.ShouldNotBeNull();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", UntrustedTenantId, Guid.NewGuid(), cookie);
    AssertRefusal(httpResponseMessage, "untrusted", "Choose another organization");
  }

  public static async Task Link_Foreign_Active_Handle_Should_Merge()
  {
    PrincipalStore.ShouldNotBeNull();
    Guid objectId = Guid.NewGuid();
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    ownerPrincipal.SetDisplayName("Owner");
    await PrincipalStore.AddPrincipalAsync(ownerPrincipal);
    Credential entraCredential = Credential.Create(
      ownerPrincipal.Id,
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(PartnerTenantId, objectId),
      EntraIssuerMaterial.FromTenantId(PartnerTenantId),
      "Microsoft 365");
    await PrincipalStore.AddCredentialAsync(entraCredential);

    Guid extraObjectId = Guid.NewGuid();
    await PrincipalStore.AddCredentialAsync(Credential.Create(ownerPrincipal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(PartnerTenantId, extraObjectId), EntraIssuerMaterial.FromTenantId(PartnerTenantId), "Microsoft 365"));
    Credential revokedCredential = Credential.Create(ownerPrincipal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(PartnerTenantId, Guid.NewGuid()), EntraIssuerMaterial.FromTenantId(PartnerTenantId), "Microsoft 365");
    revokedCredential.Revoke();
    await PrincipalStore.AddCredentialAsync(revokedCredential);

    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    callerPrincipal.SetDisplayName("Caller");
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    (await SendChallengeAsync("link", TrustedTenantId, objectId, cookie)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", PartnerTenantId, objectId, cookie, "other@example.test");
    string proof = MergeProof(httpResponseMessage);
    for (int visit = 0; visit < 2; visit++)
    {
      using HttpRequestMessage previewHttpRequestMessage = new(HttpMethod.Get, "/api/identity/entra/merge");
      previewHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", $"{cookie}; {EntraChoiceCookie.CookieName}={proof}");
      string json = await (await HttpClient!.SendAsync(previewHttpRequestMessage)).Content.ReadAsStringAsync();
      json.ShouldContain("other@example.test");
      json.ShouldContain("Southridge Design");
      json.ShouldContain(PrincipalFingerprint.Compute(callerPrincipal.Id));
      json.ShouldContain(proof);
      (await PrincipalStore.GetPrincipalAsync(ownerPrincipal.Id))!.IsActive.ShouldBeTrue();
    }

    (await ConfirmAsync(cookie, proof)).Headers.Location!.OriginalString.ShouldBe("/");
    (await PrincipalStore.ListCredentialsAsync(callerPrincipal.Id)).Count.ShouldBe(3);
    (await PrincipalStore.GetCredentialAsync(revokedCredential.Id))!.PrincipalId.ShouldBe(ownerPrincipal.Id);
    (await PrincipalStore.GetCredentialAsync(revokedCredential.Id))!.IsRevoked.ShouldBeTrue();
    (await SendChallengeAsync("bootstrap", PartnerTenantId, extraObjectId)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    AssertRefusal(await ConfirmAsync(cookie, proof), "expired", "This confirmation is no longer available. If the account is not listed below, click Link Microsoft 365 again.");
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(PartnerTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.PrincipalId.ShouldBe(callerPrincipal.Id);
    Principal? retiredPrincipal = await PrincipalStore.GetPrincipalAsync(ownerPrincipal.Id);
    retiredPrincipal.ShouldNotBeNull();
    retiredPrincipal.IsActive.ShouldBeFalse();
    retiredPrincipal.MergedIntoPrincipalId.ShouldBe(callerPrincipal.Id);
  }

  public static async Task Link_Already_On_This_Account_Returns_To_Settings()
  {
    PrincipalStore.ShouldNotBeNull();
    Guid objectId = Guid.NewGuid();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    await PrincipalStore.AddCredentialAsync(
      Credential.Create(
        callerPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, objectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "Microsoft 365"));
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, objectId, cookie);
    AssertRefusal(httpResponseMessage, "alreadylinked", "Choose another account");
  }

  public static async Task Link_With_Session_Should_Attach_And_Redirect()
  {
    PrincipalStore.ShouldNotBeNull();
    Guid objectId = Guid.NewGuid();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, objectId, cookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.PrincipalId.ShouldBe(callerPrincipal.Id);
    foundCredential.IsRevoked.ShouldBeFalse();
    foundCredential.LastUsedAt.ShouldNotBeNull("linking stamps last-used (task 252)");
    foundCredential.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    foundCredential.AccountHint.ShouldBeNull("the name claim names the person, not the account (task 250)");
  }

  public static async Task Link_Should_Store_Preferred_Username_As_Account_Hint()
  {
    PrincipalStore.ShouldNotBeNull();
    Guid objectId = Guid.NewGuid();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync(
      "link",
      TrustedTenantId,
      objectId,
      cookie,
      preferredUsername: "alex@example.test");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    foundCredential.AccountHint.ShouldBe("alex@example.test");
  }

  public static async Task Link_Second_Active_Entra_Should_Succeed()
  {
    PrincipalStore.ShouldNotBeNull();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    Guid firstObjectId = Guid.NewGuid();
    await PrincipalStore.AddCredentialAsync(
      Credential.Create(
        callerPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, firstObjectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "alex@example.test"));
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, Guid.NewGuid(), cookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    (await PrincipalStore.ListCredentialsAsync(callerPrincipal.Id)).Count.ShouldBe(2);
  }

  public static async Task Merge_Requires_Original_Session_Fresh_Proof_And_Current_Policy()
  {
    PrincipalStore.ShouldNotBeNull();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    Principal ownerPrincipal = Principal.Create(PrincipalKind.Human);
    Principal otherPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    await PrincipalStore.AddPrincipalAsync(ownerPrincipal);
    await PrincipalStore.AddPrincipalAsync(otherPrincipal);
    Guid objectId = Guid.NewGuid();
    await PrincipalStore.AddCredentialAsync(Credential.Create(ownerPrincipal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(PartnerTenantId, objectId), EntraIssuerMaterial.FromTenantId(PartnerTenantId), "Microsoft 365"));
    string cookie = await SignInAsync(callerPrincipal.Id);
    async Task<string> ProveAsync() => MergeProof(await SendChallengeAsync("link", PartnerTenantId, objectId, cookie));

    AssertRefusal(await ConfirmAsync(await SignInAsync(otherPrincipal.Id), await ProveAsync()), "expired", "This confirmation is no longer available. If the account is not listed below, click Link Microsoft 365 again.");
    string expired = await ProveAsync();
    ManualClock.Advance(TimeSpan.FromMinutes(11));
    AssertRefusal(await ConfirmAsync(cookie, expired), "expired", "This confirmation is no longer available. If the account is not listed below, click Link Microsoft 365 again.");

    ISiteSettingsStore siteSettingsStore = WebApplication!.Services.GetRequiredService<ISiteSettingsStore>();
    foreach (bool disable in new[] { false, true })
    {
      string proof = await ProveAsync();
      SiteSettings siteSettings = (await siteSettingsStore.GetAsync())!;
      IReadOnlyList<EntraAcceptedTenant> tenants = siteSettings.EntraAcceptedTenants.ToArray();
      try
      {
        siteSettings.ReplacePolicy(!disable, true, siteSettings.PasskeyPromptMode);
        if (!disable)
        {
          siteSettings.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Restricted, [EntraAcceptedTenant.IdOnly(TrustedTenantId)]);
        }

        await siteSettingsStore.UpdateAsync(siteSettings);
        AssertRefusal(await ConfirmAsync(cookie, proof), disable ? "disabled" : "untrusted", "administrator");
      }
      finally
      {
        siteSettings = (await siteSettingsStore.GetAsync())!;
        siteSettings.ReplacePolicy(true, true, siteSettings.PasskeyPromptMode);
        siteSettings.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Restricted, tenants);
        await siteSettingsStore.UpdateAsync(siteSettings);
      }
    }

    ownerPrincipal = (await PrincipalStore.GetPrincipalAsync(ownerPrincipal.Id))!;
    ownerPrincipal.Quarantine();
    await PrincipalStore.UpdatePrincipalAsync(ownerPrincipal);
    AssertRefusal(await SendChallengeAsync("link", PartnerTenantId, objectId, cookie), "locked", "Contact an administrator");
    (await PrincipalStore.ListCredentialsAsync(ownerPrincipal.Id)).Count.ShouldBe(1);
    (await PrincipalStore.ListCredentialsAsync(callerPrincipal.Id)).ShouldBeEmpty();
    (await PrincipalStore.ListCredentialsAsync(otherPrincipal.Id)).ShouldBeEmpty();
  }

  public static Task Organization_Uses_Name_Domain_Then_Home()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = new() { TenantId = TrustedTenantId.ToString("D") };
    SiteSettings siteSettings = SiteSettings.Create(entraSignInEnabled: true, entraAllowBootstrap: true,
      passkeyPromptMode: PasskeyPromptMode.Soft, entraAcceptedTenants: [new EntraAcceptedTenant(PartnerTenantId, "south.example.test")]);
    EntraOrganization.Label(PartnerTenantId, siteSettings, entraAuthenticationOptions).ShouldBe("south.example.test");
    EntraOrganization.Label(TrustedTenantId, siteSettings, entraAuthenticationOptions).ShouldBe("Home organization");
    return Task.CompletedTask;
  }

  private static void AssertRefusal(HttpResponseMessage httpResponseMessage, string reason, string guidance)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.Location!.OriginalString.ShouldBe("/Settings?link=" + reason);
    TimeWarp.Architecture.Features.Identity.EntraLinkResult.Message(reason)!.ShouldContain(guidance);
  }

  private static string MergeProof(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.Location!.OriginalString.ShouldBe("/Settings?link=merge");
    return httpResponseMessage.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(EntraChoiceCookie.CookieName, StringComparison.Ordinal))
      .Split(';')[0].Split('=')[1];
  }

  private static async Task<HttpResponseMessage> ConfirmAsync(string cookie, string proof)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/api/identity/entra/confirm-merge");
    httpRequestMessage.Headers.TryAddWithoutValidation("Cookie", cookie);
    httpRequestMessage.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["proof"] = proof });
    return await HttpClient!.SendAsync(httpRequestMessage);
  }

  private static Task<HttpResponseMessage> SendChallengeAsync(
    string mode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId,
    string? cookie = null,
    string? preferredUsername = null,
    string? name = null) =>
    EntraChallengeFixture.SendChallengeAsync(HttpClient, mode, tenantId, objectId, cookie, preferredUsername, name);

  private static Task<string> SignInAsync(PrincipalId principalId) => EntraChallengeFixture.SignInAsync(HttpClient, principalId);
}
