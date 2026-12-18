#region Purpose
// Connection-free EF model coverage for FeedbackItem.
#endregion

namespace Feedback_Model_Mapping_;

internal class Map
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Map>();

  public static async Task FeedbackItem_with_schema_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(FeedbackItem))
      .ShouldNotBeNull("FeedbackItem must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(FeedbackItemEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(FeedbackItemEntityTypeConfiguration.TableName);

    IProperty idProperty = entityType.FindProperty(nameof(FeedbackItem.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(FeedbackItemId));
    idProperty.GetValueConverter().ShouldNotBeNull("FeedbackItemId must convert to a store type (Guid)");

    IProperty kindProperty = entityType.FindProperty(nameof(FeedbackItem.FeedbackKind)).ShouldNotBeNull();
    kindProperty.GetMaxLength().ShouldBe(32);

    IProperty titleProperty = entityType.FindProperty(nameof(FeedbackItem.Title)).ShouldNotBeNull();
    titleProperty.GetMaxLength().ShouldBe(FeedbackItem.MaxTitleLength);

    IProperty bodyProperty = entityType.FindProperty(nameof(FeedbackItem.Body)).ShouldNotBeNull();
    bodyProperty.GetMaxLength().ShouldBe(FeedbackItem.MaxBodyLength);

    IProperty lastActivityAtProperty = entityType.FindProperty(nameof(FeedbackItem.LastActivityAt)).ShouldNotBeNull();
    lastActivityAtProperty.IsNullable.ShouldBeFalse();
    entityType.GetIndexes().ShouldContain(
      index => index.Properties.Count == 1 && index.Properties[0] == lastActivityAtProperty,
      "ActivityFrom filters on LastActivityAt (task 520)");

    IProperty appVersionProperty = entityType.FindProperty(nameof(FeedbackItem.AppVersion)).ShouldNotBeNull();
    appVersionProperty.IsNullable.ShouldBeTrue();
    appVersionProperty.GetMaxLength().ShouldBe(FeedbackItem.MaxAppVersionLength);
    IProperty pagePathProperty = entityType.FindProperty(nameof(FeedbackItem.PagePath)).ShouldNotBeNull();
    pagePathProperty.IsNullable.ShouldBeTrue();
    pagePathProperty.GetMaxLength().ShouldBe(FeedbackItem.MaxPagePathLength);

    IProperty versionProperty = entityType.FindProperty(nameof(FeedbackItem.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  public static async Task Activity_uses_owner_and_sequence_with_optional_transitions()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    IEntityType itemEntityType = postgresDbContext.Model.FindEntityType(typeof(FeedbackItem)).ShouldNotBeNull();
    IEntityType activityEntityType = itemEntityType.FindNavigation(nameof(FeedbackItem.Activity)).ShouldNotBeNull().TargetEntityType;
    activityEntityType.IsOwned().ShouldBeTrue();
    activityEntityType.FindPrimaryKey().ShouldNotBeNull().Properties.Select(property => property.Name)
      .ShouldBe(["FeedbackItemId", nameof(FeedbackActivity.Sequence)]);
    activityEntityType.FindProperty(nameof(FeedbackActivity.Sequence)).ShouldNotBeNull().ValueGenerated.ShouldBe(ValueGenerated.Never);

    foreach (IEntityType entityType in new[] { itemEntityType, activityEntityType })
    {
      foreach (IProperty property in entityType.GetProperties().Where(property => (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType).IsEnum))
      {
        property.GetTypeMapping().Converter.ShouldNotBeNull().ProviderClrType.ShouldBe(typeof(string));
        property.GetMaxLength().ShouldBe(32);
        property.IsNullable.ShouldBe(Nullable.GetUnderlyingType(property.ClrType) is not null);
      }
    }

    activityEntityType.FindProperty(nameof(FeedbackActivity.Body)).ShouldNotBeNull().IsNullable.ShouldBeTrue();
    activityEntityType.FindProperty(nameof(FeedbackActivity.ActingAgentPrincipalId)).ShouldNotBeNull().IsNullable.ShouldBeTrue();
  }

  public static async Task Exposes_feedback_items_dbset()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    postgresDbContext.FeedbackItemsDbSet.ShouldNotBeNull();
    postgresDbContext.FeedbackAttachmentsDbSet.ShouldNotBeNull();
  }

  public static async Task FeedbackAttachment_with_nullable_item_and_no_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(FeedbackAttachment))
      .ShouldNotBeNull("FeedbackAttachment must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(FeedbackItemEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(FeedbackAttachmentEntityTypeConfiguration.TableName);

    IProperty itemIdProperty = entityType.FindProperty(nameof(FeedbackAttachment.FeedbackItemId)).ShouldNotBeNull();
    itemIdProperty.IsNullable.ShouldBeTrue();
    itemIdProperty.GetValueConverter().ShouldNotBeNull("FeedbackItemId must convert to a store type (Guid)");

    IProperty versionProperty = entityType.FindProperty(nameof(FeedbackAttachment.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeFalse();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);

    IForeignKey foreignKey = entityType.GetForeignKeys().ShouldHaveSingleItem();
    foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(FeedbackItem));
    foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
  }

  private static PostgresDbContext CreateModelOnlyContext()
  {
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
