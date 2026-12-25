#region Purpose
// Shared host factory, session / token minting and role seeding helpers for the principals authorization
// test classes.
#endregion

#region Design
// C-create: each test class owns its HostGraph (CreateHostAsync in SetupOnce, DisposeAsync in
// CleanUpOnce) and passes its WebTestServerApplication to the helpers that touch the host. The
// fixture keeps no host state, so no host is shared across classes.
// EnsureOnlyAdminsAsync: SetupOnce reuses one process and Mint leaves leftover Administrators,
// so the helper demotes every unmerged principal except the listed admins.
#endregion

namespace PrincipalsAuthorization_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

internal static class PrincipalsAuthorizationFixture
{
  public static Task<HostGraph> CreateHostAsync() =>
#if(api)
    HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraphFactory.CreateWebAsync();
#endif

  public static async Task<string> EnsureProfileAsync(AsyncServiceScope asyncServiceScope, PrincipalId principalId)
  {
    IProfileStore profileStore = asyncServiceScope.ServiceProvider.GetRequiredService<IProfileStore>();
    string email = $"admin-{principalId.Value:N}@example.com";
    ProfileId profileId = ProfileId.From(principalId.Value);
    if (await profileStore.FindAsync(profileId) is null)
    {
      TimeWarp.Architecture.Features.Profiles.Domain.Profile profile = TimeWarp.Architecture.Features.Profiles.Domain.Profile.Create(
        profileId, "Integration Admin", "en-US", "US", "system");
      profile.SetEmail(email);
      await profileStore.AddAsync(profile);
    }

    return email;
  }

  public static async Task<T> ReadAsync<T>(HttpResponseMessage httpResponseMessage)
  {
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    return JsonSerializer.Deserialize<T>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException($"{typeof(T).Name} deserialized to null.");
  }

  public static async Task<(string AccessToken, IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey)> RegisterAndIssueAgentBearerToken(WebTestServerApplication webTestServerApplication)
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();

    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
      await webTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
    byte[] registerSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(registerChallenge),
      Signature = Base64Url.EncodeToString(registerSignature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
      await webTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
    registerResult.IsT0.ShouldBeTrue("Registration setup should succeed.");

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await webTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = registerResult.AsT0.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = [AgentScopes.IdentityRead]
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await webTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    tokenResult.IsT0.ShouldBeTrue("Token issuance setup should succeed.");

    return (tokenResult.AsT0.AccessToken, integrationSoftwareAgentKey);
  }

  public static async Task ForceMemberOnlyAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);
  }

  public static async Task EnsureOnlyAdminsAsync(
    IPrincipalRoleStore principalRoleStore,
    IPrincipalStore principalStore,
    params PrincipalId[] adminPrincipalIds)
  {
    HashSet<PrincipalId> admins = [.. adminPrincipalIds];
    IReadOnlyList<Principal> principals = await principalStore.ListPrincipalsAsync();
    foreach (Principal principal in principals)
    {
      if (principal.MergedIntoPrincipalId is not null) continue;
      if (admins.Contains(principal.Id))
      {
        await principalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
      }
      else
      {
        await principalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.MemberRoleId]);
      }
    }
  }

  public static async Task<(string Cookie, PrincipalId PrincipalId)> MintIdentitySessionCookie(WebTestServerApplication webTestServerApplication)
  {
    var integrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();
    var testApiService = new TestApiService(webTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await webTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = webTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData("localhost", includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    var registerCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    HttpResponseMessage registerHttpResponseMessage = await testApiService.GetHttpResponseMessage(registerCommand, CancellationToken.None);
    registerHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string? sessionCookie = setCookieValues!.FirstOrDefault
      (value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected the passkey registration to issue an identity-session cookie.");

    string cookieHeader = sessionCookie.Split(';')[0];

    using HttpClient sessionHttpClient = new() { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };
    sessionHttpClient.DefaultRequestHeaders.Add("Cookie", cookieHeader);
    HttpResponseMessage sessionHttpResponseMessage = await sessionHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    sessionHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string sessionJson = await sessionHttpResponseMessage.Content.ReadAsStringAsync();
    GetCurrentSession.Response response =
      JsonSerializer.Deserialize<GetCurrentSession.Response>(sessionJson, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession deserialized to null.");
    response.IsAuthenticated.ShouldBeTrue();
    response.PrincipalId.ShouldNotBeNull();

    return (cookieHeader, response.PrincipalId.Value);
  }

  public static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }
}
