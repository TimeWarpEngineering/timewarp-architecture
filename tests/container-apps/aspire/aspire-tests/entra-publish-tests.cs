#region Purpose
// Verify the Production AppHost publishes Entra settings without requiring deployment credentials.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class EntraPublishParameters_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EntraPublishParameters_Given_>();

  private static DirectoryInfo AspireHomeDirectoryInfo = null!;

  public static async Task SetupOnce()
  {
    AspireHomeDirectoryInfo = Directory.CreateTempSubdirectory("entra-publish-");
    DirectoryInfo stateDirectoryInfo = AspireHomeDirectoryInfo.CreateSubdirectory(Path.Combine("deployments", "synthetic"));
    await File.WriteAllTextAsync(Path.Combine(stateDirectoryInfo.FullName, "production.json"),
      """
      {
        "Parameters:entra-client-id": "previous-client",
        "Parameters:entra-tenant-id": "previous-tenant",
        "Parameters:entra-public-origin": "https://previous.example",
        "Parameters:entra-client-secret": "previous-credential"
      }
      """);
  }

  public static Task CleanUpOnce()
  {
    AspireHomeDirectoryInfo.Delete(recursive: true);
    return Task.CompletedTask;
  }

  public static async Task Publish_Should_UseConfiguredValuesOnEveryTarget() =>
    await AssertParametersAsync("example-client", "example-tenant", "https://app.example", "synthetic-credential");

  public static async Task Publish_Should_KeepMicrosoft365OffByDefault() =>
    await AssertParametersAsync("", "organizations", "", "unused");

  public static async Task FilesOnlyPublish_Should_AllowClientIdWithoutSecret() =>
    await AssertParametersAsync("example-client", "organizations", "", "unused");

  private static async Task AssertParametersAsync(string client, string tenant, string origin, string secret)
  {
    foreach (string target in new[] { "compose", "kubernetes", "aca", "aca-neon" })
    {
      await using IDistributedApplicationTestingBuilder distributedApplicationTestingBuilder = await CreateAsync(
        target, client, client.Length == 0 ? "" : tenant, origin, secret == "unused" ? "" : secret);
      distributedApplicationTestingBuilder.Configuration["Parameters:entra-tenant-id"].ShouldBe("previous-tenant");
      ParameterResource Parameter(string name) =>
        distributedApplicationTestingBuilder.Resources.OfType<ParameterResource>().Single(parameterResource => parameterResource.Name == name);

      Parameter("entra-client-id").Default.ShouldNotBeNull().GetDefaultValue().ShouldBe(client, target);
      Parameter("entra-tenant-id").Default.ShouldNotBeNull().GetDefaultValue().ShouldBe(tenant, target);
      Parameter("entra-public-origin").Default.ShouldNotBeNull().GetDefaultValue().ShouldBe(origin, target);
      ParameterResource secretParameterResource = Parameter("entra-client-secret");
      secretParameterResource.Secret.ShouldBeTrue();
      secretParameterResource.Default.ShouldBeNull();
      (await secretParameterResource.GetValueAsync(default(CancellationToken)) == secret).ShouldBeTrue(target);
    }
  }

  private static Task<IDistributedApplicationTestingBuilder> CreateAsync(
    string target, string client, string tenant, string origin, string secret) =>
    DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
      ["--operation", "publish", $"--ASPIRE_HOME={AspireHomeDirectoryInfo.FullName}", "--AppHostSha=synthetic",
        $"--Publish:Target={target}", $"--Parameters:entra-client-id={client}",
       $"--Parameters:entra-tenant-id={tenant}", $"--Parameters:entra-public-origin={origin}", $"--Parameters:entra-client-secret={secret}"],
      (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");
}
