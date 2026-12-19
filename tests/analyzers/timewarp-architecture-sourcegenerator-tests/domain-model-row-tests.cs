#region Purpose
// Compile standalone rows and pin their namespaces, construction, key mappings and TWE021 refusals.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class DomainModelGenerators_Given_Rows
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DomainModelGenerators_Given_Rows>();

  private const string Holder = "TimeWarp.Architecture.DomainModel.Widgets";
  private const string Model = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;

    internal static class ProbeModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Enumeration("ReceiptState", static state => state.Literal("Open").Literal("Closed"))
          .Class("Receipt", static row => row
            .Apply(new DomainProfile.Row(Table: "Receipts", Schema: "ledger"))
            .Apply(new DomainProfile.Index("Amount"))
            .Attribute("Reference", "string", static key => key.Apply(new DomainProfile.Column(MaxLength: 64, Key: true)).Apply(new DomainProfile.ReadOnly()))
            .Attribute("State", "ReceiptState")
            .Attribute("Amount", "decimal", static amount => amount.Apply(new DomainProfile.Column(Precision: 12, Scale: 2)))
            .Attribute("Paid", "bool", static paid => paid.Apply(new DomainProfile.Column(DefaultValue: false, OmitFromConstructor: true))))
          .Class("Credential", static entity => entity
            .Apply(new DomainProfile.Entity())
            .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id()))
            .Attribute("PublicMaterial", "byte[]", static material => material.Apply(new DomainProfile.Column(CopyOnGetField: "PublicMaterialField"))))
          .Class("Badge", static row => row
            .Apply(new DomainProfile.Row(Table: "Badges", Schema: "ledger"))
            .Attribute("Bytes", "byte[]")
            .Attribute("Handle", "byte[]", static handle => handle.Apply(new DomainProfile.Column(CopyOnGetField: "HandleField")))
            .Attribute("Owner", "WidgetId", static key => key.Apply(new DomainProfile.Column(Key: true))))
          .Class("Grant", static row => row
            .Apply(new DomainProfile.Row(Table: "Grants", Schema: "ledger"))
            .Attribute("Widget", "WidgetId", static key => key.Apply(new DomainProfile.Column(Key: true)))
            .Attribute("PreviousWidget", "WidgetId", "0..1")
            .Attribute("Note", "string", "0..1")
            .Attribute("Code", "string", static key => key.Apply(new DomainProfile.Column(Key: true))))
          .Build();
    }
    """;

  public static Task Rows_Should_CompileWithPrivateConstructorsAndExplicitKeys()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], Model],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    foreach (string name in new[] { "Receipt", "Badge", "Grant" })
    {
      string fullName = Holder + "." + name;
      string source = generatedSortedDictionary[fullName + ".g.cs"];
      source.ShouldContain("namespace " + Holder + ";");
      source.ShouldContain("public sealed partial class " + name + "\n{");
      source.ShouldContain("private " + name + "\n  (");
      source.ShouldNotContain("Version");
      string mapping = generatedSortedDictionary[fullName + "EntityTypeConfiguration.g.cs"];
      mapping.ShouldContain("namespace " + Holder + ";");
      mapping.ShouldContain("IEntityTypeConfiguration<global::" + fullName + ">");
      mapping.ShouldNotContain(".Version");
    }

    string receipt = generatedSortedDictionary[Holder + ".Receipt.g.cs"];
    receipt.ShouldContain("public const int ReferenceMaxLength = 64;");
    receipt.ShouldContain("public string Reference { get; }");
    receipt.ShouldContain("public bool Paid { get; private set; }");
    receipt.ShouldContain("private Receipt\n  (\n    string reference,\n    ReceiptState state,\n    decimal amount\n  )");
    string receiptMapping = generatedSortedDictionary[Holder + ".ReceiptEntityTypeConfiguration.g.cs"];
    receiptMapping.ShouldContain("public const string TableName = \"Receipts\";");
    receiptMapping.ShouldContain("public const string SchemaName = \"ledger\";");
    receiptMapping.ShouldContain("builder.ToTable(TableName, SchemaName);");
    receiptMapping.ShouldContain("builder.HasKey(receipt => receipt.Reference);");
    receiptMapping.ShouldContain(".HasMaxLength(global::" + Holder + ".Receipt.ReferenceMaxLength).IsRequired().ValueGeneratedNever();");
    receiptMapping.ShouldContain(".HasPrecision(12, 2)");
    receiptMapping.ShouldContain(".HasDefaultValue(false)");
    receiptMapping.ShouldContain("builder.HasIndex(receipt => receipt.Amount);");
    string credential = generatedSortedDictionary[Holder + ".Domain.Credential.g.cs"];
    credential.ShouldContain("private readonly byte[] PublicMaterialField;");
    credential.ShouldContain("this.PublicMaterialField = publicMaterial;");
    credential.ShouldContain("public byte[] PublicMaterial => PublicMaterialField[..];");
    generatedSortedDictionary.Keys.ShouldNotContain(Holder + ".Infrastructure.CredentialEntityTypeConfiguration.g.cs");
    string badge = generatedSortedDictionary[Holder + ".Badge.g.cs"];
    badge.ShouldContain("private readonly byte[] HandleField;");
    badge.ShouldContain("byte[] bytes,\n    byte[] handle,");
    badge.ShouldContain("Bytes = bytes;");
    badge.ShouldContain("this.HandleField = handle;");
    badge.ShouldContain("public byte[] Bytes { get; private set; }");
    badge.ShouldContain("public byte[] Handle => HandleField[..];");
    string badgeMapping = generatedSortedDictionary[Holder + ".BadgeEntityTypeConfiguration.g.cs"];
    badgeMapping.ShouldContain("badge.Bytes).HasColumnType(\"bytea\").IsRequired();");
    badgeMapping.ShouldContain("badge.Handle).HasColumnType(\"bytea\").HasField(\"HandleField\").UsePropertyAccessMode(global::Microsoft.EntityFrameworkCore.PropertyAccessMode.Field).IsRequired();");
    badgeMapping.ShouldContain("builder.HasKey(badge => badge.Owner);");
    badgeMapping.ShouldContain(".HasConversion(id => id.Value, value => global::" + Holder + ".WidgetId.From(value)).ValueGeneratedNever();");
    string grantMapping = generatedSortedDictionary[Holder + ".GrantEntityTypeConfiguration.g.cs"];
    grantMapping.ShouldContain("builder.HasKey(grant => new { grant.Widget, grant.Code });");
    grantMapping.ShouldContain("grant.Widget).HasConversion(");
    generatedSortedDictionary[Holder + ".Grant.g.cs"].ShouldContain("WidgetId? PreviousWidget");
    grantMapping.ShouldContain("grant.PreviousWidget).HasConversion(id => id.HasValue ? id.Value.Value : (global::System.Guid?)null");
    grantMapping.ShouldNotContain("ValueGeneratedNever");
    return Task.CompletedTask;
  }

  private const string Constraints = """
    namespace TimeWarp.Architecture.DomainModel.Widgets;

    internal static class ProbeModel
    {
      public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
        global::TimeWarp.Ramani.Classes.ClassModel.Named("probe")
          .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
          .ApplyProfile<DomainProfile>()
          .Class("ProfileAvatar", static row => row
            .Apply(new DomainProfile.Row("profile_avatars", "profiles"))
            .Apply(new DomainProfile.RowForeignKey("Profile", DomainProfile.DeleteBehavior.Cascade))
            .Attribute("ProfileId", "WidgetId", static key => key.Apply(new DomainProfile.Column(Key: true))))
          .Class("Profile", static root => root
            .Apply(new DomainProfile.AggregateRoot("profiles", "profiles"))
            .Attribute("Id", "WidgetId", static id => id.Apply(new DomainProfile.Id())))
          .Class("CreditBalance", static row => row
            .Apply(new DomainProfile.Row("credit_balances", "ledger"))
            .Apply(new DomainProfile.CheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0"))
            .Attribute("Reference", "string", static key => key.Apply(new DomainProfile.Column(Key: true)))
            .Attribute("Balance", "decimal"))
          .Build();
    }
    """;

  public static Task Rows_Should_MapSharedKeysAndTableChecks()
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], Constraints],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    string avatar = generatedSortedDictionary[Holder + ".ProfileAvatarEntityTypeConfiguration.g.cs"];
    avatar.ShouldContain("builder.HasOne<global::" + Holder + ".Domain.Profile>()");
    avatar.ShouldContain(".WithOne()");
    avatar.ShouldContain(".HasForeignKey<global::" + Holder + ".ProfileAvatar>(profileAvatar => profileAvatar.ProfileId)");
    avatar.ShouldContain(".IsRequired()\n      .OnDelete(global::Microsoft.EntityFrameworkCore.DeleteBehavior.Cascade);");
    generatedSortedDictionary[Holder + ".Domain.Profile.g.cs"].ShouldNotContain("ProfileAvatar");
    generatedSortedDictionary[Holder + ".ProfileAvatar.g.cs"].ShouldNotContain(" Profile {");
    generatedSortedDictionary[Holder + ".CreditBalanceEntityTypeConfiguration.g.cs"].ShouldContain
    (
      """builder.ToTable(TableName, SchemaName, table => table.HasCheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0"));"""
    );
    return Task.CompletedTask;
  }

  public static Task Row_Should_SharePrincipalConfigurationNamespaceAndSchema()
  {
    string model = Constraints.Replace("DeleteBehavior.Cascade)", "DeleteBehavior.Cascade, UsePrincipalMapping: true)", StringComparison.Ordinal);
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = DomainModelGeneratorTestFixture.Run
    (
      [DomainModelGeneratorTestFixture.ModelSources()[0], model],
      domain: true,
      entityTypeConfiguration: true
    );

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    DomainModelGeneratorTestFixture.Errors(outputCompilation).ShouldBeEmpty();
    SortedDictionary<string, string> generatedSortedDictionary = DomainModelGeneratorTestFixture.Generated(generatorDriverRunResult);
    string mapping = generatedSortedDictionary[Holder + ".Infrastructure.ProfileAvatarEntityTypeConfiguration.g.cs"];
    mapping.ShouldContain("builder.ToTable(TableName, ProfileEntityTypeConfiguration.SchemaName);");
    mapping.ShouldContain(".HasForeignKey<global::" + Holder + ".Infrastructure.ProfileAvatar>");
    ShouldRefuse(model.Replace("\"profile_avatars\", \"profiles\"", "\"profile_avatars\", \"other\"", StringComparison.Ordinal), "same named schema");
    return Task.CompletedTask;
  }

  public static Task Rows_Should_RefuseInvalidConstraints()
  {
    ShouldRefuse(Constraints.Replace("RowForeignKey(\"Profile\"", "RowForeignKey(\"Missing\"", StringComparison.Ordinal), "matching key types");
    ShouldRefuse(Constraints.Replace("RowForeignKey(\"Profile\"", "RowForeignKey(\"CreditBalance\"", StringComparison.Ordinal), "matching key types");
    ShouldRefuse(Constraints.Replace("CK_credit_balances_Balance_not_negative", " ", StringComparison.Ordinal), "with a name and SQL");
    return Task.CompletedTask;
  }

  public static Task Rows_Should_RefuseMissingKeysAndIdentity()
  {
    ShouldRefuse(Model.Replace("\"Handle\", \"byte[]\"", "\"Handle\", \"string\"", StringComparison.Ordinal), "for CopyOnGetField");
    ShouldRefuse(Model.Replace("64, Key: true", "64", StringComparison.Ordinal), "needs at least one Column(Key: true)");
    ShouldRefuse(Model.Replace(".Attribute(\"Note\", \"string\", \"0..1\")", ".Attribute(\"Id\", \"WidgetId\", static id => id.Apply(new DomainProfile.Id()))", StringComparison.Ordinal), "cannot carry «Id»");
    return Task.CompletedTask;
  }

  public static Task RowRecordList_Should_ReportTwe021()
  {
    string model = Model.Replace(""".Attribute("Note", "string", "0..1")""", """.Attribute("Note", "Entry", "0..*")""", StringComparison.Ordinal);
    ShouldRefuse(model + "\npublic sealed record Entry(string Name);", "multiplicity '0..*'");
    return Task.CompletedTask;
  }

  private static void ShouldRefuse(string model, string rule)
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
  }
}
