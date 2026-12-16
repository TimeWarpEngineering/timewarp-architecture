#region Purpose
// Pins the generated-solution-file check: the app's kebab name plus .slnx, and the dev CLI names it.
#endregion

#region Design
// The cases build a small tree in a temp folder. A clean tree has the renamed solution and dev CLI
// sources that name it, including a CI workflow that globs *.slnx and an Aspire config with no
// solution literal. A tree that still has the template solution name, or a dev CLI or skill that
// still names it, fails. The template's own kebab name is not a failure.
#endregion

namespace TemplateSmokeSolutionFile_;

internal class SolutionFileProblems_Given_
{
  private const string KebabName = "contoso-shop";
  private const string SolutionFile = "contoso-shop.slnx";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SolutionFileProblems_Given_>();

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task RenamedSolutionAndDevCli_Should_Pass() =>
    InTempTree(root =>
    {
      WriteApp(root, SolutionFile, SolutionFile);
      File.WriteAllText(Path.Combine(root, "aspire.config.json"), """{ "appHost": { "path": "app.csproj" } }""");
      Directory.CreateDirectory(Path.Combine(root, ".github", "workflows"));
      File.WriteAllText(Path.Combine(root, ".github", "workflows", "workflow.yml"), "paths:\n  - '*.slnx'\n");
      Directory.CreateDirectory(Path.Combine(root, "skills", "tw-dev-cli"));
      File.WriteAllText(Path.Combine(root, "skills", "tw-dev-cli", "SKILL.md"), "Prefer the .slnx solution.");
      TemplateSmokeSolutionFile.Problems(root, KebabName).ShouldBeEmpty();
    });

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task TemplateSolutionStillPresent_Should_Fail() =>
    InTempTree(root =>
    {
      WriteApp(root, TemplateSmokeSolutionFile.TemplateSolutionFile, SolutionFile);
      TemplateSmokeSolutionFile.Problems(root, KebabName)
        .ShouldContain($"generated app still has {TemplateSmokeSolutionFile.TemplateSolutionFile}");
    });

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task DevCliStillNamesTemplateSolution_Should_Fail() =>
    InTempTree(root =>
    {
      WriteApp(root, SolutionFile, TemplateSmokeSolutionFile.TemplateSolutionFile);
      TemplateSmokeSolutionFile.Problems(root, KebabName)
        .ShouldContain("tools/dev-cli/endpoints/build-command.cs still names timewarp-architecture.slnx");
    });

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task SkillStillNamesTemplateSolution_Should_Fail() =>
    InTempTree(root =>
    {
      WriteApp(root, SolutionFile, SolutionFile);
      Directory.CreateDirectory(Path.Combine(root, "skills", "tw-dev-cli"));
      File.WriteAllText(
        Path.Combine(root, "skills", "tw-dev-cli", "SKILL.md"),
        "Build timewarp-architecture.slnx.");
      TemplateSmokeSolutionFile.Problems(root, KebabName)
        .ShouldContain("skills/tw-dev-cli/SKILL.md still names timewarp-architecture.slnx");
    });

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task MissingSolution_Should_Fail() =>
    InTempTree(root =>
    {
      WriteApp(root, "other.slnx", SolutionFile);
      TemplateSmokeSolutionFile.Problems(root, KebabName)
        .ShouldContain($"generated app is missing {SolutionFile}");
    });

  [Proves(typeof(TemplateSmokeSolutionFile), nameof(TemplateSmokeSolutionFile.Problems))]
  public static Task TemplateKebabName_Should_Pass() =>
    InTempTree(root =>
    {
      WriteApp(root, TemplateSmokeSolutionFile.TemplateSolutionFile, TemplateSmokeSolutionFile.TemplateSolutionFile);
      TemplateSmokeSolutionFile.Problems(root, "timewarp-architecture").ShouldBeEmpty();
    });

  private static void WriteApp(string root, string solutionFileName, string namedInDevCli)
  {
    File.WriteAllText(Path.Combine(root, solutionFileName), "<Solution />\n");
    WriteDevCli(root, "build-command.cs", namedInDevCli);
    WriteDevCli(root, "test-command.cs", namedInDevCli);
  }

  private static void WriteDevCli(string root, string fileName, string solutionFileName)
  {
    string directory = Path.Combine(root, "tools", "dev-cli", "endpoints");
    Directory.CreateDirectory(directory);
    File.WriteAllText(
      Path.Combine(directory, fileName),
      $"string solutionFile = Path.Combine(RepoRoot, \"{solutionFileName}\");\n");
  }

  private static Task InTempTree(Action<string> body)
  {
    DirectoryInfo rootDirectoryInfo = Directory.CreateTempSubdirectory("solution-file-");
    try
    {
      body(rootDirectoryInfo.FullName);
    }
    finally
    {
      rootDirectoryInfo.Delete(recursive: true);
    }

    return Task.CompletedTask;
  }
}
