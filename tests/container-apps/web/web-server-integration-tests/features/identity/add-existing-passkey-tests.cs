#region Purpose
// End-to-end tests for add-existing-passkey merge and post-merge sign-in.
#endregion

#region Design
// Two software authenticators, two principals. Signed in as target C, assert source S's
// passkey, merge. Then passkey login on the moved credential signs in as C; a stale
// session cookie for S is rejected by OnValidatePrincipal.
#endregion

namespace AddExistingPasskey_;

using CompleteEntraBootstrapExisting = TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapExisting;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
using StartAddExistingPasskey = TimeWarp.Architecture.Features.Identity.StartAddExistingPasskey;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompleteAddExistingPasskey = TimeWarp.Architecture.Features.Identity.CompleteAddExistingPasskey;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;

internal class Merge_Given_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
  private const string RpId = "localhost";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Merge_Given_>();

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

  private static TestApiService TestApiService => new(WebTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

  public static async Task Complete_Merges_Source_Into_Caller_And_Moves_Credentials()
  {
    IntegrationSoftwareAuthenticator sourceIntegrationSoftwareAuthenticator = new();
    (PrincipalId sourcePrincipalId, string? sourceCookie) = await RegisterPasskeyWithCookie(sourceIntegrationSoftwareAuthenticator);

    IntegrationSoftwareAuthenticator targetIntegrationSoftwareAuthenticator = new();
    PrincipalId targetPrincipalId = await RegisterPasskey(targetIntegrationSoftwareAuthenticator);
    sourcePrincipalId.ShouldNotBe(targetPrincipalId);
    IPrincipalRoleStore principalRoleStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(sourcePrincipalId, [RoleIds.AdministratorRoleId]);
    await principalRoleStore.SetRoleIdsAsync(targetPrincipalId, []);

    CompleteAddExistingPasskey.Command completeCommand = await BuildMergeCommand(sourceIntegrationSoftwareAuthenticator);
    OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue($"Expected merge success, got {Format(result)}");
    result.AsT0.CredentialsMoved.ShouldBeGreaterThan(0);
    result.AsT0.SourcePrincipalId.ShouldBe(sourcePrincipalId);

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    await EntraTicketProcessor_.EntraTicketProcessorFixture.AssertLastAdministratorAsync(principalStore, principalRoleStore, targetPrincipalId);
    Principal? retiredPrincipal = await principalStore.GetPrincipalAsync(sourcePrincipalId);
    retiredPrincipal.ShouldNotBeNull();
    retiredPrincipal.IsActive.ShouldBeFalse();
    retiredPrincipal.MergedIntoPrincipalId.ShouldBe(targetPrincipalId);
    (await principalRoleStore.GetRoleIdsAsync(sourcePrincipalId)).ShouldBeEmpty();
    (await principalRoleStore.GetRoleIdsAsync(targetPrincipalId)).ShouldContain(RoleIds.AdministratorRoleId);
    (await principalRoleStore.GetRoleIdsAsync(targetPrincipalId)).ShouldContain(RoleIds.MemberRoleId);

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildAuthenticateCommand(sourceIntegrationSoftwareAuthenticator);
    OneOf<CompletePasskeyAuthentication.Response, FileResponse, SharedProblemDetails> login =
      await WebTestServerApplication.GetResponse<CompletePasskeyAuthentication.Response>(authenticateCommand, CancellationToken.None);
    login.IsT0.ShouldBeTrue();
    login.AsT0.PrincipalId.ShouldBe(targetPrincipalId);

    if (sourceCookie is not null)
    {
      using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sourceCookie);
      HttpResponseMessage sessionHttpResponseMessage = await isolatedHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
      string json = await sessionHttpResponseMessage.Content.ReadAsStringAsync();
      GetCurrentSession.Response? response =
        JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      response.ShouldNotBeNull();
      response.IsAuthenticated.ShouldBeFalse();
    }
  }

  public static async Task Complete_refuses_an_agent_on_either_side()
  {
    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    IntegrationSoftwareAuthenticator agentIntegrationSoftwareAuthenticator = new();
    IntegrationSoftwareAuthenticator humanIntegrationSoftwareAuthenticator = new();
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey = new();
    (PrincipalId agentPrincipalId, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, integrationSoftwareAgentKey, [AgentScopes.CredentialManage]);
    await principalStore.AddCredentialAsync(Credential.Create(agentPrincipalId, CredentialType.Passkey,
      agentIntegrationSoftwareAuthenticator.CredentialId, agentIntegrationSoftwareAuthenticator.CosePublicKey));
    PrincipalId humanPrincipalId = await RegisterPasskey(humanIntegrationSoftwareAuthenticator);
    CompleteAddExistingPasskey.Command completeCommand = await BuildMergeCommand(agentIntegrationSoftwareAuthenticator);
    OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, default);
    result.IsT2.ShouldBeTrue();
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account cannot be merged");

    using HttpClient httpClient = BoundAgentHttp.Create(WebTestServerApplication.HttpClient.BaseAddress, accessToken, integrationSoftwareAgentKey);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    using HttpResponseMessage startHttpResponseMessage = await testApiService.GetHttpResponseMessage(new StartAddExistingPasskey.Command(), default);
    startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartAddExistingPasskey.Response? startResponse = JsonSerializer.Deserialize<StartAddExistingPasskey.Response>(
      await startHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    startResponse.ShouldNotBeNull();
    using HttpResponseMessage completeHttpResponseMessage = await testApiService.GetHttpResponseMessage(
      SignMerge(humanIntegrationSoftwareAuthenticator, startResponse.OptionsJson), default);
    completeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await completeHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Account cannot be merged");
    (await principalStore.GetPrincipalAsync(agentPrincipalId))!.IsActive.ShouldBeTrue();
    (await principalStore.GetPrincipalAsync(humanPrincipalId))!.IsActive.ShouldBeTrue();
    (await principalStore.ListCredentialsAsync(agentPrincipalId)).Count.ShouldBe(2);
    (await principalStore.ListCredentialsAsync(humanPrincipalId)).Count.ShouldBe(1);
  }

  public static async Task Complete_Already_On_This_Account_Should_409()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    await RegisterPasskey(integrationSoftwareAuthenticator);
    CompleteAddExistingPasskey.Command completeCommand = await BuildMergeCommand(integrationSoftwareAuthenticator);
    OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Status.ShouldBe(409);
    result.AsT2.Title.ShouldBe("Already on this account");
  }

  public static async Task Complete_Quarantined_Source_Should_403()
  {
    IntegrationSoftwareAuthenticator sourceIntegrationSoftwareAuthenticator = new();
    PrincipalId sourcePrincipalId = await RegisterPasskey(sourceIntegrationSoftwareAuthenticator);
    IntegrationSoftwareAuthenticator targetIntegrationSoftwareAuthenticator = new();
    await RegisterPasskey(targetIntegrationSoftwareAuthenticator);

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal? sourcePrincipal = await principalStore.GetPrincipalAsync(sourcePrincipalId);
    sourcePrincipal.ShouldNotBeNull();
    sourcePrincipal.Quarantine();
    await principalStore.UpdatePrincipalAsync(sourcePrincipal);

    CompleteAddExistingPasskey.Command completeCommand = await BuildMergeCommand(sourceIntegrationSoftwareAuthenticator);
    OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account cannot be merged");
  }

  public static async Task Complete_Merged_Source_Should_403()
  {
    IntegrationSoftwareAuthenticator sourceIntegrationSoftwareAuthenticator = new();
    PrincipalId sourcePrincipalId = await RegisterPasskey(sourceIntegrationSoftwareAuthenticator);
    IntegrationSoftwareAuthenticator targetIntegrationSoftwareAuthenticator = new();
    PrincipalId targetPrincipalId = await RegisterPasskey(targetIntegrationSoftwareAuthenticator);

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal? sourcePrincipal = await principalStore.GetPrincipalAsync(sourcePrincipalId);
    sourcePrincipal.ShouldNotBeNull();
    sourcePrincipal.MergeInto(targetPrincipalId);
    await principalStore.UpdatePrincipalAsync(sourcePrincipal);

    CompleteAddExistingPasskey.Command completeCommand = await BuildMergeCommand(sourceIntegrationSoftwareAuthenticator);
    OneOf<CompleteAddExistingPasskey.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAddExistingPasskey.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    result.AsT2.Status.ShouldBe(403);
    result.AsT2.Title.ShouldBe("Account cannot be merged");
  }

  public static async Task Choose_Existing_Should_Attach_Entra_To_Passkey_Principal()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    PrincipalId principalId = await RegisterPasskey(integrationSoftwareAuthenticator);

    await using IAsyncDisposable offeredAsyncDisposable =
      await ProtectedPageDeepLink_.ProtectedPageDeepLinkFixture.EnableMicrosoft365OfferedAsync(WebTestServerApplication);
    EntraAuthenticationOptions entraAuthenticationOptions =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    string previousTenant = entraAuthenticationOptions.TenantId;
    Guid tenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    try
    {
      entraAuthenticationOptions.TenantId = tenantId.ToString("D");
      await VerifyChoiceAsync(integrationSoftwareAuthenticator, principalId, tenantId);
    }
    finally
    {
      entraAuthenticationOptions.TenantId = previousTenant;
    }
  }

  private static async Task VerifyChoiceAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator,
    PrincipalId principalId, [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId)
  {
    Guid objectId = Guid.NewGuid();
    string issuer = System.Text.Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(tenantId));
    TimeWarp.Architecture.Features.Identity.Application.EntraIdTokenClaims entraIdTokenClaims =
      new(tenantId, objectId, issuer, "Chooser");
    TimeWarp.Architecture.Features.Identity.Application.IParkedEntraClaimsStore parkedEntraClaimsStore =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<TimeWarp.Architecture.Features.Identity.Application.IParkedEntraClaimsStore>();
    string parkId = parkedEntraClaimsStore.Park(
      new TimeWarp.Architecture.Features.Identity.Application.ParkedEntraClaims(entraIdTokenClaims, "/Settings"));

    CompletePasskeyAuthentication.Command authenticateCommand = await BuildAuthenticateCommand(integrationSoftwareAuthenticator);
    CompleteEntraBootstrapExisting.Command completeCommand = new()
    {
      CredentialId = authenticateCommand.CredentialId,
      ClientDataJson = authenticateCommand.ClientDataJson,
      AuthenticatorData = authenticateCommand.AuthenticatorData,
      Signature = authenticateCommand.Signature
    };

    using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add(
      "Cookie",
      $"{TimeWarp.Architecture.Features.Identity.Application.EntraChoiceCookie.CookieName}={parkId}");
    string body = JsonSerializer.Serialize(completeCommand, ContractSerializationDefaults.JsonSerializerOptions);
    foreach (string action in new[] { "existing", "create" })
    {
      string mergeProof = parkedEntraClaimsStore.Park(
        new TimeWarp.Architecture.Features.Identity.Application.ParkedEntraClaims(entraIdTokenClaims, "/Settings")
        {
          CallerPrincipalId = principalId,
          OwnerPrincipalId = PrincipalId.New()
        });
      using HttpClient mergeHttpClient = new() { BaseAddress = isolatedHttpClient.BaseAddress };
      mergeHttpClient.DefaultRequestHeaders.Add("Cookie", $"{TimeWarp.Architecture.Features.Identity.Application.EntraChoiceCookie.CookieName}={mergeProof}");
      using HttpResponseMessage refusalHttpResponseMessage = await mergeHttpClient.PostAsync("/api/identity/entra/choice/" + action,
        new StringContent(action == "existing" ? body : "{}", System.Text.Encoding.UTF8, "application/json"));
      refusalHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await refusalHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Microsoft 365 session expired");
    }

    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.PostAsync(
      "/api/identity/entra/choice/existing",
      new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Credential? entraCredential = await principalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(tenantId, objectId));
    entraCredential.ShouldNotBeNull();
    entraCredential!.PrincipalId.ShouldBe(principalId);
  }

  public static async Task Start_Anonymous_Should_401()
  {
    using HttpClient anonymousHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await anonymousHttpClient.PostAsync(
      StartAddExistingPasskey.Command.RouteTemplate,
      new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  private static async Task<PrincipalId> RegisterPasskey(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    (PrincipalId principalId, string? _) = await RegisterPasskeyWithCookie(integrationSoftwareAuthenticator);
    return principalId;
  }

  private static async Task<(PrincipalId PrincipalId, string? Cookie)> RegisterPasskeyWithCookie(
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    start.IsT0.ShouldBeTrue();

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

    HttpResponseMessage httpResponseMessage = await TestApiService.GetHttpResponseMessage(registerCommand, CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    CompletePasskeyRegistration.Response? parsedResponse =
      JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues);
    return (parsedResponse.PrincipalId, CookieFrom(setCookieValues));
  }

  private static async Task<CompleteAddExistingPasskey.Command> BuildMergeCommand(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartAddExistingPasskey.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAddExistingPasskey.Response>(new StartAddExistingPasskey.Command(), CancellationToken.None);
    start.IsT0.ShouldBeTrue($"Start merge should succeed, got {Format(start)}");

    return SignMerge(integrationSoftwareAuthenticator, start.AsT0.OptionsJson);
  }

  private static CompleteAddExistingPasskey.Command SignMerge(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator, string optionsJson)
  {
    byte[] challenge = ReadChallenge(optionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: false);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, origin);
    byte[] signature = integrationSoftwareAuthenticator.Sign(authenticatorData, clientDataJson);

    return new CompleteAddExistingPasskey.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AuthenticatorData = Base64Url.EncodeToString(authenticatorData),
      Signature = Base64Url.EncodeToString(signature)
    };
  }

  private static async Task<CompletePasskeyAuthentication.Command> BuildAuthenticateCommand(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyAuthentication.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyAuthentication.Response>(new StartPasskeyAuthentication.Command(), CancellationToken.None);
    start.IsT0.ShouldBeTrue();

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

  private static string? CookieFrom(IEnumerable<string>? setCookieValues)
  {
    if (setCookieValues is null)
    {
      return null;
    }

    string? sessionCookie = setCookieValues.FirstOrDefault(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    return sessionCookie?.Split(';')[0];
  }

  private static string Format<T>(OneOf<T, FileResponse, SharedProblemDetails> result)
    where T : class =>
    result.IsT2 ? $"{result.AsT2.Title}: {result.AsT2.Detail}" : result.ToString();
}
