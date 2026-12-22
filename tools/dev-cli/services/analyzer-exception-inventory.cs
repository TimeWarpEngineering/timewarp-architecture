#region Purpose
// Fails when a shipped analyzer suppression has no inventory record, or a record no longer matches a suppression.
#endregion

#region Design
// A record line starts with analyzer-exception and names the diagnostic, class, scope, owner, task, recheck, and justification.
// Props, targets, csproj, and editorconfig hold the records whose owner is that file.
// Globs and single C# or Razor files live only in msbuild/analyzer-exception-inventory.txt.
// dev build runs the scan before MSBuild, in every app. Evaluate is pure so tests pass synthetic files.
// The task-folder check and the stale check for a glob owner run only in the template repository.
// A generated app checks the task id's shape and marks only an exact owner stale.
// A baseline pair counts only when that file was scanned. Other baseline paths are counted and do not fail.
// Obligations are those pairs union the parsed directives.
// A record is stale only when its owner matches a scanned file and none of those files still suppress that id.
// The directive parser and the comment blanker are partials. A quoted prefix is this file's search key, not a record.
#endregion

namespace DevCli.Services;

internal static partial class AnalyzerExceptionInventory
{
  internal const string RecordPrefix = "analyzer-exception:";
  internal const string InventoryRelativePath = "msbuild/analyzer-exception-inventory.txt";

  private const string DeliberatePolicy = "deliberate-policy";
  private const string ToolchainWorkaround = "toolchain-workaround";
  private const string CleanupDebt = "cleanup-debt";
  private const string UnknownClass = "unknown";

#if templateRepository
  private const bool RunsInTemplateRepository = true;
#else
  private const bool RunsInTemplateRepository = false;
#endif

  private static readonly string[] Classes = [DeliberatePolicy, ToolchainWorkaround, CleanupDebt, UnknownClass];

  private static readonly string[] BaselineCandidates =
  [
    ".tools/timewarp/ganda/audit/suppression-baseline.json",
    ".tools/ganda/audit/suppression-baseline.json",
    ".timewarp/suppression-baseline.json",
  ];

  private static readonly HashSet<string> SkippedSegments = new(StringComparer.Ordinal)
  {
    "bin", "obj", "artifacts", ".git", "kanban", "documentation", "goldens", "evals", "skills",
    "timewarp-templates", ".github",
  };

  internal readonly record struct TextFile(string RelativePath, string Text);

  internal sealed record Problem(string Code, string Message);

  internal sealed record Review(
    IReadOnlyList<Problem> Problems,
    int ObligationCount,
    int RuleCount,
    int OutsideBaselineCount);

  private sealed record Rule(
    string SourcePath,
    int Line,
    string Id,
    string Class,
    string Scope,
    string Owner,
    string Task,
    string Recheck,
    string Justification);

  internal static async Task<bool> ReportAsync(
    string repoRoot,
    Action<string> info,
    Action<string> error,
    CancellationToken cancellationToken)
  {
    Review review = await ReviewTreeAsync(repoRoot, cancellationToken);
    if (review.Problems.Count == 0)
    {
      info($"Analyzer exception inventory passed ({review.ObligationCount} obligations, {review.RuleCount} rules, {review.OutsideBaselineCount} baseline entries outside the scan).");
      return true;
    }

    error($"Analyzer exception inventory failed ({review.Problems.Count}):");
    foreach (Problem problem in review.Problems)
    {
      error(problem.Message);
    }

    Environment.ExitCode = 1;
    return false;
  }

  internal static async Task<Review> ReviewTreeAsync(string repoRoot, CancellationToken cancellationToken)
  {
    List<TextFile> files = await ReadTreeAsync(repoRoot, cancellationToken);
    (Dictionary<string, IReadOnlyDictionary<string, int>> baseline, string? baselineError) = ReadBaseline(repoRoot);
    IReadOnlySet<string>? knownTaskReadOnlySet = RunsInTemplateRepository ? ReadKnownTaskIds(repoRoot) : null;
    Review review = Evaluate(files, baseline, knownTaskReadOnlySet, RunsInTemplateRepository);
    if (baselineError is null)
    {
      return review;
    }

    List<Problem> problems = [new Problem("baseline", baselineError), .. review.Problems];
    return new Review(problems, review.ObligationCount, review.RuleCount, review.OutsideBaselineCount);
  }

  internal static Review Evaluate(
    IReadOnlyList<TextFile> files,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>>? baseline,
    IReadOnlySet<string>? knownTaskReadOnlySet,
    bool templateRepository = true)
  {
    List<Problem> problems = [];
    HashSet<(string Path, string Id)> directives = [];
    HashSet<string> presentPaths = new(StringComparer.Ordinal);
    foreach (TextFile textFile in files)
    {
      presentPaths.Add(textFile.RelativePath.Replace('\\', '/'));
      AddDirectives(textFile, directives);
    }

    HashSet<(string Path, string Id)> obligations = [.. directives];
    int outsideBaselineCount = 0;
    if (baseline is not null)
    {
      foreach ((string path, IReadOnlyDictionary<string, int> ids) in baseline)
      {
        string relativePath = path.Replace('\\', '/');
        foreach (string id in ids.Keys)
        {
          if (!IsScanned(relativePath) || !presentPaths.Contains(relativePath))
          {
            outsideBaselineCount++;
            continue;
          }

          string normalized = NormalizeId(id);
          if (IsDiagnosticId(normalized))
          {
            obligations.Add((relativePath, normalized));
          }
        }
      }
    }

    List<Rule> rules = [];
    foreach (TextFile textFile in files)
    {
      AddRules(textFile, rules, problems);
    }

    HashSet<string> taskIds = knownTaskReadOnlySet is null
      ? new HashSet<string>(StringComparer.Ordinal)
      : new HashSet<string>(knownTaskReadOnlySet, StringComparer.Ordinal);
    List<Rule> usable = [];
    foreach (Rule rule in rules)
    {
      if (Validate(rule, taskIds, templateRepository, problems))
      {
        usable.Add(rule);
      }
    }

    Dictionary<string, Regex> ownerRegexes = new(StringComparer.Ordinal);
    foreach ((string path, string id) in obligations.OrderBy(static pair => pair.Path, StringComparer.Ordinal).ThenBy(static pair => pair.Id, StringComparer.Ordinal))
    {
      if (!usable.Any(rule => rule.Id == id && OwnerMatches(rule.Owner, path, ownerRegexes)))
      {
        problems.Add(new Problem("unclassified", $"unclassified {path} {id}"));
      }
    }

    foreach (Rule rule in usable)
    {
      List<string> matched = [];
      foreach (TextFile textFile in files)
      {
        if (OwnerMatches(rule.Owner, textFile.RelativePath, ownerRegexes))
        {
          matched.Add(textFile.RelativePath);
        }
      }

      if (matched.Count == 0)
      {
        continue;
      }

      if (!templateRepository && rule.Owner.Contains('*', StringComparison.Ordinal))
      {
        continue;
      }

      if (!matched.Any(path => obligations.Contains((path, rule.Id))))
      {
        problems.Add(new Problem("stale", $"stale {rule.SourcePath}:{rule.Line} {rule.Id} owner {rule.Owner}"));
      }
    }

    problems.Sort(static (leftProblem, rightProblem) =>
    {
      int code = string.CompareOrdinal(leftProblem.Code, rightProblem.Code);
      return code != 0 ? code : string.CompareOrdinal(leftProblem.Message, rightProblem.Message);
    });

    return new Review(problems, obligations.Count, rules.Count, outsideBaselineCount);
  }

  internal static bool IsScanned(string relativePath)
  {
    string path = relativePath.Replace('\\', '/').TrimStart('/');
    if (path.Length == 0 || HasSkippedSegment(path))
    {
      return false;
    }

    if (path == InventoryRelativePath)
    {
      return true;
    }

    if (IsExcludedTree(path) || !HasScannedExtension(path))
    {
      return false;
    }

    return path is "Directory.Build.props" or "Directory.Build.targets" or ".editorconfig" or "tools/Directory.Build.props"
      || path.StartsWith("source/container-apps/", StringComparison.Ordinal)
      || path.StartsWith("tests/", StringComparison.Ordinal)
      || path.StartsWith("tools/dev-cli/", StringComparison.Ordinal);
  }

  internal static HashSet<string> ReadKnownTaskIds(string repoRoot)
  {
    HashSet<string> ids = new(StringComparer.Ordinal);
    string kanban = Path.Combine(repoRoot, "kanban");
    if (!Directory.Exists(kanban))
    {
      return ids;
    }

    foreach (string column in Directory.EnumerateDirectories(kanban))
    {
      foreach (string taskDirectory in Directory.EnumerateDirectories(column))
      {
        Match match = TaskFolderPattern().Match(Path.GetFileName(taskDirectory));
        if (match.Success)
        {
          ids.Add(match.Groups[1].Value);
        }
      }
    }

    return ids;
  }

  private static async Task<List<TextFile>> ReadTreeAsync(string repoRoot, CancellationToken cancellationToken)
  {
    HashSet<string> paths = new(StringComparer.Ordinal);
    CommandOutput commandOutput = await Shell.Builder("git")
      .WithArguments("ls-files", "-z")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken);

    if (commandOutput.ExitCode == 0)
    {
      foreach (string relativePath in commandOutput.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries))
      {
        string normalized = relativePath.Replace('\\', '/');
        if (IsScanned(normalized))
        {
          paths.Add(normalized);
        }
      }
    }
    else
    {
      Walk(repoRoot, repoRoot, paths);
    }

    if (File.Exists(Path.Combine(repoRoot, InventoryRelativePath)))
    {
      paths.Add(InventoryRelativePath);
    }

    List<TextFile> files = [];
    foreach (string relativePath in paths.OrderBy(static path => path, StringComparer.Ordinal))
    {
      string absolute = Path.Combine(repoRoot, relativePath);
      if (!File.Exists(absolute))
      {
        continue;
      }

      files.Add(new TextFile(relativePath, await File.ReadAllTextAsync(absolute, cancellationToken)));
    }

    return files;
  }

  private static void Walk(string repoRoot, string directory, HashSet<string> paths)
  {
    foreach (string subdirectory in Directory.EnumerateDirectories(directory))
    {
      string name = Path.GetFileName(subdirectory);
      if (SkippedSegments.Contains(name))
      {
        continue;
      }

      string relativeDirectory = Relative(repoRoot, subdirectory);
      if (IsExcludedTree(relativeDirectory))
      {
        continue;
      }

      Walk(repoRoot, subdirectory, paths);
    }

    foreach (string file in Directory.EnumerateFiles(directory))
    {
      string relativePath = Relative(repoRoot, file);
      if (IsScanned(relativePath))
      {
        paths.Add(relativePath);
      }
    }
  }

  private static (Dictionary<string, IReadOnlyDictionary<string, int>> Baseline, string? Error) ReadBaseline(string repoRoot)
  {
    foreach (string relative in BaselineCandidates)
    {
      string absolute = Path.Combine(repoRoot, relative);
      if (!File.Exists(absolute))
      {
        continue;
      }

      try
      {
        return (ParseBaseline(File.ReadAllText(absolute)), null);
      }
      catch (JsonException jsonException)
      {
        return ([], $"{relative} is not a suppression baseline ({jsonException.Message}).");
      }
    }

    return ([], null);
  }

  private static Dictionary<string, IReadOnlyDictionary<string, int>> ParseBaseline(string json)
  {
    Dictionary<string, IReadOnlyDictionary<string, int>> files = new(StringComparer.Ordinal);
    var baselineJsonNode = JsonNode.Parse(json);
    if (baselineJsonNode?["files"] is not JsonObject fileJsonObject)
    {
      return files;
    }

    foreach (KeyValuePair<string, JsonNode?> fileKeyValuePair in fileJsonObject)
    {
      if (fileKeyValuePair.Value is not JsonObject idJsonObject)
      {
        continue;
      }

      Dictionary<string, int> counts = new(StringComparer.Ordinal);
      foreach (KeyValuePair<string, JsonNode?> idKeyValuePair in idJsonObject)
      {
        counts[idKeyValuePair.Key] = idKeyValuePair.Value is JsonValue jsonValue && jsonValue.TryGetValue(out int count) ? count : 1;
      }

      files[fileKeyValuePair.Key.Replace('\\', '/')] = counts;
    }

    return files;
  }

  private static void AddRules(TextFile textFile, List<Rule> rules, List<Problem> problems)
  {
    int lineNumber = 0;
    foreach (string rawLine in textFile.Text.Split('\n'))
    {
      lineNumber++;
      string line = rawLine.TrimEnd('\r');
      int index = line.IndexOf(RecordPrefix, StringComparison.Ordinal);
      if (index < 0 || (index > 0 && line[index - 1] == '"'))
      {
        continue;
      }

      string payload = line[(index + RecordPrefix.Length)..].Trim();
      if (payload.EndsWith("-->", StringComparison.Ordinal))
      {
        payload = payload[..^3].Trim();
      }

      string[] parts = payload.Split(" | ", 7, StringSplitOptions.None);
      if (parts.Length != 7)
      {
        problems.Add(new Problem("malformed", $"malformed {textFile.RelativePath}:{lineNumber} expected 7 fields"));
        continue;
      }

      rules.Add(new Rule(
        textFile.RelativePath,
        lineNumber,
        NormalizeId(parts[0].Trim()),
        parts[1].Trim(),
        parts[2].Trim(),
        parts[3].Trim().Replace('\\', '/'),
        parts[4].Trim(),
        parts[5].Trim(),
        parts[6].Trim()));
    }
  }

  private static bool Validate(Rule rule, HashSet<string> knownTaskIds, bool templateRepository, List<Problem> problems)
  {
    bool usable = true;
    if (!Classes.Contains(rule.Class, StringComparer.Ordinal))
    {
      problems.Add(new Problem("class", $"class {rule.SourcePath}:{rule.Line} {rule.Class}"));
      usable = false;
    }

    if (!IsDiagnosticId(rule.Id))
    {
      problems.Add(new Problem("malformed", $"malformed {rule.SourcePath}:{rule.Line} id {rule.Id}"));
      usable = false;
    }

    if (rule.Scope.Length == 0)
    {
      problems.Add(new Problem("malformed", $"malformed {rule.SourcePath}:{rule.Line} empty scope"));
      usable = false;
    }

    if (IsPolicyFile(rule.SourcePath))
    {
      if (!string.Equals(rule.Owner, rule.SourcePath, StringComparison.Ordinal))
      {
        problems.Add(new Problem("owner", $"owner {rule.SourcePath}:{rule.Line} must be {rule.SourcePath}"));
        usable = false;
      }
    }
    else if (!string.Equals(rule.SourcePath, InventoryRelativePath, StringComparison.Ordinal))
    {
      problems.Add(new Problem("misplaced", $"misplaced {rule.SourcePath}:{rule.Line}"));
      usable = false;
    }
    else if (IsPolicyFile(rule.Owner) && !rule.Owner.Contains('*', StringComparison.Ordinal))
    {
      problems.Add(new Problem("misplaced", $"misplaced {rule.SourcePath}:{rule.Line} policy record belongs in {rule.Owner}"));
      usable = false;
    }

    if (rule.Justification.Length < 8)
    {
      problems.Add(new Problem("justification", $"justification {rule.SourcePath}:{rule.Line}"));
      usable = false;
    }

    if (rule.Class == DeliberatePolicy)
    {
      if (rule.Task != "-" || rule.Recheck != "-")
      {
        problems.Add(new Problem("deliberate", $"deliberate {rule.SourcePath}:{rule.Line} task and recheck must be -"));
        usable = false;
      }
    }
    else if (Classes.Contains(rule.Class, StringComparer.Ordinal))
    {
      if (!TaskIdPattern().IsMatch(rule.Task))
      {
        problems.Add(new Problem("task", $"task {rule.SourcePath}:{rule.Line} {rule.Task}"));
        usable = false;
      }
      else if (templateRepository && knownTaskIds.Count > 0 && !knownTaskIds.Contains(rule.Task))
      {
        problems.Add(new Problem("task", $"task {rule.SourcePath}:{rule.Line} {rule.Task} has no kanban directory"));
        usable = false;
      }

      if (rule.Recheck.Length < 12)
      {
        problems.Add(new Problem("recheck", $"recheck {rule.SourcePath}:{rule.Line}"));
        usable = false;
      }
    }

    return usable;
  }
}
