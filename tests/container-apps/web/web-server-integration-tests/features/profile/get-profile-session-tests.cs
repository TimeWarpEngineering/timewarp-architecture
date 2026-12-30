#region Purpose
// Regression coverage: an authorized identity-session cookie must resolve GetProfile
// to a real store-backed profile, not the anonymous demo mock; an anonymous request must still get
// the mock.
#endregion

#region Design
// Root cause: the identity-session cookie principal carries only the
// timewarp:principal_id claim (cookie-browser-session-service-server.cs /
// identity-session-defaults-server.cs); a handler that looked for a different user claim never
// found one, so GetProfile.Handler always fell through to the anonymous mock for authenticated
// callers. The fix reads the principal through ICurrentPrincipalAccessor. The
// RealProfile_Given_Authorized_Session test below fails without that fix — see Results
// for the observed failing assertion text.
// Register+authenticate+isolated-cookie pattern is modeled directly on
// features/identity/passkey-authentication-tests.cs's Returns_.Ok_With_Cookie_And_Session_Given_
// Valid_Authentication / GetCurrentSessionWithCookie (same reason: the shared HttpClient's ambient
// cookie jar must not be relied on — each test isolates its own session cookie).
// Fixture: C-create per class (co-located Jaribu runfiles default, 145-008) — SetupOnce/CleanUpOnce own a fresh
// HostGraph, same as Passkey_Authentication_Tests.cs; this suite is not expensive/multi-class
// enough to warrant opting into the session fixture.
// RealProfile_Given_Authorized_Session: Regression: before the fix, an authorized session still resolved to the anonymous contract mock (DisplayName "alias") because the handler looked for a user claim that is never issued.
#endregion

namespace GetProfileSession_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using GetProfile = TimeWarp.Architecture.Features.Profiles.GetProfile;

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

  public static async Task RealProfile_Given_Authorized_Session()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    PrincipalId principalId = await RegisterPasskey(integrationSoftwareAuthenticator);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);
    HttpResponseMessage authHttpResponseMessage = await TestApiService.GetHttpResponseMessage(authenticateCommand, CancellationToken.None);

    authHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    authHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();

    GetProfile.Response profileResponse = await GetProfileWithCookie(setCookieValues!);

    profileResponse.DisplayName.ShouldBe(TimeWarp.Architecture.Features.Profiles.Application.ProfilePreferenceDefaults.Generate(principalId), "Task 150: authorized session must get the store-backed create-if-missing profile, not the anonymous mock.");
    profileResponse.DisplayName.ShouldNotBe("alias", "Task 150: authorized session must not fall through to the anonymous contract mock.");
    profileResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
  }

  public static async Task AnonymousMock_Given_No_Session()
  {
    using HttpClient anonymousHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await anonymousHttpClient.GetAsync(GetProfile.Query.RouteTemplate);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();

    GetProfile.Response? profileResponse =
      JsonSerializer.Deserialize<GetProfile.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

    profileResponse.ShouldNotBeNull();
    profileResponse.DisplayName.ShouldBe("alias");
  }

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

  private static async Task<GetProfile.Response> GetProfileWithCookie(IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault
      (value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);

    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.GetAsync(GetProfile.Query.RouteTemplate);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();

    return JsonSerializer.Deserialize<GetProfile.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetProfile response deserialized to null.");
  }

}
