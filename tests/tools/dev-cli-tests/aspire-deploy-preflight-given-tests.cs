#region Purpose
// Gates the Helm / kubectl preflight refusals of `dev deploy` without deploying.
#endregion

#region Design
// UserSecretSubscription_Should_BeatTheAzCliAndBePassedToAspire: Aspire deploy runs as Production and does not load user secrets, so the pinned subscription is copied to Azure__SubscriptionId. The az CLI value is not the one passed.
#endregion

namespace AspireDeploy_;

internal class Preflight_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Preflight_Given_>();

  public static Task Helm42OrLater_Should_Pass()
  {
    AspireDeployCluster.ValidateHelm(true, "v4.2.0+g1a2b3c4\n").ShouldBeNull();
    AspireDeployCluster.ValidateHelm(true, "v4.3.0+gbec5b06").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task OlderHelm_Should_BeRefusedWithTheInstalledVersion()
  {
    string? error = AspireDeployCluster.ValidateHelm(true, "v3.16.2+g13654a5");
    error.ShouldNotBeNull();
    error.ShouldContain("4.2");
    error.ShouldContain("installed: 3.16.2");
    return Task.CompletedTask;
  }

  public static Task MissingOrGarbledHelm_Should_BeRefused()
  {
    AspireDeployCluster.ValidateHelm(false, "").ShouldNotBeNull().ShouldContain("not found on PATH");
    AspireDeployCluster.ValidateHelm(true, "helm: unknown").ShouldNotBeNull().ShouldContain("Could not determine");
    return Task.CompletedTask;
  }

  public static Task KubectlContext_Should_BeReturnedTrimmed()
  {
    AspireDeployCluster.ParseKubectlContext(true, "kind-simple\n").ShouldBe("kind-simple");
    return Task.CompletedTask;
  }

  public static Task NoKubectlContext_Should_BeRefused()
  {
    AspireDeployCluster.ParseKubectlContext(false, "").ShouldBeNull();
    AspireDeployCluster.ParseKubectlContext(true, "   ").ShouldBeNull();
    AspireDeployCluster.NoKubectlContextMessage.ShouldContain("kubectl config use-context");
    return Task.CompletedTask;
  }

  public static Task AzureAccount_Should_ParseIdAndName()
  {
    AzureAccount azureAccount = AspireDeployAzure.ParseAzureAccount(true, "00000000-1111-2222-3333-444444444444\nContoso Dev\n").ShouldNotBeNull();
    azureAccount.Id.ShouldBe("00000000-1111-2222-3333-444444444444");
    azureAccount.Name.ShouldBe("Contoso Dev");
    return Task.CompletedTask;
  }

  public static Task NoAzureLogin_Should_BeRefused()
  {
    AspireDeployAzure.ParseAzureAccount(false, "").ShouldBeNull();
    AspireDeployAzure.ParseAzureAccount(true, "Please run 'az login' to setup account.").ShouldBeNull();
    AspireDeployAzure.NoAzureLoginMessage.ShouldContain("az login");
    return Task.CompletedTask;
  }

  private static readonly AzureAccount CliAzureAccount = new("00000000-1111-2222-3333-444444444444", "Contoso Dev");

  public static Task NoConfiguredSubscription_Should_FallBackToTheAzCliAndPassItToAspire()
  {
    AzureSubscriptionChoice azureSubscriptionChoice = AspireDeployAzure.ChooseAzureSubscription(null, " ", CliAzureAccount);
    azureSubscriptionChoice.SubscriptionId.ShouldBe(CliAzureAccount.Id);
    azureSubscriptionChoice.PassToAspire.ShouldBeTrue();
    azureSubscriptionChoice.Detail.ShouldContain("az account show");
    azureSubscriptionChoice.Detail.ShouldContain("Contoso Dev");
    return Task.CompletedTask;
  }

  public static Task EnvironmentSubscription_Should_WinAndNotBeOverridden()
  {
    AzureSubscriptionChoice azureSubscriptionChoice = AspireDeployAzure.ChooseAzureSubscription(
      " 99999999-1111-2222-3333-444444444444 ", "88888888-1111-2222-3333-444444444444", CliAzureAccount);
    azureSubscriptionChoice.SubscriptionId.ShouldBe("99999999-1111-2222-3333-444444444444");
    azureSubscriptionChoice.PassToAspire.ShouldBeFalse();
    azureSubscriptionChoice.Detail.ShouldContain("Azure__SubscriptionId environment variable");
    return Task.CompletedTask;
  }

  public static Task UserSecretSubscription_Should_BeatTheAzCliAndBePassedToAspire()
  {
    AzureSubscriptionChoice azureSubscriptionChoice = AspireDeployAzure.ChooseAzureSubscription(null, "88888888-1111-2222-3333-444444444444", CliAzureAccount);
    azureSubscriptionChoice.SubscriptionId.ShouldBe("88888888-1111-2222-3333-444444444444");
    azureSubscriptionChoice.PassToAspire.ShouldBeTrue();
    azureSubscriptionChoice.Detail.ShouldContain("user secret Azure:SubscriptionId");
    azureSubscriptionChoice.Detail.ShouldNotContain("az account show");
    azureSubscriptionChoice.Detail.ShouldContain("does not load user secrets");
    return Task.CompletedTask;
  }

  public static Task SecretParameters_Should_BeCopiedToTheAspireEnvironmentWhenUnset()
  {
    Dictionary<string, string> environment = new()
    {
      [AspireDeployParameters.ParameterEnvironmentVariable(AspireDeploySecrets.NeonPooledConnectionStringParameter)] = "already",
    };
    Dictionary<string, string> aspireEnvironment = [];
    AspireDeployEnvironment.AddSecretParameterEnvironment(
      aspireEnvironment,
      [
        new ResolvedDeployParameter(AspireDeploySecrets.NeonPooledConnectionStringParameter, "from-env", "env"),
        new ResolvedDeployParameter(AspireDeploySecrets.NeonDirectConnectionStringParameter, "from-secret", "secret"),
      ],
      AspireDeployParameters.CaseInsensitiveEnvironment(environment));

    aspireEnvironment.ContainsKey(AspireDeployParameters.ParameterEnvironmentVariable(AspireDeploySecrets.NeonPooledConnectionStringParameter)).ShouldBeFalse();
    aspireEnvironment[AspireDeployParameters.ParameterEnvironmentVariable(AspireDeploySecrets.NeonDirectConnectionStringParameter)].ShouldBe("from-secret");
    return Task.CompletedTask;
  }

  public static Task EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled()
  {
    AppSettingsFile appSettingsFile = new("appsettings.json", """{"Parameters":{"entra-client-id":"example-client"}}""");
    const string userSecret = "Parameters:entra-client-secret = synthetic-credential";
    string? Problem(string? secret, string output) => AspireDeployParameters.EntraCredentialProblem(
      "host.csproj", name => name == "Parameters__entra-client-secret" ? secret : null, null, output, [appSettingsFile]);

    Problem(null, "").ShouldNotBeNull().ShouldContain("dotnet user-secrets set 'Parameters:entra-client-secret'");
    Problem(" Unused ", userSecret).ShouldNotBeNull().ShouldNotContain("synthetic-credential");
    Problem(null, userSecret).ShouldBeNull();
    Problem("synthetic-credential", "Parameters:entra-client-secret = unused").ShouldBeNull();
    AspireDeployParameters.EntraCredentialProblem("host.csproj", _ => null, null, "", []).ShouldBeNull();
    AspireDeployParameters.EntraCredentialProblem("host.csproj", _ => null, null, "Parameters:entra-client-id = example-client", [])
      .ShouldNotBeNull().ShouldContain("Parameters:entra-client-secret");

    const string failure = "timed out after 20s";
    string unresolved = AspireDeployParameters.EntraCredentialProblem("host.csproj", _ => null, failure, userSecret, []).ShouldNotBeNull();
    unresolved.ShouldContain("Could not read the AppHost user secrets");
    unresolved.ShouldContain(failure);
    unresolved.ShouldContain("Parameters__entra-client-id");
    unresolved.ShouldNotContain("synthetic-credential");

    string enabled = AspireDeployParameters.EntraCredentialProblem("host.csproj", _ => null, failure, userSecret, [appSettingsFile]).ShouldNotBeNull();
    enabled.ShouldContain("Could not read the AppHost user secrets");
    enabled.ShouldContain(failure);
    enabled.ShouldContain("Parameters__entra-client-secret");
    enabled.ShouldNotContain("synthetic-credential");
    AspireDeployParameters.EntraCredentialProblem(
      "host.csproj", name => name == "Parameters__entra-client-secret" ? "synthetic-credential" : null, failure, "", [appSettingsFile]).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task DeployUserSecrets_Should_ReachTheAppHostWithoutAzure()
  {
    Dictionary<string, string> aspireEnvironment = [];
    AspireDeployEnvironment.CopyPublishParametersWhenUnset(aspireEnvironment, _ => null, true,
      "Parameters:entra-client-secret = synthetic-credential\nParameters:entra-client-id = example-client\n" +
      "Parameters:entra-tenant-id = example-tenant\nParameters:entra-public-origin = https://app.example\n");
    (aspireEnvironment.GetValueOrDefault("Parameters__entra-client-secret") == "synthetic-credential").ShouldBeTrue();
    aspireEnvironment["Parameters__postgres-password"] = "deploy-only";
    Dictionary<string, string> publishEnvironment = AspireDeployEnvironment.PublishEnvironment(aspireEnvironment);
    publishEnvironment.Count.ShouldBe(4);
    publishEnvironment["Parameters__entra-client-id"].ShouldBe("example-client");
    publishEnvironment["Parameters__entra-tenant-id"].ShouldBe("example-tenant");
    publishEnvironment["Parameters__entra-public-origin"].ShouldBe("https://app.example");
    (publishEnvironment.GetValueOrDefault("Parameters__entra-client-secret") == "synthetic-credential").ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task AzureUserSecrets_Should_BeCopiedWhenTheEnvironmentIsUnset()
  {
    Dictionary<string, string> aspireEnvironment = [];
    const string output =
      "Azure:Location = eastus\nAzure:ResourceGroup = rg-example\n";
    AspireDeployEnvironment.AddAzureUserSecretEnvironment(
      aspireEnvironment,
      AspireDeployParameters.CaseInsensitiveEnvironment(new Dictionary<string, string>
      {
        [AspireDeployAzure.AzureLocationVariable] = "westus",
      }),
      true,
      output);

    aspireEnvironment.ContainsKey(AspireDeployAzure.AzureLocationVariable).ShouldBeFalse();
    aspireEnvironment[AspireDeployAzure.AzureResourceGroupVariable].ShouldBe("rg-example");
    return Task.CompletedTask;
  }

  public static Task UserSecretsList_Should_WrapTheDotnetTool()
  {
    AspireDeployParameters.BuildUserSecretsListArguments("/repo/app-host.csproj")
      .ShouldBe(["user-secrets", "list", "--project", "/repo/app-host.csproj"]);
    return Task.CompletedTask;
  }

  public static Task UserSecretsOutput_Should_YieldTheKeyCaseInsensitively()
  {
    const string output = "Parameters:postgres-password = p=a ss\nazure:subscriptionid = 88888888-1111-2222-3333-444444444444\nIngress:PublicUrl = https://x\n";
    AspireDeployParameters.ParseUserSecret(true, output, "Azure:SubscriptionId").ShouldBe("88888888-1111-2222-3333-444444444444");
    AspireDeployParameters.ParseUserSecret(true, output, "Parameters:postgres-password").ShouldBe("p=a ss");
    return Task.CompletedTask;
  }

  public static Task MissingOrFailedUserSecrets_Should_YieldNull()
  {
    AspireDeployParameters.ParseUserSecret(true, "No secrets configured for this application.\n", "Azure:SubscriptionId").ShouldBeNull();
    AspireDeployParameters.ParseUserSecret(false, "Azure:SubscriptionId = 88888888-1111-2222-3333-444444444444", "Azure:SubscriptionId").ShouldBeNull();
    AspireDeployParameters.ParseUserSecret(true, "Azure:SubscriptionId = ", "Azure:SubscriptionId").ShouldBeNull();
    AspireDeployParameters.ParseUserSecret(true, "Azure:SubscriptionIdOld = 1", "Azure:SubscriptionId").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task ContainerRuntime_Should_HonourAspireContainerRuntime()
  {
    AspireDeploy.ContainerRuntime(null).ShouldBe("docker");
    AspireDeploy.ContainerRuntime("podman").ShouldBe("podman");
    return Task.CompletedTask;
  }
}
