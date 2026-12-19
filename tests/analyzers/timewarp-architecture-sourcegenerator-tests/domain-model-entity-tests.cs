#region Purpose
// Pins the record attributes, namespace and snapshot constructor options for non-root entities.
#endregion

#region Design
// Compile the entity and a value object together without the EF generator, as in timewarp-identity.
// Each option changes independently so the other default stays covered.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelGenerators_Given_Entity
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_Entity>();

  private const string EntityModel = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;

    internal static class ProbeModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("Probe", static probe => probe
            .Apply(new DomainProfile.Entity())
            .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))
            .Attribute("Label", "string"))
          .Class("ProbeTag", static tag => tag
            .Apply(new DomainProfile.ValueObject())
            .Attribute("Label", "string"))
          .Build();
    }
    """;

  public static Task Entity_Should_DefaultToDomainAndZeroVersion()
  {
    string source = GenerateProbe(EntityModel)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"];

    source.ShouldContain("namespace TimeWarp.Architecture.DomainModel.Widgets.Domain;");
    source.ShouldContain("string label\n  ) : base(id)");
    return Task.CompletedTask;
  }

  public static Task Entity_Should_EmitRecordAttributesAndValueObjectLists()
  {
    string model = EntityModel.Replace
    (
      """.Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))""",
      """
      .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))
      .Attribute("RegisteredWith", "Registration")
      .Attribute("EntraAcceptedTenants", "AcceptedTenant", "0..*")
      .Attribute("Tags", "ProbeTag", "1..*")
      """,
      StringComparison.Ordinal
    ) + """

      public sealed record Registration(string Provider);
      public sealed record AcceptedTenant(string Name);
      """;
    string source = GenerateProbe(model)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"];

    source.ShouldContain("public global::TimeWarp.Architecture.DomainModel.Widgets.Registration RegisteredWith { get; private set; }");
    source.ShouldContain("public global::System.Collections.Generic.IReadOnlyList<global::TimeWarp.Architecture.DomainModel.Widgets.AcceptedTenant> EntraAcceptedTenants { get; private set; }");
    source.ShouldContain("public global::System.Collections.Generic.IReadOnlyList<ProbeTag> Tags { get; private set; }");
    source.ShouldContain("EntraAcceptedTenants = entraAcceptedTenants;");
    return Task.CompletedTask;
  }

  public static Task UseHolderNamespace_Should_IncludeValueObjectsWithoutChangingVersion()
  {
    string model = EntityModel.Replace("Entity()", "Entity(UseHolderNamespace: true)", StringComparison.Ordinal);
    SortedDictionary<string, string> generatedSortedDictionary = GenerateProbe(model);
    string source = generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.Probe.g.cs"];

    source.ShouldContain("namespace TimeWarp.Architecture.DomainModel.Widgets;");
    source.ShouldContain("string label\n  ) : base(id)");
    generatedSortedDictionary["TimeWarp.Architecture.DomainModel.Widgets.ProbeTag.g.cs"].ShouldContain("namespace TimeWarp.Architecture.DomainModel.Widgets;");
    return Task.CompletedTask;
  }

  public static Task StoreOwnedVersion_Should_ForwardTrailingVersionToBase()
  {
    string model = EntityModel.Replace("Entity()", "Entity(StoreOwnedVersion: true)", StringComparison.Ordinal);
    string source = GenerateProbe(model)["TimeWarp.Architecture.DomainModel.Widgets.Domain.Probe.g.cs"];

    source.ShouldContain("string label,\n    long version\n  ) : base(id, version)");
    source.ShouldNotContain("IAggregateRoot");
    return Task.CompletedTask;
  }

  private static SortedDictionary<string, string> GenerateProbe(string model)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model],
      domain: true,
      entityTypeConfiguration: false,
      withEntityFrameworkCore: false
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    return DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
  }
}
