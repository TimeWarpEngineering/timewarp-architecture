#region Purpose
// Exercise Graph reconciliation and protected restart with synthetic directories and credentials.
#endregion

namespace EntraProvisioningTests;

internal class EntraProvisioning_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EntraProvisioning_Given_>();

  private static Microsoft.Extensions.Configuration.ConfigurationManager Settings(string directory)
  {
    return new Microsoft.Extensions.Configuration.ConfigurationManager
    {
      ["Authentication:Entra:PublicOrigin"] = "",
      ["EntraProvisioning:Directory"] = directory,
      ["EntraProvisioning:Home"] = Guid.NewGuid().ToString(),
      ["EntraProvisioning:ClientId"] = Guid.NewGuid().ToString(),
      ["EntraProvisioning:Origin"] = "https://example.test",
      ["EntraProvisioning:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    };
  }

  public static Task Current_Settings_Keep_Provisioning_Separate_From_Sign_In()
  {
    Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = Settings("");
    Guid home = Guid.NewGuid();
    Guid provisioning = Guid.Parse(configurationManager["EntraProvisioning:Home"]!);
    MicrosoftAdministration.GuideData Render(SiteSettings siteSettings)
    {
      var valueHttpResult = (Microsoft.AspNetCore.Http.IValueHttpResult)ProvisioningStatus.Render(configurationManager,
        siteSettings, "Verify existing home, origin, client and credential", "", "");
      return valueHttpResult.Value.ShouldBeOfType<MicrosoftAdministration.GuideData>();
    }

    MicrosoftAdministration.GuideData inactiveGuideData = Render(SiteSettings.Create());
    inactiveGuideData.HomeEntraAcceptedTenant.ShouldNotBeNull().TenantId.ShouldBe(provisioning);
    inactiveGuideData.SignInHomeEntraAcceptedTenant.ShouldBeNull();
    inactiveGuideData.AcceptedOrganizations.ShouldNotBeNull().ShouldBeEmpty();
    inactiveGuideData.Tenants.ShouldBe("None");

    configurationManager["Authentication:Entra:ClientId"] = Guid.NewGuid().ToString();
    configurationManager["Authentication:Entra:TenantId"] = home.ToString();
    MicrosoftAdministration.GuideData activeGuideData = Render(SiteSettings.Create(
      entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(home), EntraAcceptedTenant.IdOnly(provisioning)]));
    activeGuideData.HomeEntraAcceptedTenant.ShouldNotBeNull().TenantId.ShouldBe(provisioning);
    activeGuideData.SignInHomeEntraAcceptedTenant.ShouldNotBeNull().TenantId.ShouldBe(home);
    activeGuideData.AcceptedOrganizations.ShouldNotBeNull().Single().TenantId.ShouldBe(provisioning);
    return Task.CompletedTask;
  }

  public static async Task Lost_Create_And_Failed_Readback_Resume_Without_Duplicate_Writes()
  {
    string directory = Directory.CreateTempSubdirectory().FullName;
    try
    {
      using DirectoryHandler directoryHandler = new() { LoseCreate = true };
      using HttpClient httpClient = new(directoryHandler);
      Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = Settings(directory);
      EntraProvisioning entraProvisioning = new(configurationManager);
      async Task ApplyAsync()
      {
        EntraProvisioning.Plan plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
        await entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default);
      }

      await Should.ThrowAsync<HttpRequestException>(ApplyAsync);
      entraProvisioning.Status().ShouldBe("Creating");
      entraProvisioning = new(configurationManager);
      await Should.ThrowAsync<HttpRequestException>(ApplyAsync);
      entraProvisioning.Status().ShouldBe("Password stored");
      directoryHandler.FailRead = false;
      await ApplyAsync();
      await ApplyAsync();
      directoryHandler.Writes.ShouldBe(3);
      directoryHandler.Passwords.ShouldBe(1);
      entraProvisioning.Status().ShouldBe("Restart required");
      (await File.ReadAllTextAsync(Path.Combine(directory, "entra.state"))).ShouldNotContain("synthetic-password");
      new EntraProvisioning(configurationManager).Status().ShouldBe("Active");
      configurationManager["Authentication:Entra:ClientId"].ShouldBe(directoryHandler.Client);
      configurationManager["Authentication:Entra:TenantId"].ShouldBe("organizations");
      configurationManager["Authentication:Entra:RegistrationHomeTenantId"].ShouldBe(configurationManager["EntraProvisioning:Home"]);
    }
    finally
    {
      Directory.Delete(directory, true);
    }
  }

  public static async Task Lost_Password_Requires_Operator_Reconciliation()
  {
    string directory = Directory.CreateTempSubdirectory().FullName;
    try
    {
      using DirectoryHandler directoryHandler = new() { LosePassword = true };
      using HttpClient httpClient = new(directoryHandler);
      Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = Settings(directory);
      EntraProvisioning entraProvisioning = new(configurationManager);
      EntraProvisioning.Plan plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
      await Should.ThrowAsync<HttpRequestException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default));
      entraProvisioning = new(configurationManager);
      plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
      plan.Action.ShouldContain("Reconcile");
      await Should.ThrowAsync<InvalidOperationException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default));
      directoryHandler.Passwords.ShouldBe(1);
      configurationManager["EntraProvisioning:ReconciledOperation"] = plan.Operation;
      directoryHandler.Passwords = 0;
      directoryHandler.LosePassword = false;
      plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
      await Should.ThrowAsync<HttpRequestException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default));
      entraProvisioning.Status().ShouldBe("Password stored");
    }
    finally
    {
      Directory.Delete(directory, true);
    }
  }

  public static async Task Upgrade_Requires_Fresh_Plan_And_Preserves_Existing_Wiring()
  {
    string directory = Directory.CreateTempSubdirectory().FullName;
    try
    {
      using DirectoryHandler directoryHandler = new() { Audience = "AzureADMyOrg", Principal = true };
      using HttpClient httpClient = new(directoryHandler);
      Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = Settings(directory);
      configurationManager["Authentication:Entra:ClientId"] = directoryHandler.Client;
      configurationManager["Authentication:Entra:ClientSecret"] = "existing";
      configurationManager["Authentication:Entra:TenantId"] = configurationManager["EntraProvisioning:Home"];
      EntraProvisioning entraProvisioning = new(configurationManager);
      EntraProvisioning.Plan plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
      plan.Action.ShouldBe("Upgrade");
      plan.Client.ShouldBe(directoryHandler.Client);
      plan.CreatePrincipal.ShouldBeFalse();
      plan.AddPassword.ShouldBeFalse();
      Guid home = Guid.Parse(configurationManager["EntraProvisioning:Home"]!);
      Guid partner = Guid.NewGuid();
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, true, PasskeyPromptMode.Soft,
        entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Restricted, entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(partner)]));
      SiteSettingsEntraSignInPolicy Policy() => new(inMemorySiteSettingsStore,
        Options.Create(configurationManager.GetSection(EntraAuthenticationOptions.SectionKey).Get<EntraAuthenticationOptions>()!));
      (await directoryHandler.SignInAsync(configurationManager, Policy(), home)).ShouldBe("Accepted");
      (await directoryHandler.SignInAsync(configurationManager, Policy(), partner)).ShouldBe("AADSTS50020");
      foreach (string audience in new[] { "AzureADandPersonalMicrosoftAccount", "PersonalMicrosoftAccount" })
      {
        directoryHandler.Audience = audience;
        EntraProvisioning.Plan unsupportedPlan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
        unsupportedPlan.Action.ShouldContain("Unsupported audience");
        (await entraProvisioning.ReconcileAsync(httpClient, unsupportedPlan.Revision, default)).Action.ShouldBe(unsupportedPlan.Action);
        directoryHandler.Writes.ShouldBe(0);
      }

      directoryHandler.Audience = "Unrecognized";
      EntraProvisioning.Plan unknownPlan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
      unknownPlan.Action.ShouldContain("Unknown audience");
      (await entraProvisioning.ReconcileAsync(httpClient, unknownPlan.Revision, default)).Action.ShouldBe(unknownPlan.Action);
      directoryHandler.Writes.ShouldBe(0);
      directoryHandler.Audience = "AzureADMyOrg";
      foreach (HttpStatusCode deniedHttpStatusCode in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden })
      {
        directoryHandler.DeniedHttpStatusCode = deniedHttpStatusCode;
        await Should.ThrowAsync<HttpRequestException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default));
      }

      directoryHandler.DeniedHttpStatusCode = null;
      await Should.ThrowAsync<OperationCanceledException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, new CancellationToken(true)));
      directoryHandler.Audience = "AzureADMultipleOrgs";
      await Should.ThrowAsync<InvalidOperationException>(() => entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default));
      directoryHandler.Writes.ShouldBe(0);
      directoryHandler.Audience = "AzureADMyOrg";
      await entraProvisioning.ReconcileAsync(httpClient, plan.Revision, default);
      directoryHandler.Writes.ShouldBe(1);
      configurationManager["Authentication:Entra:ClientId"] = Guid.NewGuid().ToString();
      new EntraProvisioning(configurationManager).Status().ShouldBe("Deployment settings changed");
      configurationManager["Authentication:Entra:ClientId"] = directoryHandler.Client;
      configurationManager["Authentication:Entra:TenantId"] = "common";
      configurationManager["Authentication:Entra:RegistrationHomeTenantId"] = home.ToString();
      new EntraProvisioning(configurationManager).Status().ShouldBe("Deployment settings changed");
      configurationManager["Authentication:Entra:TenantId"] = home.ToString();
      configurationManager["Authentication:Entra:RegistrationHomeTenantId"] = null;
      configurationManager["Authentication:Entra:ClientSecret"] = "rotated";
      new EntraProvisioning(configurationManager).Status().ShouldBe("Active");
      configurationManager["Authentication:Entra:ClientSecret"].ShouldBe("rotated");
      (await directoryHandler.SignInAsync(configurationManager, Policy(), home)).ShouldBe("Accepted");
      (await directoryHandler.SignInAsync(configurationManager, Policy(), partner)).ShouldBe("Accepted");
      (await directoryHandler.SignInAsync(configurationManager, Policy(), Guid.NewGuid())).ShouldBe("Denied");
      configurationManager["Authentication:Entra:ClientId"].ShouldBe(directoryHandler.Client);
    }
    finally
    {
      Directory.Delete(directory, true);
    }
  }

  public static async Task Password_Refusal_Allows_Retry_And_Disconnect_Preserves_Secret()
  {
    foreach (HttpStatusCode refusalHttpStatusCode in new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound })
    {
      string directory = Directory.CreateTempSubdirectory().FullName;
      try
      {
        using CancellationTokenSource cancellationTokenSource = new();
        using DirectoryHandler directoryHandler = new() { PasswordRefusalHttpStatusCode = refusalHttpStatusCode };
        using HttpClient httpClient = new(directoryHandler);
        Microsoft.Extensions.Configuration.ConfigurationManager configurationManager = Settings(directory);
        async Task ApplyAsync()
        {
          EntraProvisioning entraProvisioning = new(configurationManager);
          EntraProvisioning.Plan plan = await entraProvisioning.ReconcileAsync(httpClient, null, default);
          await entraProvisioning.ReconcileAsync(httpClient, plan.Revision, cancellationTokenSource.Token);
        }

        await Should.ThrowAsync<HttpRequestException>(ApplyAsync);
        new EntraProvisioning(configurationManager).Status().ShouldBe("Password refused");
        directoryHandler.PasswordRefusalHttpStatusCode = null;
        directoryHandler.DisconnectCancellationTokenSource = cancellationTokenSource;
        await Should.ThrowAsync<OperationCanceledException>(ApplyAsync);
        new EntraProvisioning(configurationManager).Status().ShouldBe("Password stored");
        EntraProvisioning resumedEntraProvisioning = new(configurationManager);
        EntraProvisioning.Plan plan = await resumedEntraProvisioning.ReconcileAsync(httpClient, null, default);
        await resumedEntraProvisioning.ReconcileAsync(httpClient, plan.Revision, default);
        directoryHandler.Passwords.ShouldBe(1);
        new EntraProvisioning(configurationManager).Status().ShouldBe("Active");
      }
      finally
      {
        Directory.Delete(directory, true);
      }
    }
  }

  private sealed class Administrator : ICurrentPrincipalAccessor
  {
    internal PrincipalId PrincipalId { get; } = Principal.Create(PrincipalKind.Human).Id;
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(PrincipalId);
  }

  private const string Route = "/admin/entra-provisioning";

  public static async Task Disabled_Provisioning_Has_No_Route()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder();
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Configuration["EntraProvisioning:Enabled"] = "false";
    EntraProvisioningEndpoints.Register(webApplicationBuilder);
    await using WebApplication webApplication = webApplicationBuilder.Build();
    EntraProvisioningEndpoints.UseProtocol(webApplication);
    webApplication.UseRouting();
    EntraProvisioningEndpoints.Map(webApplication);
    await webApplication.StartAsync();
    using HttpClient httpClient = webApplication.GetTestClient();
    (await httpClient.GetAsync(Route)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static Task Only_Confirmed_Session_Can_Redeem_Delegated_Write() => RunProtocolAsync(false, false);

  public static Task Guide_Creates_A_New_Registration() => RunProtocolAsync(true, true);

  public static Task Guide_Upgrades_The_Existing_Registration() => RunProtocolAsync(true, false);

  private static async Task RunProtocolAsync(bool guide, bool create)
  {
    string directory = Directory.CreateTempSubdirectory().FullName;
    try
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder();
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.Logging.ClearProviders();
      webApplicationBuilder.Configuration.AddInMemoryCollection(Settings(directory).AsEnumerable());
      webApplicationBuilder.Configuration["EntraProvisioning:Enabled"] = "true";
      webApplicationBuilder.Configuration["EntraProvisioning:ClientSecret"] = "synthetic";
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create());
      webApplicationBuilder.Services.AddSingleton<ISiteSettingsStore>(inMemorySiteSettingsStore);
      using DirectoryHandler directoryHandler = new();
      if (!create)
      {
        directoryHandler.Audience = "AzureADMyOrg";
        directoryHandler.Principal = true;
        webApplicationBuilder.Configuration["Authentication:Entra:ClientId"] = directoryHandler.Client;
        webApplicationBuilder.Configuration["Authentication:Entra:ClientSecret"] = "existing";
        webApplicationBuilder.Configuration["Authentication:Entra:TenantId"] = webApplicationBuilder.Configuration["EntraProvisioning:Home"];
      }

      Guid home = Guid.Parse(webApplicationBuilder.Configuration["EntraProvisioning:Home"]!);
      string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(home));
      using RSA rsa = RSA.Create(2048);
      RsaSecurityKey rsaSecurityKey = new(rsa) { KeyId = "stub" };
      using EntraOidcHandlerRoundTrip_.Callback_Given_.StubOidcTokenHandler stubOidcTokenHandler =
        new(rsaSecurityKey, webApplicationBuilder.Configuration["EntraProvisioning:ClientId"]!, issuer, home, Guid.NewGuid());
      Administrator administrator = new();
      HumanPermissionGrants humanPermissionGrants = new();
      webApplicationBuilder.Services.AddSingleton(CallerPermissionCheckFactory.Create(administrator, humanPermissionGrants,
        NoHeldAgentScopes.SharedNoHeldAgentScopes));
      webApplicationBuilder.Services.AddAntiforgery();
      webApplicationBuilder.Services.AddAuthentication(IdentitySessionDefaults.Scheme)
        .AddCookie(IdentitySessionDefaults.Scheme, cookieAuthenticationOptions =>
        {
          cookieAuthenticationOptions.Cookie.Name = IdentitySessionDefaults.CookieName;
          cookieAuthenticationOptions.Events.OnRedirectToAccessDenied = redirectContext =>
          {
            redirectContext.Response.StatusCode = 403;
            return Task.CompletedTask;
          };
        });
      EntraProvisioningEndpoints.Register(webApplicationBuilder);
      const string read = "Application.Read.All";
      const string write = "Application.ReadWrite.All";
      foreach (string scheme in new[] { read, write })
      {
        webApplicationBuilder.Services.Configure<OpenIdConnectOptions>(scheme, openIdConnectOptions =>
        {
          openIdConnectOptions.BackchannelHttpHandler = stubOidcTokenHandler;
          openIdConnectOptions.Configuration = new OpenIdConnectConfiguration
          {
            AuthorizationEndpoint = "https://stub.example.test/oauth2/v2.0/authorize",
            TokenEndpoint = "https://stub.example.test/oauth2/v2.0/token",
            Issuer = issuer
          };
          openIdConnectOptions.Configuration.SigningKeys.Add(rsaSecurityKey);
        });
      }

      await using WebApplication webApplication = webApplicationBuilder.Build();
      EntraProvisioningEndpoints.UseProtocol(webApplication);
      webApplication.UseRouting();
      webApplication.UseAuthentication();
      webApplication.MapGet("/session", (HttpContext httpContext) => httpContext.SignInAsync(IdentitySessionDefaults.Scheme,
        new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "admin")], IdentitySessionDefaults.Scheme))));
      EntraProvisioningEndpoints.Map(webApplication, () => new HttpClient(directoryHandler, false));
      await webApplication.StartAsync();
      using HttpClient httpClient = webApplication.GetTestClient();
      httpClient.BaseAddress = new Uri("https://example.test");
      static string Cookies(HttpResponseMessage httpResponseMessage) =>
        string.Join("; ", httpResponseMessage.Headers.GetValues("Set-Cookie").Select(value => value.Split(';')[0]));
      async Task<HttpResponseMessage> SendAsync(string path, string cookies, Dictionary<string, string>? fields = null)
      {
        using HttpRequestMessage httpRequestMessage = new(fields is null ? HttpMethod.Get : HttpMethod.Post, path);
        httpRequestMessage.Headers.TryAddWithoutValidation("Cookie", cookies);
        if (fields is not null) httpRequestMessage.Content = new FormUrlEncodedContent(fields);
        return await httpClient.SendAsync(httpRequestMessage);
      }

      string session = Cookies(await httpClient.GetAsync("/session"));
      (await SendAsync(Route, session)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      humanPermissionGrants.Grant(administrator.PrincipalId, PermissionIds.SettingsWrite);
      using HttpResponseMessage statusHttpResponseMessage = await SendAsync(Route, session);
      string token = JsonNode.Parse(await statusHttpResponseMessage.Content.ReadAsStringAsync())!["token"]!.ToString();
      string antiforgery = Cookies(statusHttpResponseMessage);
      (await SendAsync(Route, session, new() { ["action"] = "discover" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      Task<HttpResponseMessage> PostAsync(string action, string handle = "", string revision = "", string? other = null) =>
        SendAsync(guide ? MicrosoftAdministration.GuideUrl + "start" : Route, $"{other ?? session}; {antiforgery}; {handle}", new()
        {
          ["action"] = action, ["revision"] = revision, ["__RequestVerificationToken"] = token
        });
      async Task<string> GrantAsync(string scopes, string? revision = null, bool denied = false, string? failure = null)
      {
        stubOidcTokenHandler.Scope = scopes;
        using HttpResponseMessage challengeHttpResponseMessage = await PostAsync(revision is null ? "discover" : "confirm", revision: revision ?? "");
        challengeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(challengeHttpResponseMessage.Headers.Location!.Query);
        query["scope"].ToString().ShouldContain("https://graph.microsoft.com/" + (revision is null ? read : write));
        using HttpResponseMessage callbackHttpResponseMessage = await SendAsync(
          new Uri(query["redirect_uri"].ToString()).AbsolutePath, Cookies(challengeHttpResponseMessage),
          failure == "access_denied"
            ? new() { ["error"] = failure, ["state"] = query["state"].ToString() }
            : new() { ["code"] = failure == "invalid_grant" ? " " : query["nonce"].ToString(), ["state"] = query["state"].ToString() });
        callbackHttpResponseMessage.StatusCode.ShouldBe(denied ? HttpStatusCode.Forbidden : HttpStatusCode.Redirect);
        if (failure is not null)
        {
          string step = failure == "invalid_grant" ? "authorization-failed" : "denied";
          callbackHttpResponseMessage.Headers.Location!.ToString().ShouldBe(MicrosoftAdministration.GuideUrl + step);
          return await (await SendAsync(MicrosoftAdministration.ProtocolPath + "?guide=" + step, session)).Content.ReadAsStringAsync();
        }

        if (guide) callbackHttpResponseMessage.Headers.Location!.ToString().ShouldBe(MicrosoftAdministration.GuideUrl + (revision is null ? "plan" : "apply"));
        return denied ? "" : Cookies(callbackHttpResponseMessage);
      }

      if (guide)
      {
        async Task<string> GuideAsync(string step) =>
          await (await SendAsync(MicrosoftAdministration.ProtocolPath + "?guide=" + step, session)).Content.ReadAsStringAsync();
        JsonNode.Parse(await GuideAsync("start"))!["action"]!.ToString().ShouldBe("discover");
        (await GrantAsync(read, failure: "access_denied")).ShouldContain("Tenant consent missing");
        (await GrantAsync("openid", failure: "missing_scope")).ShouldContain("Tenant consent missing");
        (await GrantAsync(read, failure: "invalid_grant")).ShouldContain("Authorization did not complete");
        async Task SavePolicyAsync(EntraTenantAcceptanceMode entraTenantAcceptanceMode)
        {
          SiteSettings siteSettings = (await inMemorySiteSettingsStore.GetAsync())!;
          siteSettings.ReplaceEntraTenantAcceptance(entraTenantAcceptanceMode, [EntraAcceptedTenant.IdOnly(Guid.NewGuid())]);
          await inMemorySiteSettingsStore.UpdateAsync(siteSettings);
        }

        await SavePolicyAsync(EntraTenantAcceptanceMode.Any);
        (await (await PostAsync("discover")).Content.ReadAsStringAsync()).ShouldContain("Save Restricted mode");
        await SavePolicyAsync(EntraTenantAcceptanceMode.Restricted);
        directoryHandler.DeniedHttpStatusCode = HttpStatusCode.Forbidden;
        (await (await PostAsync("plan", await GrantAsync(read))).Content.ReadAsStringAsync()).ShouldContain("Administrator approval required");
        directoryHandler.DeniedHttpStatusCode = null;
        async Task<string> PreviewAsync() => await (await PostAsync("plan", await GrantAsync(read))).Content.ReadAsStringAsync();
        static string Revision(string preview) => JsonNode.Parse(preview)!["plan"]!["revision"]!.ToString();
        string html = await PreviewAsync();
        JsonNode.Parse(html)!["plan"]!["action"]!.ToString().ShouldBe(create ? "Create" : "Upgrade");
        html.ShouldNotContain("synthetic");
        string approved = Revision(html);
        if (!create) html.ShouldContain("Application configuration");
        using HttpResponseMessage refusedHttpResponseMessage = await SendAsync(
          MicrosoftAdministration.GuideUrl + "start&challenge=true", $"{session}; {antiforgery}", new()
          {
            ["action"] = "confirm", ["revision"] = "stale", ["__RequestVerificationToken"] = token
          });
        refusedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        refusedHttpResponseMessage.Headers.Location!.ToString().ShouldBe(MicrosoftAdministration.GuideUrl + "expired");
        string stale = await GrantAsync(write, approved);
        await SavePolicyAsync(EntraTenantAcceptanceMode.Restricted);
        (await (await PostAsync("confirm", revision: approved)).Content.ReadAsStringAsync()).ShouldContain("Session or plan changed");
        (await (await PostAsync("apply", stale)).Content.ReadAsStringAsync()).ShouldContain("Session or plan changed");
        approved = Revision(await PreviewAsync());
        (await (await PostAsync("cancel")).Content.ReadAsStringAsync()).ShouldContain("Authorization cancelled");
        (await (await PostAsync("confirm", revision: approved)).Content.ReadAsStringAsync()).ShouldContain("Session or plan changed");
        approved = Revision(await PreviewAsync());
        string grant = await GrantAsync(write, approved);
        JsonNode.Parse(await GuideAsync("apply"))!["action"]!.ToString().ShouldBe("apply");
        directoryHandler.Writes.ShouldBe(0);
        directoryHandler.LosePassword = create;
        directoryHandler.LoseCreate = !create;
        string failed = await (await PostAsync("apply", grant)).Content.ReadAsStringAsync();
        failed.ShouldContain("Readback or verification failed");
        failed.ShouldNotContain("synthetic-password");
        directoryHandler.FailRead = false;
        directoryHandler.LoseCreate = false;
        if (create)
        {
          string blocked = await PreviewAsync();
          blocked.ShouldContain("Issuing password");
          JsonNode.Parse(blocked)!["requiresReconciliation"]!.GetValue<bool>().ShouldBeTrue();
          blocked.ShouldNotContain("\"confirm\"");
          webApplicationBuilder.Configuration["EntraProvisioning:ReconciledOperation"] = directoryHandler.PasswordName;
          (await PreviewAsync()).ShouldNotContain("\"confirm\"");
          directoryHandler.Passwords = 0;
          directoryHandler.LosePassword = false;
          string resumed = await PreviewAsync();
          JsonNode.Parse(resumed)!["plan"]!["canApply"]!.GetValue<bool>().ShouldBeTrue();
          (await (await PostAsync("apply", await GrantAsync(write, Revision(resumed)))).Content.ReadAsStringAsync())
            .ShouldContain("Readback or verification failed");
          directoryHandler.FailRead = false;
        }

        string retry = await PreviewAsync();
        JsonNode.Parse(retry)!["plan"]!["action"]!.ToString().ShouldBe("Verify");
        string retryRevision = Revision(retry);
        string result = await (await PostAsync("apply", await GrantAsync(write, retryRevision))).Content.ReadAsStringAsync();
        directoryHandler.Writes.ShouldBe(create ? 4 : 1);
        directoryHandler.Passwords.ShouldBe(create ? 1 : 0);
        result.ShouldContain("Restart required");
        result.ShouldContain("AzureADMultipleOrgs");
        result.ShouldContain(directoryHandler.Client);
        return;
      }

      await GrantAsync("openid", denied: true);
      stubOidcTokenHandler.TenantOverride = Guid.NewGuid().ToString();
      await GrantAsync(read, denied: true);
      stubOidcTokenHandler.TenantOverride = null;
      (await PostAsync("apply", await GrantAsync(write))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      string otherSession = Cookies(await httpClient.GetAsync("/session"));
      (await PostAsync("plan", await GrantAsync(read), other: otherSession)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      string handle = await GrantAsync("https://graph.microsoft.com/application.read.all " + write);
      using HttpResponseMessage planHttpResponseMessage = await PostAsync("plan", handle);
      planHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string revision = JsonNode.Parse(await planHttpResponseMessage.Content.ReadAsStringAsync())!["revision"]!.ToString();
      (await PostAsync("plan", handle)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostAsync("confirm", revision: "stale")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
      await GrantAsync(read, revision, true);
      (await PostAsync("plan", await GrantAsync(write, revision))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      directoryHandler.Writes.ShouldBe(0);
      string confirmed = await GrantAsync("https://graph.microsoft.com/" + write, revision);
      (await PostAsync("apply", confirmed)).StatusCode.ShouldBe(HttpStatusCode.OK);
      directoryHandler.Writes.ShouldBe(1);
    }
    finally
    {
      Directory.Delete(directory, true);
    }
  }
}
