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

  public static async Task On_Should_Register_And_Report_The_Flag()
  {
    GetSignInMethods.Response offered = await ReadOfferedAsync();
    offered.AllowNewPasskeyAccounts.ShouldBeTrue();
    offered.Methods.ShouldContain(SignInMethod.Passkey);

    IntegrationSoftwareAuthenticator authenticator = new();
    CompletePasskeyRegistration.Response registered = await RegisterAsync(authenticator);
    registered.PrincipalId.ToString().ShouldNotBe(Guid.Empty.ToString());
  }

  public static async Task Off_Should_Refuse_Start_And_A_Ceremony_Started_While_On()
  {
    IntegrationSoftwareAuthenticator authenticator = new();
    CompletePasskeyRegistration.Command startedWhileOn = await BuildRegistrationAsync(authenticator);
    await SetAllowAsync(false);
    try
    {
      GetSignInMethods.Response offered = await ReadOfferedAsync();
      offered.AllowNewPasskeyAccounts.ShouldBeFalse();

      HttpResponseMessage start = await PostAsync(
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command());
      await ShouldBeRegistrationClosedAsync(start);

      HttpResponseMessage complete = await PostAsync(
        CompletePasskeyRegistration.Command.RouteTemplate,
        startedWhileOn);
      await ShouldBeRegistrationClosedAsync(complete);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Start_For_The_Signed_In_Account()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);
    await SetAllowAsync(false);
    try
    {
      using HttpClient client = Isolated(sessionCookie);
      HttpResponseMessage start = await PostAsync(
        client,
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command { ForCurrentAccount = true });
      start.StatusCode.ShouldBe(HttpStatusCode.OK);
      string json = await start.Content.ReadAsStringAsync();
      json.ShouldContain("challenge");
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Sign_In_With_An_Existing_Passkey()
  {
    IntegrationSoftwareAuthenticator authenticator = new();
    CompletePasskeyRegistration.Response registered = await RegisterAsync(authenticator);
    await SetAllowAsync(false);
    try
    {
      CompletePasskeyAuthentication.Command authenticate = await BuildAuthenticationAsync(authenticator);
      HttpResponseMessage response = await PostAsync(
        CompletePasskeyAuthentication.Command.RouteTemplate,
        authenticate);
      response.StatusCode.ShouldBe(HttpStatusCode.OK);
      CompletePasskeyAuthentication.Response? body =
        JsonSerializer.Deserialize<CompletePasskeyAuthentication.Response>(
          await response.Content.ReadAsStringAsync(),
          ContractSerializationDefaults.Options);
      body.ShouldNotBeNull();
      body.PrincipalId.ShouldBe(registered.PrincipalId);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Off_Should_Still_Start_Add_Existing()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);
    await SetAllowAsync(false);
    try
    {
      using HttpClient client = Isolated(sessionCookie);
      HttpResponseMessage start = await PostAsync(
        client,
        StartAddExistingPasskey.Command.RouteTemplate,
        new StartAddExistingPasskey.Command());
      start.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
    finally
    {
      await SetAllowAsync(true);
    }
  }

  public static async Task Unlisted_Passkey_Should_Still_Refuse_When_Registration_Is_Closed()
  {
    IOptions<SignInOptions> options = Web.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<SignInOptions>>();
    List<SignInMethod> previous = [.. options.Value.Methods];
    await SetAllowAsync(false);
    options.Value.Methods = [SignInMethod.Microsoft365];
    try
    {
      HttpResponseMessage start = await PostAsync(
        StartPasskeyRegistration.Command.RouteTemplate,
        new StartPasskeyRegistration.Command());
      start.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      string json = await start.Content.ReadAsStringAsync();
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
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);
    await GrantAdministratorAsync(principalId);
    using HttpClient client = Isolated(sessionCookie);
    GetSiteSettings.Response before = await ReadSettingsAsync(client);
    try
    {
      HttpResponseMessage put = await PutSettingsAsync(client, before, allowNewPasskeyAccounts: false);
      put.StatusCode.ShouldBe(HttpStatusCode.OK);
      UpdateSiteSettings.Response updated =
        JsonSerializer.Deserialize<UpdateSiteSettings.Response>(
          await put.Content.ReadAsStringAsync(),
          ContractSerializationDefaults.Options)
        ?? throw new InvalidOperationException("UpdateSiteSettings deserialized to null.");
      updated.AllowNewPasskeyAccounts.ShouldBeFalse();

      GetSiteSettings.Response after = await ReadSettingsAsync(client);
      after.AllowNewPasskeyAccounts.ShouldBeFalse();
    }
    finally
    {
      GetSiteSettings.Response current = await ReadSettingsAsync(client);
      HttpResponseMessage restored = await PutSettingsAsync(client, current, before.AllowNewPasskeyAccounts);
      restored.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
  }

  private static async Task GrantAdministratorAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore roleStore = scope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await roleStore.SetRoleIdsAsync(principalId, [RoleIds.Member, RoleIds.Administrator]);
  }

  private static async Task SetAllowAsync(bool allow)
  {
    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    ISiteSettingsStore store = scope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings settings = await store.GetAsync() ?? throw new InvalidOperationException("Site settings were not seeded.");
    if (settings.AllowNewPasskeyAccounts == allow)
    {
      return;
    }

    settings.SetAllowNewPasskeyAccounts(allow);
    await store.UpdateAsync(settings);
  }

  private static async Task<GetSignInMethods.Response> ReadOfferedAsync()
  {
    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    HttpResponseMessage response = await client.GetAsync(GetSignInMethods.Query.RouteTemplate);
    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSignInMethods.Response>(
        await response.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options)
      ?? throw new InvalidOperationException("GetSignInMethods deserialized to null.");
  }

  private static async Task<CompletePasskeyRegistration.Response> RegisterAsync(IntegrationSoftwareAuthenticator authenticator)
  {
    CompletePasskeyRegistration.Command command = await BuildRegistrationAsync(authenticator);
    HttpResponseMessage response = await PostAsync(CompletePasskeyRegistration.Command.RouteTemplate, command);
    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(
        await response.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options)
      ?? throw new InvalidOperationException("CompletePasskeyRegistration deserialized to null.");
  }

  private static async Task<CompletePasskeyRegistration.Command> BuildRegistrationAsync(IntegrationSoftwareAuthenticator authenticator)
  {
    HttpResponseMessage start = await PostAsync(
      StartPasskeyRegistration.Command.RouteTemplate,
      new StartPasskeyRegistration.Command());
    start.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyRegistration.Response? started =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(
        await start.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options);
    started.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(started.OptionsJson);
    string origin = Web.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = authenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);
    return new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(authenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };
  }

  private static async Task<CompletePasskeyAuthentication.Command> BuildAuthenticationAsync(IntegrationSoftwareAuthenticator authenticator)
  {
    HttpResponseMessage start = await PostAsync(
      StartPasskeyAuthentication.Command.RouteTemplate,
      new StartPasskeyAuthentication.Command());
    start.StatusCode.ShouldBe(HttpStatusCode.OK);
    StartPasskeyAuthentication.Response? started =
      JsonSerializer.Deserialize<StartPasskeyAuthentication.Response>(
        await start.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options);
    started.ShouldNotBeNull();
    byte[] challenge = ReadChallenge(started.OptionsJson);
    string origin = Web.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = authenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: false);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.get", challenge, origin);
    byte[] signature = authenticator.Sign(authenticatorData, clientDataJson);
    return new CompletePasskeyAuthentication.Command
    {
      CredentialId = Base64Url.EncodeToString(authenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AuthenticatorData = Base64Url.EncodeToString(authenticatorData),
      Signature = Base64Url.EncodeToString(signature)
    };
  }

  private static async Task ShouldBeRegistrationClosedAsync(HttpResponseMessage response)
  {
    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    SharedProblemDetails problem =
      JsonSerializer.Deserialize<SharedProblemDetails>(
        await response.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options)
      ?? throw new InvalidOperationException("Problem details deserialized to null.");
    problem.Status.ShouldBe(403);
    problem.Title.ShouldBe("Registration closed");
    problem.Type.ShouldBe(IdentityProblems.PasskeyRegistrationClosedType);
  }

  private static async Task<GetSiteSettings.Response> ReadSettingsAsync(HttpClient client)
  {
    HttpResponseMessage response = await client.GetAsync("api/settings");
    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await response.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.Options)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
  }

  private static Task<HttpResponseMessage> PutSettingsAsync(
    HttpClient client,
    GetSiteSettings.Response current,
    bool allowNewPasskeyAccounts)
  {
    string body = JsonSerializer.Serialize(
      new
      {
        entraSignInEnabled = current.EntraSignInEnabled,
        entraAllowBootstrap = current.EntraAllowBootstrap,
        passkeyPromptMode = current.PasskeyPromptMode.ToString(),
        entraTenantAcceptanceMode = current.EntraTenantAcceptanceMode.ToString(),
        entraAcceptedTenants = current.EntraAcceptedTenants,
        allowNewPasskeyAccounts,
        version = current.Version
      },
      ContractSerializationDefaults.Options);
    return client.PutAsync("api/settings", new StringContent(body, Encoding.UTF8, "application/json"));
  }

  private static HttpClient Isolated(string sessionCookie)
  {
    HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);
    return client;
  }

  private static Task<HttpResponseMessage> PostAsync(string route, object body) =>
    PostAsync(Web.HttpClient, route, body);

  private static Task<HttpResponseMessage> PostAsync(HttpClient client, string route, object body)
  {
    string json = JsonSerializer.Serialize(body, ContractSerializationDefaults.Options);
    HttpRequestMessage request = new(HttpMethod.Post, route)
    {
      Content = new StringContent(json, Encoding.UTF8, "application/json")
    };
    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    return client.SendAsync(request);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument document = JsonDocument.Parse(optionsJson);
    string challenge = document.RootElement.GetProperty("challenge").GetString()
      ?? throw new InvalidOperationException("WebAuthn options omitted challenge.");
    return Base64Url.DecodeFromChars(challenge);
  }
}
