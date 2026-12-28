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
