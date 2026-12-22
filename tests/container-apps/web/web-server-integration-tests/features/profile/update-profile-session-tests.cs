#region Purpose
// HTTP cookie PUT coverage for UpdateProfile: identity-session authorizes and persists;
// anonymous PUT stays 401. Isolated cookie jar — do not reuse the shared HttpClient jar.
#endregion

#region Design
// GET GetProfile is AllowAnonymous (dual-mode demo) so handler-only and GET
// session tests never hit FastEndpoints auth on PUT. This suite sends PUT
// api/users/current/profile on an isolated client. Register+authenticate+isolated-cookie
// matches get-profile-session-tests.cs. Persistence is proven by a follow-up GET with the
// same cookie (store-backed fields, not the anonymous mock). Fixture: C-create per class.
// Task 409: UpdateProfile also accepts the agent-token scheme (a linked agent acting for the
// human), so an anonymous PUT is challenged by that scheme too: 401 with a Bearer challenge and
// the scheme's problem body, still no profile data.
#endregion

namespace UpdateProfileSession_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetProfile = TimeWarp.Architecture.Features.Profiles.GetProfile;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using UpdateProfile = TimeWarp.Architecture.Features.Profiles.UpdateProfile;

internal class Returns_
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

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

  public static async Task Persists_Given_Authorized_Session()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    await RegisterPasskey(integrationSoftwareAuthenticator);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);
    HttpResponseMessage authHttpResponseMessage = await TestApiService.GetHttpResponseMessage(authenticateCommand, CancellationToken.None);

    authHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    authHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();

    using HttpClient isolatedHttpClient = CreateIsolatedClient(setCookieValues!);
    UpdateProfile.Command command = ValidCommand();
    HttpResponseMessage putHttpResponseMessage = await PutProfile(isolatedHttpClient, command);

    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string putJson = await putHttpResponseMessage.Content.ReadAsStringAsync();
    UpdateProfile.Response? putBodyResponse =
      JsonSerializer.Deserialize<UpdateProfile.Response>(putJson, ContractSerializationDefaults.JsonSerializerOptions);
    putBodyResponse.ShouldNotBeNull();
    putBodyResponse.DisplayName.ShouldBe(command.DisplayName);
    putBodyResponse.Email.ShouldBe(command.Email);
    putBodyResponse.Language.ShouldBe(command.Language);
    putBodyResponse.Region.ShouldBe(command.Region);
    putBodyResponse.Theme.ShouldBe(command.Theme);
    putBodyResponse.Notifications.ShouldBe(command.Notifications);

    HttpResponseMessage getHttpResponseMessage = await isolatedHttpClient.GetAsync(GetProfile.Query.RouteTemplate);
    string getJson = await getHttpResponseMessage.Content.ReadAsStringAsync();
    GetProfile.Response profileResponse =
      JsonSerializer.Deserialize<GetProfile.Response>(getJson, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetProfile response deserialized to null.");
    profileResponse.DisplayName.ShouldBe(command.DisplayName);
    profileResponse.Email.ShouldBe(command.Email);
    profileResponse.Language.ShouldBe(command.Language);
    profileResponse.Region.ShouldBe(command.Region);
    profileResponse.Theme.ShouldBe(command.Theme);
    profileResponse.Notifications.ShouldBe(command.Notifications);
    profileResponse.DisplayName.ShouldNotBe("alias", "Authorized PUT must persist store-backed fields, not the anonymous GET mock.");
  }

  public static async Task Unauthorized_Given_No_Session()
  {
    using HttpClient anonymousHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await PutProfile(anonymousHttpClient, ValidCommand());
    string body = await httpResponseMessage.Content.ReadAsStringAsync();

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.WwwAuthenticate.ShouldContain(authenticationHeaderValue => authenticationHeaderValue.Scheme == "Bearer");
    body.ShouldNotContain("profile", Case.Insensitive);
  }

  private static UpdateProfile.Command ValidCommand() => new()
  {
    DisplayName = "Ada Lovelace",
    Email = "ada@example.com",
    Language = "en-US",
    Region = "US",
    Theme = "dark",
    Notifications = true
  };

  private static async Task<PrincipalId> RegisterPasskey(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);

    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    var registerCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(registerCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Registration setup for a profile-session test should succeed.");
    return result.AsT0.PrincipalId;
  }

  private static async Task<CompletePasskeyAuthentication.Command> BuildValidAuthenticateCommand(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyAuthentication.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyAuthentication.Response>(new StartPasskeyAuthentication.Command(), CancellationToken.None);

    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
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

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

  private static HttpClient CreateIsolatedClient(IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);
    return isolatedHttpClient;
  }

  private static async Task<HttpResponseMessage> PutProfile(HttpClient httpClient, UpdateProfile.Command command)
  {
    string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
    using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
    return await httpClient.PutAsync(UpdateProfile.Command.RouteTemplate, stringContent);
  }

}
