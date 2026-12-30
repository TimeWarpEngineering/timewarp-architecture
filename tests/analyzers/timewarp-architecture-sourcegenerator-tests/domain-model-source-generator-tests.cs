#region Purpose
// Pins the domain model and EF mapping generators on the throwaway class models: the golden output,
// that it compiles, that two models are both generated, and the layer switches.
#endregion

#region Design
// Task 585. Both generators run in one compilation here, so the golden shows the domain output and
// the mapping side by side; in an app they run in web-domain and web-infrastructure. The mapping
// switch off stands for an app generated with postgres off (the template drops the property).
// Refused shapes and operation signatures live in domain-model-unsupported-shape-tests.cs.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelGenerators_Given_ThrowawayModels
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_ThrowawayModels>();

  public static Task Output_Should_MatchGoldens()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      [.. DomainModelGeneratorTestFixture.ModelSources(), DomainModelGeneratorTestFixture.HandWrittenPartial],
      domain: true,
      entityTypeConfiguration: true
    );
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);

    string goldens = Path.Combine(DomainModelGeneratorTestFixture.RepoRoot(), DomainModelGeneratorTestFixture.GoldensRelativePath);
    if (Environment.GetEnvironmentVariable("TIMEWARP_UPDATE_GOLDENS") == "1")
    {
      if (Directory.Exists(goldens)) Directory.Delete(goldens, recursive: true);
      Directory.CreateDirectory(goldens);
      foreach (KeyValuePair<string, string> goldenKeyValuePair in generatedSortedDictionary)
      {
        File.WriteAllText(Path.Combine(goldens, DomainModelGeneratorTestFixture.GoldenFileName(goldenKeyValuePair.Key)), goldenKeyValuePair.Value);
      }
    }

    string[] goldenNames = [.. Directory.GetFiles(goldens, "*.golden").Select(static path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];
    string[] expectedGoldenNames = [.. generatedSortedDictionary.Keys.Select(DomainModelGeneratorTestFixture.GoldenFileName).Order(StringComparer.Ordinal)];
    expectedGoldenNames.ShouldBe(goldenNames, "generated sources differ from the goldens; set TIMEWARP_UPDATE_GOLDENS=1 to rewrite them");
    foreach (KeyValuePair<string, string> goldenKeyValuePair in generatedSortedDictionary)
    {
      goldenKeyValuePair.Value.ShouldBe(File.ReadAllText(Path.Combine(goldens, DomainModelGeneratorTestFixture.GoldenFileName(goldenKeyValuePair.Key))), goldenKeyValuePair.Key + " differs from its golden");
    }

    return Task.CompletedTask;
  }

  public static Task Output_Should_CompileAgainstFoundationAndEntityFrameworkCore()
  {
    (_, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [.. DomainModelGeneratorTestFixture.ModelSources(), DomainModelGeneratorTestFixture.HandWrittenPartial],
      domain: true,
      entityTypeConfiguration: true
    );

    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task SecondModel_Should_BeGeneratedBesideTheFirst()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      [.. DomainModelGeneratorTestFixture.ModelSources(), DomainModelGeneratorTestFixture.HandWrittenPartial],
      domain: true,
      entityTypeConfiguration: true
    );
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);

    generatedSortedDictionary.Keys.ShouldContain("TimeWarp.Architecture.DomainModel.Widgets.Domain.Widget.g.cs");
    generatedSortedDictionary.Keys.ShouldContain("TimeWarp.Architecture.DomainModel.Widgets.Domain.Gadget.g.cs");
    generatedSortedDictionary.Keys.ShouldContain("TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.WidgetEntityTypeConfiguration.g.cs");
    generatedSortedDictionary.Keys.ShouldContain("TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.GadgetEntityTypeConfiguration.g.cs");
    return Task.CompletedTask;
  }
}

internal class DomainModelGenerators_Given_LayerSwitches
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_LayerSwitches>();

  public static Task DomainOnly_Should_EmitNoMapping()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [.. DomainModelGeneratorTestFixture.ModelSources(), DomainModelGeneratorTestFixture.HandWrittenPartial],
      domain: true,
      entityTypeConfiguration: false
    );

    string[] hintNames = [.. DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).Keys];
    hintNames.ShouldNotBeEmpty();
    hintNames.ShouldAllBe(hintName => hintName.Contains(".Domain.", StringComparison.Ordinal));
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task SwitchesOff_Should_EmitNothing()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      DomainModelGeneratorTestFixture.ModelSources(),
      domain: false,
      entityTypeConfiguration: false
    );

    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task MappingSwitchOnWithoutEntityFrameworkCore_Should_EmitNoMapping()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      DomainModelGeneratorTestFixture.ModelSources(),
      domain: false,
      entityTypeConfiguration: true,
      withEntityFrameworkCore: false
    );

    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).ShouldBeEmpty();
    return Task.CompletedTask;
  }
}
