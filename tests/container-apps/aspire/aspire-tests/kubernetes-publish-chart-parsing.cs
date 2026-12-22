#region Purpose
// KubernetesPublish_Given_ helpers: the in-proc publish and the Helm chart reading (YAML documents,
// values.yaml resolution, env entries, ConfigMap/Secret data, workloads) the facts read. Design: kubernetes-publish-tests.cs.
#endregion

namespace Aspire.Tests;

internal partial class KubernetesPublish_Given_
{
  private static async Task PublishInProcAsync(string outputDirectory)
  {
    await using IDistributedApplicationTestingBuilder appHostDistributedApplicationTestingBuilder =
      await DistributedApplicationTestingBuilder.CreateAsync<Projects.aspire_app_host>(
        ["--operation", "publish", "--step", "publish-k8s", "--output-path", outputDirectory, "--Publish:Target=kubernetes", SigNozUrlArgument, SecondaryOtlpEndpointArgument],
        (_, hostApplicationBuilderSettings) => hostApplicationBuilderSettings.EnvironmentName = "Production");

    await using DistributedApplication distributedApplication = await appHostDistributedApplicationTestingBuilder.BuildAsync();
    await distributedApplication.RunAsync();
  }

  private static List<YamlMappingNode> LoadDocuments(string path)
  {
    var yamlStream = new YamlStream();
    string text = TplQuotedExpression().Replace(File.ReadAllText(path), "\"$1\"");
    yamlStream.Load(new StringReader(UnquotedTemplateExpression().Replace(text, "0")));
    return [.. yamlStream.Documents.Select(yamlDocument => yamlDocument.RootNode).OfType<YamlMappingNode>()];
  }

  private static IEnumerable<(string Owner, string Key, string Value)> EnvironmentEntries()
  {
    foreach (YamlMappingNode manifestYamlMappingNode in Manifests)
    {
      string kind = Scalar(manifestYamlMappingNode, "kind") ?? "";
      string owner = $"{kind}/{Name(manifestYamlMappingNode)}";
      if (kind is "ConfigMap" or "Secret")
      {
        foreach (string section in new[] { "data", "stringData" })
        {
          if (manifestYamlMappingNode.Children.TryGetValue(new YamlScalarNode(section), out YamlNode? dataYamlNode))
          {
            foreach ((YamlNode keyYamlNode, YamlNode valueYamlNode) in ((YamlMappingNode)dataYamlNode).Children)
            {
              yield return (owner, ((YamlScalarNode)keyYamlNode).Value!, Resolve(((YamlScalarNode)valueYamlNode).Value ?? ""));
            }
          }
        }
      }
    }

    foreach (YamlMappingNode workloadYamlMappingNode in Workloads())
    {
      foreach (YamlMappingNode containerYamlMappingNode in Containers(workloadYamlMappingNode))
      {
        foreach (YamlMappingNode variableYamlMappingNode in Items(containerYamlMappingNode, "env"))
        {
          yield return ($"{Scalar(workloadYamlMappingNode, "kind")}/{Name(workloadYamlMappingNode)}", Scalar(variableYamlMappingNode, "name") ?? "", Resolve(Scalar(variableYamlMappingNode, "value") ?? ""));
        }
      }
    }
  }

  private static bool IsSecretShaped(string key, string value) =>
    key.Contains("PASSWORD", StringComparison.OrdinalIgnoreCase)
    || key.Contains("SECRET", StringComparison.OrdinalIgnoreCase)
    || key.StartsWith("ConnectionStrings", StringComparison.OrdinalIgnoreCase)
    || key.EndsWith("_URI", StringComparison.OrdinalIgnoreCase)
    || value.Contains("Password=", StringComparison.OrdinalIgnoreCase)
    || UriCredential().IsMatch(value);

  private static Dictionary<string, string> ConfigData(string component) => Data("ConfigMap", component, "data");

  private static Dictionary<string, string> SecretData(string component) => Data("Secret", component, "stringData");

  private static Dictionary<string, string> Data(string kind, string component, string section) =>
    Mapping(OfKind(kind).Single(manifestYamlMappingNode => Component(manifestYamlMappingNode) == component), section).Children
      .ToDictionary(keyValuePair => ((YamlScalarNode)keyValuePair.Key).Value!, keyValuePair => ((YamlScalarNode)keyValuePair.Value).Value ?? "");

  private static string Resolve(string value)
  {
    Match match = ValuesReference().Match(value);
    if (!match.Success)
    {
      return value;
    }

    YamlNode yamlNode = ValuesYamlMappingNode;
    foreach (string segment in match.Groups[1].Value.Split('.'))
    {
      if (yamlNode is not YamlMappingNode yamlMappingNode || !yamlMappingNode.Children.TryGetValue(new YamlScalarNode(segment), out YamlNode? childYamlNode))
      {
        return value;
      }

      yamlNode = childYamlNode;
    }

    return yamlNode is YamlScalarNode yamlScalarNode ? yamlScalarNode.Value ?? "" : value;
  }

  private static IEnumerable<(string Path, string Value)> Leaves(YamlMappingNode? yamlMappingNode, string path)
  {
    if (yamlMappingNode is null)
    {
      yield break;
    }

    foreach ((YamlNode keyYamlNode, YamlNode valueYamlNode) in yamlMappingNode.Children)
    {
      string childPath = $"{path}.{((YamlScalarNode)keyYamlNode).Value}";
      if (valueYamlNode is YamlMappingNode mappingYamlMappingNode)
      {
        foreach ((string Path, string Value) leaf in Leaves(mappingYamlMappingNode, childPath))
        {
          yield return leaf;
        }
      }
      else if (valueYamlNode is YamlScalarNode yamlScalarNode)
      {
        yield return (childPath, yamlScalarNode.Value ?? "");
      }
    }
  }

  private static IEnumerable<string> BackendServices(YamlMappingNode ingressYamlMappingNode)
  {
    YamlMappingNode specYamlMappingNode = Mapping(ingressYamlMappingNode, "spec");
    if (specYamlMappingNode.Children.TryGetValue(new YamlScalarNode("defaultBackend"), out YamlNode? defaultBackendYamlNode))
    {
      yield return Scalar(Mapping((YamlMappingNode)defaultBackendYamlNode, "service"), "name")!;
    }

    foreach (YamlMappingNode ruleYamlMappingNode in Items(specYamlMappingNode, "rules"))
    {
      if (ruleYamlMappingNode.Children.TryGetValue(new YamlScalarNode("http"), out YamlNode? httpYamlNode))
      {
        foreach (YamlMappingNode pathYamlMappingNode in Items((YamlMappingNode)httpYamlNode, "paths"))
        {
          yield return Scalar(Mapping(Mapping(pathYamlMappingNode, "backend"), "service"), "name")!;
        }
      }
    }
  }

  private static List<YamlMappingNode> OfKind(string kind) =>
    [.. Manifests.Where(manifestYamlMappingNode => Scalar(manifestYamlMappingNode, "kind") == kind)];

  private static List<YamlMappingNode> Workloads() =>
    [.. Manifests.Where(manifestYamlMappingNode => Scalar(manifestYamlMappingNode, "kind") is "Deployment" or "StatefulSet" or "DaemonSet" or "Job" or "CronJob" or "Pod")];

  private static IEnumerable<YamlMappingNode> Containers(YamlMappingNode workloadYamlMappingNode)
  {
    YamlMappingNode specYamlMappingNode = Mapping(workloadYamlMappingNode, "spec");
    YamlMappingNode podSpecYamlMappingNode = Scalar(workloadYamlMappingNode, "kind") == "Pod" ? specYamlMappingNode : Mapping(Mapping(specYamlMappingNode, "template"), "spec");
    return Items(podSpecYamlMappingNode, "containers").Concat(Items(podSpecYamlMappingNode, "initContainers"));
  }

  private static string Name(YamlMappingNode manifestYamlMappingNode) => Scalar(Mapping(manifestYamlMappingNode, "metadata"), "name") ?? "";

  private static string? Component(YamlMappingNode manifestYamlMappingNode) =>
    Mapping(manifestYamlMappingNode, "metadata").Children.TryGetValue(new YamlScalarNode("labels"), out YamlNode? labelsYamlNode)
      ? Scalar((YamlMappingNode)labelsYamlNode, "app.kubernetes.io/component")
      : null;

  private static YamlMappingNode Mapping(YamlMappingNode yamlMappingNode, string key) =>
    (YamlMappingNode)yamlMappingNode.Children[new YamlScalarNode(key)];

  private static YamlMappingNode? OptionalMapping(YamlMappingNode yamlMappingNode, string key) =>
    yamlMappingNode.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? valueYamlNode) ? valueYamlNode as YamlMappingNode : null;

  private static IEnumerable<YamlMappingNode> Items(YamlMappingNode yamlMappingNode, string key) =>
    yamlMappingNode.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? valueYamlNode)
      ? ((YamlSequenceNode)valueYamlNode).Children.Cast<YamlMappingNode>()
      : [];

  private static string? Scalar(YamlMappingNode yamlMappingNode, string key) =>
    yamlMappingNode.Children.TryGetValue(new YamlScalarNode(key), out YamlNode? valueYamlNode) ? ((YamlScalarNode)valueYamlNode).Value : null;

  [GeneratedRegex(@"\{\{-?\s*tpl\s+""((?:[^""\\]|\\.)*)""\s+\.\s*\|\s*quote\s*-?\}\}")]
  private static partial Regex TplQuotedExpression();

  [GeneratedRegex(@"(?<=(:|-)[ \t]+)\{\{[^}]*\}\}(?=[ \t]*$)", RegexOptions.Multiline)]
  private static partial Regex UnquotedTemplateExpression();

  [GeneratedRegex(@"^\{\{\s*\.Values\.([A-Za-z0-9_.\-]+)\s*\}\}$")]
  private static partial Regex ValuesReference();

  [GeneratedRegex(@"://[^/:@\s]+:(?!\{\{)[^@\s]+@")]
  private static partial Regex UriCredential();
}
