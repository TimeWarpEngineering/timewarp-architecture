#region Purpose
// The Compose half of `dev open` / `dev deploy migrate`: the published `.env`, the running Compose
// projects, and the `compose exec` arguments.
#endregion

#region Design
// Compose project: `aspire deploy` chooses the Compose project name itself (the published
// docker-compose.yaml has no `name:`), so the verb never guesses it. It asks the runtime —
// `<runtime> compose ls --format json`, the running projects — and uses `--project-name` when the
// operator passes one; otherwise the one project whose compose file lives in this checkout, else the
// only running project; anything else is a refusal listing the candidates. The project's own compose
// file(s) from `compose ls` are passed with --file so exec resolves the postgres service.
#endregion

namespace DevCli.Services;

internal static class DeployCompose
{
  internal static string? ParseEnvValue(string envText, string name)
  {
    foreach (string raw in envText.Split('\n'))
    {
      string line = raw.Trim();
      if (line.StartsWith('#', StringComparison.Ordinal))
      {
        continue;
      }

      int separator = line.IndexOf('=', StringComparison.Ordinal);
      if (separator > 0 && line[..separator].Trim() == name)
      {
        string value = line[(separator + 1)..].Trim().Trim('"', '\'');
        return value.Length > 0 ? value : null;
      }
    }

    return null;
  }

  internal static (string? Port, string? Source) ChooseComposePort(string? option, string? envValue, ResolvedDeployParameter? resolvedDeployParameter) =>
    !string.IsNullOrWhiteSpace(option) ? (option.Trim(), "--port")
    : envValue is not null ? (envValue, $"{DeployOperate.IngressPortVariable} in the published .env")
    : resolvedDeployParameter is not null ? (resolvedDeployParameter.Value, $"{DeployOperate.IngressPortParameter} from the {resolvedDeployParameter.Source}")
    : (null, null);

  internal static string[] BuildComposeListArguments() => ["compose", "ls", "--format", "json"];

  internal static ComposeProject[] ParseComposeProjects(string json)
  {
    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      if (jsonDocument.RootElement.ValueKind != JsonValueKind.Array)
      {
        return [];
      }

      return
      [
        .. jsonDocument.RootElement.EnumerateArray()
          .Where(entry => entry.ValueKind == JsonValueKind.Object)
          .Select(entry => new ComposeProject(
            Text(entry, "Name"),
            Text(entry, "Status"),
            [.. Text(entry, "ConfigFiles").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]))
          .Where(composeProject => composeProject.Name.Length > 0),
      ];
    }
    catch (JsonException)
    {
      return [];
    }

    static string Text(JsonElement entry, string name) =>
      entry.EnumerateObject().FirstOrDefault(jsonProperty => string.Equals(jsonProperty.Name, name, StringComparison.OrdinalIgnoreCase)).Value is
      { ValueKind: JsonValueKind.String } value
        ? value.GetString() ?? ""
        : "";
  }

  internal static ComposeProjectChoice ChooseComposeProject(IReadOnlyList<ComposeProject> projects, string? requested, string repoRoot, string runtime)
  {
    if (!string.IsNullOrWhiteSpace(requested))
    {
      ComposeProject? namedComposeProject = projects.FirstOrDefault(composeProject => string.Equals(composeProject.Name, requested.Trim(), StringComparison.Ordinal));
      return namedComposeProject is not null
        ? new ComposeProjectChoice(namedComposeProject, null)
        : new ComposeProjectChoice(null, $"No running Compose project named '{requested.Trim()}'. {ComposeCandidates(projects, runtime)}");
    }

    string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(repoRoot)) + Path.DirectorySeparatorChar;
    ComposeProject[] inCheckout =
    [
      .. projects.Where(composeProject => composeProject.ConfigFiles.Any(file => Path.GetFullPath(file).StartsWith(root, StringComparison.Ordinal))),
    ];
    if (inCheckout.Length == 1)
    {
      return new ComposeProjectChoice(inCheckout[0], null);
    }

    if (inCheckout.Length == 0 && projects.Count == 1)
    {
      return new ComposeProjectChoice(projects[0], null);
    }

    return projects.Count == 0
      ? new ComposeProjectChoice(null, $"No Compose project is running (`{runtime} compose ls` lists none). Deploy first: dev deploy --target compose")
      : new ComposeProjectChoice(null, $"Several Compose projects are running; name the deployment: dev deploy migrate --target compose --project-name <name>. {ComposeCandidates(projects, runtime)}");
  }

  private static string ComposeCandidates(IReadOnlyList<ComposeProject> projects, string runtime) =>
    projects.Count == 0
      ? $"`{runtime} compose ls` lists no running project."
      : $"Running (`{runtime} compose ls`): {string.Join(", ", projects.Select(composeProject => composeProject.Name))}.";

  internal static string[] BuildComposeMigrateArguments(ComposeProject composeProject, string psqlCommand) =>
  [
    "compose", "--project-name", composeProject.Name,
    .. composeProject.ConfigFiles.SelectMany(file => (string[])["--file", file]),
    "exec", "-T", DeployOperate.PostgresResourceName, "sh", "-c", psqlCommand,
  ];
}
