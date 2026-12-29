#region Purpose
// End-to-end tests for the passkey authentication ceremony (StartPasskeyAuthentication +
// CompletePasskeyAuthentication): real host, real cookie middleware, register-then-authenticate
// against the same deterministic software authenticator used by the registration suite.
#endregion

#region Design
// Same GetResponse-not-Send rationale as Passkey_Registration_Tests.cs — CompletePasskeyAuthentication
// also issues a cookie via CookieBrowserSessionService, which requires a real HttpContext.
// Same per-class fixture-sharing caveat as Passkey_Registration_Tests.cs's Design region
// also applies here: WebTestServerApplication/HttpClient/cookie-jar are shared across
// every test method in this class, so the happy-path test below isolates its own session cookie
// (GetCurrentSessionWithCookie) rather than relying on the shared client's ambient state.
#endregion

namespace PasskeyAuthentication_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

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

  public static async Task Ok_With_Cookie_And_Session_Given_Valid_Authentication()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    PrincipalId registeredPrincipalId = await RegisterPasskey(integrationSoftwareAuthenticator);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);

    HttpResponseMessage httpResponseMessage = await TestApiService.GetHttpResponseMessage(authenticateCommand, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));

    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    CompletePasskeyAuthentication.Response? authenticateResponse =
      JsonSerializer.Deserialize<CompletePasskeyAuthentication.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    authenticateResponse.ShouldNotBeNull();
    authenticateResponse.PrincipalId.ShouldBe(registeredPrincipalId);

    GetCurrentSession.Response sessionResponse = await GetCurrentSessionWithCookie(setCookieValues!);

    sessionResponse.IsAuthenticated.ShouldBeTrue();
    sessionResponse.PrincipalId.ShouldBe(registeredPrincipalId);
  }

  public static async Task Stamps_Credential_LastUsedAt_Given_Valid_Authentication()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    PrincipalId principalId = await RegisterPasskey(integrationSoftwareAuthenticator);
    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Credential beforeCredential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    beforeCredential.LastUsedAt.ShouldBeNull("registration alone is not a use");

    DateTimeOffset justBefore = DateTimeOffset.UtcNow.AddSeconds(-1);
    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);
    HttpResponseMessage httpResponseMessage = await TestApiService.GetHttpResponseMessage(authenticateCommand, CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    Credential afterCredential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    afterCredential.LastUsedAt.ShouldNotBeNull();
    afterCredential.LastUsedAt.Value.ShouldBeGreaterThanOrEqualTo(justBefore);
    afterCredential.LastUsedAt.Value.ShouldBeLessThanOrEqualTo(DateTimeOffset.UtcNow.AddSeconds(1));
    afterCredential.Version.ShouldBe(beforeCredential.Version + 1, "exactly one write per ceremony");
  }

  public static async Task BadRequest_Given_Unknown_Credential()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Authentication with an unregistered credential should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task BadRequest_Given_Tampered_Signature()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    await RegisterPasskey(integrationSoftwareAuthenticator);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);

    byte[] signature = Base64Url.DecodeFromChars(authenticateCommand.Signature);
    signature[0] ^= 0xFF;
    authenticateCommand.Signature = Base64Url.EncodeToString(signature);

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Authentication with a tampered signature should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task BadRequest_Given_Reused_Challenge()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    await RegisterPasskey(integrationSoftwareAuthenticator);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First authentication should succeed.");

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> replay =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);

    replay.IsT2.ShouldBeTrue("Replayed authentication should fail.");
    replay.AsT2.Status.ShouldBe(400);
  }

  public static async Task ValidationError_Given_Oversized_CredentialId()
  {
    var command = new CompletePasskeyAuthentication.Command
    {
      CredentialId = new string('A', (2 * 1024) + 1),
      ClientDataJson = "QQ",
      AuthenticatorData = "QQ",
      Signature = "QQ"
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompletePasskeyAuthentication.Response>
      (command, nameof(CompletePasskeyAuthentication.Command.CredentialId));
  }

  public static async Task Forbidden_Given_Quarantined_Principal()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    PrincipalId principalId = await RegisterPasskey(integrationSoftwareAuthenticator);
    await QuarantinePrincipal(principalId);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator);

    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Authentication of a quarantined principal should return a problem.");
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account locked");
    result.AsT2.Type.ShouldBe("urn:timewarp:problem:account-locked");

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal principal = (await principalStore.GetPrincipalAsync(principalId))!;
    principal.ClearQuarantine();
    await principalStore.UpdatePrincipalAsync(principal);
    (await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(
      await BuildValidAuthenticateCommand(integrationSoftwareAuthenticator), CancellationToken.None)).AsT0.PrincipalId.ShouldBe(principalId);
  }

  private static async Task QuarantinePrincipal(PrincipalId principalId)
  {
    IPrincipalStore principalStore =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal? principal = await principalStore.GetPrincipalAsync(principalId);
    principal.ShouldNotBeNull();
    principal.Quarantine();
    await principalStore.UpdatePrincipalAsync(principal);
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

    result.IsT0.ShouldBeTrue("Registration setup for an authentication test should succeed.");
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

  private static async Task<GetCurrentSession.Response> GetCurrentSessionWithCookie(IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault
      (value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);

    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();

    return JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession response deserialized to null.");
  }

}
