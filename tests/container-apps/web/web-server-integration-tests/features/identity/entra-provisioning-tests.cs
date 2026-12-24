#region Purpose
// Exercise Graph reconciliation and protected restart with synthetic directories and credentials.
#endregion

namespace EntraProvisioningTests;

internal class EntraProvisioning_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EntraProvisioning_Given_>();

  private sealed class DirectoryHandler : HttpMessageHandler
  {
    internal readonly string Client = Guid.NewGuid().ToString();
    internal readonly string ObjectKey = Guid.NewGuid().ToString();
    internal readonly string PasswordKey = Guid.NewGuid().ToString();
    internal string? Audience;
    internal bool Principal;
    internal int Passwords;
    internal int Writes;
    internal bool LoseCreate;
    internal bool FailRead;
    internal bool LosePassword;
    internal HttpStatusCode? PasswordRefusalHttpStatusCode;
    internal CancellationTokenSource? DisconnectCancellationTokenSource;
    internal HttpStatusCode? DeniedHttpStatusCode;

    internal async Task<string> SignInAsync(IConfiguration configuration, SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy,
      [ExternalId("Synthetic work directory.")] Guid tenantId)
    {
      string authority = configuration["Authentication:Entra:TenantId"]!;
      if ((Audience == "AzureADMyOrg" || authority != "organizations") &&
          tenantId.ToString() != configuration["EntraProvisioning:Home"])
      {
        return "AADSTS50020";
      }

      string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(tenantId));
      string header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
      string payload = Base64UrlEncoder.Encode(JsonSerializer.Serialize(new { iss = issuer, tid = tenantId }));
      JsonWebToken jsonWebToken = new($"{header}.{payload}.");
      EntraIssuerValidator.Validate(issuer, jsonWebToken, new TokenValidationParameters()).ShouldBe(issuer);
      EntraSignInDecision entraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, tenantId);
      return entraSignInDecision.Allowed ? "Accepted" : "Denied";
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
      string path = httpRequestMessage.RequestUri!.AbsolutePath;
      httpRequestMessage.RequestUri.Host.ShouldBe("graph.microsoft.com");
      if (DeniedHttpStatusCode.HasValue) return new(DeniedHttpStatusCode.Value);
      if (httpRequestMessage.Method == HttpMethod.Get)
      {
        if (FailRead) return new(HttpStatusCode.ServiceUnavailable);
        if (path.Contains("servicePrincipals", StringComparison.Ordinal))
          return Principal ? Response(new { appId = Client }) : new(HttpStatusCode.NotFound);
        if (Audience is null) return new(HttpStatusCode.NotFound);
        return Response(new
        {
          id = ObjectKey, appId = Client, signInAudience = Audience,
          web = new { redirectUris = new[] { "https://example.test/signin-oidc", "https://second.test/" } },
          passwordCredentials = Passwords == 0 ? Array.Empty<object>() : [new { keyId = PasswordKey }]
        });
      }

      Writes++;
      if (path.EndsWith("addPassword", StringComparison.Ordinal))
      {
        if (PasswordRefusalHttpStatusCode.HasValue) return new(PasswordRefusalHttpStatusCode.Value);
        DisconnectCancellationTokenSource?.Cancel();
        cancellationToken.ThrowIfCancellationRequested();
        Passwords++;
        if (LosePassword) throw new HttpRequestException();
        FailRead = DisconnectCancellationTokenSource is null;
        return Response(new { keyId = PasswordKey, secretText = "synthetic-password" });
      }

      if (path.EndsWith("servicePrincipals", StringComparison.Ordinal))
      {
        Principal = true;
        return Response(new { appId = Client });
      }

      string body = await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken);
      if (Audience is null)
      {
        path.ShouldContain("uniqueName");
        body.ShouldContain("https://example.test/signin-oidc");
      }
      else
      {
        path.ShouldEndWith(ObjectKey);
        body.ShouldBe("{\"signInAudience\":\"AzureADMultipleOrgs\"}");
      }

      Audience = "AzureADMultipleOrgs";
      if (LoseCreate) throw new HttpRequestException();
      return new(HttpStatusCode.NoContent);
    }

    private static HttpResponseMessage Response(object value) =>
      new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value)) };
  }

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
        SendAsync(guide ? EntraProvisioningGuide.Url + "start" : Route, $"{other ?? session}; {antiforgery}; {handle}", new()
        {
          ["action"] = action, ["revision"] = revision, ["__RequestVerificationToken"] = token
        });
      async Task<string> GrantAsync(string scopes, string? revision = null, bool denied = false)
      {
        stubOidcTokenHandler.Scope = scopes;
        using HttpResponseMessage challengeHttpResponseMessage = await PostAsync(revision is null ? "discover" : "confirm", revision: revision ?? "");
        challengeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(challengeHttpResponseMessage.Headers.Location!.Query);
        query["scope"].ToString().ShouldContain("https://graph.microsoft.com/" + (revision is null ? read : write));
        using HttpResponseMessage callbackHttpResponseMessage = await SendAsync(
          new Uri(query["redirect_uri"].ToString()).AbsolutePath, Cookies(challengeHttpResponseMessage),
          new() { ["code"] = query["nonce"].ToString(), ["state"] = query["state"].ToString() });
        callbackHttpResponseMessage.StatusCode.ShouldBe(denied ? HttpStatusCode.Forbidden : HttpStatusCode.Redirect);
        if (guide) callbackHttpResponseMessage.Headers.Location!.ToString().ShouldBe(EntraProvisioningGuide.Url + (revision is null ? "plan" : "apply"));
        return denied ? "" : Cookies(callbackHttpResponseMessage);
      }

      if (guide)
      {
        async Task<string> GuideAsync(string step) =>
          await (await SendAsync(EntraProvisioningGuide.Url + step, session)).Content.ReadAsStringAsync();
        (await GuideAsync("start")).ShouldContain("Discover registration");
        directoryHandler.DeniedHttpStatusCode = HttpStatusCode.Forbidden;
        (await (await PostAsync("plan", await GrantAsync(read))).Content.ReadAsStringAsync()).ShouldContain("Administrator approval required");
        directoryHandler.DeniedHttpStatusCode = null;
        string html = await (await PostAsync("plan", await GrantAsync(read))).Content.ReadAsStringAsync();
        html.ShouldContain(create ? "<h2>Create" : "<h2>Upgrade");
        html.ShouldNotContain("synthetic");
        string approved = html.Split("name=\"revision\" value=\"")[1].Split('"')[0];
        string grant = await GrantAsync(write, approved);
        (await GuideAsync("apply")).ShouldContain("Apply approved changes");
        directoryHandler.Writes.ShouldBe(0);
        directoryHandler.LoseCreate = !create;
        string failed = await (await PostAsync("apply", grant)).Content.ReadAsStringAsync();
        failed.ShouldContain("Readback or verification failed");
        failed.ShouldNotContain("synthetic-password");
        directoryHandler.FailRead = false;
        directoryHandler.LoseCreate = false;
        string retry = await (await PostAsync("plan", await GrantAsync(read))).Content.ReadAsStringAsync();
        retry.ShouldContain("<h2>Verify");
        string retryRevision = retry.Split("name=\"revision\" value=\"")[1].Split('"')[0];
        string result = await (await PostAsync("apply", await GrantAsync(write, retryRevision))).Content.ReadAsStringAsync();
        directoryHandler.Writes.ShouldBe(create ? 3 : 1);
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
