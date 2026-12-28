#region Purpose
// Verify the Production AppHost publishes Entra settings and refuses incomplete credentials.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class EntraPublish_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EntraPublish_Given_>();

#if web
  public static async Task Publish_Should_UseConfiguredValuesOnEveryTarget() =>
    await AssertParametersAsync("example-client", "example-tenant", "https://app.example", "synthetic-credential");

  public static async Task Publish_Should_KeepMicrosoft365OffByDefault() =>
    await AssertParametersAsync("", "organizations", "", "unused");

  public static async Task ClientId_Should_RequireARealSecret()
  {
    foreach (string secret in new[] { "", "unused" })
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () =>
      {
        await using IDistributedApplicationTestingBuilder distributedApplicationTestingBuilder =
          await CreateAsync("compose", "example-client", "", "", secret);
      });
      invalidOperationException.Message.ShouldContain("Parameters:entra-client-secret");
    }
  }

  private static async Task AssertParametersAsync(string client, string tenant, string origin, string secret)
  {
    foreach (string target in new[] { "compose", "kubernetes", "aca", "aca-neon" })
    {
      await using IDistributedApplicationTestingBuilder distributedApplicationTestingBuilder = await CreateAsync(
        target, client, client.Length == 0 ? "" : tenant, origin, client.Length == 0 ? "" : secret);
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
      ["--operation", "publish", $"--Publish:Target={target}", $"--Parameters:entra-client-id={client}",
       $"--Parameters:entra-tenant-id={tenant}", $"--Parameters:entra-public-origin={origin}", $"--Parameters:entra-client-secret={secret}"],
      (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");
#endif
}
