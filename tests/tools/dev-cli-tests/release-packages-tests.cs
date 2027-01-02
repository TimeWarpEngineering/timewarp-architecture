#region Purpose
// Guards the template repository's release packages: the expected packages
// (source/ plus the template pack) must share the one source/Directory.Build.props version, which master runs
// publish Packages-* and how (pack-only, carry forward), which runs pack and verify the set (a pull
// request that changes it, task 618), and the workflow.yml shape that promotes them.
#endregion

namespace ReleasePackages_;

internal partial class CandidateProjectPaths_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CandidateProjectPaths_Given_>();

  public static Task SourceAndTemplate_Should_BeCandidatesWithoutBuildOutput()
  {
    string root = Directory.CreateTempSubdirectory("release-packages-").FullName;
    try
    {
      string library = Touch(root, "source/libraries/a/a.csproj");
      Touch(root, "source/libraries/a/obj/staged.csproj");
      Touch(root, "source/libraries/a/bin/release/copy.csproj");
      string template = Touch(root, ReleasePackages.TemplateProjectRelativePath);
      Touch(root, "timewarp-templates/source/other/other.csproj");

      ReleasePackages.CandidateProjectPaths(root).ShouldBe([library, template], ignoreOrder: true);
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static async Task Repository_Should_PackTheExpectedPackages()
  {
    string root = Repository.Root();
    string version = SourceVersion(File.ReadAllText(Path.Combine(root, SourceBuildProps)));
    List<string> packageIds = [];
    await Parallel.ForEachAsync(ReleasePackages.CandidateProjectPaths(root), async (project, cancellationToken) =>
    {
      CommandOutput commandOutput = await DotNet.Builder()
        .WithArguments("msbuild", project, "-nologo", "-nodeReuse:false", "-getProperty:IsPackable,PackageId,PackageVersion")
        .WithNoValidation()
        .CaptureAsync(cancellationToken);
      commandOutput.ExitCode.ShouldBe(0, project);

      JsonElement properties = JsonElement.Parse(commandOutput.Stdout).GetProperty("Properties");
      if (properties.GetProperty("IsPackable").GetString() == "true")
      {
        properties.GetProperty("PackageVersion").GetString().ShouldBe(version, project);
        lock (packageIds) packageIds.Add(properties.GetProperty("PackageId").GetString().ShouldNotBeNull());
      }
    });

    packageIds.ShouldBe(
      [
        "TimeWarp.402",
        "TimeWarp.Architecture",
        "TimeWarp.Architecture.Analyzers",
        "TimeWarp.Architecture.Attributes",
        "TimeWarp.Architecture.Generators",
        "TimeWarp.Foundation.Application",
        "TimeWarp.Foundation.Contracts",
        "TimeWarp.Foundation.Domain",
        "TimeWarp.Foundation.Infrastructure",
        "TimeWarp.Foundation.Server",
        "TimeWarp.Identity",
        "TimeWarp.Mail",
        "TimeWarp.Mail.Inbound",
        "TimeWarp.Mail.Inbound.Resend",
        "TimeWarp.Mail.Resend",
        "TimeWarp.Mail.Smtp",
        "TimeWarp.Modules",
      ],
      ignoreOrder: true);
  }

  public static async Task SourceVersionEdit_Should_MoveTheTemplateVersion()
  {
    string repository = Repository.Root();
    string root = Directory.CreateTempSubdirectory("release-packages-version-").FullName;
    try
    {
      string sourceProps = File.ReadAllText(Path.Combine(repository, SourceBuildProps));
      string bumped = sourceProps.Replace($">{SourceVersion(sourceProps)}<", ">9.8.7-beta.618<", StringComparison.Ordinal);
      Write(root, SourceBuildProps, bumped);
      Write(root, TemplateBuildProps, File.ReadAllText(Path.Combine(repository, TemplateBuildProps)));
      Write(root, SourceVersionProps, File.ReadAllText(Path.Combine(repository, SourceVersionProps)));
      string template = Write(root, ReleasePackages.TemplateProjectRelativePath, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>");

      CommandOutput commandOutput = await DotNet.Builder()
        .WithArguments("msbuild", template, "-nologo", "-nodeReuse:false", "-getProperty:PackageVersion")
        .WithNoValidation()
        .CaptureAsync();

      commandOutput.ExitCode.ShouldBe(0, commandOutput.Stdout + commandOutput.Stderr);
      commandOutput.Stdout.Trim().ShouldBe("9.8.7-beta.618");
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }
  }

  public static Task TemplateProps_Should_DeclareNoVersionOfItsOwn()
  {
    string templateProps = File.ReadAllText(Path.Combine(Repository.Root(), TemplateBuildProps));

    VersionLiteral().IsMatch(templateProps).ShouldBeFalse();
    templateProps.ShouldContain("../msbuild/timewarp-source-version.props");
    return Task.CompletedTask;
  }

  private const string SourceBuildProps = "source/Directory.Build.props";
  private const string TemplateBuildProps = "timewarp-templates/Directory.Build.props";
  private const string SourceVersionProps = "msbuild/timewarp-source-version.props";

  private static string SourceVersion(string props)
  {
    MatchCollection matchCollection = VersionLiteral().Matches(props);
    matchCollection.Count.ShouldBe(1, SourceBuildProps);
    return matchCollection[0].Groups[1].Value;
  }

  [GeneratedRegex(@"<Version>\s*(\d[^<]*?)\s*</Version>")]
  private static partial Regex VersionLiteral();

  private static string Write(string root, string relativePath, string content)
  {
    string path = Path.GetFullPath(Path.Combine(root, relativePath));
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content);
    return path;
  }

  private static string Touch(string root, string relativePath)
  {
    string path = Path.GetFullPath(Path.Combine(root, relativePath));
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, "<Project />");
    return path;
  }
}

internal class MasterPackages_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MasterPackages_Given_>();

  public static Task MasterPushAndDispatch_Should_StagePackages()
  {
    ReleasePackages.StagesPackages("push", "refs/heads/master").ShouldBeTrue();
    ReleasePackages.StagesPackages("workflow_dispatch", "refs/heads/master").ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task PullRequestsReleasesAndOtherBranches_Should_NotStagePackages()
  {
    ReleasePackages.StagesPackages("pull_request", "refs/pull/12/merge").ShouldBeFalse();
    ReleasePackages.StagesPackages("pull_request", "refs/heads/master").ShouldBeFalse();
    ReleasePackages.StagesPackages("push", "refs/heads/feature/x").ShouldBeFalse();
    ReleasePackages.StagesPackages("release", "refs/tags/v2.0.0").ShouldBeFalse();
    ReleasePackages.StagesPackages("schedule", "refs/heads/master").ShouldBeFalse();
    ReleasePackages.StagesPackages(null, null).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task MasterWithCiOff_Should_RunPackOnly()
  {
    ReleasePackages.OutputLines(stages: true, ciRuns: false, carryRun: null, packageSetChanged: false).ShouldBe(["packages=true", "pack=true", "carry_run=", "pack_check=true"]);
    ReleasePackages.OutputLines(stages: true, ciRuns: false, carryRun: 42, packageSetChanged: false).ShouldBe(["packages=true", "pack=true", "carry_run=42", "pack_check=true"]);
    return Task.CompletedTask;
  }

  public static Task MasterWithCiOn_Should_PackInCiGroup()
  {
    ReleasePackages.OutputLines(stages: true, ciRuns: true, carryRun: 42, packageSetChanged: false).ShouldBe(["packages=true", "pack=false", "carry_run=", "pack_check=true"]);
    return Task.CompletedTask;
  }

  public static Task PullRequest_Should_StageNothing()
  {
    ReleasePackages.OutputLines(stages: false, ciRuns: false, carryRun: 42, packageSetChanged: false).ShouldBe(["packages=false", "pack=false", "carry_run=", "pack_check=false"]);
    return Task.CompletedTask;
  }

  public static Task PullRequestThatChangesThePackageSet_Should_PackAndVerifyWithoutStaging()
  {
    ReleasePackages.OutputLines(stages: false, ciRuns: true, carryRun: 42, packageSetChanged: true).ShouldBe(["packages=false", "pack=false", "carry_run=", "pack_check=true"]);
    return Task.CompletedTask;
  }

  public static Task SplitVersionPullRequest_Should_RunThePackageSetCheck()
  {
    string[] changed = ["source/Directory.Build.props", "kanban/in-progress/618-task/work.md"];
    bool packageSetChanged = WorkflowPathClasses.ChecksPackageSet(changed);
    CiLegs ciLegs = WorkflowPathClasses.ClassifyCiLegs(changed, pullRequest: true, paths => paths.Any(path => !path.StartsWith("kanban/", StringComparison.Ordinal)));

    packageSetChanged.ShouldBeTrue();
    ciLegs.Publish.ShouldBeTrue();
    ReleasePackages.OutputLines(ReleasePackages.StagesPackages("pull_request", "refs/pull/1/merge"), ciRuns: true, carryRun: null, packageSetChanged)
      .ShouldContain("pack_check=true");
    return Task.CompletedTask;
  }

  public static Task CarryRun_Should_BeTheNewestLiveNonPullRequestRun()
  {
    CarryCandidate[] candidates =
    [
      new(900, "pull_request", true),
      new(800, "push", true),
      new(850, "push", false),
      new(700, "workflow_dispatch", true),
      new(950, "push", true),
    ];

    ReleasePackages.SelectCarryRun(candidates, currentRunId: 950).ShouldBe(800);
    ReleasePackages.SelectCarryRun([new(900, "pull_request", true)], currentRunId: 1).ShouldBeNull();
    ReleasePackages.SelectCarryRun([], currentRunId: 1).ShouldBeNull();
    return Task.CompletedTask;
  }
}

internal class Workflow_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Workflow_Given_>();

  private const string WorkflowPath = ".github/workflows/workflow.yml";

  public static Task Workflow_Should_HaveThePromotionJobsAndInputs()
  {
    List<string> errors = [];
    HashSet<string> keys = AppCiWorkflowShape.ParseKeyPaths(Workflow(), errors);

    errors.ShouldBeEmpty();
    keys.ShouldContain("jobs/pack-only");
    keys.ShouldContain("jobs/release/permissions/actions");
    keys.ShouldContain("jobs/ci/permissions/actions");
    keys.ShouldContain("on/workflow_dispatch/inputs/confirm");
    keys.ShouldContain("jobs/classify/outputs/packages");
    keys.ShouldContain("jobs/classify/outputs/carry_run");
    keys.ShouldContain("jobs/classify/outputs/pack_check");
    return Task.CompletedTask;
  }

  public static Task ReleaseJob_Should_PromoteWithoutBuildingOrUploading()
  {
    string release = Job("release");

    release.ShouldContain("fetch-depth: 0");
    release.ShouldContain("actions: read");
    release.ShouldContain("GH_TOKEN: ${{ github.token }}");
    release.ShouldContain("inputs.confirm != 'release'");
    release.ShouldContain("workflow --mode release --api-key");
    release.ShouldContain("aspire-cli: 'true'");
    release.ShouldNotContain("upload-artifact");
    return Task.CompletedTask;
  }

  public static Task PackagesArtifact_Should_BeUploadedOnlyByCiOnMaster()
  {
    string workflow = Workflow();
    Occurrences(workflow, "name: Packages-").ShouldBe(1);

    string ci = Job("ci");
    ci.ShouldContain("name: Packages-${{ github.run_number }}");
    ci.ShouldContain("if: success() && needs.classify.outputs.packages == 'true'");
    ci.ShouldContain("retention-days: 3");
    ci.ShouldContain("$keep = 2");
    ci.ShouldContain("select(.name == \"staged-packages\")");
    ci.ShouldContain("needs: [classify, ci-group, pack-only]");
    return Task.CompletedTask;
  }

  public static Task StagedPackages_Should_ComeFromPublishOrPackOnly()
  {
    Job("ci-group").ShouldContain("if: success() && matrix.name == 'publish' && needs.classify.outputs.packages == 'true'");
    Job("ci-group").ShouldContain("needs.classify.outputs.pack_check == 'true' && ' --pack'");
    Job("ci-group").ShouldNotContain("needs.classify.outputs.packages == 'true' && ' --pack'");

    string packOnly = Job("pack-only");
    packOnly.ShouldContain("needs.classify.outputs.pack == 'true'");
    packOnly.ShouldContain("--phase pack --carry-run");
    packOnly.ShouldContain("name: staged-packages");
    Occurrences(Workflow(), "name: staged-packages").ShouldBe(3);
    Occurrences(Job("ci"), "name: staged-packages").ShouldBe(1);
    return Task.CompletedTask;
  }

  public static Task PackOnly_Should_WriteNoGreenKeyMarker()
  {
    string greenKey = Job("green-key");
    greenKey.ShouldContain("needs: [classify, ci-group, skill-lint, template-smoke]");
    greenKey.ShouldNotContain("pack-only");
    Job("pack-only").ShouldNotContain("green-key-v1");
    return Task.CompletedTask;
  }

  private static string Workflow() => File.ReadAllText(Path.Combine(Repository.Root(), WorkflowPath));

  private static string Job(string name)
  {
    string[] lines = Workflow().Split('\n');
    int jobs = Array.IndexOf(lines, "jobs:");
    int from = Array.IndexOf(lines, $"  {name}:", jobs + 1);
    from.ShouldBeGreaterThan(jobs, name);

    int to = from + 1;
    while (to < lines.Length && !IsJobKey(lines[to])) to++;
    return string.Join('\n', lines[from..to]);
  }

  private static bool IsJobKey(string line) =>
    line.Length > 3 && line.StartsWith("  ", StringComparison.Ordinal) && line[2] != ' ' && line[2] != '#' && line[^1] == ':';

  private static int Occurrences(string text, string value) =>
    (text.Length - text.Replace(value, "", StringComparison.Ordinal).Length) / value.Length;
}

internal static class Repository
{
  internal static string Root()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !Path.Exists(Path.Combine(directoryInfo.FullName, ".git")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo.ShouldNotBeNull().FullName;
  }
}
