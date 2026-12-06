#region Purpose
// Integration tests for the Entra link challenge mode (attach a Microsoft 365 identity to a signed-in principal).
#endregion

#region Design
// Host and request helpers are in EntraChallengeFixture. Link of a foreign active handle merges;
// already-on-this-account is 409. Link asserts the last-used stamp end-to-end.
#endregion

namespace EntraChallenge_;

using static EntraChallenge_.EntraChallengeFixture;

internal class Challenge_Link_Given_
{
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;
  private static IPrincipalStore? PrincipalStore;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge_Link_Given_>();

  public static async Task SetupOnce()
  {
    WebApplication = await EntraChallengeFixture.StartAsync();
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

  public static async Task Link_Without_Session_Should_401()
  {
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, Guid.NewGuid());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Link_Untrusted_Tenant_Should_403()
  {
    PrincipalStore.ShouldNotBeNull();
    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", UntrustedTenantId, Guid.NewGuid(), cookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Untrusted tenant");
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
      EntraAccountHandle.Encode(TrustedTenantId, objectId),
      EntraIssuerMaterial.FromTenantId(TrustedTenantId),
      "Microsoft 365");
    await PrincipalStore.AddCredentialAsync(entraCredential);

    Principal callerPrincipal = Principal.Create(PrincipalKind.Human);
    callerPrincipal.SetDisplayName("Caller");
    await PrincipalStore.AddPrincipalAsync(callerPrincipal);
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, objectId, cookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.PrincipalId.ShouldBe(callerPrincipal.Id);
    Principal? retiredPrincipal = await PrincipalStore.GetPrincipalAsync(ownerPrincipal.Id);
    retiredPrincipal.ShouldNotBeNull();
    retiredPrincipal.IsActive.ShouldBeFalse();
    retiredPrincipal.MergedIntoPrincipalId.ShouldBe(callerPrincipal.Id);
  }

  public static async Task Link_Already_On_This_Account_Should_409()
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
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Already on this account");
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
      preferredUsername: "Steven.Cramer@TimeWarp.Enterprises");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.Label.ShouldBe(EntraIdTokenClaims.ProviderLabel);
    foundCredential.AccountHint.ShouldBe("Steven.Cramer@TimeWarp.Enterprises");
  }

  public static async Task Link_Second_Active_Entra_Should_409()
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
        "Steven.Cramer@TimeWarp.Enterprises"));
    string cookie = await SignInAsync(callerPrincipal.Id);

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("link", TrustedTenantId, Guid.NewGuid(), cookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Microsoft 365 already linked");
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
