#region Purpose
// PasskeyAudience on the three server passkey paths: new account, add a passkey, and sign in.
#endregion

#region Design
// One host. The row starts at Anyone (the type default). Each method that changes the audience
// restores Anyone in finally so later methods on this shared host see the default; accounts are
// registered while it is Anyone. Administrator is set explicitly through IPrincipalRoleStore
// (Member, or Member plus Administrator) because the first passkey on the host claims
// Administrator and method order is not fixed.
// New account: Anyone allows start and complete. ExistingAccounts and AdministratorsOnly return
// 403 Registration closed, including a ceremony started under Anyone.
// Add a passkey: Anyone and ExistingAccounts allow ForCurrentAccount start and start-add-existing.
// AdministratorsOnly returns 403 PasskeyAdministratorsOnly to a non-administrator on start,
// AddPasskey, and both add-existing endpoints, and allows an administrator. GetCredentials
// CanAddPasskey follows the same answer.
// Sign in: Anyone and ExistingAccounts sign in. AdministratorsOnly refuses a non-administrator
// with 403 "Sign in with Microsoft 365" only after the assertion verifies (a bad signature is still
// the generic 400), keeps the passkey, and signs in again once the role is granted; an
// administrator who loses the role is refused and works again when it returns.
// Save: AdministratorsOnly is 400 while Microsoft 365 is not offered and 200 once it is listed and
// offered by the same save. Passkey omitted from SignInOptions still returns the
// sign-in-method-disabled problem, which runs before the audience.
#endregion

namespace PasskeyAudience_;

using AddPasskey = TimeWarp.Architecture.Features.Identity.AddPasskey;
using CompleteAddExistingPasskey = TimeWarp.Architecture.Features.Identity.CompleteAddExistingPasskey;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;
using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;
using StartAddExistingPasskey = TimeWarp.Architecture.Features.Identity.StartAddExistingPasskey;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

internal class Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
  private static PasskeyAudienceHttp PasskeyAudienceHttp => new(WebTestServerApplication);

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

  public static async Task Anyone_Should_Register_Add_And_Sign_In()
  {
    GetSignInMethods.Response offeredResponse = await PasskeyAudienceHttp.ReadOfferedAsync();
    offeredResponse.PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
    offeredResponse.Methods.ShouldContain(SignInMethod.Passkey);

    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: false);

    await ShouldStartForCurrentAccountAsync(sessionCookie);
    await ShouldStartAddExistingAsync(sessionCookie);
    (await ReadCanAddPasskeyAsync(sessionCookie)).ShouldBeTrue();
    await ShouldSignInAsync(integrationSoftwareAuthenticator, principalId);
  }

  public static async Task ExistingAccounts_Should_Refuse_New_Accounts_Only()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: false);
    CompletePasskeyRegistration.Command startedUnderAnyoneCommand = await PasskeyAudienceHttp.BuildRegistrationAsync(new IntegrationSoftwareAuthenticator());
    await SetAudienceAsync(PasskeyAudience.ExistingAccounts);
    try
    {
      (await PasskeyAudienceHttp.ReadOfferedAsync()).PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
      await ShouldBeRegistrationClosedAsync(await PasskeyAudienceHttp.PostAsync(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command()));
      await ShouldBeRegistrationClosedAsync(await PasskeyAudienceHttp.PostAsync(CompletePasskeyRegistration.Command.RouteTemplate, startedUnderAnyoneCommand));

      await ShouldStartForCurrentAccountAsync(sessionCookie);
      await ShouldStartAddExistingAsync(sessionCookie);
      (await ReadCanAddPasskeyAsync(sessionCookie)).ShouldBeTrue();
      await ShouldSignInAsync(integrationSoftwareAuthenticator, principalId);
    }
    finally
    {
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task AdministratorsOnly_Should_Refuse_A_Non_Administrator_On_Every_Path()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: false);
    CompletePasskeyRegistration.Command startedUnderAnyoneCommand = await PasskeyAudienceHttp.BuildRegistrationAsync(new IntegrationSoftwareAuthenticator());
    await SetAudienceAsync(PasskeyAudience.AdministratorsOnly);
    try
    {
      (await PasskeyAudienceHttp.ReadOfferedAsync()).PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      await ShouldBeRegistrationClosedAsync(await PasskeyAudienceHttp.PostAsync(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command()));
      await ShouldBeRegistrationClosedAsync(await PasskeyAudienceHttp.PostAsync(CompletePasskeyRegistration.Command.RouteTemplate, startedUnderAnyoneCommand));

      using HttpClient httpClient = PasskeyAudienceHttp.Isolated(sessionCookie);
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(httpClient, StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command { ForCurrentAccount = true }),
        IdentityProblems.PasskeyAdministratorsOnlyType);
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(httpClient, AddPasskey.Command.RouteTemplate, new AddPasskey.Command { CredentialId = "AA", ClientDataJson = "AA", AttestationObject = "AA" }),
        IdentityProblems.PasskeyAdministratorsOnlyType);
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(httpClient, StartAddExistingPasskey.Command.RouteTemplate, new StartAddExistingPasskey.Command()),
        IdentityProblems.PasskeyAdministratorsOnlyType);
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(
          httpClient,
          CompleteAddExistingPasskey.Command.RouteTemplate,
          new CompleteAddExistingPasskey.Command { CredentialId = "AA", ClientDataJson = "AA", AuthenticatorData = "AA", Signature = "AA" }),
        IdentityProblems.PasskeyAdministratorsOnlyType);
      (await ReadCanAddPasskeyAsync(sessionCookie)).ShouldBeFalse();

      HttpResponseMessage signInHttpResponseMessage = await PasskeyAudienceHttp.PostAsync(
        CompletePasskeyAuthentication.Command.RouteTemplate,
        await PasskeyAudienceHttp.BuildAuthenticationAsync(integrationSoftwareAuthenticator));
      SharedProblemDetails sharedProblemDetails =
        await ShouldBeProblemAsync(signInHttpResponseMessage, IdentityProblems.PasskeySignInAdministratorsOnlyType);
      sharedProblemDetails.Title.ShouldBe("Sign in with Microsoft 365");
      sharedProblemDetails.Detail.ShouldNotBeNull().ShouldContain("Microsoft 365");
      (await HasActivePasskeyAsync(principalId)).ShouldBeTrue();
    }
    finally
    {
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task AdministratorsOnly_Should_Allow_An_Administrator()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: true);
    await SetAudienceAsync(PasskeyAudience.AdministratorsOnly);
    try
    {
      await ShouldStartForCurrentAccountAsync(sessionCookie);
      await ShouldStartAddExistingAsync(sessionCookie);
      (await ReadCanAddPasskeyAsync(sessionCookie)).ShouldBeTrue();
      await ShouldSignInAsync(integrationSoftwareAuthenticator, principalId);
    }
    finally
    {
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task AdministratorsOnly_Should_Follow_The_Role_When_It_Is_Lost_And_Regained()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, _) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: true);
    await SetAudienceAsync(PasskeyAudience.AdministratorsOnly);
    try
    {
      await ShouldSignInAsync(integrationSoftwareAuthenticator, principalId);

      await SetAdministratorAsync(principalId, isAdministrator: false);
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(CompletePasskeyAuthentication.Command.RouteTemplate, await PasskeyAudienceHttp.BuildAuthenticationAsync(integrationSoftwareAuthenticator)),
        IdentityProblems.PasskeySignInAdministratorsOnlyType);
      (await HasActivePasskeyAsync(principalId)).ShouldBeTrue();

      await SetAdministratorAsync(principalId, isAdministrator: true);
      await ShouldSignInAsync(integrationSoftwareAuthenticator, principalId);
    }
    finally
    {
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task AdministratorsOnly_Should_Not_Answer_Before_The_Passkey_Verifies()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    (PrincipalId principalId, _) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, integrationSoftwareAuthenticator);
    await SetAdministratorAsync(principalId, isAdministrator: false);
    await SetAudienceAsync(PasskeyAudience.AdministratorsOnly);
    try
    {
      CompletePasskeyAuthentication.Command authenticateCommand = await PasskeyAudienceHttp.BuildAuthenticationAsync(integrationSoftwareAuthenticator);
      byte[] signature = Base64Url.DecodeFromChars(authenticateCommand.Signature);
      signature[^1] ^= 0xFF;
      authenticateCommand.Signature = Base64Url.EncodeToString(signature);

      HttpResponseMessage httpResponseMessage = await PasskeyAudienceHttp.PostAsync(CompletePasskeyAuthentication.Command.RouteTemplate, authenticateCommand);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      string json = await httpResponseMessage.Content.ReadAsStringAsync();
      json.ShouldNotContain(IdentityProblems.PasskeySignInAdministratorsOnlyType);
    }
    finally
    {
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task Unlisted_Passkey_Should_Still_Refuse_Before_The_Audience()
  {
    IOptions<SignInOptions> options = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<SignInOptions>>();
    List<SignInMethod> previous = [.. options.Value.Methods];
    await SetAudienceAsync(PasskeyAudience.ExistingAccounts);
    options.Value.Methods = [SignInMethod.Microsoft365];
    try
    {
      await ShouldBeProblemAsync(
        await PasskeyAudienceHttp.PostAsync(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command()),
        IdentityProblems.SignInMethodDisabledType);
    }
    finally
    {
      options.Value.Methods = previous;
      await SetAudienceAsync(PasskeyAudience.Anyone);
    }
  }

  public static async Task Save_Should_Refuse_AdministratorsOnly_Until_Microsoft365_Is_Offered()
  {
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await SetAdministratorAsync(principalId, isAdministrator: true);
    IOptions<SignInOptions> options = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<SignInOptions>>();
    List<SignInMethod> previous = [.. options.Value.Methods];
    using HttpClient httpClient = PasskeyAudienceHttp.Isolated(sessionCookie);
    GetSiteSettings.Response beforeResponse = await PasskeyAudienceHttp.ReadSettingsAsync(httpClient);
    try
    {
      options.Value.Methods = [SignInMethod.Passkey];
      HttpResponseMessage refusedHttpResponseMessage =
        await PasskeyAudienceHttp.PutSettingsAsync(httpClient, beforeResponse, PasskeyAudience.AdministratorsOnly, entraSignInEnabled: true);
      refusedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await refusedHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(UpdateSiteSettings.AdministratorsOnlyNeedsMicrosoft365ProblemType);
      (await PasskeyAudienceHttp.ReadSettingsAsync(httpClient)).PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);

      options.Value.Methods = [SignInMethod.Passkey, SignInMethod.Microsoft365];
      HttpResponseMessage notOfferedHttpResponseMessage =
        await PasskeyAudienceHttp.PutSettingsAsync(httpClient, beforeResponse, PasskeyAudience.AdministratorsOnly, entraSignInEnabled: false);
      notOfferedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

      HttpResponseMessage savedHttpResponseMessage =
        await PasskeyAudienceHttp.PutSettingsAsync(httpClient, beforeResponse, PasskeyAudience.AdministratorsOnly, entraSignInEnabled: true);
      savedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      UpdateSiteSettings.Response updatedResponse =
        JsonSerializer.Deserialize<UpdateSiteSettings.Response>(
          await savedHttpResponseMessage.Content.ReadAsStringAsync(),
          ContractSerializationDefaults.JsonSerializerOptions)
        ?? throw new InvalidOperationException("UpdateSiteSettings deserialized to null.");
      updatedResponse.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      (await PasskeyAudienceHttp.ReadSettingsAsync(httpClient)).PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
      (await PasskeyAudienceHttp.ReadOfferedAsync()).PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);

      GetSiteSettings.Response currentResponse = await PasskeyAudienceHttp.ReadSettingsAsync(httpClient);
      HttpResponseMessage restoredHttpResponseMessage =
        await PasskeyAudienceHttp.PutSettingsAsync(httpClient, currentResponse, PasskeyAudience.ExistingAccounts, beforeResponse.EntraSignInEnabled);
      restoredHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await PasskeyAudienceHttp.ReadSettingsAsync(httpClient)).PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
    }
    finally
    {
      options.Value.Methods = previous;
      GetSiteSettings.Response currentResponse = await PasskeyAudienceHttp.ReadSettingsAsync(httpClient);
      HttpResponseMessage restoredHttpResponseMessage =
        await PasskeyAudienceHttp.PutSettingsAsync(httpClient, currentResponse, PasskeyAudience.Anyone, beforeResponse.EntraSignInEnabled);
      restoredHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
  }

  private static async Task SetAdministratorAsync(PrincipalId principalId, bool isAdministrator)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(
      principalId,
      isAdministrator ? [RoleIds.Member, RoleIds.Administrator] : [RoleIds.Member]);
  }

  private static async Task SetAudienceAsync(PasskeyAudience passkeyAudience)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    ISiteSettingsStore siteSettingsStore = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings siteSettings = await siteSettingsStore.GetAsync() ?? throw new InvalidOperationException("Site settings were not seeded.");
    if (siteSettings.PasskeyAudience == passkeyAudience)
    {
      return;
    }

    siteSettings.SetPasskeyAudience(passkeyAudience);
    await siteSettingsStore.UpdateAsync(siteSettings);
  }

  private static async Task<bool> HasActivePasskeyAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    IReadOnlyList<Credential> credentials = await principalStore.ListCredentialsAsync(principalId, includeRevoked: false);
    return credentials.Any(static credential => credential.CredentialType == CredentialType.Passkey);
  }

  private static async Task ShouldStartForCurrentAccountAsync(string sessionCookie)
  {
    using HttpClient httpClient = PasskeyAudienceHttp.Isolated(sessionCookie);
    HttpResponseMessage httpResponseMessage = await PasskeyAudienceHttp.PostAsync(
      httpClient,
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command { ForCurrentAccount = true });
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("challenge");
  }

  private static async Task ShouldStartAddExistingAsync(string sessionCookie)
  {
    using HttpClient httpClient = PasskeyAudienceHttp.Isolated(sessionCookie);
    HttpResponseMessage httpResponseMessage = await PasskeyAudienceHttp.PostAsync(
      httpClient,
      StartAddExistingPasskey.Command.RouteTemplate,
      new StartAddExistingPasskey.Command());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  private static async Task ShouldSignInAsync(IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator, PrincipalId principalId)
  {
    HttpResponseMessage httpResponseMessage = await PasskeyAudienceHttp.PostAsync(
      CompletePasskeyAuthentication.Command.RouteTemplate,
      await PasskeyAudienceHttp.BuildAuthenticationAsync(integrationSoftwareAuthenticator));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    CompletePasskeyAuthentication.Response? bodyResponse =
      JsonSerializer.Deserialize<CompletePasskeyAuthentication.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    bodyResponse.ShouldNotBeNull();
    bodyResponse.PrincipalId.ShouldBe(principalId);
  }

  private static async Task<bool> ReadCanAddPasskeyAsync(string sessionCookie)
  {
    using HttpClient httpClient = PasskeyAudienceHttp.Isolated(sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/identity/credentials");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetCredentials.Response credentialsResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCredentials deserialized to null.");
    return credentialsResponse.CanAddPasskey;
  }

  private static async Task ShouldBeRegistrationClosedAsync(HttpResponseMessage httpResponseMessage)
  {
    SharedProblemDetails sharedProblemDetails =
      await ShouldBeProblemAsync(httpResponseMessage, IdentityProblems.PasskeyRegistrationClosedType);
    sharedProblemDetails.Title.ShouldBe("Registration closed");
  }

  private static async Task<SharedProblemDetails> ShouldBeProblemAsync(HttpResponseMessage httpResponseMessage, string problemType)
  {
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden, json);
    SharedProblemDetails sharedProblemDetails =
      JsonSerializer.Deserialize<SharedProblemDetails>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("Problem details deserialized to null.");
    sharedProblemDetails.Status.ShouldBe(403);
    sharedProblemDetails.Type.ShouldBe(problemType);
    return sharedProblemDetails;
  }

}
