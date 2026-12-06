#region Purpose
// HTTP and WebAuthn ceremony calls for PasskeyAudience_.Returns_ against one test host.
#endregion

#region Design
// Split from passkey-audience-tests.cs so the test file stays under the line cap. Each call goes
// to the host this instance was built with. Anonymous ceremonies use the host's shared client;
// signed-in calls build an isolated client carrying only the session cookie, so one caller's
// cookie never leaks into another call. Assertions here are transport checks (200 on a start);
// the behavior under test stays in the test class.
#endregion

namespace PasskeyAudience_;

using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

internal sealed class PasskeyAudienceHttp(WebTestServerApplication webTestServerApplication)
{
  private const string RpId = "localhost";

  private WebTestServerApplication WebTestServerApplication { get; } = webTestServerApplication;

  public async Task<GetSignInMethods.Response> ReadOfferedAsync()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetSignInMethods.Query.RouteTemplate);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSignInMethods.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSignInMethods deserialized to null.");
  }

  public async Task<CompletePasskeyRegistration.Command> BuildRegistrationAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    HttpResponseMessage startHttpResponseMessage = await PostAsync(
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command());
    startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyRegistration.Response? startedResponse =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(
        await startHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    startedResponse.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(startedResponse.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);
    return new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };
  }

  public async Task<CompletePasskeyAuthentication.Command> BuildAuthenticationAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    HttpResponseMessage startHttpResponseMessage = await PostAsync(
      StartPasskeyAuthentication.Command.RouteTemplate,
      new StartPasskeyAuthentication.Command());
    startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyAuthentication.Response? startedResponse =
      JsonSerializer.Deserialize<StartPasskeyAuthentication.Response>(
        await startHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    startedResponse.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(startedResponse.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: false);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, origin);
    byte[] signature = integrationSoftwareAuthenticator.Sign(authenticatorData, clientDataJson);
    return new CompletePasskeyAuthentication.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AuthenticatorData = Base64Url.EncodeToString(authenticatorData),
      Signature = Base64Url.EncodeToString(signature)
    };
  }

  public static async Task<GetSiteSettings.Response> ReadSettingsAsync(HttpClient httpClient)
  {
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
  }

  public static Task<HttpResponseMessage> PutSettingsAsync(
    HttpClient httpClient,
    GetSiteSettings.Response currentResponse,
    PasskeyAudience passkeyAudience,
    bool entraSignInEnabled)
  {
    string body = JsonSerializer.Serialize(
      new
      {
        entraSignInEnabled,
        entraAllowBootstrap = currentResponse.EntraAllowBootstrap,
        passkeyPromptMode = currentResponse.PasskeyPromptMode.ToString(),
        entraTenantAcceptanceMode = currentResponse.EntraTenantAcceptanceMode.ToString(),
        entraAcceptedTenants = currentResponse.EntraAcceptedTenants,
        passkeyAudience = passkeyAudience.ToString(),
        version = currentResponse.Version
      },
      ContractSerializationDefaults.JsonSerializerOptions);
    return httpClient.PutAsync("api/settings", new StringContent(body, Encoding.UTF8, "application/json"));
  }

  public HttpClient Isolated(string sessionCookie)
  {
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);
    return httpClient;
  }

  public Task<HttpResponseMessage> PostAsync(string route, object body) =>
    PostAsync(WebTestServerApplication.HttpClient, route, body);

  public static Task<HttpResponseMessage> PostAsync(HttpClient httpClient, string route, object body)
  {
    string json = JsonSerializer.Serialize(body, body.GetType(), ContractSerializationDefaults.JsonSerializerOptions);
    HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, route)
    {
      Content = new StringContent(json, Encoding.UTF8, "application/json")
    };
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    return httpClient.SendAsync(httpRequestMessage);
  }

  public static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challenge = jsonDocument.RootElement.GetProperty("challenge").GetString()
      ?? throw new InvalidOperationException("WebAuthn options omitted challenge.");
    return Base64Url.DecodeFromChars(challenge);
  }
}
