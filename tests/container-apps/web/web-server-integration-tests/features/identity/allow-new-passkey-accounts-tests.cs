#region Purpose
// AllowNewPasskeyAccounts closes only new-account passkey registration.
#endregion

#region Design
// One host. The row starts open (the type default). Registration start and complete succeed,
// and GET sign-in-methods reports the flag true. The suite then turns the flag off and restores
// it in finally so later methods on this shared host still see the default. While off: start
// and complete of a ceremony that began while the flag was on return 403 Registration closed;
// ForCurrentAccount start for a signed-in caller succeeds; an existing passkey still signs in;
// start-add-existing succeeds; sign-in-methods reports false. Passkey omitted from
// SignInOptions still returns the sign-in-method-disabled problem, which runs before this flag.
#endregion

namespace AllowNewPasskeyAccounts_;

using StartAddExistingPasskey = TimeWarp.Architecture.Features.Identity.StartAddExistingPasskey;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;

internal class Returns_
{
  private const string RpId = "localhost";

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

  public static async Task On_Should_Register_And_Report_The_Flag()
  {
    GetSignInMethods.Response offeredResponse = await ReadOfferedAsync();
    offeredResponse.AllowNewPasskeyAccounts.ShouldBeTrue();
    offeredResponse.Methods.ShouldContain(SignInMethod.Passkey);

    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    CompletePasskeyRegistration.Response registeredResponse = await RegisterAsync(integrationSoftwareAuthenticator);
    registeredResponse.PrincipalId.ToString().ShouldNotBe(Guid.Empty.ToString());
  }

  public static async Task Off_Should_Refuse_Start_And_A_Ceremony_Started_While_On()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    CompletePasskeyRegistration.Command startedWhileOnCommand = await BuildRegistrationAsync(integrationSoftwareAuthenticator);
    await SetAllowAsync(false);
    try
    {
      GetSignInMethods.Response offeredResponse = await ReadOfferedAsync();
      offeredResponse.AllowNewPasskeyAccounts.ShouldBeFalse();

      HttpResponseMessage startHttpResponseMessage = await PostAsync(
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command());
      await ShouldBeRegistrationClosedAsync(startHttpResponseMessage);

      HttpResponseMessage completeHttpResponseMessage = await PostAsync(
        CompletePasskeyRegistration.Command.RouteTemplate,
        startedWhileOnCommand);
      await ShouldBeRegistrationClosedAsync(completeHttpResponseMessage);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Start_For_The_Signed_In_Account()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetAllowAsync(false);
    try
    {
      using HttpClient httpClient = Isolated(sessionCookie);
      HttpResponseMessage startHttpResponseMessage = await PostAsync(
        httpClient,
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command { ForCurrentAccount = true });
      startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string json = await startHttpResponseMessage.Content.ReadAsStringAsync();
      json.ShouldContain("challenge");
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Sign_In_With_An_Existing_Passkey()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    CompletePasskeyRegistration.Response registeredResponse = await RegisterAsync(integrationSoftwareAuthenticator);
    await SetAllowAsync(false);
    try
    {
      CompletePasskeyAuthentication.Command authenticateCommand = await BuildAuthenticationAsync(integrationSoftwareAuthenticator);
      HttpResponseMessage httpResponseMessage = await PostAsync(
        CompletePasskeyAuthentication.Command.RouteTemplate,
        authenticateCommand);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      CompletePasskeyAuthentication.Response? bodyResponse =
        JsonSerializer.Deserialize<CompletePasskeyAuthentication.Response>(
          await httpResponseMessage.Content.ReadAsStringAsync(),
          ContractSerializationDefaults.JsonSerializerOptions);
      bodyResponse.ShouldNotBeNull();
      bodyResponse.PrincipalId.ShouldBe(registeredResponse.PrincipalId);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Start_Add_Existing()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetAllowAsync(false);
    try
    {
      using HttpClient httpClient = Isolated(sessionCookie);
      HttpResponseMessage startHttpResponseMessage = await PostAsync(
        httpClient,
        StartAddExistingPasskey.Command.RouteTemplate,
        new StartAddExistingPasskey.Command());
      startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Unlisted_Passkey_Should_Still_Refuse_When_Registration_Is_Closed()
  {
    IOptions<SignInOptions> options = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<SignInOptions>>();
    List<SignInMethod> previous = [.. options.Value.Methods];
    await SetAllowAsync(false);
    options.Value.Methods = [SignInMethod.Microsoft365];
    try
    {
      HttpResponseMessage startHttpResponseMessage = await PostAsync(
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command());
      startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      string json = await startHttpResponseMessage.Content.ReadAsStringAsync();
      json.ShouldContain(IdentityProblems.SignInMethodDisabledType);
    }
    finally
    {
      options.Value.Methods = previous;
      await SetAllowAsync(true);
    }
  }

  public static async Task Administrator_Put_Should_RoundTrip_The_Flag()
  {
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = Isolated(sessionCookie);
    GetSiteSettings.Response beforeResponse = await ReadSettingsAsync(httpClient);
    try
    {
      HttpResponseMessage putHttpResponseMessage = await PutSettingsAsync(httpClient, beforeResponse, allowNewPasskeyAccounts: false);
      putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      UpdateSiteSettings.Response updatedResponse =
        JsonSerializer.Deserialize<UpdateSiteSettings.Response>(
          await putHttpResponseMessage.Content.ReadAsStringAsync(),
          ContractSerializationDefaults.JsonSerializerOptions)
        ?? throw new InvalidOperationException("UpdateSiteSettings deserialized to null.");
      updatedResponse.AllowNewPasskeyAccounts.ShouldBeFalse();

      GetSiteSettings.Response afterResponse = await ReadSettingsAsync(httpClient);
      afterResponse.AllowNewPasskeyAccounts.ShouldBeFalse();
    }
    finally
    {
      GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
      HttpResponseMessage restoredHttpResponseMessage = await PutSettingsAsync(httpClient, currentResponse, beforeResponse.AllowNewPasskeyAccounts);
      restoredHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
  }

  private static async Task GrantAdministratorAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.Member, RoleIds.Administrator]);
  }

  private static async Task SetAllowAsync(bool allow)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    ISiteSettingsStore siteSettingsStore = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings siteSettings = await siteSettingsStore.GetAsync() ?? throw new InvalidOperationException("Site settings were not seeded.");
    if (siteSettings.AllowNewPasskeyAccounts == allow)
    {
      return;
    }

    siteSettings.SetAllowNewPasskeyAccounts(allow);
    await siteSettingsStore.UpdateAsync(siteSettings);
  }

  private static async Task<GetSignInMethods.Response> ReadOfferedAsync()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetSignInMethods.Query.RouteTemplate);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSignInMethods.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSignInMethods deserialized to null.");
  }

  private static async Task<CompletePasskeyRegistration.Response> RegisterAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    CompletePasskeyRegistration.Command command = await BuildRegistrationAsync(integrationSoftwareAuthenticator);
    HttpResponseMessage httpResponseMessage = await PostAsync(CompletePasskeyRegistration.Command.RouteTemplate, command);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("CompletePasskeyRegistration deserialized to null.");
  }

  private static async Task<CompletePasskeyRegistration.Command> BuildRegistrationAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    HttpResponseMessage startHttpResponseMessage = await PostAsync(
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command());
    startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyRegistration.Response? startedResponse =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(
        await startHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    startedResponse.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(startedResponse.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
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

  private static async Task<CompletePasskeyAuthentication.Command> BuildAuthenticationAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    HttpResponseMessage startHttpResponseMessage = await PostAsync(
      StartPasskeyAuthentication.Command.RouteTemplate,
      new StartPasskeyAuthentication.Command());
    startHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyAuthentication.Response? startedResponse =
      JsonSerializer.Deserialize<StartPasskeyAuthentication.Response>(
        await startHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    startedResponse.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(startedResponse.OptionsJson);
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

  private static async Task ShouldBeRegistrationClosedAsync(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    SharedProblemDetails sharedProblemDetails =
      JsonSerializer.Deserialize<SharedProblemDetails>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("Problem details deserialized to null.");
    sharedProblemDetails.Status.ShouldBe(403);
    sharedProblemDetails.Title.ShouldBe("Registration closed");
    sharedProblemDetails.Type.ShouldBe(IdentityProblems.PasskeyRegistrationClosedType);
  }

  private static async Task<GetSiteSettings.Response> ReadSettingsAsync(HttpClient httpClient)
  {
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
  }

  private static Task<HttpResponseMessage> PutSettingsAsync(
    HttpClient httpClient,
    GetSiteSettings.Response currentResponse,
    bool allowNewPasskeyAccounts)
  {
    string body = JsonSerializer.Serialize(
      new
      {
        entraSignInEnabled = currentResponse.EntraSignInEnabled,
        entraAllowBootstrap = currentResponse.EntraAllowBootstrap,
        passkeyPromptMode = currentResponse.PasskeyPromptMode.ToString(),
        entraTenantAcceptanceMode = currentResponse.EntraTenantAcceptanceMode.ToString(),
        entraAcceptedTenants = currentResponse.EntraAcceptedTenants,
        allowNewPasskeyAccounts,
        version = currentResponse.Version
      },
      ContractSerializationDefaults.JsonSerializerOptions);
    return httpClient.PutAsync("api/settings", new StringContent(body, Encoding.UTF8, "application/json"));
  }

  private static HttpClient Isolated(string sessionCookie)
  {
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);
    return httpClient;
  }

  private static Task<HttpResponseMessage> PostAsync(string route, object body) =>
    PostAsync(WebTestServerApplication.HttpClient, route, body);

  private static Task<HttpResponseMessage> PostAsync(HttpClient httpClient, string route, object body)
  {
    string json = JsonSerializer.Serialize(body, ContractSerializationDefaults.JsonSerializerOptions);
    HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, route)
    {
      Content = new StringContent(json, Encoding.UTF8, "application/json")
    };
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    return httpClient.SendAsync(httpRequestMessage);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challenge = jsonDocument.RootElement.GetProperty("challenge").GetString()
      ?? throw new InvalidOperationException("WebAuthn options omitted challenge.");
    return Base64Url.DecodeFromChars(challenge);
  }
}
