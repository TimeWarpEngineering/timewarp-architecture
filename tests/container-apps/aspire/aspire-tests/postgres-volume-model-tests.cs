#region Purpose
// AppHost model inspection: the Postgres data volume keeps WithDataVolume's identity
// under WithVolume(env:), and Postgres:UseDataVolume=false still yields no volume.
#endregion

#region Design
// Model-only: DistributedApplicationTestingBuilder.CreateAsync runs the AppHost entry point up to
// Build and hands back the builder — nothing is built or started, so no Docker, no containers and
// no contact with the maintainer's real volume. Identity parity is checked against Aspire itself,
// not a hard-coded string: a throwaway probe resource gets WithDataVolume() on the same builder,
// and its generated name/target (with the probe's resource segment swapped for "postgres") is what
// the real resource must carry. An Aspire upgrade that moves WithDataVolume's target or naming
// scheme fails here instead of silently orphaning dev data.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class PostgresVolumeModel_Given_
{
  private const string ProbeResourceName = "volume-probe";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PostgresVolumeModel_Given_>();

  public static async Task DefaultConfig_Should_MatchWithDataVolumeIdentity()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    ContainerMountAnnotation probeContainerMountAnnotation = appHostDistributedApplicationTestingBuilder.AddPostgres(ProbeResourceName).WithDataVolume()
      .Resource.Annotations.OfType<ContainerMountAnnotation>().Single();

    ContainerMountAnnotation containerMountAnnotation = VolumeMounts(appHostDistributedApplicationTestingBuilder).ShouldHaveSingleItem();
    containerMountAnnotation.Source.ShouldBe(probeContainerMountAnnotation.Source!.Replace($"-{ProbeResourceName}-data", "-postgres-data", StringComparison.Ordinal));
    containerMountAnnotation.Target.ShouldBe(probeContainerMountAnnotation.Target);
    containerMountAnnotation.Target.ShouldBe("/var/lib/postgresql");
    containerMountAnnotation.IsReadOnly.ShouldBeFalse();
  }

  public static async Task DefaultConfig_Should_ExposeMountPathEnvironmentVariable()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>([]);

    Dictionary<string, string> environment = await PostgresEnvironmentAsync(appHostDistributedApplicationTestingBuilder);

    environment.ShouldContainKeyAndValue("POSTGRES_DATA_VOLUME", "/var/lib/postgresql");
    environment.ShouldNotContainKey("PGDATA");
  }

  public static async Task UseDataVolumeFalse_Should_HaveNoVolumeAndNoVariable()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--Postgres:UseDataVolume=false"]);

    VolumeMounts(appHostDistributedApplicationTestingBuilder).ShouldBeEmpty();
    (await PostgresEnvironmentAsync(appHostDistributedApplicationTestingBuilder)).ShouldNotContainKey("POSTGRES_DATA_VOLUME");
  }

  private static PostgresServerResource Postgres(IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder) =>
    appHostDistributedApplicationTestingBuilder.Resources.OfType<PostgresServerResource>().Single(postgresServerResource => postgresServerResource.Name == "postgres");

  private static List<ContainerMountAnnotation> VolumeMounts(IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder) =>
    [.. Postgres(appHostDistributedApplicationTestingBuilder).Annotations.OfType<ContainerMountAnnotation>().Where(containerMountAnnotation => containerMountAnnotation.Type == ContainerMountType.Volume)];

  private static async Task<Dictionary<string, string>> PostgresEnvironmentAsync(IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder)
  {
    PostgresServerResource postgresServerResource = Postgres(appHostDistributedApplicationTestingBuilder);
    var environmentCallbackContext = new EnvironmentCallbackContext(
      new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), postgresServerResource);
    foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in postgresServerResource.Annotations.OfType<EnvironmentCallbackAnnotation>())
    {
      await environmentCallbackAnnotation.Callback(environmentCallbackContext);
    }

    return environmentCallbackContext.EnvironmentVariables.ToDictionary(keyValuePair => keyValuePair.Key, keyValuePair => keyValuePair.Value?.ToString() ?? "");
  }
}
