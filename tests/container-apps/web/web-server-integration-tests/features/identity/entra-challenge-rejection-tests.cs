#region Purpose
// Integration tests for Entra challenge requests that are rejected (disabled, invalid mode, bad token claims).
#endregion

#region Design
// Host and request helpers are in EntraChallengeFixture. Each case is refused before a ticket
// completes: sign-in disabled is 403, an unknown mode and bad token claims are 400.
#endregion

namespace EntraChallenge_;

using static EntraChallenge_.EntraChallengeFixture;

internal class Challenge_Rejection_Given_
{
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge_Rejection_Given_>();

  public static async Task SetupOnce()
  {
    WebApplication = await EntraChallengeFixture.StartAsync();
    HttpClient = WebApplication.GetTestClient();
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static async Task Challenge_When_Sign_In_Disabled_Should_403()
  {
    WebApplication.ShouldNotBeNull();
    ISiteSettingsStore siteSettingsStore = WebApplication.Services.GetRequiredService<ISiteSettingsStore>();
    SiteSettings? currentSiteSettings = await siteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    bool previous = currentSiteSettings!.EntraSignInEnabled;
    currentSiteSettings.ReplacePolicy(false, currentSiteSettings.EntraAllowBootstrap, currentSiteSettings.PasskeyPromptMode);
    await siteSettingsStore.UpdateAsync(currentSiteSettings);
    try
    {
      HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, Guid.NewGuid());
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
      sharedProblemDetails.Title.ShouldBe("Sign-in disabled");
    }
    finally
    {
      SiteSettings? restoreSiteSettings = await siteSettingsStore.GetAsync();
      restoreSiteSettings.ShouldNotBeNull();
      restoreSiteSettings!.ReplacePolicy(previous, restoreSiteSettings.EntraAllowBootstrap, restoreSiteSettings.PasskeyPromptMode);
      await siteSettingsStore.UpdateAsync(restoreSiteSettings);
    }
  }

  public static async Task Invalid_Mode_Should_400()
  {
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("signin", TrustedTenantId, Guid.NewGuid());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Invalid Entra challenge mode");
  }

  public static async Task Issuer_Mismatch_Should_400()
  {
    HttpClient.ShouldNotBeNull();
    using HttpRequestMessage httpRequestMessage = new(
      HttpMethod.Get,
      "/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2F");
    httpRequestMessage.Headers.TryAddWithoutValidation(TenantIdHeader, TrustedTenantId.ToString("D"));
    httpRequestMessage.Headers.TryAddWithoutValidation(ObjectIdHeader, Guid.NewGuid().ToString("D"));
    httpRequestMessage.Headers.TryAddWithoutValidation(FakeEntraHeaders.Issuer, "https://login.microsoftonline.com/wrong/v2.0");
    HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Invalid Entra token");
    sharedProblemDetails.Detail.ShouldBe("The Entra ID token issuer does not match the tenant.");
  }

  public static async Task Missing_Oid_Should_400_Naming_The_Failing_Check()
  {
    HttpClient.ShouldNotBeNull();
    using HttpRequestMessage httpRequestMessage = new(
      HttpMethod.Get,
      "/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2F");
    httpRequestMessage.Headers.TryAddWithoutValidation(TenantIdHeader, TrustedTenantId.ToString("D"));
    httpRequestMessage.Headers.TryAddWithoutValidation(FakeEntraHeaders.OmitObjectId, "1");
    HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Invalid Entra token");
    sharedProblemDetails.Detail.ShouldBe("The Entra ID token is missing the oid claim.");
    (sharedProblemDetails.Detail ?? "").ShouldNotContain(TrustedTenantId.ToString("D"));
  }

  private static Task<HttpResponseMessage> SendChallengeAsync(
    string mode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId,
    string? cookie = null,
    string? preferredUsername = null,
    string? name = null) =>
    EntraChallengeFixture.SendChallengeAsync(HttpClient, mode, tenantId, objectId, cookie, preferredUsername, name);
}
