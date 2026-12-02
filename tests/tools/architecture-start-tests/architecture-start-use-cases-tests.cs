#region Purpose
// Proves the URL-to-app use case model, its traces, and that every branch has a sandbox scenario.
#endregion

namespace ArchitectureStartUseCases_;

public class Definition_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_>();

  [Proves(typeof(ArchitectureStartUseCases), nameof(ArchitectureStartUseCases.Definition))]
  public static Task Model_Should_PassDefinitionValidator()
  {
    UseCaseModelDefinition definition = ArchitectureStartUseCases.Definition();
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(definition);
    diagnostics.ShouldBeEmpty();
    definition.Diagnostics.ShouldBeEmpty();
    definition.Name.ShouldBe(ArchitectureStartUseCases.ModelName);
    definition.FindActor(ArchitectureStartUseCases.Human).ShouldNotBeNull();
    definition.FindActor(ArchitectureStartUseCases.ShellAgent).ShouldNotBeNull();
    definition.Subjects.ShouldHaveSingleItem().Name.ShouldBe(ArchitectureStartUseCases.SubjectName);
    return Task.CompletedTask;
  }

  public static Task Traces_Should_PlayIncludesAndConditionalExtends()
  {
    UseCaseModelDefinition definition = ArchitectureStartUseCases.Definition();
    string[] started = [ArchitectureStartUseCases.CreateApp];
    UseCaseTrace.Available(definition, ArchitectureStartUseCases.Human).ShouldBe(started);
    UseCaseTrace.Available(definition, ArchitectureStartUseCases.ShellAgent).ShouldBe(started);

    string[] included =
    [
      ArchitectureStartUseCases.CreateApp,
      "InstallTemplate",
      "GenerateApp",
      "InitGit",
      "InstallDevCli",
    ];
    UseCaseTrace.Play(definition, ArchitectureStartUseCases.CreateApp).ShouldBe(included);

    string[] everyExtension = [.. definition.Extends.Select(extend => extend.Extension)];
    string[] full = [.. included, .. everyExtension];
    UseCaseTrace.Play(definition, ArchitectureStartUseCases.CreateApp, everyExtension).ShouldBe(full);

    UseCaseTrace.Play(definition, ArchitectureStartUseCases.CreateApp, ["InstallSdk"])
      .ShouldBe([.. included, "InstallSdk"]);
    return Task.CompletedTask;
  }

  public static Task Extensions_Should_CoverTheStartPageBranches()
  {
    UseCaseModelDefinition definition = ArchitectureStartUseCases.Definition();
    UseCase create = definition.FindUseCase(ArchitectureStartUseCases.CreateApp).ShouldNotBeNull();
    string[] points = [.. create.ExtensionPoints.Select(point => point.Name)];
    points.ShouldBe(
    [
      "sdkMissing",
      "chooseFlags",
      "wireSkills",
      "rebrand",
      "removeDemos",
      "firstSlice",
      "verify",
    ]);

    string[] extended = [.. definition.Extends.Select(extend => extend.Extension)];
    extended.ShouldBe(
    [
      "InstallSdk",
      "ChooseFlags",
      "WireSkills",
      "RebrandApp",
      "RemoveDemoSlices",
      "AddFirstSlice",
      "VerifyApp",
    ]);
    definition.Extends.ShouldAllBe(extend =>
      extend.ExtendedCase == ArchitectureStartUseCases.CreateApp && extend.Condition != null);
    definition.Includes.Select(include => include.Addition).ShouldBe(
    [
      "InstallTemplate",
      "GenerateApp",
      "InitGit",
      "InstallDevCli",
    ]);
    return Task.CompletedTask;
  }
}

public class SkillMap_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SkillMap_Given_>();

  public static Task EveryUseCaseAndExtend_Should_NameASandboxScenario()
  {
    UseCaseModelDefinition definition = ArchitectureStartUseCases.Definition();
    string[] useCases = [.. definition.UseCases.Select(useCase => useCase.Name)];
    string[] mapped = [.. ArchitectureStartUseCases.Maps.Select(map => map.UseCase)];
    mapped.ShouldBe(useCases);

    string[] scenarios = [.. ArchitectureStartUseCases.Maps.Select(map => map.Scenario)];
    scenarios.Distinct(StringComparer.Ordinal).Count().ShouldBe(scenarios.Length);
    foreach (ArchitectureStartUseCases.SkillMap map in ArchitectureStartUseCases.Maps)
    {
      map.Scenario.ShouldNotBeNullOrWhiteSpace();
      map.Skills.ShouldNotBeEmpty();
    }

    foreach (Extend extend in definition.Extends)
    {
      ArchitectureStartUseCases.Maps.ShouldContain(map => map.UseCase == extend.Extension);
    }

    return Task.CompletedTask;
  }

  public static Task MappedSkills_Should_ExistUnderSkills()
  {
    string root = Repo.RepoRoot();
    foreach (string skill in ArchitectureStartUseCases.Maps.SelectMany(map => map.Skills).Distinct(StringComparer.Ordinal))
    {
      string path = Path.Combine(root, "skills", skill, "SKILL.md");
      File.Exists(path).ShouldBeTrue($"missing {path}");
    }

    return Task.CompletedTask;
  }
}

public class PeleDiagram_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PeleDiagram_Given_>();

  public static async Task Emit_Should_MatchTheCheckedInDiagram()
  {
    string emitted = ArchitectureStartUseCases.PeleDiagram.Replace("\r\n", "\n", StringComparison.Ordinal);
    emitted.ShouldStartWith("usecase-beta\n");
    emitted.ShouldContain(ArchitectureStartUseCases.CreateApp);
    emitted.ShouldContain("InstallSdk");
    emitted.ShouldContain("..> : include");
    emitted.ShouldContain("..> : extend");

    string path = Path.Combine(Repo.RepoRoot(), ArchitectureStartUseCases.DiagramRelativePath);
    string checkedIn = (await File.ReadAllTextAsync(path)).Replace("\r\n", "\n", StringComparison.Ordinal);
    checkedIn.ShouldBe(emitted);
  }
}

public class SdkProbe_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SdkProbe_Given_>();

  public static async Task Pin_Should_MatchGlobalJson()
  {
    string globalJson = await File.ReadAllTextAsync(Path.Combine(Repo.RepoRoot(), "global.json"));
    globalJson.ShouldContain($"\"version\": \"{ArchitectureStartUseCases.SdkVersion}\"");
    globalJson.ShouldContain("\"rollForward\": \"latestFeature\"");
  }

  public static Task MissingFeatureBand_Should_NeedDotnetup()
  {
    ArchitectureStartUseCases.SdkIsInstalled([]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled(["10.0.100 [/usr/share/dotnet/sdk]"]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled(["11.0.100 [/usr/share/dotnet/sdk]"]).ShouldBeTrue();
    ArchitectureStartUseCases.SdkIsInstalled(["11.0.200 [/usr/share/dotnet/sdk]"]).ShouldBeTrue();
    ArchitectureStartUseCases.SdkInstallCommand.ShouldBe($"dotnetup sdk install {ArchitectureStartUseCases.SdkVersion}");
    return Task.CompletedTask;
  }
}

file static class Repo
{
  public static string RepoRoot()
  {
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, "timewarp-architecture.slnx")))
    {
      root = Path.GetDirectoryName(root);
    }

    root.ShouldNotBeNull();
    return root;
  }
}
