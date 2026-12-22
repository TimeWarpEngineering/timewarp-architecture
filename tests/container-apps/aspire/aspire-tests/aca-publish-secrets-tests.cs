#region Purpose
// AcaPublish_Given_ facts over secrets and data: secrets stay in container-app secrets, Microsoft365
// comes from a parameter, ACA scale and Postgres shape, the pinned postgres secrets and firewall,
// the passkey host, and that run mode carries no Azure wiring. Setup and the rule set: aca-publish-tests.cs.
#endregion

#region Design
// Publish_Should_PinThePostgresSecrets: Key Vault holds the connection string, but Aspire's WithReference also hands web-server the password as two container-app secrets built from the @secure parameter. Pin that set: a new copy (or a copy on another app) must be a deliberate change, not a side effect of a refactor.
#endregion

namespace Aspire.Tests;

internal partial class AcaPublish_Given_
{
  public static async Task Publish_Should_KeepSecretsInSecrets()
  {
    foreach (ContainerApp containerApp in ContainerApps)
    {
      foreach (EnvironmentEntry environmentEntry in containerApp.Environment.Where(environmentEntry => IsSecretShaped(environmentEntry.Name)))
      {
        environmentEntry.IsSecretRef.ShouldBeTrue($"{containerApp.Name}:{environmentEntry.Name} is an inline value, not a secretRef");
      }

      foreach (string secret in ArrayItems(containerApp.Text, "secrets"))
      {
        string name = Unquote(Field(secret, "name"));
        if (secret.Contains("keyVaultUrl:", StringComparison.Ordinal))
        {
          continue;
        }

        string value = Field(secret, "value").ShouldNotBeNull($"{containerApp.Name} secret '{name}' has neither keyVaultUrl nor value");
        IsStringLiteral(value).ShouldBeFalse($"{containerApp.Name} secret '{name}' is a literal");
        ParameterNames(value).ShouldNotBeEmpty($"{containerApp.Name} secret '{name}' does not come from a parameter");
        foreach (string parameter in ParameterNames(value).Where(IsSecretShaped))
        {
          SecureParameters(Modules[containerApp.Module]).ShouldContain(parameter, $"{containerApp.Name} secret '{name}' reads non-@secure() parameter '{parameter}'");
        }
      }
    }

    foreach ((string module, string text) in Modules)
    {
      foreach (Match parameterMatch in ParameterDeclaration().Matches(text))
      {
        string name = parameterMatch.Groups["name"].Value;
        if (!IsSecretShaped(name))
        {
          continue;
        }

        parameterMatch.Groups["secure"].Success.ShouldBeTrue($"{module} parameter '{name}' is not @secure()");
        parameterMatch.Groups["default"].Success.ShouldBeFalse($"{module} parameter '{name}' ships a default value");
      }

      LiteralCredential().IsMatch(text).ShouldBeFalse($"{module} carries a literal credential");
    }

    if (ContainerApps.SingleOrDefault(containerApp => containerApp.Name == WebServerApp) is { } webServerContainerApp)
    {
      Entry(webServerContainerApp, "Authentication__Entra__ClientSecret").IsSecretRef.ShouldBeTrue();
    }

    await Task.CompletedTask;
  }

  public static Task Publish_Should_WireMicrosoft365FromTheClientIdParameter()
  {
    if (ContainerApps.SingleOrDefault(containerApp => containerApp.Name == WebServerApp) is not { } webServerContainerApp)
    {
      return Task.CompletedTask;
    }

    EnvironmentEntry environmentEntry = Entry(webServerContainerApp, "Authentication__Entra__ClientId");
    environmentEntry.IsSecretRef.ShouldBeFalse();
    IsStringLiteral(environmentEntry.Expression).ShouldBeFalse(environmentEntry.Expression);
    ParameterNames(environmentEntry.Expression).ShouldNotBeEmpty(environmentEntry.Expression);
    webServerContainerApp.Environment.ShouldNotContain(environmentEntry => environmentEntry.Name.StartsWith("SignInOptions__", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Publish_Should_KeepAcaScaleAndPostgres()
  {
    string all = string.Join('\n', Modules.Values);
    all.ShouldNotContain("minReplicas: 0");
    all.ShouldNotContain("neon-pooled-connection-string");
    all.ShouldNotContain("neon-direct-connection-string");
    all.ShouldNotContain("Postgres__RetryCount");
    all.ShouldNotContain("Postgres__RetryDelaySeconds");
#if web
#if postgres
    all.ShouldContain("Microsoft.DBforPostgreSQL/flexibleServers");
    all.ShouldContain("Microsoft.KeyVault/vaults");
#endif
#endif
    return Task.CompletedTask;
  }

  public static async Task Publish_Should_UseAFlexibleServerForPostgres()
  {
    ContainerApps.ShouldNotContain(containerApp => containerApp.Name == PostgresModule);
    foreach ((string module, string text) in Modules)
    {
      text.ShouldNotContain("Microsoft.App/managedEnvironments/storages", Case.Sensitive, $"{module} declares an Azure Files share");
    }

    string postgresModule = $"{PostgresModule}/{PostgresModule}.bicep";
    if (!Modules.TryGetValue(postgresModule, out string? postgres))
    {
      return;
    }

    postgres.ShouldContain("'Microsoft.DBforPostgreSQL/flexibleServers@");
    postgres.ShouldContain("passwordAuth: 'Enabled'");
    SecureParameters(postgres).ShouldContain("administratorLoginPassword");
    postgres.ShouldContain("name: 'postgres-db'");
    postgres.ShouldContain("name: 'connectionstrings--postgres-db'");
    postgres.ShouldContain("'Microsoft.KeyVault/vaults/secrets@");

    ContainerApp webServerContainerApp = ContainerApps.Single(containerApp => containerApp.Name == WebServerApp);
    EnvironmentEntry connectionStringEnvironmentEntry = Entry(webServerContainerApp, "ConnectionStrings__postgres-db");
    connectionStringEnvironmentEntry.IsSecretRef.ShouldBeTrue();
    string secret = ArrayItems(webServerContainerApp.Text, "secrets").Single(item => Field(item, "name") == connectionStringEnvironmentEntry.Expression);
    secret.ShouldContain("keyVaultUrl:");

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_PinThePostgresSecrets()
  {
    if (!Modules.ContainsKey($"{PostgresModule}/{PostgresModule}.bicep"))
    {
      return;
    }

    foreach (ContainerApp containerApp in ContainerApps.Where(containerApp => containerApp.Name != WebServerApp))
    {
      PostgresSecrets(containerApp).ShouldBeEmpty($"container app '{containerApp.Name}' carries postgres-derived secrets");
    }

    ContainerApp webServerContainerApp = ContainerApps.Single(containerApp => containerApp.Name == WebServerApp);
    Dictionary<string, string> secrets = PostgresSecrets(webServerContainerApp);
    string.Join(", ", secrets.Keys.Order(StringComparer.Ordinal)).ShouldBe(
      "connectionstrings--postgres-db, postgres-db-password, postgres-db-uri",
      "web-server's postgres-derived secrets changed");
    secrets["connectionstrings--postgres-db"].ShouldContain("keyVaultUrl:");
    foreach (string name in new[] { "postgres-db-password", "postgres-db-uri" })
    {
      string value = Field(secrets[name], "value").ShouldNotBeNull($"web-server secret '{name}' has no value");
      ParameterNames(value).ShouldContain("postgres_password_value", $"web-server secret '{name}' is not built from the password parameter");
      SecureParameters(Modules[webServerContainerApp.Module]).ShouldContain("postgres_password_value");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_PinTheFlexibleServerFirewall()
  {
    string postgresModule = $"{PostgresModule}/{PostgresModule}.bicep";
    if (!Modules.ContainsKey(postgresModule))
    {
      return;
    }

    List<(string Module, string Name, string? Start, string? End)> rules = [.. Modules.SelectMany(moduleKeyValuePair =>
      FirewallRuleDeclaration().Matches(moduleKeyValuePair.Value).Select(match =>
      {
        string block = Block(moduleKeyValuePair.Value, moduleKeyValuePair.Value.IndexOf('{', match.Index, StringComparison.Ordinal));
        return (moduleKeyValuePair.Key, Unquote(Field(block, "name")), Field(block, "startIpAddress"), Field(block, "endIpAddress"));
      }))];

    Modules.Values.Sum(text => text.Split("firewallRules").Length - 1).ShouldBe(1, "firewall rules declared outside the parsed top-level shape");
    Modules.Values.Sum(text => text.Split("startIpAddress").Length - 1).ShouldBe(1, "IP ranges declared outside the parsed top-level shape");

    rules.ShouldHaveSingleItem($"firewall rules: {string.Join("; ", rules)}");
    (string module, string name, string? start, string? end) = rules[0];
    module.ShouldBe(postgresModule);
    name.ShouldBe("AllowAllAzureIps");
    start.ShouldBe("'0.0.0.0'", $"firewall rule '{name}' starts at {start}");
    end.ShouldBe("'0.0.0.0'", $"firewall rule '{name}' ends at {end}");

    await Task.CompletedTask;
  }
#if web
#if yarp
  public static async Task Publish_Should_AllowTheIngressHostForPasskeys()
  {
    ContainerApp webServerContainerApp = ContainerApps.Single(containerApp => containerApp.Name == WebServerApp);
    webServerContainerApp.Text.ShouldContain("WebAuthnOptions__AllowedRpIds__0");
    webServerContainerApp.Text.ShouldContain("ingress.${aca_env_outputs_azure_container_apps_environment_default_domain}");
    await Task.CompletedTask;
  }
#else
  public static async Task Publish_Should_AllowTheWebServerHostForPasskeys()
  {
    ContainerApp webServerContainerApp = ContainerApps.Single(containerApp => containerApp.Name == WebServerApp);
    webServerContainerApp.Text.ShouldContain("WebAuthnOptions__AllowedRpIds__0");
    webServerContainerApp.Text.ShouldContain("web-server.${aca_env_outputs_azure_container_apps_environment_default_domain}");
    await Task.CompletedTask;
  }
#endif
#endif

  public static async Task RunMode_Should_CarryNoAzureWiring()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(["--Publish:Target=aca"]);

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(
      resource => resource.GetType().Namespace!.StartsWith("Aspire.Hosting.Azure", StringComparison.Ordinal),
      "run mode declared an Azure resource");
    if (appHostDistributedApplicationTestingBuilder.Resources.SingleOrDefault(resource => resource.Name == PostgresModule) is { } postgresResource)
    {
      postgresResource.GetType().Name.ShouldBe("PostgresServerResource");
    }
  }
}
