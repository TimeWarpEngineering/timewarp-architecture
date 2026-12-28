#region Purpose
// HTTP proof that Get/Update site settings enforce SettingsRead/SettingsWrite and 409 on stale Version,
// and that the public assistant identity carries only the name, the avatar, and the on/off flag (task 635) and follows a rename.
#endregion

#region Design
// Real HTTP through the ASP.NET pipeline (not in-process mediator). First passkey claims
// Administrator so SettingsWrite is present; ForceMemberOnly strips it for the write-403 case.
// Anonymous offered read is the offered method list only. GetAssistantIdentity is anonymous and carries
// only name, avatar, and enabled (the exact JSON property set); the rename test restores the name it read
// first, in a finally, so test order and a failed assertion do not matter.
#endregion

namespace SiteSettingsEndpoints_;

using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal partial class Returns_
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

  public static async Task Anonymous_Get_Settings_Should_401()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Anonymous_Offered_Should_Return_Only_Methods()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/identity/sign-in-methods");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("methods");
    json.ShouldNotContain("tenant");
    json.ShouldNotContain("bootstrap");
    json.ShouldNotContain("trusted");
    GetSignInMethods.Response? parsedResponse =
      JsonSerializer.Deserialize<GetSignInMethods.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.Methods.ShouldContain(SignInMethod.Passkey);
  }

  public static async Task Member_Get_Should_200()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetSiteSettings.Response settingsResponse =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
    EntraAuthenticationOptions entraAuthenticationOptions =
      asyncServiceScope.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    settingsResponse.Microsoft365Wired.ShouldBe(entraAuthenticationOptions.IsWired);
    settingsResponse.ConfigurationHomeTenantId.ShouldBe(entraAuthenticationOptions.HomeTenantId);
  }

  public static async Task Anonymous_Get_Entra_Tenant_Should_401()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings/entra-tenant?domain=contoso.com");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Member_Get_Entra_Tenant_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings/entra-tenant?domain=contoso.com");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Member_Put_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    const string body =
      """{"entraSignInEnabled":false,"entraAllowBootstrap":false,"passkeyPromptMode":"Soft","version":0}""";
    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      "api/settings",
      new StringContent(body, Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Administrator_Put_Stale_Version_Should_409()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync("api/settings");
    getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetSiteSettings.Response currentResponse =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await getHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");

    string staleBody = JsonSerializer.Serialize(
      new
      {
        entraSignInEnabled = currentResponse.EntraSignInEnabled,
        entraAllowBootstrap = currentResponse.EntraAllowBootstrap,
        passkeyPromptMode = currentResponse.PasskeyPromptMode.ToString(),
        entraTenantAcceptanceMode = currentResponse.EntraTenantAcceptanceMode.ToString(),
        entraAcceptedTenants = currentResponse.EntraAcceptedTenants,
        version = currentResponse.Version + 100
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings",
      new StringContent(staleBody, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    string json = await putHttpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("Concurrency conflict");
  }

  public static async Task Administrator_Put_Should_Persist_And_Advance_Version()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync("api/settings");
    getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetSiteSettings.Response currentResponse =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await getHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");

    Guid acceptedTenant = Guid.Parse("00000000-0000-0000-0000-000000000001");
    string body = JsonSerializer.Serialize(
      new
      {
        entraSignInEnabled = true,
        entraAllowBootstrap = true,
        passkeyPromptMode = "Required",
        entraTenantAcceptanceMode = "Any",
        entraAcceptedTenants = new[] { new { tenantId = acceptedTenant, domain = (string?)null } },
        version = currentResponse.Version
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    UpdateSiteSettings.Response updatedResponse =
      JsonSerializer.Deserialize<UpdateSiteSettings.Response>(
        await putHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("UpdateSiteSettings deserialized to null.");
    updatedResponse.EntraSignInEnabled.ShouldBeTrue();
    updatedResponse.EntraAllowBootstrap.ShouldBeTrue();
    updatedResponse.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    updatedResponse.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
    updatedResponse.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(acceptedTenant)]);
    updatedResponse.Version.ShouldBe(currentResponse.Version + 1);
  }

  public static async Task Administrator_Put_Should_Persist_Tenant_Domain()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    GetSiteSettings.Response beforeResponse = await ReadSettingsAsync(httpClient);
    Guid acceptedTenant = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    try
    {
      string body = JsonSerializer.Serialize(
        new
        {
          entraSignInEnabled = beforeResponse.EntraSignInEnabled,
          entraAllowBootstrap = beforeResponse.EntraAllowBootstrap,
          passkeyPromptMode = beforeResponse.PasskeyPromptMode.ToString(),
          entraTenantAcceptanceMode = "Restricted",
          entraAcceptedTenants = new[] { new { tenantId = acceptedTenant, domain = "Contoso.COM" } },
          version = beforeResponse.Version
        },
        ContractSerializationDefaults.JsonSerializerOptions);
      HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
        "api/settings",
        new StringContent(body, Encoding.UTF8, "application/json"));
      putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

      GetSiteSettings.Response afterResponse = await ReadSettingsAsync(httpClient);
      afterResponse.EntraAcceptedTenants.ShouldBe([new EntraAcceptedTenant(acceptedTenant, "contoso.com")]);
    }
    finally
    {
      GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
      string restore = JsonSerializer.Serialize(
        new
        {
          entraSignInEnabled = beforeResponse.EntraSignInEnabled,
          entraAllowBootstrap = beforeResponse.EntraAllowBootstrap,
          passkeyPromptMode = beforeResponse.PasskeyPromptMode.ToString(),
          entraTenantAcceptanceMode = beforeResponse.EntraTenantAcceptanceMode.ToString(),
          entraAcceptedTenants = beforeResponse.EntraAcceptedTenants,
          version = currentResponse.Version
        },
        ContractSerializationDefaults.JsonSerializerOptions);
      HttpResponseMessage restoredHttpResponseMessage = await httpClient.PutAsync(
        "api/settings",
        new StringContent(restore, Encoding.UTF8, "application/json"));
      restoredHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
  }

  public static async Task Anonymous_Assistant_Identity_Should_Return_Only_Name_Avatar_And_Enabled()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings/assistant");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using (JsonDocument jsonDocument = JsonDocument.Parse(json))
    {
      jsonDocument.RootElement.ValueKind.ShouldBe(JsonValueKind.Object);
      string[] properties = [.. jsonDocument.RootElement.EnumerateObject().Select(static jsonProperty => jsonProperty.Name).Order(StringComparer.Ordinal)];
      properties.ShouldBe(["avatar", "enabled", "name"]);
    }

    GetAssistantIdentity.Response? parsedResponse =
      JsonSerializer.Deserialize<GetAssistantIdentity.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.Name.ShouldNotBeNullOrWhiteSpace();
    parsedResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
  }

  public static async Task Administrator_Rename_Should_Show_In_The_Public_Identity()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    using HttpClient anonymousHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    GetAssistantIdentity.Response beforeResponse = await ReadIdentityAsync(anonymousHttpClient);

    try
    {
      UpdateAssistantName.Response renamedResponse = await PutAssistantNameAsync(httpClient, "  Zawadi  ");
      renamedResponse.AssistantName.ShouldBe("Zawadi");
      GetAssistantIdentity.Response afterResponse = await ReadIdentityAsync(anonymousHttpClient);
      afterResponse.Name.ShouldBe("Zawadi");
      afterResponse.Avatar.ShouldNotBe(beforeResponse.Avatar);
      (await ReadIdentityAsync(anonymousHttpClient)).Avatar.ShouldBe(afterResponse.Avatar);
    }
    finally
    {
      UpdateAssistantName.Response restoredResponse = await PutAssistantNameAsync(httpClient, beforeResponse.Name);
      restoredResponse.AssistantName.ShouldBe(beforeResponse.Name);
    }
  }

  public static async Task Member_Put_Assistant_Name_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    const string body = """{"assistantName":"Zawadi","version":0}""";
    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      "api/settings/assistant",
      new StringContent(body, Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Administrator_Put_Assistant_Name_Stale_Version_Should_409()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
    string body = JsonSerializer.Serialize(
      new { assistantName = "Zawadi", version = currentResponse.Version + 100 },
      ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings/assistant",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await putHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Concurrency conflict");
  }

  public static async Task Administrator_Put_Ai_Byok_Mode_Should_Survive_An_Authentication_Save()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    GetSiteSettings.Response beforeResponse = await ReadSettingsAsync(httpClient);
    try
    {
      UpdateAiByokMode.Response updatedResponse = await PutAiByokModeAsync(httpClient, AiByokMode.Required);
      updatedResponse.AiByokMode.ShouldBe(AiByokMode.Required);
      updatedResponse.Version.ShouldBe(beforeResponse.Version + 1);

      GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
      currentResponse.AiByokMode.ShouldBe(AiByokMode.Required);
      string authBody = JsonSerializer.Serialize(
        new
        {
          entraSignInEnabled = currentResponse.EntraSignInEnabled,
          entraAllowBootstrap = currentResponse.EntraAllowBootstrap,
          passkeyPromptMode = currentResponse.PasskeyPromptMode.ToString(),
          entraTenantAcceptanceMode = currentResponse.EntraTenantAcceptanceMode.ToString(),
          entraAcceptedTenants = currentResponse.EntraAcceptedTenants,
          version = currentResponse.Version,
        },
        ContractSerializationDefaults.JsonSerializerOptions);
      HttpResponseMessage authHttpResponseMessage = await httpClient.PutAsync(
        "api/settings",
        new StringContent(authBody, Encoding.UTF8, "application/json"));
      authHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await ReadSettingsAsync(httpClient)).AiByokMode.ShouldBe(AiByokMode.Required);
    }
    finally
    {
      await PutAiByokModeAsync(httpClient, beforeResponse.AiByokMode);
    }
  }

  public static async Task Administrator_Put_Ai_Byok_Mode_Stale_Version_Should_409()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
    string body = JsonSerializer.Serialize(
      new { aiByokMode = AiByokMode.Off.ToString(), version = currentResponse.Version + 100 },
      ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings/ai-byok",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await putHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Concurrency conflict");
    (await ReadSettingsAsync(httpClient)).AiByokMode.ShouldBe(currentResponse.AiByokMode);
  }

  public static async Task Member_Put_Ai_Byok_Mode_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    const string body = """{"aiByokMode":"Required","version":0}""";
    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      "api/settings/ai-byok",
      new StringContent(body, Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Administrator_Put_Markup_Name_Should_400()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);

    string body = JsonSerializer.Serialize(
      new { assistantName = "<b>Zawadi</b>", version = currentResponse.Version },
      ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings/assistant",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  private static async Task<GetAssistantIdentity.Response> ReadIdentityAsync(HttpClient httpClient)
  {
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings/assistant");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetAssistantIdentity.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetAssistantIdentity deserialized to null.");
  }

  private static async Task<GetSiteSettings.Response> ReadSettingsAsync(HttpClient httpClient)
  {
    HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync("api/settings");
    getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await getHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
  }

  private static async Task<UpdateAssistantName.Response> PutAssistantNameAsync(HttpClient httpClient, string assistantName)
  {
    GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
    string body = JsonSerializer.Serialize(
      new { assistantName, version = currentResponse.Version },
      ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings/assistant",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<UpdateAssistantName.Response>(
        await putHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("UpdateAssistantName deserialized to null.");
  }

  private static async Task<UpdateAiByokMode.Response> PutAiByokModeAsync(HttpClient httpClient, AiByokMode aiByokMode)
  {
    GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
    string body = JsonSerializer.Serialize(
      new { aiByokMode = aiByokMode.ToString(), version = currentResponse.Version },
      ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage putHttpResponseMessage = await httpClient.PutAsync(
      "api/settings/ai-byok",
      new StringContent(body, Encoding.UTF8, "application/json"));
    putHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    return JsonSerializer.Deserialize<UpdateAiByokMode.Response>(
        await putHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("UpdateAiByokMode deserialized to null.");
  }

  private static async Task GrantAdministratorAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
  }
}
