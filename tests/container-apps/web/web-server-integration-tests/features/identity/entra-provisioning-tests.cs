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
        Passwords++;
        if (LosePassword) throw new HttpRequestException();
        FailRead = true;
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
      configurationManager["Authentication:Entra:ClientSecret"] = "override";
      new EntraProvisioning(configurationManager).Status().ShouldBe("Deployment settings changed");
      configurationManager["Authentication:Entra:ClientSecret"] = "existing";
      new EntraProvisioning(configurationManager).Status().ShouldBe("Active");
      configurationManager["Authentication:Entra:ClientSecret"].ShouldBe("existing");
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
}
