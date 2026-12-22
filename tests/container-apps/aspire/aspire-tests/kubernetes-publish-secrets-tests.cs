#region Purpose
// KubernetesPublish_Given_ facts over secrets and storage: nothing secret-shaped in a ConfigMap or
// inline env, Postgres as a StatefulSet on a persistent volume, Microsoft365 from a parameter, run mode
// carries no Kubernetes wiring, and an unknown target is rejected. Setup and the rule set: kubernetes-publish-tests.cs.
#endregion

namespace Aspire.Tests;

internal partial class KubernetesPublish_Given_
{
  public static async Task Publish_Should_KeepSecretsInSecretObjects()
  {
    foreach ((string owner, string key, string value) in EnvironmentEntries().Where(entry => !entry.Owner.StartsWith("Secret/", StringComparison.Ordinal)))
    {
      IsSecretShaped(key, value).ShouldBeFalse($"{owner}:{key} is not in a Secret");
    }

    foreach (string section in new[] { "config", "parameters" })
    {
      foreach ((string path, string value) in Leaves(OptionalMapping(ValuesYamlMappingNode, section), section))
      {
        IsSecretShaped(path, value).ShouldBeFalse($"values.yaml {path} is not under secrets");
      }
    }

    foreach ((string path, string value) in Leaves(OptionalMapping(ValuesYamlMappingNode, "secrets"), "secrets"))
    {
      value.ShouldBeEmpty($"values.yaml {path} ships a literal secret");
    }

    if (Workloads().Any(workloadYamlMappingNode => Component(workloadYamlMappingNode) == PostgresComponent))
    {
      SecretData(PostgresComponent)["POSTGRES_PASSWORD"].ShouldBe("{{ .Values.secrets.postgres.postgres_password }}");
    }

    if (Workloads().Any(workloadYamlMappingNode => Component(workloadYamlMappingNode) == WebServerComponent))
    {
      SecretData(WebServerComponent)["Authentication__Entra__ClientSecret"].ShouldBe("{{ .Values.secrets.web_server.entra_client_secret }}");
    }

    await Task.CompletedTask;
  }

  public static async Task Publish_Should_RunPostgresAsAStatefulSetOnAPersistentVolume()
  {
    if (!Workloads().Any(workloadYamlMappingNode => Component(workloadYamlMappingNode) == PostgresComponent))
    {
      return;
    }

    OfKind("Deployment").ShouldNotContain(deploymentYamlMappingNode => Component(deploymentYamlMappingNode) == PostgresComponent);
    YamlMappingNode statefulSetYamlMappingNode = OfKind("StatefulSet").Single(workloadYamlMappingNode => Component(workloadYamlMappingNode) == PostgresComponent);
    YamlMappingNode podSpecYamlMappingNode = Mapping(Mapping(Mapping(statefulSetYamlMappingNode, "spec"), "template"), "spec");

    YamlMappingNode mountYamlMappingNode = Items(Containers(statefulSetYamlMappingNode).Single(), "volumeMounts").ShouldHaveSingleItem();
    Scalar(mountYamlMappingNode, "mountPath").ShouldBe("/var/lib/postgresql");
    YamlMappingNode volumeYamlMappingNode = Items(podSpecYamlMappingNode, "volumes").Single(yamlMappingNode => Scalar(yamlMappingNode, "name") == Scalar(mountYamlMappingNode, "name"));
    string claimName = Scalar(Mapping(volumeYamlMappingNode, "persistentVolumeClaim"), "claimName").ShouldNotBeNull();
    claimName.ShouldBe("postgres-data");
    OfKind("PersistentVolumeClaim").Select(Name).ShouldContain(claimName);

    Scalar(Mapping(statefulSetYamlMappingNode, "spec"), "replicas").ShouldBe("1");
    Resolve(ConfigData(PostgresComponent)["POSTGRES_DB"]).ShouldBe("postgres-db");

    await Task.CompletedTask;
  }

  public static Task Publish_Should_WireMicrosoft365FromTheClientIdParameter()
  {
    if (!Workloads().Any(workloadYamlMappingNode => Component(workloadYamlMappingNode) == WebServerComponent))
    {
      return Task.CompletedTask;
    }

    string templates = string.Join(
      '\n',
      Directory.EnumerateFiles(Path.Combine(OutputDirectory, "templates"), "*.yaml", SearchOption.AllDirectories)
        .Select(File.ReadAllText));
    int at = templates.IndexOf("Authentication__Entra__ClientId", StringComparison.Ordinal);
    at.ShouldBeGreaterThan(-1);
    string window = templates.Substring(at, Math.Min(400, templates.Length - at));
    window.ShouldContain(".Values");
    templates.ShouldNotContain("SignInOptions__");
    return Task.CompletedTask;
  }

  public static async Task RunMode_Should_CarryNoKubernetesWiring()
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(["--Publish:Target=kubernetes"]);

    appHostDistributedApplicationTestingBuilder.Resources.ShouldNotContain(resource => resource is IComputeEnvironmentResource && resource.Name == "k8s");
    string[] kubernetesParameters =
      ["k8s-namespace", "helm-release-name", "helm-chart-version", "ingress-class", "registry-endpoint", "registry-repository", "postgres-storage-capacity"];
    appHostDistributedApplicationTestingBuilder.Resources.OfType<ParameterResource>().Select(parameterResource => parameterResource.Name)
      .ShouldNotContain(name => kubernetesParameters.Contains(name));
  }

  public static async Task Publish_Should_RejectAnUnknownTarget()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () =>
    {
      await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
        await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
          ["--operation", "publish", "--Publish:Target=swarm"],
          (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");
    });
    invalidOperationException.Message.ShouldContain("Publish:Target");
  }
}
