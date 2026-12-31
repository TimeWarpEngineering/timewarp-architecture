#region Purpose
// Pins strict ownership generation: the teaching Tenant, Order, Customer and Line model, and the
// graphs TWE022 refuses.
#endregion

#region Design
// Task 724. The throwaway ids TenantId, OrderId and CustomerId live beside WidgetId, and again
// in the Orders and SelfTenants namespaces. Those two sets are separate id assemblies: the EF
// converter name is the simple type name, so one compilation cannot hold both. The teaching and
// self-association models are the files the ownership teaching library compiles. They are not added to
// ModelSources, so the value-object goldens stay the non-strict first cut. A legacy run of those
// sources must not emit an ownership document.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelOwnership_Given_StrictModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelOwnership_Given_StrictModel>();

  public static Task TeachingModel_Should_EmitIdsPoliciesAndConventionCascade()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = Run(ReadModel("orders/orders-model.cs"));
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);

    string order = generated["TimeWarp.Architecture.DomainModel.Orders.Domain.Order.g.cs"];
    order.ShouldContain("public global::TimeWarp.Architecture.DomainModel.Orders.TenantId TenantId { get; private set; }");
    order.ShouldContain("public global::TimeWarp.Architecture.DomainModel.Orders.CustomerId CustomerId { get; private set; }");
    order.ShouldContain("IReadOnlyList<Line> Lines");
    order.ShouldNotContain("IReadOnlyList<Order>");
    order.ShouldContain("TenantId tenantId");
    order.ShouldContain("CustomerId customerId");
    generated["TimeWarp.Architecture.DomainModel.Orders.Domain.Tenant.g.cs"].ShouldNotContain("IReadOnlyList<Order>");
    generated["TimeWarp.Architecture.DomainModel.Orders.Domain.Customer.g.cs"].ShouldContain("TenantId TenantId { get; private set; }");
    generated["TimeWarp.Architecture.DomainModel.Orders.Domain.Line.g.cs"].ShouldNotContain("OrderId");

    string configuration = generated["TimeWarp.Architecture.DomainModel.Orders.Infrastructure.OrderEntityTypeConfiguration.g.cs"];
    configuration.ShouldContain(".OnDelete(global::Microsoft.EntityFrameworkCore.DeleteBehavior.Restrict)");
    configuration.ShouldContain(".OnDelete(global::Microsoft.EntityFrameworkCore.DeleteBehavior.NoAction)");
    configuration.ShouldContain("OwnsMany");
    configuration.ShouldContain(".WithMany()");
    Count(configuration, ".WithOne()").ShouldBe(1);
    configuration.ShouldNotContain("ClientSetNull");
    configuration.ShouldNotContain("ClientNoAction");
    int onDelete = Count(configuration, ".OnDelete(");
    onDelete.ShouldBe(3);
    configuration.ShouldContain(".HasForeignKey(part => part.OrderId)");
    configuration.ShouldContain("DeleteBehavior.Cascade");
    configuration.ShouldContain("TimeWarp:Composition");
    string line = generated["TimeWarp.Architecture.DomainModel.Orders.Infrastructure.OrderLineEntityTypeConfiguration.g.cs"];
    line.ShouldContain(".HasKey(orderLine => orderLine.Id)");
    line.ShouldContain("OrderLineId.From(value)");
    line.ShouldContain("OrderId.From(value)");

    string guards = generated["TimeWarp.Architecture.DomainModel.Orders.Infrastructure.OrdersOwnershipGuards.g.cs"];
    guards.ShouldContain("BEFORE UPDATE OF");
    guards.ShouldContain("OrderId");
    guards.ShouldContain("OrderLine_owner_immutable");
    guards.ShouldContain("IS DISTINCT FROM");
    guards.ShouldContain("composition owner is immutable");
    guards.ShouldContain("public static class");

    string ownership = generated["TimeWarp.Architecture.DomainModel.Orders.Domain.OrdersOwnership.g.cs"];
    ownership.ShouldContain("TenantClassification = \"ApplicationRoot\"");
    ownership.ShouldContain("OrderClassification = \"Aggregation\"");
    ownership.ShouldContain("OrderOwner = \"Tenant\"");
    ownership.ShouldContain("OrderPolicy = \"Restrict\"");
    ownership.ShouldContain("OrderEf = \"Restrict\"");
    ownership.ShouldContain("OrderOrigin = \"Default\"");
    ownership.ShouldContain("CustomerClassification = \"Aggregation\"");
    ownership.ShouldContain("LineClassification = \"Composition\"");
    ownership.ShouldContain("LinePolicy = \"Cascade\"");
    ownership.ShouldContain("LineEf = \"\"");
    ownership.ShouldContain("LineOrigin = \"Convention\"");
    ownership.ShouldContain("OrderLineClassification = \"Composition\"");
    ownership.ShouldContain("OrderLineOwner = \"Order\"");
    ownership.ShouldContain("OrderLineEf = \"Cascade\"");
    ownership.ShouldContain("OrderCustomerPolicy = \"NoAction\"");
    ownership.ShouldContain("OrderCustomerEf = \"NoAction\"");
    ownership.ShouldContain("OrderCustomerOrigin = \"Default\"");
    return Task.CompletedTask;
  }

  public static Task OptionalAssociation_Should_EmitClientNoAction()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = Run(OptionalModel);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    string configuration = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)["TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.OrderEntityTypeConfiguration.g.cs"];
    configuration.ShouldContain(".IsRequired(false)");
    configuration.ShouldContain(".OnDelete(global::Microsoft.EntityFrameworkCore.DeleteBehavior.ClientNoAction)");
    string ownership = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult)["TimeWarp.Architecture.DomainModel.Widgets.Domain.OrdersOwnership.g.cs"];
    ownership.ShouldContain("OrderCustomerPolicy = \"NoAction\"");
    ownership.ShouldContain("OrderCustomerEf = \"ClientNoAction\"");
    return Task.CompletedTask;
  }

  public static Task SelfAssociation_Should_StayAReference()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = Run(ReadModel("self/self-tenants-model.cs"));
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    string configuration = generated["TimeWarp.Architecture.DomainModel.SelfTenants.Infrastructure.TenantEntityTypeConfiguration.g.cs"];
    configuration.ShouldContain(".WithOne()");
    configuration.ShouldNotContain(".WithMany()");
    configuration.ShouldContain(".IsRequired(false)");
    configuration.ShouldContain(".OnDelete(global::Microsoft.EntityFrameworkCore.DeleteBehavior.ClientNoAction)");
    string ownership = generated["TimeWarp.Architecture.DomainModel.SelfTenants.Domain.SelfTenantsOwnership.g.cs"];
    ownership.ShouldContain("TenantClassification = \"ApplicationRoot\"");
    ownership.ShouldContain("TenantTenantEf = \"ClientNoAction\"");
    ownership.ShouldNotContain("does not reach");
    generated.Keys.Any(hint => hint.Contains("OwnershipGuards", StringComparison.Ordinal)).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task LegacyValueObjects_Should_StayOnTheFirstCut()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = DomainModelGeneratorTestFixture.Run
    (
      DomainModelGeneratorTestFixture.ModelSources(),
      domain: true,
      entityTypeConfiguration: true
    );
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).Keys
      .Any(hint => hint.Contains("Ownership", StringComparison.Ordinal)).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task MissingOwner_Should_ReportTwe022() =>
    Refuse(RootlessModel, "has no owner and is not «ApplicationRoot»");

  public static Task SameTypeOwnership_Should_ReportTwe022() =>
    Refuse(SameTypeModel, "same-type ownership requires");

  public static async Task RecursiveOwnership_Should_RequireAnExclusiveRootedPair()
  {
    string model = ReadModel("folders/folders-model.cs");
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation compilation) = Run(model);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(compilation).ShouldBeEmpty();
    SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    generated["TimeWarp.Architecture.DomainModel.Folders.Domain.FoldersOwnership.g.cs"].ShouldContain("Container or Folder");
    generated["TimeWarp.Architecture.DomainModel.Folders.Infrastructure.FoldersOwnershipGuards.g.cs"].ShouldContain("WITH RECURSIVE");
    await Refuse(model.Replace(".Apply(new DomainProfile.ApplicationRoot())", "", StringComparison.Ordinal), "optional application root");
    await Refuse(model.Replace("\"Container\", \"0..1\"", "\"Container\", \"1\"", StringComparison.Ordinal), "optional application root");
    await Refuse(EntityCompositionModel.Replace("\"Tenant\", \"Lines\"", "\"Line\", \"Lines\"", StringComparison.Ordinal), "same-type ownership");
  }

  public static Task Cycle_Should_ReportTwe022() =>
    Refuse(CycleModel, "does not reach an application root");

  public static Task TwoOwners_Should_ReportTwe022() =>
    Refuse(TwoOwnersModel, "has owners");

  public static Task NestedValueObject_Should_ShareRootSchemaWithEntityAndBothGuards()
  {
    string model = Model("NestedModel", Tenant.Replace("AggregateRoot()", "AggregateRoot(Schema: \"sales\")", StringComparison.Ordinal) + """
        .Class("Line", static line => line
          .Apply(new DomainProfile.Entity())
          .Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Sku", "string"))
        .Class("Note", static note => note
          .Apply(new DomainProfile.ValueObject())
          .Attribute("Text", "string"))
        .Composition(
          "Tenant", "Lines", "0..*", "Line", "Tenant", "1",
          wholeEnd: static end => end.Apply(new DomainProfile.Owned(Table: "order_lines")),
          partEnd: static end => end.NonNavigable())
        .Composition(
          "Line", "Notes", "0..*", "Note", "Line", "1",
          partEnd: static end => end.NonNavigable())
    """);
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = Run(model);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generated = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    const string infrastructure = "TimeWarp.Architecture.DomainModel.Widgets.Infrastructure.";
    string configuration = generated[infrastructure + "LineEntityTypeConfiguration.g.cs"];
    configuration.ShouldContain("SchemaName = \"sales\"");
    configuration.ShouldContain("TableName = \"order_lines\"");
    configuration.ShouldContain("NotesTableName = \"Note\"");
    configuration.ShouldContain("builder.ToTable(TableName, SchemaName)");
    configuration.ShouldContain("notesBuilder.ToTable(NotesTableName, SchemaName)");
    string guards = generated[infrastructure + "OrdersOwnershipGuards.g.cs"].Replace("\\\"", "\"", StringComparison.Ordinal);
    foreach (string table in new[] { "order_lines", "Note" })
    {
      guards.ShouldContain($"CREATE OR REPLACE FUNCTION \"sales\".\"{table}_reject_owner_reparent\"()");
      guards.ShouldContain($"ON \"sales\".\"{table}\" FOR EACH ROW EXECUTE FUNCTION \"sales\".\"{table}_reject_owner_reparent\"()");
    }

    return Task.CompletedTask;
  }

  public static Task EntityTable_Should_ReportTwe022() =>
    Refuse(EntityCompositionModel.Replace("Entity()", "Entity(Table: \"order_lines\")", StringComparison.Ordinal), "Set «Owned» Table on the whole end 'Tenant.Lines'");

  public static Task EntitySchema_Should_ReportTwe022() =>
    Refuse(EntityCompositionModel.Replace("Entity()", "Entity(Schema: \"sales\")", StringComparison.Ordinal), "Schema on the «AggregateRoot»");

  public static Task OptionalEntityOwner_Should_ReportTwe022() =>
    Refuse(EntityCompositionModel.Replace("\"Tenant\", \"1\"", "\"Tenant\", \"0..1\"", StringComparison.Ordinal), "an owner multiplicity is 1");

  public static Task AggregatePart_Should_ReportTwe022() =>
    Refuse(EntityCompositionModel.Replace("DomainProfile.Entity()", "DomainProfile.AggregateRoot()", StringComparison.Ordinal), "composes an «AggregateRoot»");

  public static Task RestrictEntityComposition_Should_ReportTwe022() =>
    Refuse(EntityCompositionModel.Replace("partEnd: static end => end.NonNavigable())",
      "partEnd: static end => end.NonNavigable(), configure: static association => association.Apply(new DomainProfile.Delete(DomainProfile.DeleteBehavior.Restrict)))",
      StringComparison.Ordinal), "requires Cascade");

  public static Task InvalidEntityIdentity_Should_RejectGeneration()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = Run(EntityCompositionModel.Replace("OrderId", "string", StringComparison.Ordinal));
    generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("[TypedId]", StringComparison.Ordinal));
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Reference_colliding_with_association_fk_should_report_Twe022() =>
    Refuse(OptionalModel.Replace(
      """.Attribute("Note", "string")""",
      """.Attribute("CustomerId", "CustomerId", static link => link.Apply(new DomainProfile.Reference("customers", "Customer", "Customer", "Id", DomainProfile.ReferencePolicy.Logical)))""",
      StringComparison.Ordinal), "'Order' already has an attribute named 'CustomerId'");

  public static Task NavigableAssociation_Should_ReportTwe022() =>
    Refuse(NavigableAssociationModel, "both ends non-navigable");

  public static Task ManyToMany_Should_ReportTwe022() =>
    Refuse(ManyToManyModel, "both ends many-valued");

  public static Task CascadeAssociation_Should_ReportTwe022() =>
    Refuse(CascadeAssociationModel, "cannot cascade");

  public static Task OptionalRestrict_Should_ReportTwe022() =>
    Refuse(OptionalRestrictModel, "optional association");

  public static Task AggregationNoAction_Should_ReportTwe022() =>
    Refuse(AggregationNoActionModel, "NoAction is not allowed on an aggregation");

  public static Task NullableOwner_Should_ReportTwe022() =>
    Refuse(NullableOwnerModel, "an owner multiplicity is 1");

  public static Task ApplicationRootWithOwner_Should_ReportTwe022() =>
    Refuse(RootWithOwnerModel, "also has an owner");

  private static Task Refuse(string model, string fragment)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, _) = Run(model);
    Diagnostic[] diagnostics = [.. generatorDriverRunResult.Diagnostics];
    diagnostics.ShouldNotBeEmpty();
    diagnostics.ShouldAllBe(diagnostic => diagnostic.Id == "TWE022");
    string.Join('\n', diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture))).ShouldContain(fragment);
    DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  private static string ReadModel(string relativePath) =>
    File.ReadAllText(Path.Combine(
      DomainModelGeneratorTestFixture.RepoRoot(),
      "tests/container-apps/web/ownership-teaching",
      relativePath));

  private static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) Run(string model) =>
    DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model],
      domain: true,
      entityTypeConfiguration: true
    );

  private static int Count(string text, string fragment)
  {
    int count = 0;
    int index = 0;
    while ((index = text.IndexOf(fragment, index, StringComparison.Ordinal)) >= 0)
    {
      count++;
      index += fragment.Length;
    }

    return count;
  }

  private static string Model(string name, string body) =>
    "namespace TimeWarp.Architecture.DomainModel.Widgets;\n\n" +
    "internal static class " + name + "\n{\n" +
    "  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>\n" +
    "    global::TimeWarp.Ramani.Classes.ClassModel.Named(\"Orders\")\n" +
    "      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)\n" +
    "      .ApplyProfile<DomainProfile>()\n" +
    body +
    "      .Build();\n}\n";

  private const string Tenant = """
        .Class("Tenant", static tenant => tenant
          .Apply(new DomainProfile.AggregateRoot())
          .Apply(new DomainProfile.ApplicationRoot())
          .Attribute("Id", "TenantId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
    """;

  private const string Customer = """
        .Class("Customer", static customer => customer
          .Apply(new DomainProfile.AggregateRoot())
          .Attribute("Id", "CustomerId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
    """;

  private const string Order = """
        .Class("Order", static order => order
          .Apply(new DomainProfile.AggregateRoot())
          .Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Note", "string"))
    """;

  private const string QuietEnds = """
        wholeEnd: static end => end.NonNavigable(),
        partEnd: static end => end.NonNavigable()
    """;

  private static readonly string OptionalModel = Model("OptionalModel", Tenant + Customer + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Aggregation("Tenant", "Customers", "0..*", "Customer", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Association(
          "Order", "Customer", "0..1", "Customer", "Orders", "0..*",
          end1: static end => end.NonNavigable(),
          end2: static end => end.NonNavigable())
    """);

  private static readonly string RootlessModel = Model("RootlessModel", Tenant + Order);

  private static readonly string SameTypeModel = Model("SameTypeModel", Tenant + """
        .Aggregation("Tenant", "Parent", "0..1", "Tenant", "Children", "1",
    """ + QuietEnds + ")");

  private static readonly string CycleModel = Model("CycleModel", """
        .Class("Left", static left => left
          .Apply(new DomainProfile.AggregateRoot())
          .Attribute("Id", "TenantId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
        .Class("Right", static right => right
          .Apply(new DomainProfile.AggregateRoot())
          .Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
        .Aggregation("Left", "Rights", "0..*", "Right", "Left", "1",
    """ + QuietEnds + """
        )
        .Aggregation("Right", "Lefts", "0..*", "Left", "Right", "1",
    """ + QuietEnds + ")");

  private static readonly string TwoOwnersModel = Model("TwoOwnersModel", Tenant + """
        .Class("House", static house => house
          .Apply(new DomainProfile.AggregateRoot())
          .Apply(new DomainProfile.ApplicationRoot())
          .Attribute("Id", "CustomerId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
    """ + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Aggregation("House", "Orders", "0..*", "Order", "House", "1",
    """ + QuietEnds + ")");

  private static readonly string EntityCompositionModel = Model("EntityCompositionModel", Tenant + """
        .Class("Line", static line => line
          .Apply(new DomainProfile.Entity())
          .Attribute("Id", "OrderId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Sku", "string"))
        .Composition(
          "Tenant", "Lines", "0..*", "Line", "Tenant", "1",
          partEnd: static end => end.NonNavigable())
    """);

  private static readonly string NavigableAssociationModel = Model("NavigableModel", Tenant + Customer + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Aggregation("Tenant", "Customers", "0..*", "Customer", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Association("Order", "Customer", "1", "Customer", "Orders", "0..*")
    """);

  private static readonly string ManyToManyModel = Model("ManyModel", Tenant + """
        .Class("Customer", static customer => customer
          .Apply(new DomainProfile.AggregateRoot())
          .Apply(new DomainProfile.ApplicationRoot())
          .Attribute("Id", "CustomerId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
        .Association(
          "Tenant", "Customers", "0..*", "Customer", "Tenants", "0..*",
          end1: static end => end.NonNavigable(),
          end2: static end => end.NonNavigable())
    """);

  private static readonly string CascadeAssociationModel = Model("CascadeModel", Tenant + Customer + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Aggregation("Tenant", "Customers", "0..*", "Customer", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Association(
          "Order", "Customer", "1", "Customer", "Orders", "0..*",
          end1: static end => end.NonNavigable(),
          end2: static end => end.NonNavigable(),
          configure: static association => association.Apply(new DomainProfile.Delete(DomainProfile.DeleteBehavior.Cascade)))
    """);

  private static readonly string OptionalRestrictModel = Model("OptionalRestrictModel", Tenant + Customer + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Aggregation("Tenant", "Customers", "0..*", "Customer", "Tenant", "1",
    """ + QuietEnds + """
        )
        .Association(
          "Order", "Customer", "0..1", "Customer", "Orders", "0..*",
          end1: static end => end.NonNavigable(),
          end2: static end => end.NonNavigable(),
          configure: static association => association.Apply(new DomainProfile.Delete(DomainProfile.DeleteBehavior.Restrict)))
    """);

  private static readonly string AggregationNoActionModel = Model("NoActionModel", Tenant + Order + """
        .Aggregation(
          "Tenant", "Orders", "0..*", "Order", "Tenant", "1",
    """ + QuietEnds + """
          , configure: static association => association.Apply(new DomainProfile.Delete(DomainProfile.DeleteBehavior.NoAction)))
    """);

  private static readonly string NullableOwnerModel = Model("NullableOwnerModel", Tenant + Order + """
        .Aggregation("Tenant", "Orders", "0..*", "Order", "Tenant", "0..1",
    """ + QuietEnds + ")");

  private static readonly string RootWithOwnerModel = Model("RootWithOwnerModel", Tenant + """
        .Class("House", static house => house
          .Apply(new DomainProfile.AggregateRoot())
          .Apply(new DomainProfile.ApplicationRoot())
          .Attribute("Id", "CustomerId", static id => id.Apply(new DomainProfile.Id()))
          .Attribute("Name", "string"))
        .Aggregation("Tenant", "Houses", "0..*", "House", "Tenant", "1",
    """ + QuietEnds + ")");
}
