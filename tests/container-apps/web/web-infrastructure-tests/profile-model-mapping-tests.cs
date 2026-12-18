#region Purpose
// Connection-free EF model coverage for Profile (email column) and AgentHumanLink.
#endregion

namespace Profile_Model_Mapping_;

internal class Map
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Map>();

  public static async Task Profile_with_schema_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(Profile))
      .ShouldNotBeNull("Profile must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(ProfileEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(ProfileEntityTypeConfiguration.TableName);

    IProperty idProperty = entityType.FindProperty(nameof(Profile.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(ProfileId));
    idProperty.GetValueConverter().ShouldNotBeNull("ProfileId must convert to a store type (Guid)");

    entityType.FindProperty(nameof(Profile.DisplayName)).ShouldNotBeNull().GetMaxLength().ShouldBe(Profile.DisplayNameMaxLength);
    entityType.FindProperty(nameof(Profile.Notifications)).ShouldNotBeNull().IsNullable.ShouldBeFalse();

    IProperty emailProperty = entityType.FindProperty(nameof(Profile.Email)).ShouldNotBeNull();
    emailProperty.IsNullable.ShouldBeTrue();
    emailProperty.GetMaxLength().ShouldBe(Profile.EmailMaxLength);

    IProperty versionProperty = entityType.FindProperty(nameof(Profile.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  public static async Task Exposes_profiles_dbset()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    postgresDbContext.ProfilesDbSet.ShouldNotBeNull();
  }

  public static async Task Exposes_agent_human_links_dbset()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    postgresDbContext.AgentHumanLinksDbSet.ShouldNotBeNull();
  }

  public static async Task AgentHumanLink_with_schema_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(AgentHumanLink))
      .ShouldNotBeNull("AgentHumanLink must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(AgentHumanLinkEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(AgentHumanLinkEntityTypeConfiguration.TableName);

    IProperty idProperty = entityType.FindProperty(nameof(AgentHumanLink.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(AgentHumanLinkId));
    idProperty.GetValueConverter().ShouldNotBeNull("AgentHumanLinkId must convert to a store type (Guid)");

    IProperty versionProperty = entityType.FindProperty(nameof(AgentHumanLink.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  private static PostgresDbContext CreateModelOnlyContext()
  {
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
