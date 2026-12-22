#region Purpose
// Argument builders, parsers and refusals for the kubernetes target's helm, kubectl, kind and
// registry probes, and the precedence of the cluster refusals.
#endregion

#region Design
// Kubernetes preflight requires the context's API to answer, and for a kind context (kind-<cluster>) that the
// kind cluster exists and the registry at registry-endpoint answers its /v2/ API (an HTTP probe, so still no
// container CLI). The target needs Helm 4.2+ (Aspire's helm upgrade --install).
//
// Which cluster checks run and which refusals reach the report (CollectClusterProblems,
// CollectKubernetesProblems) is decided here, so it is tested; the process half only gathers probe
// results. CollectClusterProblems reports a missing kind cluster instead of an unreachable API,
// because the missing cluster is the root cause. Every probe has a timeout (ProbeTimeout): an exec credential plugin waiting for an
// interactive login or a wedged Docker daemon is reported as timed out, not waited on.
//
// The process half (services/aspire-deploy-preflight.cs) runs the probes with these argument builders and hands
// the results back.
#endregion

namespace DevCli.Services;

internal static class AspireDeployCluster
{
  internal static readonly Version MinimumHelmVersion = new(4, 2);
  internal const string KindContextPrefix = "kind-";
  internal const string ReachabilityTimeout = "5s";

  internal static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);

  internal static string FirstLine(string text, string fallback) =>
    text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? fallback;

  internal static string ProbeTimedOutMessage(string executable, IReadOnlyList<string> arguments) =>
    $"`{executable} {string.Join(' ', arguments)}` timed out after {ProbeTimeout.TotalSeconds:0}s (an exec credential plugin waiting for "
    + "an interactive login, or a wedged Docker daemon?). Make it answer from this shell, then re-run.";

  internal static string[] BuildHelmVersionArguments() => ["version", "--short"];

  internal static string[] BuildKubectlContextArguments() => ["config", "current-context"];

  internal static string[] BuildKubectlReachabilityArguments(string context) =>
    ["--context", context, "get", "--raw", "/version", $"--request-timeout={ReachabilityTimeout}"];

  internal static string? ValidateKubectlReachable(bool probeSucceeded, string context, string error)
  {
    if (probeSucceeded)
    {
      return null;
    }

    string reason = FirstLine(error, "no response");
    return $"The kubectl context {context} does not answer (`kubectl --context {context} get --raw /version` failed: {reason}). "
      + "Start or recreate the cluster, or switch context with `kubectl config use-context <name>`.";
  }

  internal static string? KindClusterName(string context) =>
    context.StartsWith(KindContextPrefix, StringComparison.Ordinal) && context.Length > KindContextPrefix.Length
      ? context[KindContextPrefix.Length..]
      : null;

  internal static string[] BuildKindClustersArguments() => ["get", "clusters"];

  internal static string? ValidateKindCluster(bool probeSucceeded, string output, string cluster)
  {
    if (!probeSucceeded)
    {
      return $"The kubectl context {KindContextPrefix}{cluster} is a kind context, but kind is not on PATH or `kind get clusters` failed. Install kind, or switch context.";
    }

    bool exists = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Any(line => string.Equals(line, cluster, StringComparison.Ordinal));
    return exists
      ? null
      : $"The kind cluster '{cluster}' (context {KindContextPrefix}{cluster}) does not exist — `kind get clusters` does not list it. "
        + $"Create it (see Local Kubernetes with kind in the tw-deploy skill), or delete the stale context: kubectl config delete-context {KindContextPrefix}{cluster}";
  }

  internal static Uri? BuildRegistryProbeUri(string endpoint)
  {
    string trimmed = endpoint.Trim().TrimEnd('/');
    string withScheme = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : $"http://{trimmed}";
    return Uri.TryCreate(withScheme, UriKind.Absolute, out Uri? rootUri) && rootUri.Scheme is "http" or "https"
      ? new Uri(rootUri, "/v2/")
      : null;
  }

  internal static string? ValidateRegistry(bool answered, string endpoint, string appHostProject, string? failure = null) =>
    answered
      ? null
      : $"The container registry at {endpoint} ({AspireDeployParameters.RegistryEndpointParameter}) does not answer{(string.IsNullOrWhiteSpace(failure) ? "" : $" ({failure.Trim()})")}. "
        + "For kind, start the local registry container (kind-registry in the tw-deploy skill's kind recipe), or point the parameter at a running registry: "
        + $"dotnet user-secrets set '{AspireDeployParameters.ParameterConfigurationKey(AspireDeployParameters.RegistryEndpointParameter)}' '<host:port>' --project '{appHostProject}'";

  internal static string? RegistryToProbe(string context, DeployParameterResolution deployParameterResolution, bool deploying) =>
    deploying && KindClusterName(context) is not null
      ? deployParameterResolution.Resolved.FirstOrDefault(resolvedDeployParameter => resolvedDeployParameter.Name == AspireDeployParameters.RegistryEndpointParameter)?.Value
      : null;

  internal static string[] CollectClusterProblems(ClusterProbeResults clusterProbeResults, string appHostProject)
  {
    string? kindCluster = KindClusterName(clusterProbeResults.Context);
    string? kindError = kindCluster is null ? null : clusterProbeResults.KindTimedOut
      ? ProbeTimedOutMessage("kind", BuildKindClustersArguments())
      : ValidateKindCluster(clusterProbeResults.KindProbeSucceeded, clusterProbeResults.KindOutput, kindCluster);
    string? clusterError = kindError ?? ValidateKubectlReachable(clusterProbeResults.Reachable, clusterProbeResults.Context, clusterProbeResults.ReachabilityError);
    string? registryError = kindCluster is not null && clusterProbeResults.RegistryEndpoint is not null
      ? ValidateRegistry(clusterProbeResults.RegistryAnswered, clusterProbeResults.RegistryEndpoint, appHostProject, clusterProbeResults.RegistryFailure)
      : null;
    return [.. new[] { clusterError, registryError }.OfType<string>()];
  }

  internal static string[] CollectKubernetesProblems(
    IReadOnlyList<string> parameterProblems, string? helmError, string? contextError, string? context, IReadOnlyList<string> clusterProblems) =>
  [
    .. parameterProblems,
    .. helmError is null ? (string[])[] : [helmError],
    .. context is null ? [contextError ?? NoKubectlContextMessage] : clusterProblems,
  ];

  internal static Version? ParseHelmVersion(string versionOutput)
  {
    string text = versionOutput.Trim().TrimStart('v', 'V');
    int end = text.IndexOfAny(['+', '-', ' ', '\n', '\r']);
    string core = end < 0 ? text : text[..end];
    return Version.TryParse(core, out Version? version) ? version : null;
  }

  internal static string? ValidateHelm(bool probeSucceeded, string versionOutput)
  {
    if (!probeSucceeded)
    {
      return $"helm was not found on PATH or `helm version` failed. The kubernetes target needs Helm {MinimumHelmVersion} or later on PATH.";
    }

    Version? version = ParseHelmVersion(versionOutput);
    if (version is null)
    {
      return $"Could not determine the Helm version from `helm version --short` output '{versionOutput.Trim()}'. "
        + $"The kubernetes target needs Helm {MinimumHelmVersion} or later.";
    }

    return version < MinimumHelmVersion
      ? $"The kubernetes target needs Helm {MinimumHelmVersion} or later (installed: {version})."
      : null;
  }

  internal static string? ParseKubectlContext(bool probeSucceeded, string output)
  {
    string context = output.Trim();
    return probeSucceeded && context.Length > 0 && !context.Contains('\n', StringComparison.Ordinal) ? context : null;
  }

  internal const string NoKubectlContextMessage =
    "No current kubectl context (kubectl is not on PATH or `kubectl config current-context` failed). Point kubectl at the target "
    + "cluster first, e.g. `kubectl config use-context <name>` (a local kind cluster is just a context).";
}
