#region Purpose
// Guards `dev workflow --phase classify`: which changed paths turn on skill lint, template smoke, and
// the ci (publish) package-set check (task 618),
// how a push event's before/after SHAs are read, how a known or unknown diff becomes the ci,
// skill, and template outputs, and which ci-group legs run (with the ci green-key marker gate).
#endregion

#region Design
// RepoBuildConfig_Should_SkipSkillPathsAndBuildTheSetupAction: The build rule is PullRequestBuildClassifier.RequiresBuild (TimeWarp.Nuru.DevCli content, not compiled into this project). This repo's half of that rule is .tools/timewarp/dev-cli/dev.jsonc: the skill paths on.push.paths starts a run for must be non-build there, and the CI setup action must build.
// Builds: A build rule like PullRequestBuildClassifier's: documentation/ and kanban/ do not build.
// SkillsOnlyDiff_Should_RunFastOnly: ci is off for this diff because of the build rule; the legs say what ci-group would run.
#endregion

namespace WorkflowPathClasses_;

internal class IsSkillPath_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IsSkillPath_Given_>();

  public static Task SkillAndCiPaths_Should_RunSkillLint()
  {
    string[] paths =
    [
      "skills/tw-deploy/SKILL.md",
      "skills/tw-deploy/references/azure-container-apps.md",
      "source/foo/SKILL.md",
      "skills/tw-blazor/evals/eval.yaml",
      ".vally.yaml",
      "evals/readme.md",
      ".github/workflows/workflow.yml",
      ".github/actions/setup-ci/action.yml",
      "tools/dev-cli/services/skill-spec-lint.cs",
      "tools/dev-cli/endpoints/lint-skills-command.cs",
      "tools/dev-cli/vally-cli.version",
      "tools/dev-cli/services/client-name-scan.cs",
      "tools/dev-cli/dev.cs",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsSkillPath(path).ShouldBeTrue(path);
    }

    return Task.CompletedTask;
  }

  public static Task ProductAndKanbanPaths_Should_NotRunSkillLint()
  {
    string[] paths =
    [
      "source/container-apps/web/projects/web-spa/program.cs",
      KanbanPrefix + "to-do/503-task/task.md",
      "Directory.Packages.props",
      "tools/agent-identity-cli/program.cs",
      "documentation/developer/guides/release.md",
      "tools/dev-cli/services/release-packages.cs",
      "tools/dev-cli/endpoints/workflow-template-release.cs",
      "tools/dev-cli/endpoints/publish-all-command.cs",
      "tests/tools/dev-cli-tests/release-packages-tests.cs",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsSkillPath(path).ShouldBeFalse(path);
    }

    return Task.CompletedTask;
  }
}

internal class IsTemplatePath_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IsTemplatePath_Given_>();

  public static Task TemplateContentAndCiPaths_Should_RunTemplateSmoke()
  {
    string[] paths =
    [
      "source/container-apps/web/projects/web-spa/program.cs",
      "tests/common/timewarp-testing/in-proc-test-ports.cs",
      "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj",
      ".template.config/template.json",
      "msbuild/timewarp-platform-packages.props",
      "Directory.Build.props",
      "Directory.Packages.props",
      "timewarp-architecture.slnx",
      ".tools/timewarp/dev-cli/dev.jsonc",
      ".timewarp/dev.jsonc",
      ".envrc",
      "./tools/dev-cli/endpoints/template-smoke-command.cs",
      "tools/dev-cli/services/release-packages.cs",
      ".github/workflows/workflow.yml",
      ".github/actions/setup-ci/action.yml",
      ".github/app-workflows/workflow.yml",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsTemplatePath(path).ShouldBeTrue(path);
    }

    return Task.CompletedTask;
  }

  public static Task SkillKanbanAndGoldenPaths_Should_NotRunTemplateSmoke()
  {
    string[] paths =
    [
      "skills/tw-deploy/SKILL.md",
      KanbanPrefix + "to-do/503-task/task.md",
      "goldens/ingress/WebServerApiRoutePrefixes.g.cs",
      "tools/agent-identity-cli/program.cs",
      "documentation/Directory.Build.props",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsTemplatePath(path).ShouldBeFalse(path);
    }

    return Task.CompletedTask;
  }
}

internal class TryReadPushShas_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryReadPushShas_Given_>();

  private const string Before = "0123456789abcdef0123456789abcdef01234567";
  private const string After = "89abcdef0123456789abcdef0123456789abcdef";

  public static Task PushEvent_Should_ReadBeforeAndAfter()
  {
    string json = $$"""{ "before": "{{Before}}", "after": "{{After}}", "ref": "refs/heads/master" }""";
    WorkflowPathClasses.TryReadPushShas(json, out string before, out string after).ShouldBeTrue();
    before.ShouldBe(Before);
    after.ShouldBe(After);
    return Task.CompletedTask;
  }

  public static Task NewBranch_Should_HaveNoBase()
  {
    string json = $$"""{ "before": "{{new string('0', 40)}}", "after": "{{After}}" }""";
    WorkflowPathClasses.TryReadPushShas(json, out _, out _).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task MissingOrInvalid_Should_HaveNoBase()
  {
    WorkflowPathClasses.TryReadPushShas(null, out _, out _).ShouldBeFalse();
    WorkflowPathClasses.TryReadPushShas("not json", out _, out _).ShouldBeFalse();
    WorkflowPathClasses.TryReadPushShas($$"""{ "after": "{{After}}" }""", out _, out _).ShouldBeFalse();
    WorkflowPathClasses.TryReadPushShas($$"""{ "before": "zz-not-a-sha", "after": "{{After}}" }""", out _, out _)
      .ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class Classify_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Classify_Given_>();

  private static readonly string[] SkillOnlyPush =
  [
    "skills/tw-deploy/SKILL.md",
    "skills/tw-blazor/evals/eval.yaml",
    "evals/readme.md",
    ".vally.yaml",
  ];

  public static Task UnknownDiff_Should_RunEveryJob()
  {
    WorkflowJobs workflowJobs = WorkflowPathClasses.Classify(
      null,
      _ => throw new InvalidOperationException("An unknown diff must not reach the build rule."));

    workflowJobs.ShouldBe(new WorkflowJobs(Ci: true, Skill: true, Template: true));
    return Task.CompletedTask;
  }

  public static Task SkillOnlyDiff_Should_TakeCiFromTheBuildRule()
  {
    IReadOnlyList<string>? ruleInput = null;
    WorkflowJobs workflowJobs = WorkflowPathClasses.Classify(
      SkillOnlyPush,
      paths =>
      {
        ruleInput = paths;
        return false;
      });

    ruleInput.ShouldBe(SkillOnlyPush);
    workflowJobs.ShouldBe(new WorkflowJobs(Ci: false, Skill: true, Template: false));
    return Task.CompletedTask;
  }

  public static Task EditorConfigOnlyDiff_Should_RunTemplateSmoke()
  {
    WorkflowPathClasses.Classify([".editorconfig"], _ => true).Template.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task BuildDiff_Should_RunCiAndTemplateSmoke()
  {
    string[] changed = ["source/container-apps/web/projects/web-spa/program.cs", "timewarp-architecture.slnx"];
    WorkflowJobs workflowJobs = WorkflowPathClasses.Classify(changed, _ => true);

    workflowJobs.ShouldBe(new WorkflowJobs(Ci: true, Skill: false, Template: true));
    return Task.CompletedTask;
  }

  public static Task RepoBuildConfig_Should_SkipSkillPathsAndBuildTheSetupAction()
  {
    string root = RepoRoot();
    string canonicalPath = Path.Combine(root, ".tools", "timewarp", "dev-cli", "dev.jsonc");
    string path = File.Exists(canonicalPath) ? canonicalPath : Path.Combine(root, ".timewarp", "dev.jsonc");
    using var jsonDocument = JsonDocument.Parse(
      File.ReadAllText(path),
      new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    JsonElement pullRequestBuild = jsonDocument.RootElement.GetProperty("pullRequestBuild");

    string[] nonBuild = Entries(pullRequestBuild, "nonBuildPaths");
    nonBuild.ShouldContain("skills/**");
    nonBuild.ShouldContain("evals/**");
    nonBuild.ShouldContain(".vally.yaml");

    string[] build = Entries(pullRequestBuild, "buildPaths");
    build.ShouldContain(".github/actions/**");
    build.ShouldContain("timewarp-templates/**");
    return Task.CompletedTask;
  }

  private static string[] Entries(JsonElement pullRequestBuild, string name) =>
    [.. pullRequestBuild.GetProperty(name).EnumerateArray().Select(entry => entry.GetString() ?? "")];

  internal static string RepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !Path.Exists(Path.Combine(directoryInfo.FullName, ".git")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo.ShouldNotBeNull().FullName;
  }
}

internal class IsPackageSetPath_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IsPackageSetPath_Given_>();

  public static Task VersionProjectTemplateRuleAndCiPaths_Should_CheckThePackageSet()
  {
    string[] paths =
    [
      "source/Directory.Build.props",
      "./source/Directory.Build.props",
      "Directory.Build.props",
      "source/libraries/foundation/Directory.Build.props",
      "source/libraries/foundation/timewarp-foundation-domain/timewarp-foundation-domain.csproj",
      "timewarp-templates/Directory.Build.props",
      "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj",
      "msbuild/timewarp-source-version.props",
      ".template.config/template.json",
      "tools/dev-cli/services/release-packages.cs",
      "tools/dev-cli/services/architecture-packable-project-service.cs",
      "tools/dev-cli/endpoints/workflow-template-packages.cs",
      ".github/workflows/workflow.yml",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsPackageSetPath(path).ShouldBeTrue(path);
    }

    return Task.CompletedTask;
  }

  public static Task OtherPaths_Should_NotCheckThePackageSet()
  {
    string[] paths =
    [
      "source/container-apps/web/projects/web-spa/program.cs",
      "tests/container-apps/web/web-integration-tests/web-integration-tests.csproj",
      "tests/Directory.Build.props",
      "tools/dev-cli/Directory.Build.props",
      "tools/dev-cli/endpoints/workflow-template-release.cs",
      "Directory.Packages.props",
      "msbuild/timewarp-platform-packages.props",
      "skills/tw-deploy/SKILL.md",
      KanbanPrefix + "in-progress/618-task/work.md",
    ];

    foreach (string path in paths)
    {
      WorkflowPathClasses.IsPackageSetPath(path).ShouldBeFalse(path);
    }

    return Task.CompletedTask;
  }

  public static Task UnknownOrPackageSetDiff_Should_CheckThePackageSet()
  {
    WorkflowPathClasses.ChecksPackageSet(null).ShouldBeTrue();
    WorkflowPathClasses.ChecksPackageSet([KanbanPrefix + "x.md", "source/Directory.Build.props"]).ShouldBeTrue();
    WorkflowPathClasses.ChecksPackageSet([KanbanPrefix + "x.md", "source/container-apps/web/projects/web-spa/program.cs"]).ShouldBeFalse();
    WorkflowPathClasses.ChecksPackageSet([]).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class ClassifyCiLegs_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ClassifyCiLegs_Given_>();

  private static readonly string[] Fast = ["fast"];
  private static readonly string[] Every = ["fast", "integration", "publish"];

  private static bool Builds(IReadOnlyList<string> paths) =>
    paths.Any(path => !path.StartsWith("documentation/", StringComparison.Ordinal) && !path.StartsWith(KanbanPrefix, StringComparison.Ordinal) && !path.StartsWith("skills/", StringComparison.Ordinal));

  private static CiLegs PullRequest(params string[] changed) => WorkflowPathClasses.ClassifyCiLegs(changed, pullRequest: true, Builds);

  public static Task DevCliReleaseAndWorkflowServiceDiff_Should_RunFastOnly()
  {
    CiLegs ciLegs = PullRequest(
      "tools/dev-cli/endpoints/workflow-template-release.cs",
      "tools/dev-cli/services/green-key.cs",
      "tests/tools/dev-cli-tests/release-packages-tests.cs",
      "documentation/developer/guides/release.md",
      KanbanPrefix + "in-progress/534-task/task.md");

    ciLegs.Names.ShouldBe(Fast);
    ciLegs.Full.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task PackageRuleDiff_Should_RunPublish()
  {
    string[] paths =
    [
      "tools/dev-cli/services/release-packages.cs",
      "tools/dev-cli/services/architecture-packable-project-service.cs",
      "tools/dev-cli/endpoints/workflow-template-packages.cs",
    ];

    foreach (string path in paths)
    {
      PullRequest(path, "tests/tools/dev-cli-tests/release-packages-tests.cs").ShouldBe(new CiLegs(Integration: false, Publish: true), path);
    }

    return Task.CompletedTask;
  }

  public static Task LintSkillsDiff_Should_RunFastOnly()
  {
    PullRequest("tools/dev-cli/endpoints/lint-skills-command.cs", "tools/dev-cli/vally-cli.version").Names.ShouldBe(Fast);
    return Task.CompletedTask;
  }

  public static Task PublishCommandDiff_Should_RunPublish()
  {
    PullRequest("tools/dev-cli/endpoints/publish-aca-command.cs").ShouldBe(new CiLegs(Integration: false, Publish: true));
    PullRequest("tools/dev-cli/services/aspire-publish-targets.cs").ShouldBe(new CiLegs(Integration: false, Publish: true));
    return Task.CompletedTask;
  }

  public static Task TestRunnerDiff_Should_RunIntegration()
  {
    PullRequest("tools/dev-cli/endpoints/test-command.cs").ShouldBe(new CiLegs(Integration: true, Publish: false));
    PullRequest("tools/dev-cli/services/test-groups.cs").ShouldBe(new CiLegs(Integration: true, Publish: false));
    PullRequest("./tools/dev-cli/services/dotnet-test-arguments.cs").ShouldBe(new CiLegs(Integration: true, Publish: false));
    return Task.CompletedTask;
  }

  public static Task DevCliHostDiff_Should_RunEveryLeg()
  {
    foreach (string path in (string[])["tools/dev-cli/dev.cs", "tools/dev-cli/Directory.Build.props", "tools/dev-cli/endpoints/workflow-command.cs"])
    {
      PullRequest(path).Names.ShouldBe(Every, path);
    }

    return Task.CompletedTask;
  }

  public static Task BuildPathOutsideDevCli_Should_RunEveryLeg()
  {
    string[] paths =
    [
      "source/container-apps/web/projects/web-spa/program.cs",
      "tests/container-apps/web/web-integration-tests/foo-tests.cs",
      "Directory.Packages.props",
      ".tools/timewarp/dev-cli/dev.jsonc",
      ".timewarp/dev.jsonc",
      ".github/workflows/workflow.yml",
      ".github/actions/setup-ci/action.yml",
    ];

    foreach (string path in paths)
    {
      PullRequest("tools/dev-cli/services/release-packages.cs", path).ShouldBe(CiLegs.AllCiLegs, path);
    }

    return Task.CompletedTask;
  }

  public static Task BuildRule_Should_SeeOnlyPathsOutsideTheFastOnlyRoots()
  {
    IReadOnlyList<string>? ruleInput = null;
    WorkflowPathClasses.ClassifyCiLegs(
      ["tools/dev-cli/services/green-key.cs", "tests/tools/dev-cli-tests/green-key-tests.cs", "documentation/x.md"],
      pullRequest: true,
      paths =>
      {
        ruleInput = paths;
        return false;
      });

    ruleInput.ShouldBe(["documentation/x.md"]);

    WorkflowPathClasses.ClassifyCiLegs(
      ["tools/dev-cli/services/green-key.cs"],
      pullRequest: true,
      _ => throw new InvalidOperationException("A dev-cli-only diff has nothing left for the build rule."))
      .Names.ShouldBe(Fast);
    return Task.CompletedTask;
  }

  public static Task SkillsOnlyDiff_Should_RunFastOnly()
  {
    PullRequest("skills/tw-deploy/SKILL.md").Names.ShouldBe(Fast);
    return Task.CompletedTask;
  }

  public static Task UnknownDiffOrPush_Should_RunEveryLeg()
  {
    WorkflowPathClasses.ClassifyCiLegs(null, pullRequest: true, _ => throw new InvalidOperationException("unknown diff"))
      .ShouldBe(CiLegs.AllCiLegs);
    WorkflowPathClasses.ClassifyCiLegs(["tools/dev-cli/services/release-packages.cs"], pullRequest: false, _ => throw new InvalidOperationException("push"))
      .ShouldBe(CiLegs.AllCiLegs);
    return Task.CompletedTask;
  }

  public static Task OutputLines_Should_WriteTheMatrixAndGateTheCiMarker()
  {
    CiLegs.AllCiLegs.OutputLines(ci: true).ShouldBe(["ci_legs=[\"fast\",\"integration\",\"publish\"]", "ci_marker=true"]);
    CiLegs.AllCiLegs.OutputLines(ci: false).ShouldBe(["ci_legs=[\"fast\",\"integration\",\"publish\"]", "ci_marker=false"]);
    new CiLegs(Integration: false, Publish: false).OutputLines(ci: true).ShouldBe(["ci_legs=[\"fast\"]", "ci_marker=false"]);
    new CiLegs(Integration: true, Publish: false).OutputLines(ci: true).ShouldBe(["ci_legs=[\"fast\",\"integration\"]", "ci_marker=false"]);
    return Task.CompletedTask;
  }
}

internal class Workflow_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Workflow_Given_>();

  public static Task CiGroup_Should_TakeItsMatrixFromCiLegs()
  {
    string workflow = Workflow();

    workflow.ShouldContain("ci_legs: ${{ steps.classify.outputs.ci_legs || '[\"fast\",\"integration\",\"publish\"]' }}");
    workflow.ShouldContain("name: ${{ fromJSON(needs.classify.outputs.ci_legs) }}");
    workflow.ShouldContain("matrix.name != 'integration'");
    return Task.CompletedTask;
  }

  public static Task CiMarker_Should_NeedEveryLeg()
  {
    string workflow = Workflow();

    workflow.ShouldContain("ci_marker: ${{ steps.classify.outputs.ci_marker || 'false' }}");
    workflow.ShouldContain("if: needs.ci-group.result == 'success' && needs.classify.outputs.ci_marker == 'true'");
    return Task.CompletedTask;
  }

  private static string Workflow() => File.ReadAllText(Path.Combine(Classify_Given_.RepoRoot(), ".github/workflows/workflow.yml"));
}
