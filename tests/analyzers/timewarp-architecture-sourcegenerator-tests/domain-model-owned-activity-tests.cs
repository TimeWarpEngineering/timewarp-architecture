#region Purpose
// Compile a factory-created owned record and pin its key, nullable columns and enum storage.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelGenerators_Given_OwnedActivity
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_OwnedActivity>();

  public static Task Activity_Should_EmitPrivateConstructorAndOwnedKey()
  {
    const string model = """
      namespace TimeWarp.Architecture.DomainModel.Widgets;

      internal static class ProbeModel
      {
        public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
          global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
            .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
            .ApplyProfile<DomainProfile>()
            .Enumeration("ProbeStatus", static status => status.Literal("Open").Literal("Closed"))
            .Class("Probe", static probe => probe
              .Apply(new DomainProfile.AggregateRoot())
              .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))
              .Attribute("Status", "ProbeStatus", static status => status.Apply(new DomainProfile.Column(MaxLength: 32, EnumAsString: true))))
            .Class("ProbeTag", static tag => tag
              .Apply(new DomainProfile.ValueObject(PrivateConstructor: true))
              .Attribute("Sequence", "int", static sequence => sequence.Apply(new DomainProfile.Column(Key: true)))
              .Attribute("Previous", "ProbeStatus", "0..1", static previous => previous.Apply(new DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
              .Attribute("Note", "string", "0..1", static note => note.Apply(new DomainProfile.Column(MaxLength: 64)))
              .Attribute("Summary", "string", static summary => summary.Derived())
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
    const string body = """
      namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;

      public sealed partial record ProbeTag
      {
        internal static ProbeTag Create(int sequence, string label) => new(sequence, null, null, label);

        public partial string Summary => Note ?? Label;
      }
      """;
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model, body],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    string recordSource = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Domain.ProbeTag.g.cs"];
    recordSource.ShouldContain("private ProbeTag(int sequence, ProbeStatus? previous, string? note, string label)");
    recordSource.ShouldNotContain("public ProbeTag(");
    recordSource.ShouldContain("public partial string Summary { get; }");
    recordSource.ShouldContain("if (note is not null)");
    recordSource.ShouldContain("const int PreviousMaxLength = 32;");
    string mapping = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("tagsBuilder.HasKey(ProbeIdColumn, nameof(global::TimeWarp.Architecture.DomainModel.Widgets.Domain.ProbeTag.Sequence));");
    mapping.ShouldContain("tagsBuilder.Property(entry => entry.Sequence).ValueGeneratedNever();");
    mapping.ShouldContain("tagsBuilder.Ignore(entry => entry.Summary);");
    mapping.ShouldContain("tagsBuilder.Property(entry => entry.Previous).HasConversion<string>().HasMaxLength(global::TimeWarp.Architecture.DomainModel.Widgets.Domain.ProbeTag.PreviousMaxLength);");
    mapping.ShouldContain("builder.Property(probe => probe.Status).HasConversion<string>().HasMaxLength(global::TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.StatusMaxLength);");
    return Task.CompletedTask;
  }

  public static Task UnmarkedKey_Should_IncludeOnlyRequiredStoredAttributes()
  {
    const string model = """
      namespace TimeWarp.Architecture.DomainModel.Widgets;

      internal static class ProbeModel
      {
        public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
          global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
            .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
            .ApplyProfile<DomainProfile>()
            .Class("Probe", static probe => probe
              .Apply(new DomainProfile.AggregateRoot())
              .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id())))
            .Class("ProbeTag", static tag => tag
              .Apply(new DomainProfile.ValueObject())
              .Attribute("Sequence", "int")
              .Attribute("Note", "string", "0..1")
              .Attribute("Summary", "string", static summary => summary.Derived()))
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
    const string body = """
      namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;

      public sealed partial record ProbeTag
      {
        public partial string Summary => Note ?? string.Empty;
      }
      """;
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model, body],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    string mapping = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)
      ["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.ProbeEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("tagsBuilder.HasKey(ProbeIdColumn, nameof(global::TimeWarp.Architecture.DomainModel.Widgets.Domain.ProbeTag.Sequence));");
    mapping.ShouldContain("tagsBuilder.Property(entry => entry.Sequence).ValueGeneratedNever();");
    mapping.ShouldContain("tagsBuilder.Property(entry => entry.Note);");
    mapping.ShouldContain("tagsBuilder.Ignore(entry => entry.Summary);");
    return Task.CompletedTask;
  }
}
