#region Purpose
// TWA0001: the primary partial carries the full specifiers, a secondary file does not repeat them,
// and a generated partial is exempt.
#endregion

namespace PartialClassDeclarationAnalyzer_;

internal class Should_Trigger_PartialClassDeclaration
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Trigger_PartialClassDeclaration>();

  public static async Task Given_PrimaryFileWithoutFullSpecifiers()
  {
    const string primaryFile =
      """
      partial class ApplicationState
      {
          // Primary file content
      }
      """;

    const string secondaryFile =
      """
      partial class ApplicationState
      {
          // Secondary file content
      }
      """;

    DiagnosticResult expectedDiagnosticResult = new DiagnosticResult(id: "TWA0001", DiagnosticSeverity.Warning)
      .WithSpan("ApplicationState.cs", startLine: 1, startColumn: 15, endLine: 1, endColumn: 31)
      .WithArguments("ApplicationState", "should have full specifiers in the primary file");

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("ApplicationState.Partial.cs", secondaryFile)
        }
      }
    };

    csharpAnalyzerTest.ExpectedDiagnostics.Add(expectedDiagnosticResult);

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_SecondaryFileWithExcessiveSpecifiers()
  {
    const string primaryFile =
      """
      public partial class ApplicationState
      {
          // Primary file content
      }
      """;

    const string secondaryFile =
      """
      public partial class ApplicationState
      {
          // Secondary file content
      }
      """;

    DiagnosticResult expectedDiagnosticResult = new DiagnosticResult(id: "TWA0001", DiagnosticSeverity.Warning)
      .WithSpan("ApplicationState.CloseModal.cs", startLine: 1, startColumn: 22, endLine: 1, endColumn: 38)
      .WithArguments("ApplicationState", "should have minimal specifiers in secondary files");

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("ApplicationState.CloseModal.cs", secondaryFile)
        }
      }
    };

    csharpAnalyzerTest.ExpectedDiagnostics.Add(expectedDiagnosticResult);

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_IncorrectNamingConvention()
  {
    const string primaryFile =
      """
      public partial class ApplicationState
      {
          // Primary file content
      }
      """;

    const string incorrectSecondaryFile =
      """
      partial class ApplicationState
      {
          // Secondary file content
      }
      """;

    DiagnosticResult expectedDiagnosticResult = new DiagnosticResult(id: "TWA0001", DiagnosticSeverity.Warning)
      .WithSpan("WrongFileName.cs", startLine: 1, startColumn: 15, endLine: 1, endColumn: 31)
      .WithArguments("ApplicationState", "file name 'WrongFileName.cs' does not follow the expected naming convention");

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("WrongFileName.cs", incorrectSecondaryFile)
        }
      }
    };

    csharpAnalyzerTest.ExpectedDiagnostics.Add(expectedDiagnosticResult);

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_CorrectImplementation()
  {
    const string primaryFile =
      """
      public partial class ApplicationState
      {
          // Primary content
      }
      """;

    const string secondaryFile1 =
      """
      partial class ApplicationState
      {
          // Secondary content 1
      }
      """;

    const string secondaryFile2 =
      """
      partial class ApplicationState
      {
          // Secondary content 2
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("ApplicationState.CloseModal.cs", secondaryFile1),
          ("ApplicationState.ResetStore.cs", secondaryFile2)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_KebabCaseFileNaming()
  {
    const string primaryFile =
      """
      public partial class ApplicationState
      {
          // Primary content
      }
      """;

    const string secondaryFile1 =
      """
      partial class ApplicationState
      {
          // Secondary content 1
      }
      """;

    const string secondaryFile2 =
      """
      partial class ApplicationState
      {
          // Secondary content 2
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("application-state.cs", primaryFile),
          ("application-state.close-modal.cs", secondaryFile1),
          ("application-state.reset-store.cs", secondaryFile2)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_SecondaryFileWithClassInheritance()
  {
    const string primaryFile =
      """
      public abstract class BaseApplicationState
      {
      }

      public partial class ApplicationState
      {
          // Primary content
      }
      """;

    const string secondaryFile =
      """
      partial class ApplicationState : BaseApplicationState
      {
          // Secondary content with class inheritance
      }
      """;

    DiagnosticResult expectedDiagnosticResult = new DiagnosticResult(id: "TWA0001", DiagnosticSeverity.Warning)
      .WithSpan("ApplicationState.Extensions.cs", startLine: 1, startColumn: 32, endLine: 1, endColumn: 54)
      .WithArguments("ApplicationState", "should not include class inheritance in secondary files");

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("ApplicationState.Extensions.cs", secondaryFile)
        }
      }
    };

    csharpAnalyzerTest.ExpectedDiagnostics.Add(expectedDiagnosticResult);

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_SecondaryFileWithInterfaceOnly()
  {
    const string primaryFile =
      """
      public interface IAnotherInterface
      {
      }

      public partial class ApplicationState
      {
          // Primary content
      }
      """;

    const string secondaryFile =
      """
      partial class ApplicationState : IAnotherInterface
      {
          // Secondary content with interface implementation
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", primaryFile),
          ("ApplicationState.Interfaces.cs", secondaryFile)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_SinglePartialDeclaration()
  {
    const string singleFile =
      """
      partial class ApplicationState
      {
          // Only declaration
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("ApplicationState.cs", singleFile)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_SingleAuthoredFileWithGeneratedPartial()
  {
    const string authoredFile =
      """
      public sealed partial class DevelopmentEmailSender
      {
          private static partial void LogMail(string to);
      }
      """;

    const string generatedFile =
      """
      // <auto-generated/>
      partial class DevelopmentEmailSender
      {
          private static partial void LogMail(string to) { }
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("development-email-sender-server.cs", authoredFile),
          ("Logging.g.cs", generatedFile)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_AutoGeneratedHeaderWithoutGeneratedFileName()
  {
    const string authoredFile =
      """
      public partial class ApplicationState
      {
      }
      """;

    const string generatedFile =
      """
      // <auto-generated/>
      partial class ApplicationState
      {
      }
      """;

    var csharpAnalyzerTest = new CSharpAnalyzerTest<PartialClassDeclarationAnalyzer, RoslynTestVerifier>
    {
      TestState =
      {
        Sources =
        {
          ("application-state-server.cs", authoredFile),
          ("Output.cs", generatedFile)
        }
      }
    };

    await csharpAnalyzerTest.RunAsync();
  }
}
