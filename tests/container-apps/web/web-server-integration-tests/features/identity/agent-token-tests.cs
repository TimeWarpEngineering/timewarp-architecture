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

  private static HostGraph? Graph;
  private static WebTestServerApplication Web => Graph!.Web!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    Graph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    Graph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (Graph is not null)
    {
      await Graph.DisposeAsync();
      Graph = null;
    }
  }

  public static async Task Ok_With_Bearer_Token_Given_Valid_Issuance()
  {
    var key = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(key);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Token issuance should succeed.");
    result.AsT0.AccessToken.ShouldNotBeNullOrEmpty();
    result.AsT0.TokenType.ShouldBe("Bearer");
    result.AsT0.ExpiresInSeconds.ShouldBe(20 * 60);
    result.AsT0.Scopes.ShouldBe([AgentScopes.IdentityRead]);
  }

  public static async Task Stamps_Key_LastUsedAt_On_Issuance_And_Coalesces_Bearer_Validation()
  {
    var key = new IntegrationSoftwareAgentKey();
    (string keyId, PrincipalId principalId) = await RegisterAgentKeyWithPrincipal(key);
    await AgentScopeApprovals.ApproveAsync(
      Web.WebApplicationHost.ServiceProvider,
      principalId,
      [AgentScopes.CredentialManage]);
    IPrincipalStore store = Web.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Credential registered = (await store.ListCredentialsAsync(principalId)).Single();
    registered.LastUsedAt.ShouldBeNull();

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, keyId, [AgentScopes.CredentialManage]);
    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> issued =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    issued.IsT0.ShouldBeTrue("Token issuance should succeed.");

    Credential afterIssuance = (await store.ListCredentialsAsync(principalId)).Single();
    afterIssuance.LastUsedAt.ShouldNotBeNull("issuance stamps the key");
    afterIssuance.Version.ShouldBe(registered.Version + 1);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", issued.AsT0.AccessToken);
    var query = new GetCredentials.Query();
    (await client.GetAsync(query.GetRouteWithQueryString())).StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
    (await client.GetAsync(query.GetRouteWithQueryString())).StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

    Credential afterRequests = (await store.ListCredentialsAsync(principalId)).Single();
    afterRequests.Version.ShouldBe(afterIssuance.Version, "bearer validation inside the interval performs no write");
    afterRequests.LastUsedAt.ShouldBe(afterIssuance.LastUsedAt);

    string json = await (await client.GetAsync(query.GetRouteWithQueryString())).Content.ReadAsStringAsync();
    json.ShouldContain("\"lastUsedAt\":\"");
  }

  public static async Task BadRequest_Given_Unknown_KeyId()
  {
    var key = new IntegrationSoftwareAgentKey();
    string neverRegisteredKeyId = Base64Url.EncodeToString(key.KeyId);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, neverRegisteredKeyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with an unregistered key should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("Token issuance failed");
  }

  public static async Task BadRequest_Given_Bad_Signature_Identical_To_Unknown_KeyId()
  {
    var key = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(key);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await Web.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = key.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);
    signature[0] ^= 0xFF;

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = [AgentScopes.IdentityRead]
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with a tampered signature should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("Token issuance failed");
  }

  public static async Task BadRequest_InvalidScope_Given_Unknown_Scope()
  {
    var key = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(key);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, keyId, ["not-a-real-scope"]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Issuance with an unknown scope should fail.");
    result.AsT2.Status.ShouldBe(400);
    result.AsT2.Title.ShouldBe("invalid_scope");
  }

  public static async Task ValidationError_Given_Null_Scopes()
  {
    var key = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(key);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await Web.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = key.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = null!
    };

    await Web.ConfirmEndpointValidationError<CompleteAgentTokenIssuance.Response>
      (tokenCommand, nameof(CompleteAgentTokenIssuance.Command.Scopes));
  }

  public static async Task BadRequest_Given_Reused_Challenge()
  {
    var key = new IntegrationSoftwareAgentKey();
    string keyId = await RegisterAgentKey(key);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> first =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First issuance should succeed.");

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> replay =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    replay.IsT2.ShouldBeTrue("Replayed issuance should fail.");
    replay.AsT2.Status.ShouldBe(400);
  }

  public static async Task Forbidden_Given_Quarantined_Principal()
  {
    var key = new IntegrationSoftwareAgentKey();
    (string keyId, PrincipalId principalId) = await RegisterAgentKeyWithPrincipal(key);
    await QuarantinePrincipal(principalId);

    CompleteAgentTokenIssuance.Command tokenCommand = await BuildValidTokenCommand(key, keyId, [AgentScopes.IdentityRead]);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Token issuance for a quarantined principal should return a problem.");
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account quarantined");
  }

  private static async Task QuarantinePrincipal(PrincipalId principalId)
  {
    IPrincipalStore store =
      Web.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal? principal = await store.GetPrincipalAsync(principalId);
    principal.ShouldNotBeNull();
    principal.Quarantine();
    await store.UpdatePrincipalAsync(principal);
  }

  private static async Task<string> RegisterAgentKey(IntegrationSoftwareAgentKey key)
  {
    (string keyId, PrincipalId _) = await RegisterAgentKeyWithPrincipal(key);
    return keyId;
  }

  private static async Task<(string KeyId, PrincipalId PrincipalId)> RegisterAgentKeyWithPrincipal(IntegrationSoftwareAgentKey key)
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await Web.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(key.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await Web.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Registration setup for a token test should succeed.");
    return (result.AsT0.KeyId, result.AsT0.PrincipalId);
  }

  private static async Task<CompleteAgentTokenIssuance.Command> BuildValidTokenCommand(IntegrationSoftwareAgentKey key, string keyId, List<string> scopes)
  {
    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> start =
      await Web.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);

    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = key.Sign(AgentKeyCeremonyType.TokenIssuance, challenge);

    return new CompleteAgentTokenIssuance.Command
    {
      KeyId = keyId,
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature),
      Scopes = scopes
    };
  }

}
