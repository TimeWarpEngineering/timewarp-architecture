#region Purpose
// Shared ceremony-composition helpers for credential-management integration tests
// (Credential_List_Tests, Credential_Add_Tests, Credential_Revoke_Tests) — the WebAuthn/agent-key
// "start a ceremony, build a cryptographic proof" boilerplate that all three files need identically.
#endregion

#region Design
// Deliberate DEPARTURE from this folder's usual per-file duplication convention (see
// Roles_Authorization_Tests.cs's Design region for that convention's own rationale: "~15 lines isn't
// worth the coupling"). This helper is a different scale: three new test files each need BOTH "mint a
// passkey-backed session" and "mint an agent bearer token with a given scope set" as setup, plus a
// second, independent "build a fresh WebAuthn/agent-key proof against a live challenge" primitive for
// the add-credential flows — duplicating that across three files would be ~150+ near-identical lines,
// not ~15, and the cost of a byte-layout mistake diverging between copies (a subtly wrong
// attestationObject that still happens to pass one test's assertions by accident) is exactly the kind
// of risk IntegrationSoftwareAuthenticator/IntegrationSoftwareAgentKey themselves exist to avoid.
// Extracting HERE, not duplicating three times, keeps that same principle intact.
// These helpers return ready-to-use CONTRACT FIELDS (base64url strings), not HTTP responses — each
// test file still owns which endpoint it posts the result to (CompletePasskeyRegistration for a first
// credential vs. AddPasskey for an additional one) and which auth header (if any) it attaches, so the
// actual behavior under test stays local to each file, not hidden in this helper.
// Uses WebTestServerApplication.HttpClient (the shared per-class ambient client) for the anonymous
// ceremony calls (new-account Start*/Complete*), where auth headers and the ambient cookie jar do not
// matter. The one exception is a passkey Start for AddPasskey: AddPasskey refuses a
// new-account challenge, so that Start runs ForCurrentAccount on an isolated client carrying only the
// caller's session cookie. Otherwise callers extract the returned
// cookie/token and attach it to their OWN isolated HttpClient for the actual authenticated call under
// test (same isolation posture as Roles_Authorization_Tests.cs's MintIdentitySessionCookie).
// BuildPasskeyAttestationAsync: the same authenticator instance across two calls shares the
// credential handle, which is how a duplicate-handle conflict is reached without replaying a
// consumed challenge.
#endregion

namespace TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

internal static class CredentialCeremonyHelpers
{
  public static async Task<(string CredentialId, string ClientDataJson, string AttestationObject)> BuildPasskeyAttestationAsync
  (
    WebTestServerApplication app,
    IntegrationSoftwareAuthenticator? authenticator = null,
    string? sessionCookie = null
  )
  {
    authenticator ??= new IntegrationSoftwareAuthenticator();

    string optionsJson = sessionCookie is null
      ? (await app.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None)).AsT0.OptionsJson
      : await StartForCurrentAccountAsync(app, sessionCookie);
    byte[] challenge = ReadChallenge(optionsJson);
    string origin = app.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = authenticator.BuildAuthenticatorData("localhost", includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    return
    (
      Base64Url.EncodeToString(authenticator.CredentialId),
      Base64Url.EncodeToString(clientDataJson),
      Base64Url.EncodeToString(attestationObject)
    );
  }

  public static async Task<(PrincipalId PrincipalId, string SessionCookie)> RegisterPasskeyAndMintSessionAsync
  (
    WebTestServerApplication app,
    IntegrationSoftwareAuthenticator? authenticator = null
  )
  {
    (string credentialId, string clientDataJson, string attestationObject) = await BuildPasskeyAttestationAsync(app, authenticator);

    var registerCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };

    var testApiService = new TestApiService(app.HttpClient, ContractSerializationDefaults.Options);
    HttpResponseMessage registerResponse = await testApiService.GetHttpResponseMessage(registerCommand, CancellationToken.None);
    registerResponse.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string? sessionCookie = setCookieValues.FirstOrDefault(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected passkey registration to issue an identity-session cookie.");

    string json = await registerResponse.Content.ReadAsStringAsync();
    CompletePasskeyRegistration.Response? response =
      JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(json, ContractSerializationDefaults.Options);
    response.ShouldNotBeNull();

    return (response.PrincipalId, sessionCookie.Split(';')[0]);
  }

  public static async Task<(string PublicKey, string Challenge, string Signature)> BuildAgentKeyRegistrationProofAsync
  (
    WebTestServerApplication app,
    IntegrationSoftwareAgentKey key
  )
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await app.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = key.Sign(AgentKeyCeremonyType.Registration, challenge);

    return
    (
      Base64Url.EncodeToString(key.SpkiPublicKey),
      Base64Url.EncodeToString(challenge),
      Base64Url.EncodeToString(signature)
    );
  }

  public static async Task<(PrincipalId PrincipalId, string KeyId, string AccessToken)> RegisterAgentKeyAndIssueTokenAsync
  (
    WebTestServerApplication app,
    IntegrationSoftwareAgentKey key,
    List<string> scopes
  )
  {
    (string publicKey, string registerChallenge, string registerSignature) = await BuildAgentKeyRegistrationProofAsync(app, key);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = publicKey,
      Challenge = registerChallenge,
      Signature = registerSignature
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
      await app.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
    registerResult.IsT0.ShouldBeTrue("Agent key registration setup should succeed.");

    await AgentScopeApprovals.ApproveAsync(
      app.WebApplicationHost.ServiceProvider,
      registerResult.AsT0.PrincipalId,
      scopes);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await app.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = key.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = registerResult.AsT0.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = scopes
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await app.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    tokenResult.IsT0.ShouldBeTrue("Token issuance setup should succeed.");

    return (registerResult.AsT0.PrincipalId, registerResult.AsT0.KeyId, tokenResult.AsT0.AccessToken);
  }

  private static async Task<string> StartForCurrentAccountAsync(WebTestServerApplication app, string sessionCookie)
  {
    using HttpClient client = new() { BaseAddress = app.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);
    HttpResponseMessage response = await testApiService.GetHttpResponseMessage
    (
      new StartPasskeyRegistration.Command { ForCurrentAccount = true },
      CancellationToken.None
    );
    response.EnsureSuccessStatusCode();

    StartPasskeyRegistration.Response? start =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(await response.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    start.ShouldNotBeNull();
    return start.OptionsJson;
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument document = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = document.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }
}
