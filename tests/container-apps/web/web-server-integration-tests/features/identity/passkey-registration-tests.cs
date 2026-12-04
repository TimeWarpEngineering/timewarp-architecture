#region Purpose
// End-to-end tests for the passkey registration ceremony (StartPasskeyRegistration +
// CompletePasskeyRegistration): real host, real cookie middleware, a deterministic software
// authenticator standing in for the browser/platform authenticator.
#endregion

#region Design
// These tests deliberately use WebTestServerApplication.GetResponse (real HTTP, through
// TestApiService/HttpClient), never .Send (ScopedSender — in-process, no HttpContext).
// CookieBrowserSessionService.IssueAsync requires an active HttpContext (it throws otherwise), so
// only the real-HTTP path can exercise a completing ceremony; .Send is what the Roles/TrackEvent
// suites use precisely because those handlers need no HttpContext.
// WebTestServerApplication — and its HttpClient, and that
// HttpClient's cookie container — is constructed ONCE and shared across every test method in this
// class (one SetupOnce host per class; the sibling integration-software-authenticator.cs Design
// region documents the same observation, and it is precisely WHY that fixture's CredentialId had to
// become per-instance-random rather than a fixed constant — a fresh-per-method host could never have
// collided). Consequently the shared HttpClient's ambient cookie jar can carry a session cookie from
// an EARLIER test method into a LATER one. Every test here that asserts session state therefore
// isolates its own cookie explicitly (GetCurrentSessionWithCookie, using a fresh HttpClient scoped to
// just the Set-Cookie value this test's own completion response returned) rather than relying on the
// shared client's ambient state, so no test's session assertion depends on run order.
// BadRequest_Given_Reused_Challenge: Replaying the exact same completed payload: the challenge was already consumed on the first call (challenge-consume-before-verify is deliberate — see the handler's Design region), so this must fail even though the payload itself is otherwise byte-identical to a valid one.
// Ok_Given_Http_Localhost_Origin_With_Empty_AllowedOrigins: The browser origin of `dev open --target kubernetes` (a plain-http kubectl port-forward). The host's AllowedOrigins is empty, so the loopback-http fallback must accept it.
#endregion

namespace PasskeyRegistration_;

using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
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

  public static async Task Ok_With_Cookie_And_Session_Given_Valid_Registration()
  {
    CompletePasskeyRegistration.Command completeCommand = await BuildValidCompleteCommand(new IntegrationSoftwareAuthenticator());

    HttpResponseMessage httpResponseMessage = await TestApiService.GetHttpResponseMessage(completeCommand, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));

    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    CompletePasskeyRegistration.Response? completeResponse =
      JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    completeResponse.ShouldNotBeNull();

    GetCurrentSession.Response sessionResponse = await GetCurrentSessionWithCookie(setCookieValues!);

    sessionResponse.IsAuthenticated.ShouldBeTrue();
    sessionResponse.PrincipalId.ShouldBe(completeResponse.PrincipalId);
  }

  public static async Task BadRequest_Given_Reused_Challenge()
  {
    CompletePasskeyRegistration.Command completeCommand = await BuildValidCompleteCommand(new IntegrationSoftwareAuthenticator());

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(completeCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First completion should succeed.");

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> replay =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(completeCommand, CancellationToken.None);

    replay.IsT2.ShouldBeTrue("Replayed completion should fail.");
    replay.AsT2.Status.ShouldBe(400);
  }

  public static async Task BadRequest_Given_Wrong_Origin()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();

    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, "https://evil.example");

    var completeCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Wrong-origin completion should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task Ok_Given_Http_Localhost_Origin_With_Empty_AllowedOrigins()
  {
    CompletePasskeyRegistration.Command completeCommand =
      await BuildValidCompleteCommand(new IntegrationSoftwareAuthenticator(), origin: "http://localhost:36371");

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("http://localhost completion should succeed with an empty AllowedOrigins.");
  }

  public static async Task BadRequest_Given_Http_Non_Loopback_Origin()
  {
    CompletePasskeyRegistration.Command completeCommand =
      await BuildValidCompleteCommand(new IntegrationSoftwareAuthenticator(), origin: "http://evil.example");

    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("http on a non-loopback host should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task ValidationError_Given_Empty_CredentialId()
  {
    var command = new CompletePasskeyRegistration.Command
    {
      CredentialId = "",
      ClientDataJson = "QQ",
      AttestationObject = "QQ"
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompletePasskeyRegistration.Response>
      (command, nameof(CompletePasskeyRegistration.Command.CredentialId));
  }

  public static async Task ValidationError_Given_Oversized_CredentialId()
  {
    var command = new CompletePasskeyRegistration.Command
    {
      CredentialId = new string('A', (2 * 1024) + 1),
      ClientDataJson = "QQ",
      AttestationObject = "QQ"
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompletePasskeyRegistration.Response>
      (command, nameof(CompletePasskeyRegistration.Command.CredentialId));
  }

  public static async Task Conflict_Given_Duplicate_Credential()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();

    CompletePasskeyRegistration.Command firstCommand = await BuildValidCompleteCommand(integrationSoftwareAuthenticator);
    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(firstCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First registration should succeed.");

    CompletePasskeyRegistration.Command secondCommand = await BuildValidCompleteCommand(integrationSoftwareAuthenticator);
    OneOf<CompletePasskeyRegistration.Response, FileResponse, SharedProblemDetails> second =
      await WebTestServerApplication.GetResponse<CompletePasskeyRegistration.Response>(secondCommand, CancellationToken.None);

    second.IsT2.ShouldBeTrue("Duplicate credential registration should fail.");
    second.AsT2.Status.ShouldBe(409);
  }

  private static async Task<CompletePasskeyRegistration.Command> BuildValidCompleteCommand
  (
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator,
    string? origin = null
  )
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);

    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    origin ??= WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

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
