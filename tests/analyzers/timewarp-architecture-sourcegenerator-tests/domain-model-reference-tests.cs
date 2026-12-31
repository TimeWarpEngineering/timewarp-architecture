#region Purpose
// Resolve property references independently of model discovery order and reject unsafe policies.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelReferences
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelReferences>();

  private const string Target = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;
    internal static class OrdersModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("orders")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("Order", static order => order
            .Apply(new DomainProfile.AggregateRoot())
            .Apply(new DomainProfile.ExportKey())
            .Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id())))
          .Build();
    }
    """;

  private const string Source = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;
    internal static class GadgetsModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("gadgets")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("Gadget", static gadget => gadget
            .Apply(new DomainProfile.Entity())
            .Attribute("Id", "GadgetId", static id => id.Apply(new DomainProfile.Id()))
            .Attribute("CustomerId", "CustomerId")
            .Attribute("PreviousId", "OrderId", static previous => previous.Apply(new DomainProfile.Reference("orders", "Order", "Previous", "Id", DomainProfile.ReferencePolicy.Logical)))
            .Attribute("OrderId", "OrderId", "0..1", static link => link.Apply(new DomainProfile.Reference("orders", "Order", "Order", "Id", DomainProfile.ReferencePolicy.CascadeWhileLinked))))
          .Build();
    }
    """;

  private const string Import = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;
    internal static class GadgetsModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("gadgets")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("Gadget", static gadget => gadget
            .Apply(new DomainProfile.Entity())
            .Attribute("Id", "GadgetId", static id => id.Apply(new DomainProfile.Id()))
            .Attribute("OwnerId", "CustomerId", static owner => owner.Apply(new DomainProfile.Reference("customers", "Customer", "Owner", "Id", DomainProfile.ReferencePolicy.Logical))))
          .Build();
    }
    """;

  public static Task Logical_reference_binds_only_one_matching_export()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation compilation) = Run([Import]);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(compilation).ShouldBeEmpty();
    SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    generated.Values.ShouldContain(text => text.Contains("OwnerId", StringComparison.Ordinal));
    generated.Keys.ShouldNotContain(name => name.EndsWith(".GadgetReferences.g.cs", StringComparison.Ordinal));

    Refuses("missing or ambiguous", Import.Replace("Customer\"", "Absent\"", StringComparison.Ordinal));
    Refuses("missing or ambiguous", Import.Replace("CustomerId", "OrderId", StringComparison.Ordinal));
    string local = Target.Replace("orders", "customers", StringComparison.Ordinal).Replace("Order", "Customer", StringComparison.Ordinal);
    Refuses("missing or ambiguous", Import, local);
    Refuses("Logical on a required reference", Import.Replace("\"CustomerId\", ", "\"CustomerId\", \"0..1\", ", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static Task Export_requires_one_tag_and_a_typed_identity()
  {
    const string export = ".Apply(new DomainProfile.ExportKey())";
    Refuses("single «ExportKey»", Target.Replace(export, export + export, StringComparison.Ordinal));
    string value = Target.Replace("AggregateRoot()", "ValueObject()", StringComparison.Ordinal)
      .Replace(""".Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id()))""", """.Attribute("Name", "string")""", StringComparison.Ordinal);
    Refuses("single «ExportKey»", value);
    return Task.CompletedTask;
  }

  public static Task Both_orders_bind_existing_property_once()
  {
    foreach (string[] sources in new string[][] { [Source, Target], [Target, Source] })
    {
      (GeneratorDriverRunResult generatorDriverRunResult, Compilation compilation) = Run(sources);
      generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
      DomainModelGeneratorTestFixture.Errors(compilation).ShouldBeEmpty();
      SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
      string mapping = generated.Single(pair => pair.Key.EndsWith(".GadgetReferences.g.cs", StringComparison.Ordinal)).Value;
      mapping.ShouldContain("HasForeignKey(entity => entity.OrderId)");
      mapping.ShouldContain("IsRequired(false).OnDelete(DeleteBehavior.Cascade)");
      mapping.ShouldNotContain("PreviousId");
      mapping.ShouldNotContain("CustomerId");
      generated.Keys.ShouldNotContain(name => name.Contains("Ownership", StringComparison.Ordinal));
      generated.Values.ShouldContain(text => text.Contains("TimeWarp.Domain.Key:orders:Order.Id", StringComparison.Ordinal));
    }

    return Task.CompletedTask;
  }

  public static Task Invalid_ends_refuse_mapping()
  {
    Refuses("missing or ambiguous", Source);
    Refuses("missing or ambiguous", Source, Target, Target.Replace("OrdersModel", "MoreOrdersModel", StringComparison.Ordinal)
      .Replace("Order\"", "Widget\"", StringComparison.Ordinal));
    Refuses("compatible key", Source, Target.Replace("OrderId", "WidgetId", StringComparison.Ordinal));
    Refuses("compatible key", Source.Replace("\"Order\", \"Previous\"", "\"Absent\", \"Previous\"", StringComparison.Ordinal), Target);
    Refuses("role matching", Source.Replace("\"Previous\"", "\"Bad\"", StringComparison.Ordinal), Target);
    Refuses("target key", Source.Replace("\"Previous\", \"Id\"", "\"Previous\", \"Code\"", StringComparison.Ordinal), Target);
    Refuses("optional", Source.Replace("\"0..1\", ", "", StringComparison.Ordinal), Target);
    Refuses("non-root", Source.Replace("DomainProfile.Entity()", "DomainProfile.AggregateRoot()", StringComparison.Ordinal), Target);
    Refuses("duplicate", Source.Replace("link.Apply", "link.Apply(new DomainProfile.Reference(\"orders\", \"Order\", \"Order\", \"Id\", DomainProfile.ReferencePolicy.Logical)).Apply", StringComparison.Ordinal), Target);
    return Task.CompletedTask;
  }

  private static void Refuses(string message, params string[] sources)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = Run(sources);
    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.Id == "TWE021" && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains(message, StringComparison.Ordinal));
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).Keys.ShouldNotContain(name => name.EndsWith(".GadgetReferences.g.cs", StringComparison.Ordinal));
  }

  private static (GeneratorDriverRunResult, Compilation) Run(string[] sources) =>
    DomainModelGeneratorTestFixture.Run([DomainModelGeneratorTestFixture.ModelSources()[0], .. sources], domain: true, entityTypeConfiguration: true);
}
