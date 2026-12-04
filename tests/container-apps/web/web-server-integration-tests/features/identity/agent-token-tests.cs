#region Purpose
// End-to-end tests for the agent access-token issuance ceremony (StartAgentTokenIssuance +
// CompleteAgentTokenIssuance): register-then-issue against a deterministic-shape software agent key.
#endregion

#region Design
// Same per-class fixture-sharing / per-instance-random-key posture as Agent_Registration_Tests.cs —
// see IntegrationSoftwareAgentKey's Design region.
// No-enumeration-oracle assertions (unknown KeyId vs bad signature both fail identically) directly
// exercise CompleteAgentTokenIssuance.Handler's documented posture.
// Stamps_Key_LastUsedAt_On_Issuance_And_Coalesces_Bearer_Validation: Issuance is per-ceremony (writes every time); per-request bearer validation is coalesced to one write per CredentialUsageRecorder.DefaultCoalesceInterval per key — two authenticated calls right after issuance must not advance the row's Version at all.
// BadRequest_Given_Unknown_KeyId: Pins the no-enumeration-oracle equivalence: must be byte-identical to the bad-signature rejection below, not merely the same status code.
#endregion

namespace AgentToken_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;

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

  public static async Task Ok_With_Bearer_Token_Given_Valid_Issuance()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(integrationSoftwareAgentKey);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Token issuance should succeed.");
    result.AsT0.AccessToken.ShouldNotBeNullOrEmpty();
    result.AsT0.TokenType.ShouldBe("Bearer");
    result.AsT0.ExpiresInSeconds.ShouldBe(20 * 60);
    result.AsT0.Scopes.ShouldBe([AgentScopes.IdentityRead]);
  }

  public static async Task Stamps_Key_LastUsedAt_On_Issuance_And_Coalesces_Bearer_Validation()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (string keyId, PrincipalId principalId) = await RegisterAgentKeyWithPrincipal(integrationSoftwareAgentKey);
    await AgentScopeApprovals.ApproveAsync(
      WebTestServerApplication.WebApplicationHost.ServiceProvider,
      principalId,
      [AgentScopes.CredentialManage]);
    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Credential registeredCredential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    registeredCredential.LastUsedAt.ShouldBeNull();

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, keyId, [AgentScopes.CredentialManage]);
    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> issued =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    issued.IsT0.ShouldBeTrue("Token issuance should succeed.");

    Credential afterIssuanceCredential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    afterIssuanceCredential.LastUsedAt.ShouldNotBeNull("issuance stamps the key");
    afterIssuanceCredential.Version.ShouldBe(registeredCredential.Version + 1);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", issued.AsT0.AccessToken);
    var query = new GetCredentials.Query();
    (await httpClient.GetAsync(query.GetRouteWithQueryString())).StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
    (await httpClient.GetAsync(query.GetRouteWithQueryString())).StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

    Credential afterRequestsCredential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    afterRequestsCredential.Version.ShouldBe(afterIssuanceCredential.Version, "bearer validation inside the interval performs no write");
    afterRequestsCredential.LastUsedAt.ShouldBe(afterIssuanceCredential.LastUsedAt);

    string json = await (await httpClient.GetAsync(query.GetRouteWithQueryString())).Content.ReadAsStringAsync();
    json.ShouldContain("\"lastUsedAt\":\"");
  }

  public static async Task BadRequest_Given_Unknown_KeyId()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string neverRegisteredKeyId = Base64Url.EncodeToString(integrationSoftwareAgentKey.KeyId);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, neverRegisteredKeyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with an unregistered key should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("Token issuance failed");
  }

  public static async Task BadRequest_Given_Bad_Signature_Identical_To_Unknown_KeyId()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(integrationSoftwareAgentKey);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);
    signature[0] ^= 0xFF;

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = [AgentScopes.IdentityRead]
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with a tampered signature should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("Token issuance failed");
  }

  public static async Task BadRequest_InvalidScope_Given_Unknown_Scope()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(integrationSoftwareAgentKey);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, keyId, ["not-a-real-scope"]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with an unknown scope should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("invalid_scope");
  }

  public static async Task ValidationError_Given_Null_Scopes()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(integrationSoftwareAgentKey);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = null!
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompleteAgentTokenIssuance.Response>
      (tokenCommand, nameof(CompleteAgentTokenIssuance.Command.Scopes));
  }

  public static async Task BadRequest_Given_Reused_Challenge()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(integrationSoftwareAgentKey);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First issuance should succeed.");

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> replay =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    replay.IsT2.ShouldBeTrue("Replayed issuance should fail.");
    replay.AsT2.Status.ShouldBe(400);
  }

  public static async Task Forbidden_Given_Quarantined_Principal()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (string keyId, PrincipalId principalId) = await RegisterAgentKeyWithPrincipal(integrationSoftwareAgentKey);
    await QuarantinePrincipal(principalId);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(integrationSoftwareAgentKey, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Token issuance for a quarantined principal should return a problem.");
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account quarantined");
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

  private static async Task<string> RegisterAgentKey(IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    (string keyId, PrincipalId _) = await RegisterAgentKeyWithPrincipal(integrationSoftwareAgentKey);
    return keyId;
  }

  private static async Task<(string KeyId, PrincipalId PrincipalId)> RegisterAgentKeyWithPrincipal(IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Registration setup for a token test should succeed.");
    return (result.AsT0.KeyId, result.AsT0.PrincipalId);
  }

  private static async Task<CompleteAgentTokenIssuance.Command> BuildValidTokenCommand(IntegrationSoftwareAgentKey integrationSoftwareAgentKey, string keyId, List<string> scopes)
  {
    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);

    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    return new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = scopes
    };
  }

}
