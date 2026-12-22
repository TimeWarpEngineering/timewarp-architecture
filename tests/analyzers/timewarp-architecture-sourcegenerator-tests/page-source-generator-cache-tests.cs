#region Purpose
// Verifies page/registry outputs stay cached across unrelated edits (value-equatable models).
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

using static TimeWarp.Architecture.SourceGenerator.Tests.PageSourceGeneratorTestFixture;

internal class PageSourceGenerator_Cache_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PageSourceGenerator_Cache_Tests>();

  public static Task Should_Cache_Page_And_Registry_Outputs_When_Unrelated_Tree_Is_Added()
  {
    var csharpCompilation = CSharpCompilation.Create(
      "Test.WebSpa",
      new[]
      {
        CSharpSyntaxTree.ParseText("""
          namespace Test.Pages;
          using TimeWarp.Architecture.Attributes;
          public enum NavGroup
          {
            [NavGroupIn(NavPlacement.Sidebar, Title = "")] Main,
            [NavGroupIn(NavPlacement.Sidebar)] Demos,
          }
          [Page("/Counter", Navigable = true)]
          [Nav(NavGroup.Demos, Order = 1)]
          public partial class CounterPage { }
          [Page("/todoitems/{TodoItemId:Guid}", Navigable = true)]
          public partial class TodoItemPage { }
          [Page("/clients", "/clients/revenue", "/clients/{ClientId}/revenue", Navigable = true)]
          [Nav(NavGroup.Main, Order = 1)]
          public partial class ClientsPage { }
          [Page("/a", "/A")]
          public partial class DuplicatePage { }
          [Page("/tabs", "/tabs/one")]
          public partial class TabsPage { }
          """),
      },
      DefaultReferences,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new PageSourceGenerator().AsSourceGenerator()),
      optionsProvider: new TestAnalyzerConfigOptionsProvider(
        new Dictionary<string, string> { ["build_property.RootNamespace"] = RootNamespace }),
      driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    csharpCompilation = csharpCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("""
      namespace Unrelated;
      [System.Obsolete]
      public sealed class Other { }
      """));
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.Single();
    IncrementalStepRunReason[] reasons =
    [
      .. generatorRunResult.TrackedOutputSteps
        .SelectMany(static keyValuePair => keyValuePair.Value)
        .SelectMany(static incrementalGeneratorRunStep => incrementalGeneratorRunStep.Outputs)
        .Select(static output => output.Reason),
    ];

    reasons.ShouldNotBeEmpty();
    reasons.ShouldAllBe(static incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached || incrementalStepRunReason == IncrementalStepRunReason.Unchanged);
    generatorRunResult.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE009");
    generatorRunResult.Diagnostics.ShouldContain(static diagnostic => diagnostic.Id == "TWE010");

    SyntaxTree originalSyntaxTree = csharpCompilation.SyntaxTrees.ToList()[0];
    SyntaxTree editedSyntaxTree = originalSyntaxTree.WithChangedText(
      Microsoft.CodeAnalysis.Text.SourceText.From(originalSyntaxTree.ToString().Replace("\"/tabs/one\"", "\"/tabs/two\"", StringComparison.Ordinal)));
    csharpCompilation = csharpCompilation.ReplaceSyntaxTree(originalSyntaxTree, editedSyntaxTree);
    generatorDriver = generatorDriver.RunGenerators(csharpCompilation);

    GeneratorRunResult editedGeneratorRunResult = generatorDriver.GetRunResult().Results.Single();
    string editedOutput = string.Join(
      Environment.NewLine,
      editedGeneratorRunResult.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));
    editedOutput.ShouldContain("[Route(\"/tabs/two\")]");
    editedOutput.ShouldNotContain("/tabs/one");
    editedGeneratorRunResult.TrackedOutputSteps
      .SelectMany(static keyValuePair => keyValuePair.Value)
      .SelectMany(static incrementalGeneratorRunStep => incrementalGeneratorRunStep.Outputs)
      .Select(static output => output.Reason)
      .ShouldContain(static incrementalStepRunReason => incrementalStepRunReason != IncrementalStepRunReason.Cached && incrementalStepRunReason != IncrementalStepRunReason.Unchanged);
    return Task.CompletedTask;
  }
}
