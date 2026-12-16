#region Purpose
// Template smoke: every generated app has its own UserSecretsId values, never the template's.
#endregion
#region Design
// Task 622. The `guids` list in .template.config/template.json holds the template's UserSecretsId
// values (web-server, aspire-app-host). dotnet new replaces each listed GUID with a new one per
// generation, in every file and every format, so AiChatDefaults.UserSecretsId,
// AiPreflight.UserSecretsId and the readme's --id lines follow the csproj. The template repository
// keeps its own ids, so the secret stores on developer machines keep working.
// TemplateGuids reads that list from template.json; no copy of it lives here.
// UnlistedTemplateIds is the check that the list and the template agree: every <UserSecretsId> in a
// template csproj must be listed, so a new project with user secrets cannot skip it.
// GeneratedIdProblems runs per generation: every generated <UserSecretsId> is a GUID and not a listed
// one, and no generated file holds a listed GUID (dashed or 32-digit form, any case).
// AssertRegenerated returns the generation's ids, and TemplateSmokeRunner fails when two generations
// share one.
// The file walk skips bin, obj, artifacts (template-smoke's own generated apps), .git and node_modules.
#endregion

namespace DevCli.Services;

internal sealed partial class TemplateSmokeUserSecretsIds
{
  private static readonly HashSet<string> SkippedDirectories =
    new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "artifacts", ".git", "node_modules" };

  private readonly ITerminal Terminal;
  private readonly string RepoRoot;

  public TemplateSmokeUserSecretsIds(ITerminal terminal, string repoRoot)
  {
    Terminal = terminal;
    RepoRoot = repoRoot;
  }

  [GeneratedRegex(@"<UserSecretsId>\s*([^<]*?)\s*</UserSecretsId>")]
  private static partial Regex UserSecretsIdElement();

  public static IReadOnlyList<string> TemplateGuids(string templateJsonText)
  {
    using var jsonDocument = JsonDocument.Parse(
      templateJsonText,
      new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    if (!jsonDocument.RootElement.TryGetProperty("guids", out JsonElement guids) || guids.ValueKind != JsonValueKind.Array)
      return [];

    return [.. guids.EnumerateArray().Where(element => element.ValueKind == JsonValueKind.String).Select(element => element.GetString()!)];
  }

  public static IReadOnlyList<(string RelativePath, string Id)> UserSecretsIds(string root)
  {
    List<(string RelativePath, string Id)> userSecretsIds = [];
    foreach (string path in EnumerateFiles(root).Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)))
    {
      foreach (Match match in UserSecretsIdElement().Matches(File.ReadAllText(path)))
        userSecretsIds.Add((RelativePath(root, path), match.Groups[1].Value));
    }

    return userSecretsIds;
  }

  public static IReadOnlyList<string> UnlistedTemplateIds(string templateRoot, IReadOnlyList<string> templateGuids) =>
    [.. UserSecretsIds(templateRoot)
      .Where(entry => !templateGuids.Contains(entry.Id, StringComparer.OrdinalIgnoreCase))
      .Select(entry => $"{entry.RelativePath}: {entry.Id}")];

  public static IReadOnlyList<string> GeneratedIdProblems(string outputDir, IReadOnlyList<string> templateGuids)
  {
    List<string> problems = [];
    IReadOnlyList<(string RelativePath, string Id)> userSecretsIds = UserSecretsIds(outputDir);
    if (userSecretsIds.Count == 0)
      problems.Add("no generated csproj has a <UserSecretsId>");

    foreach ((string relativePath, string id) in userSecretsIds)
    {
      if (!Guid.TryParse(id, out _))
        problems.Add($"{relativePath}: UserSecretsId '{id}' is not a GUID");
      else if (templateGuids.Contains(id, StringComparer.OrdinalIgnoreCase))
        problems.Add($"{relativePath}: UserSecretsId {id} is the template's");
    }

    string[] forms = [.. templateGuids.SelectMany(guid => new[] { guid, guid.Replace("-", "", StringComparison.Ordinal) })];
    foreach (string path in EnumerateFiles(outputDir))
    {
      string text = File.ReadAllText(path);
      foreach (string form in forms.Where(form => text.Contains(form, StringComparison.OrdinalIgnoreCase)))
        problems.Add($"{RelativePath(outputDir, path)} holds the template's GUID {form}");
    }

    return problems;
  }

  public bool AssertTemplateIdsListed()
  {
    if (ReadTemplateGuids() is not { } templateGuids)
      return false;

    IReadOnlyList<string> unlisted = UnlistedTemplateIds(RepoRoot, templateGuids);
    if (unlisted.Count == 0)
      return true;

    foreach (string entry in unlisted)
      Terminal.WriteErrorLine($"{entry} is not in .template.config/template.json guids, so every generated app would share it.".Red());

    return false;
  }

  public IReadOnlyList<string>? AssertRegenerated(string outputDir)
  {
    if (ReadTemplateGuids() is not { } templateGuids)
      return null;

    IReadOnlyList<string> problems = GeneratedIdProblems(outputDir, templateGuids);
    if (problems.Count > 0)
    {
      foreach (string problem in problems)
        Terminal.WriteErrorLine($"Generated app {problem} (template.json guids did not replace it).".Red());

      return null;
    }

    IReadOnlyList<string> ids = [.. UserSecretsIds(outputDir).Select(entry => entry.Id).Distinct(StringComparer.OrdinalIgnoreCase)];
    Terminal.WriteLine($"UserSecretsId values are the app's own: {string.Join(", ", ids)}.");
    return ids;
  }

  private IReadOnlyList<string>? ReadTemplateGuids()
  {
    string templateJson = Path.Combine(RepoRoot, ".template.config", "template.json");
    try
    {
      IReadOnlyList<string> templateGuids = TemplateGuids(File.ReadAllText(templateJson));
      if (templateGuids.Count > 0)
        return templateGuids;

      Terminal.WriteErrorLine(".template.config/template.json has no guids list (the template's UserSecretsId values).".Red());
      return null;
    }
    catch (Exception exception) when (exception is JsonException or IOException)
    {
      Terminal.WriteErrorLine($".template.config/template.json could not be read: {exception.Message}".Red());
      return null;
    }
  }

  private static string RelativePath(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

  private static IEnumerable<string> EnumerateFiles(string directory)
  {
    foreach (string path in Directory.EnumerateFiles(directory))
      yield return path;

    foreach (string child in Directory.EnumerateDirectories(directory))
    {
      if (SkippedDirectories.Contains(Path.GetFileName(child)))
        continue;

      foreach (string path in EnumerateFiles(child))
        yield return path;
    }
  }
}
