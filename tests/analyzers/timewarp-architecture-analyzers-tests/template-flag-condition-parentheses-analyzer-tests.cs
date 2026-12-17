#region Purpose
// Tests for TWA0057: a compound directive condition naming a template flag flags unless the whole
// condition is one parenthesized expression; single flags, a lone negation, and conditions with no
// template flag stay clean.
#endregion

#region Design
// Directive lines in the embedded sample sources are composed at runtime, as in the TWA0010
// tests: this file is template content and the engine would process a literal directive. Both
// fake flags are defined as preprocessor symbols in every test so TWA0010 stays silent and only
// TWA0057 is under test.
#endregion

namespace TemplateFlagConditionParenthesesAnalyzer_;

internal class Should_Require_Parentheses_Around_Compound_Template_Flag_Conditions
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Require_Parentheses_Around_Compound_Template_Flag_Conditions>();

  private const string Hash = "#";
  private const string If = Hash + "if";
  private const string Elif = Hash + "elif";
  private const string Endif = Hash + "endif";

  private const string FakeTemplateJson =
    """
    {
      "symbols": {
        "alpha": { "type": "parameter", "datatype": "bool", "defaultValue": "true" },
        "beta": { "type": "parameter", "datatype": "bool", "defaultValue": "true" }
      }
    }
    """;

  private static CSharpAnalyzerTest<TemplateFlagConstantsAnalyzer, RoslynTestVerifier> Test(string[] lines)
  {
    CSharpAnalyzerTest<TemplateFlagConstantsAnalyzer, RoslynTestVerifier> csharpAnalyzerTest =
      new() { TestState = { Sources = { ("Sample.cs", string.Join("\n", lines)) } } };

    csharpAnalyzerTest.TestState.AdditionalFiles.Add(("template.json", FakeTemplateJson));
    csharpAnalyzerTest.SolutionTransforms.Add((solution, projectId) =>
      solution.WithProjectParseOptions(projectId, new CSharpParseOptions(preprocessorSymbols: ["alpha", "beta"])));

    return csharpAnalyzerTest;
  }

  private static DiagnosticResult Hit(string[] lines, int lineNumber, string condition)
  {
    int column = lines[lineNumber - 1].IndexOf(condition, System.StringComparison.Ordinal) + 1;
    return new DiagnosticResult(id: "TWA0057", DiagnosticSeverity.Warning)
      .WithSpan("Sample.cs", lineNumber, column, lineNumber, column + condition.Length)
      .WithArguments(condition);
  }

  private static async Task AssertFlagged(string directive, string condition)
  {
    string[] lines =
    [
      $"{directive} {condition}",
      "public class C1 { }",
      Endif,
    ];

    CSharpAnalyzerTest<TemplateFlagConstantsAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(lines);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Hit(lines, 1, condition));
    await csharpAnalyzerTest.RunAsync();
  }

  private static async Task AssertClean(string condition)
  {
    string[] lines =
    [
      $"{If} {condition}",
      "public class C2 { }",
      Endif,
    ];

    await Test(lines).RunAsync();
  }

  public static async Task Given_Bare_Or_Flags() => await AssertFlagged(If, "alpha || beta");

  public static async Task Given_Bare_And_With_Negation_Flags() => await AssertFlagged(If, "!alpha && beta");

  public static async Task Given_Negated_Group_Flags() => await AssertFlagged(If, "!(alpha || beta)");

  public static async Task Given_Parenthesized_Operands_Flags() => await AssertFlagged(If, "(alpha) || (beta)");

  public static async Task Given_Bare_Elif_Flags()
  {
    string[] lines =
    [
      $"{If} (alpha)",
      "public class C3 { }",
      $"{Elif} alpha && beta",
      "public class C4 { }",
      Endif,
    ];

    CSharpAnalyzerTest<TemplateFlagConstantsAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(lines);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Hit(lines, 3, "alpha && beta"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Wrapped_Or_IsClean() => await AssertClean("(alpha || beta)");

  public static async Task Given_Wrapped_Negated_And_IsClean() => await AssertClean("(!alpha && beta)");

  public static async Task Given_Single_Flag_IsClean() => await AssertClean("alpha");

  public static async Task Given_Negated_Single_Flag_IsClean() => await AssertClean("!alpha");

  public static async Task Given_Compound_Without_Template_Flag_IsClean() => await AssertClean("DEBUG || RELEASE");
}
