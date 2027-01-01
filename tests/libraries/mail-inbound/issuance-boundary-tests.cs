#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.CodeAnalysis.CSharp
#:include global-usings.cs
#:property PublishAot=false
#:property AssemblyName=issuance-boundary-tests

#region Purpose
// Compile the same issuance call inside the ceremony assembly and as an ordinary web feature.
#endregion

namespace TimeWarp.Mail.Inbound;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class IssuanceBoundary_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<IssuanceBoundary_Given_>();

  public static async Task Issuer_Should_CompileOnlyInsideInbound()
  {
    const string probe = """
      using TimeWarp.Mail.Inbound;
      internal static class Feature
      {
        internal static VerifiedPrincipalEmail Verify() =>
          VerifiedPrincipalEmail.VerificationBoundary.Issue(
            TimeWarp.Identity.PrincipalId.New(), "test@example.org", System.DateTimeOffset.UtcNow, "ceremony");
      }
      """;
    string[] references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
    string inbound = typeof(VerifiedPrincipalEmail).Assembly.Location;
    Microsoft.CodeAnalysis.MetadataReference[] shared = references.Where(path => path != inbound)
      .Select(path => Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(path)).ToArray();
    Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions cSharpCompilationOptions = new(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary);
    string source = await File.ReadAllTextAsync(Path.Combine(RepositoryRoot(), "source/libraries/timewarp-mail-inbound/verified-principal-email.cs"));
    Microsoft.CodeAnalysis.CSharp.CSharpCompilation productionCSharpCompilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("TimeWarp.Mail.Inbound",
      [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("using System; using TimeWarp.Identity;\n" + source), Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(probe)], shared, cSharpCompilationOptions);
    productionCSharpCompilation.GetDiagnostics().Where(itemDiagnostic => itemDiagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).ShouldBeEmpty();
    Microsoft.CodeAnalysis.CSharp.CSharpCompilation hostCSharpCompilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("web-application", [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(probe)],
      [.. shared, Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(inbound)], cSharpCompilationOptions);
    Microsoft.CodeAnalysis.Diagnostic diagnostic = hostCSharpCompilation.GetDiagnostics().Single(itemDiagnostic => itemDiagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    diagnostic.Id.ShouldBeOneOf("CS0117", "CS0122");
    diagnostic.ToString().ShouldContain("VerificationBoundary");
  }

  private static string RepositoryRoot([System.Runtime.CompilerServices.CallerFilePath] string path = "") =>
    Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "../../.."));
}
