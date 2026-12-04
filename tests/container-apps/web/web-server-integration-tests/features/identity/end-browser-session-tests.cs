#region Purpose
// Integration tests for EndBrowserSession: register passkey → cookie → POST session/end → anonymous.
#endregion

#region Design
// Mirrors passkey-registration-tests isolation of Set-Cookie (shared HostGraph HttpClient jar).
// The JSON endpoint clears the identity-session cookie for a cookie-jar client. The
// SPA's browser sign-out reuses the same handler — see sign-out-browser-session-tests.
// Session_Then_Anonymous_After_End: CookieContainer applies the expired Set-Cookie. Resending
// the pre-logout Cookie header alone would still present a valid encrypted ticket.
#endregion

namespace EndBrowserSession_;

using EndBrowserSession = TimeWarp.Architecture.Features.Identity.EndBrowserSession;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

internal class Ends_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Ends_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  private const string RpId = "localhost";
  private static TestApiService TestApiService => new(WebTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

  public static async Task Session_Then_Anonymous_After_End()
  {
    CompletePasskeyRegistration.Command completeCommand =
      await BuildValidCompleteCommand(new IntegrationSoftwareAuthenticator());

    HttpResponseMessage completeHttpResponseMessage =
      await TestApiService.GetHttpResponseMessage(completeCommand, CancellationToken.None);
    completeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    completeHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues)
      .ShouldBeTrue();

    GetCurrentSession.Response beforeResponse = await GetCurrentSessionWithCookie(setCookieValues!);
    beforeResponse.IsAuthenticated.ShouldBeTrue();
    beforeResponse.PrincipalId.ShouldNotBeNull();

    using HttpClient isolatedHttpClient = CreateClientWithCookieContainer(setCookieValues!);
    HttpResponseMessage endHttpResponseMessage = await isolatedHttpClient.PostAsync(
      EndBrowserSession.Command.RouteTemplate,
      content: null);
    endHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage sessionAfterHttpResponseMessage = await isolatedHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    sessionAfterHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await sessionAfterHttpResponseMessage.Content.ReadAsStringAsync();
    GetCurrentSession.Response afterResponse =
      JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("null session");
    afterResponse.IsAuthenticated.ShouldBeFalse();
    afterResponse.PrincipalId.ShouldBeNull();
  }

  public static async Task Idempotent_When_Already_Anonymous()
  {
    OneOf<EndBrowserSession.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<EndBrowserSession.Response>(
        new EndBrowserSession.Command(),
        CancellationToken.None);

    result.IsT0.ShouldBeTrue("End session without cookie must succeed.");
  }

  private static async Task<CompletePasskeyRegistration.Command> BuildValidCompleteCommand(
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(
        new StartPasskeyRegistration.Command(),
        CancellationToken.None);

    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson(
      "webauthn.create",
      challenge,
      origin);

    return new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject),
    };
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

  private static async Task<GetCurrentSession.Response> GetCurrentSessionWithCookie(
    IEnumerable<string> setCookieValues)
  {
    using HttpClient isolatedHttpClient = CreateClientWithCookieHeader(setCookieValues);
    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();

    return JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession response deserialized to null.");
  }

  private static HttpClient CreateClientWithCookieHeader(IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);
    return isolatedHttpClient;
  }

  private static HttpClient CreateClientWithCookieContainer(IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    Uri baseUri = WebTestServerApplication.HttpClient.BaseAddress
      ?? throw new InvalidOperationException("Web HttpClient BaseAddress is null.");
    var cookieContainer = new CookieContainer();
    string nameValue = sessionCookie.Split(';')[0];
    string[] nv = nameValue.Split('=', 2);
    nv.Length.ShouldBe(2);
    cookieContainer.Add(baseUri, new Cookie(nv[0].Trim(), nv[1].Trim()));

    var httpClientHandler = new HttpClientHandler
    {
      UseCookies = true,
      CookieContainer = cookieContainer,
      CheckCertificateRevocationList = true,
    };
    return new HttpClient(httpClientHandler) { BaseAddress = baseUri };
  }
}
