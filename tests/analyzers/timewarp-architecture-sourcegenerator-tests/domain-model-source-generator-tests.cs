#region Purpose
// Pins the domain model and EF mapping generators on the throwaway class models: the golden output,
// that it compiles, that two models are both generated, the layer switches, TWE021, and plain
// operations as partial declarations.
#endregion

#region Design
// Task 585, operations in task 596. Both generators run in one compilation here, so the golden
// shows the domain output and the mapping side by side; in an app they run in web-domain and
// web-infrastructure. The mapping switch off stands for an app generated with postgres off (the
// template drops the property). Each TWE021 case changes one fact of a small valid model, so the
// message proves which rule fired. A Pre on an untyped operation is Ramani CM010 and never reaches
// this reader; the Pre TWE021 case uses Operation<T> so the condition is in the model. A missing
// operation body is CS8795 from the compiler, not TWE021. A many-valued parameter (0..*) emits
// IEnumerable<T> of the bound type, not IReadOnlyList<T>. A Returns emits the bound return type, a
// 0..1 parameter or return emits T?, and a many-valued return is TWE021. Each emit case compiles
// against a hand-written body, so the signature the generator writes is the one an author writes.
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

internal class DomainModelGenerators_Given_UnsupportedShapes
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_UnsupportedShapes>();

  private const string ValidModel = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;

    internal static class ProbeModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("Probe", static probe => probe
            .Apply(new DomainProfile.AggregateRoot())
            .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))
            .Attribute("Label", "string"))
          .Class("ProbeTag", static tag => tag
            .Apply(new DomainProfile.ValueObject())
            .Attribute("Label", "string"))
          .Composition
          (
            "Probe", "Tags", "0..*",
            "ProbeTag", "Probe", "1",
            wholeEnd: static end => end.Apply(new DomainProfile.Owned()),
            partEnd: static end => end.NonNavigable()
          )
          .Build();
    }
    """;

  private static string ProbeWith(string extraOnProbe) =>
    ValidModel.Replace
    (
      ".Attribute(\"Label\", \"string\"))\n      .Class(\"ProbeTag\"",
      ".Attribute(\"Label\", \"string\")\n            " + extraOnProbe + ")\n      .Class(\"ProbeTag\"",
      StringComparison.Ordinal
    );

  public static Task ValidProbe_Should_GenerateWithNoDiagnostic() =>
    ShouldGenerate(ValidModel);

  public static Task RecordsOn_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace("RecordEmission.Off", "RecordEmission.On", StringComparison.Ordinal), "records on");

  private static SortedDictionary<string, string> GenerateProbe(params string[] sources)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], .. sources],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
  }

  public static Task ReadOnly_Should_KeepConstructorAssignmentAndExplicitMapping()
  {
    string model = ProbeWith("""
      .Attribute("OriginalCount", "int", static count => count.Apply(new DomainProfile.ReadOnly()))
      .Attribute("CurrentCount", "int")
      """);
    SortedDictionary<string, string> generatedSortedDictionary = GenerateProbe(model);
    string domain = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"];
    domain.ShouldContain("OriginalCount = originalCount;");
    domain.ShouldContain("public int OriginalCount { get; }");
    domain.ShouldContain("public int CurrentCount { get; private set; }");
    string mapping = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("builder.Property(probe => probe.OriginalCount);");
    return Task.CompletedTask;
  }

  public static Task AggregateStorage_Should_EmitIndexDefaultsAndJsonbStringList()
  {
    string model = ProbeWith("""
      .Apply(new DomainProfile.Index("AgentPrincipalId, HumanPrincipalId", Unique: true, Filter: "\"Status\" IN (0, 1)"))
      .Attribute("AgentPrincipalId", "string")
      .Attribute("HumanPrincipalId", "string")
      .Attribute("Status", "int")
      .Attribute("GrantsAllPermissions", "bool", static flag => flag.Apply(new DomainProfile.Column(DefaultValue: false)))
      .Attribute("GrantedPermissionIds", "string", "0..*", static ids => ids
        .Apply(new DomainProfile.JsonbStringList("PermissionIdsConverter", "PermissionIdsComparer"))
        .Apply(new DomainProfile.Column(DefaultValueSql: "'[]'::jsonb")))
      """);
    const string configuration = """
      namespace TimeWarp.Architecture.DomainModel.Widgets.Infrastructure;

      public sealed partial class ProbeEntityTypeConfiguration
      {
        private static Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<IReadOnlyList<string>, string> PermissionIdsConverter => throw new NotImplementedException();
        private static Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<IReadOnlyList<string>> PermissionIdsComparer => throw new NotImplementedException();
      }
      """;
    SortedDictionary<string, string> generatedSortedDictionary = GenerateProbe(model, configuration);
    generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"].ShouldContain("IReadOnlyList<string> GrantedPermissionIds { get; private set; }");
    string mapping = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("""builder.HasIndex(probe => new { probe.AgentPrincipalId, probe.HumanPrincipalId }).IsUnique().HasFilter("\"Status\" IN (0, 1)");""");
    mapping.ShouldContain("builder.Property(probe => probe.GrantsAllPermissions).HasDefaultValue(false);");
    mapping.ShouldContain("""builder.Property(probe => probe.GrantedPermissionIds).HasColumnType("jsonb").HasConversion(PermissionIdsConverter, PermissionIdsComparer).HasDefaultValueSql("'[]'::jsonb").IsRequired();""");
    return Task.CompletedTask;
  }

  public static Task IndexFilterMember_Should_UseConfigurationPartialWithoutJsonbList()
  {
    string model = ProbeWith("""
      .Apply(new DomainProfile.Index("AgentPrincipalId, HumanPrincipalId", Unique: true, FilterMember: "OpenLinkIndexFilter"))
      .Attribute("AgentPrincipalId", "string")
      .Attribute("HumanPrincipalId", "string")
      .Attribute("Status", "int")
      """);
    const string configuration = """
      namespace TimeWarp.Architecture.DomainModel.Widgets.Infrastructure;

      public sealed partial class ProbeEntityTypeConfiguration
      {
        private static string OpenLinkIndexFilter => nameof(Domain.Probe.Status) + " IN (0, 1)";
      }
      """;
    string mapping = GenerateProbe(model, configuration)["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("public sealed partial class ProbeEntityTypeConfiguration");
    mapping.ShouldContain("builder.HasIndex(probe => new { probe.AgentPrincipalId, probe.HumanPrincipalId }).IsUnique().HasFilter(OpenLinkIndexFilter);");
    return Task.CompletedTask;
  }

  public static Task ConflictingIndexFilters_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Apply(new DomainProfile.Index("Id", Filter: "TRUE", FilterMember: "Predicate"))"""), "without Filter");

  public static Task InvalidIndexFilterMember_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Apply(new DomainProfile.Index("Id", FilterMember: "Predicate()"))"""), "valid FilterMember");

  public static Task AggregateValueObjectList_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("OtherTags", "ProbeTag", "0..*")"""), "multiplicity '0..*'");

  public static Task MultiValuedNonString_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("Counts", "int", "0..*", static counts => counts.Apply(new DomainProfile.JsonbStringList("ConvertCounts", "CompareCounts")))"""), "many-valued string");

  public static Task SingleOwnedPart_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace("\"Tags\", \"0..*\"", "\"Tags\", \"1\"", StringComparison.Ordinal), "whole role multiplicity");

  public static Task OptionalKey_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace(".Apply(new DomainProfile.ValueObject())", """
      .Apply(new DomainProfile.ValueObject())
      .Attribute("Note", "string", "0..1", static note => note.Apply(new DomainProfile.Column(Key: true)))
      """, StringComparison.Ordinal), "required «ValueObject»");

  public static Task OmitRequiredStringFromConstructor_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("Title", "string", static title => title.Apply(new DomainProfile.Column(OmitFromConstructor: true)))"""), "needs an optional or value-type entity attribute");

  public static Task ReadOnlyOmittedFromConstructor_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("Count", "int", static count => count.Apply(new DomainProfile.Column(OmitFromConstructor: true)).Apply(new DomainProfile.ReadOnly()))"""), "included in the constructor for «ReadOnly»");

  public static Task ReadOnlyDerivedAttribute_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("Count", "int", static count => count.Derived().Apply(new DomainProfile.ReadOnly()))"""), "included in the constructor for «ReadOnly»");

  public static Task ReadOnlyValueObjectAttribute_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace(".Apply(new DomainProfile.ValueObject())", """
      .Apply(new DomainProfile.ValueObject())
      .Attribute("Count", "int", static count => count.Apply(new DomainProfile.ReadOnly()))
      """, StringComparison.Ordinal), "included in the constructor for «ReadOnly»");

  public static Task EnumAsStringOnInt_Should_ReportTwe021() =>
    ShouldRefuse(ProbeWith(""".Attribute("Count", "int", static count => count.Apply(new DomainProfile.Column(EnumAsString: true)))"""), "needs an enum");

  public static Task MultiValuedAttribute_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace(".Attribute(\"Label\", \"string\"))\n      .Class(\"ProbeTag\"", ".Attribute(\"Label\", \"string\", \"0..*\"))\n      .Class(\"ProbeTag\"", StringComparison.Ordinal), "multiplicity '0..*'");

  public static Task MissingId_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace(".Attribute(\"Id\", \"WidgetId\", static id => id.Apply(new DomainProfile.Id()))", "", StringComparison.Ordinal), "exactly one «Id»");

  public static Task IdThatIsNotATypedId_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace("\"Id\", \"WidgetId\"", "\"Id\", \"System.Guid\"", StringComparison.Ordinal), "[TypedId]");

  public static Task NavigablePartEnd_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace("partEnd: static end => end.NonNavigable()", "partEnd: null", StringComparison.Ordinal), "non-navigable part end");

  public static Task Aggregation_Should_ReportTwe021() =>
    ShouldRefuse(ValidModel.Replace(".Composition", ".Aggregation", StringComparison.Ordinal), "not a composition");

  public static Task MaxLengthOnInt_Should_ReportTwe021() =>
    ShouldRefuse
    (
      ValidModel.Replace(".Attribute(\"Label\", \"string\"))\n      .Class(\"ProbeTag\"", ".Attribute(\"Count\", \"int\", static count => count.Apply(new DomainProfile.Column(MaxLength: 4))))\n      .Class(\"ProbeTag\"", StringComparison.Ordinal),
      "apply only to string"
    );

  public static Task OperationPre_Should_ReportTwe021() =>
    ShouldRefuse
    (
      ProbeWith(".Operation<Probe>(\"Rename\", static rename => rename.Parameter(\"name\", \"string\").Pre(\"Always\", static probe => true))"),
      "declares a Pre"
    );

  public static Task OperationGuarded_Should_ReportTwe021() =>
    ShouldRefuse
    (
      ProbeWith(".Operation<Probe>(\"Rename\", static rename => rename.Parameter(\"name\", \"string\").Guarded())"),
      "is guarded"
    );

  public static Task OperationWithoutBody_Should_BeCs8795()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], ProbeWith(".Operation(\"Rename\", static rename => rename.Parameter(\"name\", \"string\"))")],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"]
      .ShouldContain("public partial void Rename(string name);");
    string error = DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldHaveSingleItem();
    error.ShouldContain("CS8795");
    error.ShouldContain("Rename");
    return Task.CompletedTask;
  }

  public static Task OperationMultiValuedParameter_Should_EmitIEnumerable()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [
        DomainModelGeneratorTestFixture.ModelSources()[0],
        ProbeWith(".Operation(\"SetLabels\", static setLabels => setLabels.Parameter(\"labels\", \"string\", \"0..*\"))"),
        """
        namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;

        public sealed partial class Probe
        {
          public partial void SetLabels(global::System.Collections.Generic.IEnumerable<string> labels)
          {
          }
        }
        """,
      ],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"]
      .ShouldContain("public partial void SetLabels(global::System.Collections.Generic.IEnumerable<string> labels);");
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task OperationReturns_Should_EmitBoundReturnType() =>
    ShouldEmitOperation
    (
      ".Operation(\"Describe\", static describe => describe.Returns(\"string\"))",
      "public partial string Describe();",
      "public partial string Describe() => Label;"
    );

  public static Task OperationOptionalParameterAndReturn_Should_EmitNullable() =>
    ShouldEmitOperation
    (
      ".Operation(\"Find\", static find => find.Parameter(\"name\", \"string\", \"0..1\").Returns(\"string\", \"0..1\"))",
      "public partial string? Find(string? name);",
      "public partial string? Find(string? name) => name;"
    );

  public static Task OperationManyValuedReturn_Should_ReportTwe021() =>
    ShouldRefuse
    (
      ProbeWith(".Operation(\"Labels\", static labels => labels.Returns(\"string\", \"0..*\"))"),
      "returns multiplicity '0..*'"
    );

  public static Task OperationWithBody_Should_Compile()
  {
    (_, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [
        DomainModelGeneratorTestFixture.ModelSources()[0],
        ProbeWith(".Operation(\"Rename\", static rename => rename.Parameter(\"name\", \"string\"))"),
        """
        namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;

        public sealed partial class Probe
        {
          public partial void Rename(string name)
          {
          }
        }
        """,
      ],
      domain: true,
      entityTypeConfiguration: true
    );

    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private static Task ShouldEmitOperation(string operation, string declaration, string body)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [
        DomainModelGeneratorTestFixture.ModelSources()[0],
        ProbeWith(operation),
        "namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;\n\npublic sealed partial class Probe\n{\n  " + body + "\n}\n",
      ],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"]
      .ShouldContain(declaration);
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private static Task ShouldGenerate(string model)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).Keys.ShouldBe
    (
      [
        "TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs",
        "TimeWarp.Architecture.DomainModel.Widgets.Domain.ProbeTag.g.cs",
        "TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs",
      ]
    );
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private static Task ShouldRefuse(string model, string rule)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model],
      domain: true,
      entityTypeConfiguration: true
    );

    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("TWE021");
    diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain(rule);
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).ShouldBeEmpty();
    return Task.CompletedTask;
  }
}
