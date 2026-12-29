#region Purpose
// Publish both Azure targets with an explicit empty or configured domain in each generated web variant.
#endregion

namespace Aspire.Tests;

#if web
[TestTag("Integration")]
internal class AcaDomainPublishParameters_Given_
{
#if yarp
  private const string Edge = "ingress";
#else
  private const string Edge = "web-server";
#endif

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AcaDomainPublishParameters_Given_>();

  public static Task Aca_Should_BindOnlyWhenConfigured() => CheckAsync("aca");

  public static Task Neon_Should_BindOnlyWhenConfigured() => CheckAsync("aca-neon");

  public static async Task Publish_Should_Preserve_The_Original_Site_On_Every_Target()
  {
    const string host = "login.new-name.com";
    const string original = "app.example.com";
    foreach ((string target, string step, string rpId) in new[]
    {
      ("compose", "publish-compose", original), ("kubernetes", "publish-k8s", original),
      ("aca", "publish-azure-environment", original), ("aca-neon", "publish-azure-environment", original),
      ("aca", "publish-azure-environment", $"{Edge}.environment.centralus.azurecontainerapps.io")
    })
    {
      string origins = $"https://{rpId},https://{host}";
      string directory = Directory.CreateTempSubdirectory("passkey-site-").FullName;
      try
      {
        await using IDistributedApplicationTestingBuilder distributedApplicationTestingBuilder =
          await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
            ["--operation", "publish", $"--ASPIRE_HOME={directory}", "--step", step, "--output-path", directory,
              $"--Publish:Target={target}", $"--Parameters:passkey-rp-host={host}", $"--Parameters:passkey-rp-id={rpId}",
              $"--Parameters:passkey-origins={origins}"],
            (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");
        string? Parameter(string name) => distributedApplicationTestingBuilder.Resources.OfType<ParameterResource>()
          .Single(parameterResource => parameterResource.Name == name).Default!.GetDefaultValue();
        Parameter("passkey-rp-host").ShouldBe(host);
        Parameter("passkey-rp-id").ShouldBe(rpId);
        Parameter("passkey-origins").ShouldBe(origins);
        await using DistributedApplication distributedApplication = await distributedApplicationTestingBuilder.BuildAsync();
        await distributedApplication.RunAsync();

        bool azure = step == "publish-azure-environment";
        string[] files = [.. Directory.GetFiles(directory, azure ? "*.bicep" : "*.yaml", SearchOption.AllDirectories).Select(File.ReadAllText)];
        string web = files.Single(text => text.Contains("WebAuthnOptions__Sites__0__Host", StringComparison.Ordinal));
        web.ShouldContain("WebAuthnOptions__Sites__0__RpId");
        web.ShouldContain("WebAuthnOptions__Sites__0__Origins");
        web.ShouldNotContain("WebAuthnOptions__AllowedRpIds__1");
        if (azure)
        {
          web.ShouldContain("WebAuthnOptions__AllowedRpIds__0");
          web.ShouldContain(Edge + ".${aca_env_outputs_azure_container_apps_environment_default_domain}");
          string edge = files.Single(text => text.Contains("customDomains:", StringComparison.Ordinal));
          string domains = edge.Split("customDomains:", StringSplitOptions.None)[1].Split(']')[0];
          domains.ShouldContain("name: passkey_rp_host\n");
          if (rpId != original)
          {
            domains.ShouldNotContain("passkey_rp_host_1");
            domains.Split("/managedCertificates/", StringSplitOptions.None).Length.ShouldBe(2);
            continue;
          }

          Parameter("passkey-rp-host-1").ShouldBe(rpId);
          domains.ShouldContain("name: passkey_rp_host_1");
          domains.Split("/managedCertificates/", StringSplitOptions.None).Length.ShouldBe(3);
        }
        else
        {
          web.ShouldNotContain("WebAuthnOptions__AllowedRpIds__");
        }
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }
  }

  private static async Task CheckAsync(string target)
  {
    foreach (string host in new[] { "", "app.example.com" })
    {
      string directory = Directory.CreateTempSubdirectory("aca-domain-").FullName;
      try
      {
        string state = Path.Combine(directory, "deployments", "synthetic");
        Directory.CreateDirectory(state);
        await File.WriteAllTextAsync(Path.Combine(state, "production.json"), """{"Parameters:passkey-rp-host":"old.example.com"}""");
        await using IDistributedApplicationTestingBuilder distributedApplicationTestingBuilder =
          await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
            ["--operation", "publish", $"--ASPIRE_HOME={directory}", "--AppHostSha=synthetic", "--step", "publish-azure-environment", "--output-path", directory,
              $"--Publish:Target={target}", $"--Parameters:passkey-rp-host={host}"],
            (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");
        await using DistributedApplication distributedApplication = await distributedApplicationTestingBuilder.BuildAsync();
        await distributedApplication.RunAsync();

        string[] modules = [.. Directory.GetFiles(directory, "*.bicep", SearchOption.AllDirectories).Select(File.ReadAllText)];
        string[] apps = [.. modules.Where(text => text.Contains("Microsoft.App/containerApps@", StringComparison.Ordinal))];
        string webServer = apps.Single(text => text.Contains("name: 'web-server'", StringComparison.Ordinal));
        webServer.ShouldContain(Edge + ".${aca_env_outputs_azure_container_apps_environment_default_domain}");
        webServer.ShouldContain("WebAuthnOptions__AllowedRpIds__0");
        if (host.Length == 0)
        {
          apps.ShouldNotContain(text => text.Contains("customDomains:", StringComparison.Ordinal));
          webServer.ShouldNotContain("WebAuthnOptions__AllowedRpIds__1");
          continue;
        }

        string edge = apps.Single(text => text.Contains("customDomains:", StringComparison.Ordinal));
        edge.ShouldContain($"name: '{Edge}'");
        edge.ShouldContain("external: true");
        edge.ShouldContain("SniEnabled");
        edge.ShouldContain("/managedCertificates/");
        webServer.ShouldContain("WebAuthnOptions__AllowedRpIds__1");
        if (target == "aca-neon")
        {
          edge.ShouldContain("minReplicas: 0");
        }
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }
  }
}
#endif
