#region Purpose
// Proves the URL-to-app use case model, its traces, and that every branch has a sandbox scenario.
#endregion

namespace ArchitectureStartUseCases_;

internal class Definition_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_>();

  [Proves(typeof(ArchitectureStartUseCases), nameof(ArchitectureStartUseCases.Definition))]
  public static Task Model_Should_PassDefinitionValidator()
  {
    UseCaseModelDefinition useCaseModelDefinition = ArchitectureStartUseCases.Definition();
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(useCaseModelDefinition);
    diagnostics.ShouldBeEmpty();
    useCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    useCaseModelDefinition.Name.ShouldBe(ArchitectureStartUseCases.ModelName);
    useCaseModelDefinition.FindActor(ArchitectureStartUseCases.Human).ShouldNotBeNull();
    useCaseModelDefinition.FindActor(ArchitectureStartUseCases.ShellAgent).ShouldNotBeNull();
    useCaseModelDefinition.Subjects.ShouldHaveSingleItem().Name.ShouldBe(ArchitectureStartUseCases.SubjectName);
    return Task.CompletedTask;
  }

  public static Task Traces_Should_PlayIncludesAndConditionalExtends()
  {
    UseCaseModelDefinition useCaseModelDefinition = ArchitectureStartUseCases.Definition();
    string[] started = [ArchitectureStartUseCases.CreateApp];
    UseCaseTrace.Available(useCaseModelDefinition, ArchitectureStartUseCases.Human).ShouldBe(started);
    UseCaseTrace.Available(useCaseModelDefinition, ArchitectureStartUseCases.ShellAgent).ShouldBe(started);

    string[] included =
    [
      ArchitectureStartUseCases.CreateApp,
      "InstallTemplate",
      "ChooseFlags",
      "GenerateApp",
      "InitGit",
      "InstallDevCli",
    ];
    UseCaseTrace.Play(useCaseModelDefinition, ArchitectureStartUseCases.CreateApp).ShouldBe(included);

    string[] everyExtension = [.. useCaseModelDefinition.Extends.Select(extend => extend.Extension)];
    string[] full = [.. included, .. everyExtension];
    UseCaseTrace.Play(useCaseModelDefinition, ArchitectureStartUseCases.CreateApp, everyExtension).ShouldBe(full);

    UseCaseTrace.Play(useCaseModelDefinition, ArchitectureStartUseCases.CreateApp, ["InstallSdk"])
      .ShouldBe([.. included, "InstallSdk"]);
    return Task.CompletedTask;
  }

  public static Task Extensions_Should_CoverTheStartPageBranches()
  {
    UseCaseModelDefinition useCaseModelDefinition = ArchitectureStartUseCases.Definition();
    UseCase createUseCase = useCaseModelDefinition.FindUseCase(ArchitectureStartUseCases.CreateApp).ShouldNotBeNull();
    string[] points = [.. createUseCase.ExtensionPoints.Select(extensionPoint => extensionPoint.Name)];
    points.ShouldBe(
    [
      "sdkMissing",
      "wireSkills",
      "rebrand",
      "removeDemos",
      "firstSlice",
      "verify",
    ]);

    string[] extended = [.. useCaseModelDefinition.Extends.Select(extend => extend.Extension)];
    extended.ShouldBe(
    [
      "InstallSdk",
      "WireSkills",
      "RebrandApp",
      "RemoveDemoSlices",
      "AddFirstSlice",
      "VerifyApp",
    ]);
    useCaseModelDefinition.Extends.ShouldAllBe(extend =>
      extend.ExtendedCase == ArchitectureStartUseCases.CreateApp && extend.Condition != null);
    useCaseModelDefinition.Includes.Select(include => include.Addition).ShouldBe(
    [
      "InstallTemplate",
      "ChooseFlags",
      "GenerateApp",
      "InitGit",
      "InstallDevCli",
    ]);
    return Task.CompletedTask;
  }
}

internal class SkillMap_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SkillMap_Given_>();

  public static Task EveryUseCaseAndExtend_Should_NameASandboxScenario()
  {
    UseCaseModelDefinition useCaseModelDefinition = ArchitectureStartUseCases.Definition();
    string[] useCases = [.. useCaseModelDefinition.UseCases.Select(useCase => useCase.Name)];
    string[] mapped = [.. ArchitectureStartUseCases.Maps.Select(skillMap => skillMap.UseCase)];
    mapped.ShouldBe(useCases);

    string[] scenarios = [.. ArchitectureStartUseCases.Maps.Select(skillMap => skillMap.Scenario)];
    scenarios.Distinct(StringComparer.Ordinal).Count().ShouldBe(scenarios.Length);
    foreach (ArchitectureStartUseCases.SkillMap skillMap in ArchitectureStartUseCases.Maps)
    {
      skillMap.Scenario.ShouldNotBeNullOrWhiteSpace();
      skillMap.Skills.ShouldNotBeEmpty();
    }

    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      ArchitectureStartUseCases.Maps.ShouldContain(skillMap => skillMap.UseCase == extend.Extension);
    }

    return Task.CompletedTask;
  }

  public static Task MappedSkills_Should_ExistUnderSkills()
  {
    string root = ArchitectureStartRepo.RepoRoot();
    foreach (string skill in ArchitectureStartUseCases.Maps.SelectMany(skillMap => skillMap.Skills).Distinct(StringComparer.Ordinal))
    {
      string path = Path.Combine(root, "skills", skill, "SKILL.md");
      File.Exists(path).ShouldBeTrue($"missing {path}");
    }

    return Task.CompletedTask;
  }
}

internal class PeleDiagram_Given_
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

    string path = Path.Combine(ArchitectureStartRepo.RepoRoot(), ArchitectureStartUseCases.DiagramRelativePath);
    string checkedIn = (await File.ReadAllTextAsync(path)).Replace("\r\n", "\n", StringComparison.Ordinal);
    checkedIn.ShouldBe(emitted);
  }
}

internal class SdkProbe_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SdkProbe_Given_>();

  public static async Task Pin_Should_MatchGlobalJson()
  {
    string globalJson = await File.ReadAllTextAsync(Path.Combine(ArchitectureStartRepo.RepoRoot(), "global.json"));
    globalJson.ShouldContain($"\"version\": \"{ArchitectureStartUseCases.SdkVersion}\"");
    globalJson.ShouldContain("\"rollForward\": \"latestFeature\"");
  }

  public static Task MissingFeatureBand_Should_NeedDotnetup()
  {
    string band = ArchitectureStartUseCases.SdkFeatureBand;
    string outside = $"9{band}100 [/usr/share/dotnet/sdk]";
    string exact = $"{ArchitectureStartUseCases.SdkVersion} [/usr/share/dotnet/sdk]";
    string sameBand = $"{band}200 [/usr/share/dotnet/sdk]";
    int pinPatch = int.Parse(ArchitectureStartUseCases.SdkVersion[band.Length..], System.Globalization.CultureInfo.InvariantCulture);
    string belowPin = $"{band}{pinPatch - 1} [/usr/share/dotnet/sdk]";
    string pinPrerelease = $"{ArchitectureStartUseCases.SdkVersion}-rc.1.25451.107 [/usr/share/dotnet/sdk]";

    ArchitectureStartUseCases.SdkIsInstalled([]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled([outside]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled([exact]).ShouldBeTrue();
    ArchitectureStartUseCases.SdkIsInstalled([sameBand]).ShouldBeTrue();
    ArchitectureStartUseCases.SdkIsInstalled([belowPin]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled([pinPrerelease]).ShouldBeFalse();
    ArchitectureStartUseCases.SdkIsInstalled([belowPin, exact]).ShouldBeTrue();
    band.ShouldEndWith(".");
    ArchitectureStartUseCases.SdkInstallCommand.ShouldBe($"dotnetup sdk install {ArchitectureStartUseCases.SdkVersion}");
    return Task.CompletedTask;
  }
}
