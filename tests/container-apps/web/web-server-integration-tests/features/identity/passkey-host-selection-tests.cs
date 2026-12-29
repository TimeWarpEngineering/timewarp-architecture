#region Purpose
// End-to-end tests for per-request WebAuthn RP-ID selection: the same running host
// serves passkeys under a second allowlisted host, rejects an unlisted host (by Host or by
// X-Forwarded-Host), and selects from X-Forwarded-Host when the ingress (or the InteractiveServer
// self-call) sets it — the RP ID is chosen from the public host against
// WebAuthnOptions.AllowedRpIds.
#endregion

#region Design
// The test project's appsettings.web-server.test.json pins AllowedRpIds to ["localhost","webauthn-second.test"]
// (localhost is the C# default; webauthn-second.test is appended — see WebAuthnOptions_Binding_Tests).
// Each request sets its Host explicitly via HttpRequestMessage.Headers.Host so a single shared host
// (bound via InProcTestPorts.WebHostUrl, localhost:<base>) exercises multiple RP IDs. Raw HttpRequestMessage (not TestApiService)
// is required because per-request Host cannot be set through the shared HttpClient's default headers.
// The ceremony vectors are built with rpId/origin matching the SELECTED host: registering under
// webauthn-second.test means authenticatorData hashes "webauthn-second.test" and clientDataJSON's
// origin is https://webauthn-second.test — the empty-AllowedOrigins fallback then accepts it because
// its host equals the selected RP ID.
// X-Forwarded-Host is the public host (the ingress SETS it and sends the destination as Host —
// HttpRequestHostAccessor's Design region). It only SELECTS: an allowlisted forwarded host moves
// rp.id to it, and an unlisted one is "Host not allowed" even when the real Host is allowlisted —
// the forged value is never replaced by Host and never expands AllowedRpIds.
// The sign-in message (task 629): the 400 never carries the host; it carries the problem type and,
// in Development (every integration host), the development flag. The SPA builds the message from
// PasskeyHostDefaults with the host it is on, so the fact asserts that message for this host in
// both modes, and that the refused host is in PasskeyHostSightings for Admin → Setup.
// Post: SocketsHttpHandler checks the certificate name against the request authority, and
// Headers.Host does not change that authority, so a non-localhost host needs the certificate
// override. Localhost does not.
#endregion

namespace PasskeyHostSelection_;

using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using PasskeyHostDefaults = TimeWarp.Architecture.Features.Identity.PasskeyHostDefaults;
using PasskeyHostSightings = TimeWarp.Architecture.Abstractions.PasskeyHostSightings;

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

  private const string SecondHost = "webauthn-second.test";
  private const string SecondOrigin = "https://webauthn-second.test";
  private const string UnlistedHost = "not-allowed.example";

  public static Task Ok_Register_And_Authenticate_Under_Second_Allowed_Host() =>
    Exercise(SecondHost, SecondHost, SecondOrigin, SecondHost, SecondOrigin);

  public static Task Keep_Account_Across_Subdomains() =>
    Exercise("example.test", "app.example.test", "https://app.example.test", "portal.example.test", "https://portal.example.test");

  public static Task Keep_Account_Across_Domains() =>
    Exercise("old-name.test", "old-name.test", "https://old-name.test", "new-name.test", "https://new-name.test");

  public static async Task Reject_Unlisted_And_Other_Party_Origins()
  {
    foreach (string origin in new[] { "https://foreign.test", "https://other.example.test", "https://new-name.test", "https://app.example.test:444" })
    {
      await Exercise("example.test", "app.example.test", origin, "portal.example.test", origin, rejectRegistration: true);
      await Exercise("example.test", "app.example.test", "https://app.example.test", "portal.example.test", origin, rejectAuthentication: true);
    }
  }

  public static async Task Serve_Only_The_Requested_Rp_Origins()
  {
    using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/.well-known/webauthn");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", "old-name.test");
    using HttpResponseMessage httpResponseMessage = await WebTestServerApplication.HttpClient.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    JsonElement documentJsonElement = JsonElement.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    documentJsonElement.GetProperty("origins").EnumerateArray().Select(jsonElement => jsonElement.GetString())
      .ShouldBe(new[] { "https://old-name.test", "https://new-name.test" });

    using var aliasHttpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "/.well-known/webauthn");
    aliasHttpRequestMessage.Headers.Add("X-Forwarded-Host", "new-name.test");
    using HttpResponseMessage aliasHttpResponseMessage = await WebTestServerApplication.HttpClient.SendAsync(aliasHttpRequestMessage);
    aliasHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  private static async Task Exercise
  (
    string rpId, string registrationHost, string registrationOrigin, string authenticationHost, string authenticationOrigin,
    bool rejectRegistration = false, bool rejectAuthentication = false
  )
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();

    byte[] registerChallenge = await StartCeremony(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command(), registrationHost);

    byte[] registerAuthData = integrationSoftwareAuthenticator.BuildAuthenticatorData(rpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(registerAuthData);
    byte[] registerClientData = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", registerChallenge, registrationOrigin);

    var completeRegisterCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(registerClientData),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    HttpResponseMessage registerHttpResponseMessage = await Post(CompletePasskeyRegistration.Command.RouteTemplate, completeRegisterCommand, registrationHost);
    if (rejectRegistration)
    {
      registerHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      return;
    }

    registerHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    byte[] authChallenge = await StartCeremony(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command(), authenticationHost);

    byte[] assertAuthData = integrationSoftwareAuthenticator.BuildAuthenticatorData(rpId, includeAttestedCredentialData: false);
    byte[] assertClientData = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.get", authChallenge, authenticationOrigin);
    byte[] signature = integrationSoftwareAuthenticator.Sign(assertAuthData, assertClientData);

    var completeAuthenticateCommand = new CompletePasskeyAuthentication.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(assertClientData),
      AuthenticatorData = Base64Url.EncodeToString(assertAuthData),
      Signature = Base64Url.EncodeToString(signature)
    };

    HttpResponseMessage authenticateHttpResponseMessage = await Post(CompletePasskeyAuthentication.Command.RouteTemplate, completeAuthenticateCommand, authenticationHost);
    if (rejectAuthentication)
    {
      authenticateHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      return;
    }

    authenticateHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    JsonElement registeredJsonElement = JsonElement.Parse(await registerHttpResponseMessage.Content.ReadAsStringAsync());
    JsonElement authenticatedJsonElement = JsonElement.Parse(await authenticateHttpResponseMessage.Content.ReadAsStringAsync());
    authenticatedJsonElement.GetProperty("principalId").GetRawText().ShouldBe(registeredJsonElement.GetProperty("principalId").GetRawText());
  }

  public static async Task BadRequest_StartRegistration_Given_Unlisted_Host()
  {
    HttpResponseMessage httpResponseMessage = await Post(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command(), UnlistedHost);

    await ShouldBeHostNotAllowed(httpResponseMessage);
  }

  public static async Task BadRequest_StartAuthentication_Given_Unlisted_Host()
  {
    HttpResponseMessage httpResponseMessage = await Post(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command(), UnlistedHost);

    await ShouldBeHostNotAllowed(httpResponseMessage);
  }

  public static async Task SignInMessage_Names_The_Unlisted_Host_And_Development_Prints_The_Command()
  {
    HttpResponseMessage httpResponseMessage = await Post(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command(), UnlistedHost);

    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldNotContain(UnlistedHost);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    SharedProblemDetails sharedProblemDetails =
      JsonSerializer.Deserialize<SharedProblemDetails>(body, ContractSerializationDefaults.JsonSerializerOptions).ShouldNotBeNull();
    PasskeyHostDefaults.IsHostNotAllowed(sharedProblemDetails).ShouldBeTrue();
    PasskeyHostDefaults.IsDevelopment(sharedProblemDetails).ShouldBeTrue();

    PasskeyHostDefaults.NotAllowedTitle(UnlistedHost).ShouldBe($"Passkeys are not set up for {UnlistedHost}");
    string developmentMessage = PasskeyHostDefaults.NotAllowedBody(UnlistedHost, development: true);
    developmentMessage.ShouldContain($"reached at {UnlistedHost}");
    developmentMessage.ShouldContain(PasskeyHostDefaults.PublicUrlKey);
    developmentMessage.ShouldEndWith(
      $"dotnet user-secrets set \"Ingress:PublicUrl\" \"https://{UnlistedHost}\" --id {PasskeyHostDefaults.AppHostUserSecretsId}");

    string deployedMessage = PasskeyHostDefaults.NotAllowedBody(UnlistedHost, development: false);
    deployedMessage.ShouldContain($"reached at {UnlistedHost}");
    deployedMessage.ShouldNotContain(PasskeyHostDefaults.PublicUrlKey);
    deployedMessage.ShouldNotContain(PasskeyHostDefaults.AppHostUserSecretsId);

    WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<PasskeyHostSightings>()
      .RefusedHosts.ShouldContain(UnlistedHost);
  }

  public static async Task Selection_Follows_Allowed_XForwardedHost()
  {
    HttpResponseMessage httpResponseMessage = await Post
    (
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command(),
      host: "localhost",
      forwardedHost: SecondHost
    );

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    (await ReadRpId(httpResponseMessage)).ShouldBe(SecondHost);
  }

  public static async Task BadRequest_StartRegistration_Given_Unlisted_XForwardedHost()
  {
    HttpResponseMessage httpResponseMessage = await Post
    (
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command(),
      host: "localhost",
      forwardedHost: UnlistedHost
    );

    await ShouldBeHostNotAllowed(httpResponseMessage);
  }

  private static async Task<string> ReadRpId(HttpResponseMessage httpResponseMessage)
  {
    StartPasskeyRegistration.Response? startResponse =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    startResponse.ShouldNotBeNull();

    using JsonDocument optionsJsonDocument = JsonDocument.Parse(startResponse.OptionsJson);
    return optionsJsonDocument.RootElement.GetProperty("rp").GetProperty("id").GetString()!;
  }

  private static async Task<byte[]> StartCeremony<TCommand>(string routeTemplate, TCommand command, string host)
    where TCommand : class
  {
    HttpResponseMessage httpResponseMessage = await Post(routeTemplate, command, host);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    string optionsJson = JsonElement.Parse(body).GetProperty("optionsJson").GetString()!;
    return ReadChallenge(optionsJson);
  }

  private static async Task<HttpResponseMessage> Post<TCommand>
  (
    string routeTemplate,
    TCommand command,
    string host,
    string? forwardedHost = null
  )
  {
    string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);

    using var httpClientHandler = new HttpClientHandler
    {
      CheckCertificateRevocationList = true,
      ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    };
    using var httpClient = new HttpClient(httpClientHandler) { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

    using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, routeTemplate)
    {
      Content = new StringContent(json, Encoding.UTF8, "application/json")
    };
    httpRequestMessage.Headers.Host = host;
    if (forwardedHost is not null)
    {
      httpRequestMessage.Headers.Add("X-Forwarded-Host", forwardedHost);
    }

    return await httpClient.SendAsync(httpRequestMessage);
  }

  private static async Task ShouldBeHostNotAllowed(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    SharedProblemDetails? sharedProblemDetails =
      JsonSerializer.Deserialize<SharedProblemDetails>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    sharedProblemDetails.ShouldNotBeNull();
    sharedProblemDetails.Status.ShouldBe(400);
    sharedProblemDetails.Title.ShouldBe("Host not allowed");
    sharedProblemDetails.Type.ShouldBe(PasskeyHostDefaults.HostNotAllowedProblemType);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

}
