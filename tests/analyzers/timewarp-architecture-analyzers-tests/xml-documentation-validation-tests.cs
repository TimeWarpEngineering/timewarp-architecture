#region Purpose
// Locks the documentation-file behavior the root props rely on: unused imports, cref resolution, and valid generated XML.
#endregion

#region Design
// DocumentationMode.Diagnose is the compiler mode GenerateDocumentationFile turns on.
// The probe suppresses CS1591 the way XmlDocsSilenced adds 1591 to NoWarn, and leaves every other XML id reported.
// IDE0005 is the C# code-style analyzer the SDK runs during build. A using that appears only inside a cref stays necessary.
// Use the central CodeStyle pin because Workspaces can load a newer compiler than the SDK uses.
// The test output copies the compiler assembly, so its file location is not the package folder.
// The props and targets reads keep 1591 as the only XML silence and keep documentation files out of the OpenAPI copy set.
#endregion

namespace XmlDocumentationValidation_;

internal class Compile_Given_
{
  private const string DocumentedWithBothImports = """
    using System.IO;
    using System.Text;

    /// <summary>See <see cref="StringBuilder"/>.</summary>
    public sealed class Sample
    {
      public void Undocumented() { }
    }
    """;

  private const string DocumentedWithoutTextImport = """
    using System.IO;

    /// <summary>See <see cref="StringBuilder"/>.</summary>
    public sealed class Sample
    {
      public void Undocumented() { }
    }
    """;

  private const string ValidGeneratedMetadata = """
    /// <summary>Marker type identifying this assembly for scanning.</summary>
    public interface IAssemblyMarker
    {
    }

    /// <summary>The ingress loops over <see cref="All"/>.</summary>
    public static class Prefixes
    {
      /// <summary>The prefixes.</summary>
      public static readonly string All = "api";
    }

    /// <summary>One action.</summary>
    /// <param name="Name">Catalog name.</param>
    /// <param name="StateType">The state type that owns the action.</param>
    /// <param name="ActionType">The nested Action type.</param>
    /// <param name="RequiredParameterCount">Constructor parameters without a default.</param>
    /// <param name="OptOutReason">Opt-out reason, or null.</param>
    /// <param name="Execute">Sends the action, or null.</param>
    public sealed record Entry
    (
      string Name,
      System.Type StateType,
      System.Type ActionType,
      int RequiredParameterCount,
      string? OptOutReason,
      System.Action? Execute
    );

    /// <summary>Creates ids.</summary>
    public static class Ids
    {
      /// <summary>Creates an id. Throws when <paramref name="value"/> is empty.</summary>
      public static string From(string value) => value;
    }
    """;

  private const string IncompleteParamList = """
    /// <summary>One action.</summary>
    /// <param name="Name">Catalog name.</param>
    public sealed record Entry(string Name, string StateType);
    """;

  private static readonly string[] XmlValidationIds =
  [
    "CS0419",
    "CS1570",
    "CS1571",
    "CS1572",
    "CS1573",
    "CS1574",
    "CS1580",
    "CS1581",
    "CS1584",
    "CS1587",
    "CS1589",
    "CS1590",
    "CS1592",
    "CS1710",
    "CS1711",
    "CS1712",
    "CS1734",
  ];

  private static readonly MetadataReference[] References = CreateReferences();

  private static Type? ImportsAnalyzerType;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Compile_Given_>();

  public static async Task UnusedImportAndCrefImport_Should_ReportIde0005OnlyForSystemIo()
  {
    Diagnostic[] silenced = await CompileAsync(DocumentedWithBothImports, silenceMissingDocumentation: true);
    AssertNoErrors(silenced);
    Count(silenced, "IDE0005", "System.IO").ShouldBe(1);
    Count(silenced, "IDE0005", "System.Text").ShouldBe(0);
    Count(silenced, "CS1574").ShouldBe(0);
    Count(silenced, "CS1591").ShouldBe(0);

    Diagnostic[] reported = await CompileAsync(DocumentedWithBothImports, silenceMissingDocumentation: false);
    AssertNoErrors(reported);
    Count(reported, "CS1591", "Undocumented").ShouldBe(1);
  }

  public static async Task RemovedCrefImport_Should_ReportCs1574()
  {
    Diagnostic[] diagnostics = await CompileAsync(DocumentedWithoutTextImport, silenceMissingDocumentation: true);
    AssertNoErrors(diagnostics);
    Count(diagnostics, "IDE0005", "System.IO").ShouldBe(1);
    Count(diagnostics, "CS1574", "StringBuilder").ShouldBe(1);
    Count(diagnostics, "CS1591").ShouldBe(0);
  }

  public static async Task ValidGeneratedMetadata_Should_ReportNoXmlValidationDiagnostic()
  {
    Diagnostic[] diagnostics = await CompileAsync(ValidGeneratedMetadata, silenceMissingDocumentation: true);
    AssertNoErrors(diagnostics);
    Matching(diagnostics, XmlValidationIds).ShouldBeEmpty();
    Count(diagnostics, "IDE0005").ShouldBe(0);
    Count(diagnostics, "CS1591").ShouldBe(0);
  }

  public static async Task IncompleteParamList_Should_ReportCs1573()
  {
    Diagnostic[] diagnostics = await CompileAsync(IncompleteParamList, silenceMissingDocumentation: true);
    AssertNoErrors(diagnostics);
    Count(diagnostics, "CS1573", "StateType").ShouldBe(1);
  }

  public static Task RootProps_Should_SilenceOnlyMissingDocumentation()
  {
    string root = RepoRoot();
    string props = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
    string targets = File.ReadAllText(Path.Combine(root, "Directory.Build.targets"));

    props.ShouldContain("<GenerateDocumentationFile>true</GenerateDocumentationFile>");
    props.ShouldContain("<PublishDocumentationFiles>false</PublishDocumentationFiles>");
    AllowedExtensions(props).ShouldNotContain(".xml");
    targets.ShouldContain("Label=\"XmlDocsSilenced\"");
    targets.ShouldContain("<NoWarn>$(NoWarn);1591</NoWarn>");
    targets.ShouldContain("Label=\"XmlDocsNotCopied\"");
    targets.ShouldContain("<CopyDocumentationFileToOutputDirectory>false</CopyDocumentationFileToOutputDirectory>");

    foreach (string id in XmlValidationIds)
    {
      string token = ";" + id[2..];
      props.ShouldNotContain(token);
    }

    return Task.CompletedTask;
  }

  private static string AllowedExtensions(string props)
  {
    const string startMarker = "<AllowedReferenceRelatedFileExtensions>";
    const string endMarker = "</AllowedReferenceRelatedFileExtensions>";
    int start = props.IndexOf(startMarker, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    int end = props.IndexOf(endMarker, start, StringComparison.Ordinal);
    end.ShouldBeGreaterThan(start);
    return props[start..end];
  }

  private static async Task<Diagnostic[]> CompileAsync(string source, bool silenceMissingDocumentation)
  {
    CSharpParseOptions csharpParseOptions = CSharpParseOptions.Default
      .WithLanguageVersion(LanguageVersion.Preview)
      .WithDocumentationMode(DocumentationMode.Diagnose);
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, csharpParseOptions, path: "Sample.cs");
    ImmutableDictionary<string, ReportDiagnostic> diagnosticOptions = ImmutableDictionary<string, ReportDiagnostic>.Empty;
    if (silenceMissingDocumentation)
    {
      diagnosticOptions = diagnosticOptions.Add("CS1591", ReportDiagnostic.Suppress);
    }

    CSharpCompilation csharpCompilation = CSharpCompilation.Create
    (
      "XmlDocumentationProbe",
      [syntaxTree],
      References,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, specificDiagnosticOptions: diagnosticOptions)
    );
    DiagnosticAnalyzer diagnosticAnalyzer = (DiagnosticAnalyzer)Activator.CreateInstance(ImportsAnalyzer())!;
    CompilationWithAnalyzers compilationWithAnalyzers = csharpCompilation.WithAnalyzers([diagnosticAnalyzer]);
    ImmutableArray<Diagnostic> diagnostics = await compilationWithAnalyzers.GetAllDiagnosticsAsync();
    return diagnostics.Where(static diagnostic => !diagnostic.IsSuppressed).ToArray();
  }

  private static void AssertNoErrors(Diagnostic[] diagnostics)
  {
    string[] errors = diagnostics
      .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(static diagnostic => diagnostic.ToString())
      .ToArray();
    errors.ShouldBeEmpty();
  }

  private static int Count(Diagnostic[] diagnostics, string id, string? text = null)
  {
    int count = 0;
    foreach (Diagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Id != id)
      {
        continue;
      }

      if (text is null || Line(diagnostic).Contains(text, StringComparison.Ordinal))
      {
        count++;
      }
    }

    return count;
  }

  private static string[] Matching(Diagnostic[] diagnostics, string[] ids)
  {
    return diagnostics
      .Where(diagnostic => ids.Contains(diagnostic.Id, StringComparer.Ordinal))
      .Select(static diagnostic => diagnostic.Id + " " + Line(diagnostic))
      .ToArray();
  }

  private static string Line(Diagnostic diagnostic)
  {
    if (diagnostic.Location.SourceTree is null)
    {
      return diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
    }

    return diagnostic.Location.SourceTree.GetText().Lines
      .GetLineFromPosition(diagnostic.Location.SourceSpan.Start)
      .ToString();
  }

  private static MetadataReference[] CreateReferences()
  {
    string? trusted = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
    ArgumentNullException.ThrowIfNull(trusted);
    string? core = trusted
      .Split(Path.PathSeparator)
      .FirstOrDefault(static path => path.EndsWith("System.Private.CoreLib.dll", StringComparison.Ordinal));
    ArgumentNullException.ThrowIfNull(core);
    return [MetadataReference.CreateFromFile(core)];
  }

  private static Type ImportsAnalyzer() => ImportsAnalyzerType ??= LoadImportsAnalyzerType();

  private static Type LoadImportsAnalyzerType()
  {
    string packageVersion = System.Xml.Linq.XDocument.Load(Path.Combine(RepoRoot(), "Directory.Packages.props"))
      .Descendants("PackageVersion")
      .Single(xElement => (string?)xElement.Attribute("Include") == "Microsoft.CodeAnalysis.CSharp.CodeStyle")
      .Attribute("Version")?.Value
      ?? throw new InvalidOperationException("The central CodeStyle package pin has no version.");
    string? nugetPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
    if (string.IsNullOrEmpty(nugetPackages))
    {
      nugetPackages = Path.Combine
      (
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".nuget",
        "packages"
      );
    }

    string analyzerDirectory = Path.Combine
    (
      nugetPackages,
      "microsoft.codeanalysis.csharp.codestyle",
      packageVersion,
      "analyzers",
      "dotnet",
      "cs"
    );
    string analyzerPath = Path.Combine(analyzerDirectory, "Microsoft.CodeAnalysis.CSharp.CodeStyle.dll");
    if (!File.Exists(analyzerPath))
    {
      throw new FileNotFoundException
      (
        "C# code-style analyzer was not in the NuGet package at " + analyzerPath + ".",
        analyzerPath
      );
    }

    CodeStyleLoadContext codeStyleLoadContext = new(analyzerDirectory);
    Assembly assembly = codeStyleLoadContext.LoadFromAssemblyPath(analyzerPath);
    return assembly.GetType
    (
      "Microsoft.CodeAnalysis.CSharp.RemoveUnnecessaryImports.CSharpRemoveUnnecessaryImportsDiagnosticAnalyzer",
      throwOnError: true
    )!;
  }

  private static string RepoRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    if (directory is null)
    {
      throw new InvalidOperationException("Repo root was not found from " + AppContext.BaseDirectory);
    }

    return directory;
  }

  private sealed class CodeStyleLoadContext : AssemblyLoadContext
  {
    private readonly string AnalyzerDirectory;

    internal CodeStyleLoadContext(string analyzerDirectory)
      : base(isCollectible: false)
    {
      AnalyzerDirectory = analyzerDirectory;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
      string candidate = Path.Combine(AnalyzerDirectory, assemblyName.Name + ".dll");
      if (File.Exists(candidate))
      {
        return LoadFromAssemblyPath(candidate);
      }

      return null;
    }
  }
}
