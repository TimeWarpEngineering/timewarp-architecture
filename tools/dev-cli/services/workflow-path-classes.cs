#region Purpose
// Which CI jobs a changed path turns on: skill lint, template smoke, and which ci-group legs run.
// `dev workflow --phase classify` writes the answers (with ci from PullRequestBuildClassifier) to
// GITHUB_OUTPUT.
#endregion

#region Design
// Pure string rules (no Amuru, no git), so dev-cli-tests Compile-include this file. Classify is
// the whole classify decision: an unknown diff (null) turns on every job; a known diff takes ci
// from the build rule the caller passes (PullRequestBuildClassifier.RequiresBuild with
// dev.jsonc pullRequestBuild, content of TimeWarp.Nuru.DevCli that dev-cli-tests do not
// compile) and skill and template from the rules below. Push and pull request use the same rule.
// CI roots (.github/workflows/, .github/actions/) turn on every job: they change how CI itself runs.
// Skill lint: SKILL.md or eval.yaml anywhere, .vally.yaml, evals/, skills/, and the dev CLI files
// `dev lint-skills` runs (SkillDevCliPaths: the verb, the vally pin, the spec lint, the client-name
// scan it runs first, and the CLI host files every verb compiles with). Any other tools/dev-cli/
// edit (release, pack, deploy, workflow services) does not lint skills (task 534).
// Template smoke: the template content roots (source/, tests/, timewarp-templates/,
// .template.config/, msbuild/), all of tools/dev-cli/ (generated apps ship the dev CLI), the root
// files the generated app inherits, including both DevCli config paths and .envrc (task
// 530), and the generated app's workflow under .github/app-workflows/ (task 531).
//
// ci-group legs (task 534). ClassifyCiLegs decides whether ci (integration) and ci (publish) run
// beside ci (fast), which always runs when ci is on. Only a pull request with a known diff narrows:
// a push (master merges stage Packages-* from ci (publish)), a dispatch, and an unknown diff run
// every leg. A pull request skips a leg when every changed path is either a non-build path (the
// caller's build rule, over the rest) or fast-only: tools/dev-cli/ and tests/tools/dev-cli-tests/,
// whose tests run in the fast group. A dev CLI file the leg itself runs turns it back on:
// IntegrationDevCliPaths (the test verb and its services) for integration, PublishDevCliPaths
// (publish verbs and Aspire publish targets) and the package-set paths (below) for publish,
// HostDevCliPaths (dev.cs, the props, the global usings, and workflow-command.cs, which runs both
// phases) for both. The lists name direct
// entry points, not every transitive helper; the master push after the merge runs every leg, so a
// missed helper fails there, not in production. A run that skipped a leg is not a full ci pass:
// its classify writes ci_marker=false, so workflow.yml's green-key job uploads no ci marker and the
// master push cannot skip ci-group on that key.
// Package set (task 618). IsPackageSetPath names the paths that can change which packages pack or
// at which version: Directory.Build.props/.targets at the root or under source/ (the version line
// and IsPackable defaults), a source/ *.csproj (IsPackable, PackageId), the template pack tree
// timewarp-templates/ and the template definition .template.config/, the version read
// msbuild/timewarp-source-version.props (task 621: the template package version), the package rule files
// (PackageRuleDevCliPaths: ReleasePackages, ArchitecturePackableProjectService,
// WorkflowTemplatePackages), and the CI roots. ChecksPackageSet over a pull request's diff (an
// unknown diff counts) makes ci (publish) pack and verify the packable set without uploading, and
// ClassifyCiLegs keeps the publish leg on for those paths, so a split version or a missing package
// fails the pull request, not the master push after it.
// A push event carries before/after SHAs; an all-zero before (a new branch) has no base, and the
// caller treats an unknown diff as "every job runs".
#endregion

namespace DevCli.Services;

internal static class WorkflowPathClasses
{
  internal static readonly string[] CiRoots = [".github/workflows/", ".github/actions/"];

  internal static readonly string[] CiLegNames = ["fast", "integration", "publish"];

  private const string DevCliRoot = "tools/dev-cli/";

  private static readonly string[] SkillRoots = ["evals/", "skills/"];

  private static readonly string[] HostDevCliPaths =
  [
    "tools/dev-cli/dev.cs",
    "tools/dev-cli/Directory.Build.props",
    "tools/dev-cli/global-usings.cs",
    "tools/dev-cli/endpoints/workflow-command.cs",
  ];

  private static readonly string[] SkillDevCliPaths =
  [
    "tools/dev-cli/vally-cli.version",
    "tools/dev-cli/endpoints/lint-skills",
    "tools/dev-cli/services/skill-spec-lint",
    "tools/dev-cli/endpoints/check-client-names",
    "tools/dev-cli/services/client-name-scan",
  ];

  private static readonly string[] IntegrationDevCliPaths =
  [
    "tools/dev-cli/endpoints/test-command",
    "tools/dev-cli/services/test-",
    "tools/dev-cli/services/dotnet-test-arguments",
    "tools/dev-cli/services/jaribu-aggregator-summary-gate",
  ];

  private static readonly string[] PublishDevCliPaths =
  [
    "tools/dev-cli/endpoints/publish-",
    "tools/dev-cli/services/publish-",
    "tools/dev-cli/services/aspire-publish",
  ];

  private static readonly string[] PackageRuleDevCliPaths =
  [
    "tools/dev-cli/services/release-packages.cs",
    "tools/dev-cli/services/architecture-packable-project-service.cs",
    "tools/dev-cli/endpoints/workflow-template-packages.cs",
  ];

  private static readonly string[] PackageSetRoots = ["timewarp-templates/", ".template.config/"];

  private static readonly string[] PackageSetFileNames = ["Directory.Build.props", "Directory.Build.targets"];

  private static readonly string[] PackageSetFiles = ["msbuild/timewarp-source-version.props"];

  private static readonly string[] FastOnlyRoots = [DevCliRoot, "tests/tools/dev-cli-tests/"];

  private static readonly string[] TemplateRoots =
    ["source/", "tests/", "timewarp-templates/", ".sync/", ".template.config/", "msbuild/", ".github/app-workflows/", DevCliRoot];

  private static readonly string[] TemplateRootFiles =
  [
    ".config/dotnet-tools.json",
    ".editorconfig",
    ".envrc",
    ".gitattributes",
    ".gitignore",
    ".tools/timewarp/dev-cli/dev.jsonc",
    ".timewarp/dev.jsonc",
    "aspire.config.json",
    "BannedSymbols.txt",
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "global.json",
    "sync.md",
    "timewarp-architecture.slnx",
    "tools/Directory.Build.props",
    "unlicense.md",
  ];

  internal static WorkflowJobs Classify(IReadOnlyList<string>? changed, Func<IReadOnlyList<string>, bool> requiresBuild)
  {
    ArgumentNullException.ThrowIfNull(requiresBuild);
    if (changed is null) return new WorkflowJobs(Ci: true, Skill: true, Template: true);

    return new WorkflowJobs(requiresBuild(changed), changed.Any(IsSkillPath), changed.Any(IsTemplatePath));
  }

  internal static bool IsSkillPath(string path)
  {
    path = Normalize(path);
    string name = path.Split('/')[^1];
    return name is "SKILL.md" or "eval.yaml"
      || path == ".vally.yaml"
      || StartsWithAny(path, SkillRoots)
      || StartsWithAny(path, CiRoots)
      || StartsWithAny(path, SkillDevCliPaths)
      || StartsWithAny(path, HostDevCliPaths);
  }

  internal static bool IsTemplatePath(string path)
  {
    path = Normalize(path);
    return StartsWithAny(path, TemplateRoots)
      || TemplateRootFiles.Contains(path, StringComparer.Ordinal)
      || StartsWithAny(path, CiRoots);
  }

  internal static bool IsPackageSetPath(string path)
  {
    path = Normalize(path);
    string name = path.Split('/')[^1];
    bool sourceOrRoot = path.StartsWith("source/", StringComparison.Ordinal) || !path.Contains('/', StringComparison.Ordinal);
    return (sourceOrRoot && PackageSetFileNames.Contains(name, StringComparer.Ordinal))
      || (path.StartsWith("source/", StringComparison.Ordinal) && name.EndsWith(".csproj", StringComparison.Ordinal))
      || StartsWithAny(path, PackageSetRoots)
      || PackageRuleDevCliPaths.Contains(path, StringComparer.Ordinal)
      || PackageSetFiles.Contains(path, StringComparer.Ordinal)
      || StartsWithAny(path, CiRoots);
  }

  internal static bool ChecksPackageSet(IReadOnlyList<string>? changed) =>
    changed?.Any(IsPackageSetPath) != false;

  internal static CiLegs ClassifyCiLegs(IReadOnlyList<string>? changed, bool pullRequest, Func<IReadOnlyList<string>, bool> requiresBuild)
  {
    ArgumentNullException.ThrowIfNull(requiresBuild);
    if (changed is null || !pullRequest) return CiLegs.AllCiLegs;

    string[] normalized = [.. changed.Select(Normalize)];
    string[] rest = [.. normalized.Where(path => !StartsWithAny(path, FastOnlyRoots))];
    bool full = rest.Length > 0 && requiresBuild(rest);
    bool host = normalized.Any(path => StartsWithAny(path, HostDevCliPaths));
    return new CiLegs(
      Integration: full || host || normalized.Any(path => StartsWithAny(path, IntegrationDevCliPaths)),
      Publish: full || host || normalized.Any(path => StartsWithAny(path, PublishDevCliPaths) || IsPackageSetPath(path)));
  }

  internal static bool TryReadPushShas(string? json, out string before, out string after)
  {
    before = "";
    after = "";
    if (string.IsNullOrWhiteSpace(json)) return false;

    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != JsonValueKind.Object
        || !TryReadSha(root, "before", out string baseSha)
        || !TryReadSha(root, "after", out string headSha)
        || baseSha.All(character => character == '0'))
      {
        return false;
      }

      before = baseSha;
      after = headSha;
      return true;
    }
    catch (JsonException)
    {
      return false;
    }
  }

  private static bool TryReadSha(JsonElement root, string name, out string sha)
  {
    sha = "";
    if (!root.TryGetProperty(name, out JsonElement element) || element.ValueKind != JsonValueKind.String)
    {
      return false;
    }

    string value = element.GetString() ?? "";
    if (value.Length is < 7 or > 64 || !value.All(char.IsAsciiHexDigit)) return false;

    sha = value;
    return true;
  }

  private static string Normalize(string path)
  {
    path = path.Replace('\\', '/').Trim();
    return path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path;
  }

  private static bool StartsWithAny(string path, string[] roots) =>
    roots.Any(root => path.StartsWith(root, StringComparison.Ordinal));
}

internal readonly record struct CiLegs(bool Integration, bool Publish)
{
  internal const string LegsOutputName = "ci_legs";

  internal const string MarkerOutputName = "ci_marker";

  internal static CiLegs AllCiLegs { get; } = new(Integration: true, Publish: true);

  internal bool Full => Integration && Publish;

  internal string[] Names
  {
    get
    {
      List<string> names = [WorkflowPathClasses.CiLegNames[0]];
      if (Integration) names.Add(WorkflowPathClasses.CiLegNames[1]);
      if (Publish) names.Add(WorkflowPathClasses.CiLegNames[2]);
      return [.. names];
    }
  }

  internal string[] OutputLines(bool ci) =>
    [$"{LegsOutputName}=[{string.Join(',', Names.Select(name => $"\"{name}\""))}]", $"{MarkerOutputName}={(ci && Full ? "true" : "false")}"];
}
