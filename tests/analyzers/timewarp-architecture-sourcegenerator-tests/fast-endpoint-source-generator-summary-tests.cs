#region Purpose
// FastEndpoint generator OpenAPI text: the summary is [Operation].Description, the description
// is [Operation].Details, and no XML doc comment is read or written.
#endregion

#region Design
// The XML cases compile the contract with its documentation attached to the reference and also
// pass the .xml as an AdditionalFile, the two ways the generator used to read it, so a fallback
// that comes back through either path fails here.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class FastEndpointSourceGenerator_Summary_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FastEndpointSourceGenerator_Summary_Tests>();

  private static readonly MetadataReference OperationAttributeMetadataReference =
    MetadataReference.CreateFromFile(typeof(TimeWarp.Contracts.OperationAttribute).Assembly.Location);

  private const string RequestDoc = "/// <summary>Request summary.</summary>\n/// <remarks>Request remarks.</remarks>";
  private const string OuterDoc = "/// <summary>Outer summary.</summary>\n/// <remarks>Outer remarks.</remarks>";
  private const string OperationWithDescription =
    "[TimeWarp.Contracts.Operation(\"roles.set-permissions\", Description = \"Operation description.\")]";
  private const string OperationWithDetails =
    "[TimeWarp.Contracts.Operation(\"roles.set-permissions\", Description = \"Operation description.\", Details = \"Operation details.\")]";

  public static Task Should_Use_Operation_Description_As_The_Summary()
  {
    string generated = Generate(Contract(outerDoc: "", OperationWithDescription, requestDoc: ""));

    generated.ShouldContain("s.Summary = \"Operation description.\";");
    generated.ShouldNotContain("s.Description =");
    return Task.CompletedTask;
  }

  public static Task Should_Use_Operation_Details_As_The_Description()
  {
    string generated = Generate(Contract(outerDoc: "", OperationWithDetails, requestDoc: ""));

    generated.ShouldContain("s.Summary = \"Operation description.\";");
    generated.ShouldContain("s.Description = \"Operation details.\";");
    return Task.CompletedTask;
  }

  public static Task Should_Keep_Line_Breaks_In_Details()
  {
    const string operation =
      "[TimeWarp.Contracts.Operation(\"roles.set-permissions\", Description = \"Operation description.\", Details = \"First line.\\nSecond \\\"line\\\".\")]";

    string generated = Generate(Contract(outerDoc: "", operation, requestDoc: ""));

    generated.ShouldContain("s.Description = \"First line.\\nSecond \\\"line\\\".\";");
    return Task.CompletedTask;
  }

  public static Task Should_Ignore_Request_And_Outer_Class_Xml_Doc_Comments()
  {
    string source = Contract(OuterDoc, OperationWithDescription, RequestDoc);
    (MetadataReference metadataReference, string documentationXml) = GeneratorTestHarness.CompileContractAssembly(
      source,
      "Test.Contracts",
      stampMarker: true,
      attachDocumentation: true);
    documentationXml.ShouldContain("Request remarks.");

    GeneratorDriverRunResult generatorDriverRunResult = GeneratorTestHarness.Run(
      [metadataReference, OperationAttributeMetadataReference],
      enabled: true,
      contractAssemblies: "Test.Contracts",
      additionalTexts: [new InMemoryAdditionalText("Test.Contracts.xml", documentationXml)]);

    string generated = SingleEndpoint(generatorDriverRunResult);
    generated.ShouldContain("s.Summary = \"Operation description.\";");
    generated.ShouldNotContain("s.Description =");
    generated.ShouldNotContain("Request summary.");
    generated.ShouldNotContain("Request remarks.");
    generated.ShouldNotContain("Outer summary.");
    generated.ShouldNotContain("Outer remarks.");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_No_Summary_Without_An_Operation_Description()
  {
    string generated = Generate(Contract(OuterDoc, operation: "", RequestDoc));

    generated.ShouldNotContain("s.Summary =");
    generated.ShouldNotContain("Summary(s =>");
    return Task.CompletedTask;
  }

  public static Task Should_Emit_No_Xml_Doc_Comment_On_The_Endpoint_Class()
  {
    string generated = Generate(Contract(outerDoc: "", OperationWithDetails, requestDoc: ""));

    generated.ShouldNotContain("///");
    return Task.CompletedTask;
  }

  private static string Contract(string outerDoc, string operation, string requestDoc) => $$"""
    using TimeWarp.Architecture;
    using TimeWarp.Architecture.Attributes;

    namespace Test.Features.Admin.Roles;

    {{outerDoc}}
    [ApiEndpoint]
    public static partial class SetRolePermissions
    {
        {{requestDoc}}
        [ApiRoute("api/Roles/{RoleId}/permissions", HttpVerb.Put)]
        {{operation}}
        public sealed partial class Command { public string? RoleId { get; set; } }

        public sealed class Response { }
    }
    """;

  private static string Generate(string contractSource)
  {
    MetadataReference contractMetadataReference = GeneratorTestHarness.CompileContractAssembly(contractSource);
    return SingleEndpoint(GeneratorTestHarness.Run([contractMetadataReference, OperationAttributeMetadataReference], enabled: true, "Test.Contracts"));
  }

  private static string SingleEndpoint(GeneratorDriverRunResult generatorDriverRunResult)
    => generatorDriverRunResult.Results
      .SelectMany(static generatorRunResult => generatorRunResult.GeneratedSources)
      .Single(static generatedSourceResult => generatedSourceResult.HintName.Contains("SetRolePermissions", StringComparison.Ordinal))
      .SourceText.ToString();
}
