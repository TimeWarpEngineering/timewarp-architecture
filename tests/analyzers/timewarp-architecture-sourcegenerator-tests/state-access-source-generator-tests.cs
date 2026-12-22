#region Purpose
// Verifies the generator emits typed StateAccess accessors into the shared BaseComponent and
// BaseHandler partials, plus the marker attribute in the RootNamespace.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class StateAccessSourceGenerator_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StateAccessSourceGenerator_Tests>();

  private const string Source = """
    namespace Test.Features.Counters;

    [StateAccess]
    public sealed class CounterState { }
    """;

  private static string RunAndConcat(string rootNamespace)
  {
    var csharpCompilation = CSharpCompilation.Create(
      "Test.WebSpa",
      new[] { CSharpSyntaxTree.ParseText(Source) },
      new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    var options = new Dictionary<string, string> { ["build_property.RootNamespace"] = rootNamespace };

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
      generators: ImmutableArray.Create(new StateAccessSourceGenerator().AsSourceGenerator()),
      optionsProvider: new TestAnalyzerConfigOptionsProvider(options));

    GeneratorDriverRunResult generatorDriverRunResult = generatorDriver.RunGenerators(csharpCompilation).GetRunResult();
    return string.Join(
      Environment.NewLine,
      generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
  }

  public static Task Should_Emit_Marker_Attribute_In_RootNamespace()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldContain("namespace TimeWarp.Architecture");
    generated.ShouldContain("internal sealed class StateAccessAttribute : System.Attribute");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_BaseComponent_Accessors()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldContain("namespace TimeWarp.Architecture.Features;");
    generated.ShouldContain("public partial class BaseComponent");
    generated.ShouldContain("internal global::Test.Features.Counters.CounterState CounterState => GetState<global::Test.Features.Counters.CounterState>();");
    generated.ShouldContain("internal global::Test.Features.Counters.CounterState NoSubCounterState => GetState<global::Test.Features.Counters.CounterState>(false);");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_BaseHandler_Accessor()
  {
    string generated = RunAndConcat("TimeWarp.Architecture");

    generated.ShouldContain("internal abstract partial class BaseHandler<TAction>");
    generated.ShouldContain("protected global::Test.Features.Counters.CounterState CounterState => Store.GetState<global::Test.Features.Counters.CounterState>();");
    return Task.CompletedTask;
  }
}
