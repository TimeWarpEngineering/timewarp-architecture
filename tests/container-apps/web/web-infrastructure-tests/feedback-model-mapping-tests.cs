#region Purpose
// Connection-free EF model coverage for FeedbackItem.
#endregion

namespace Feedback_Model_Mapping_;

using Microsoft.EntityFrameworkCore.Metadata;
using TimeWarp.Architecture.Features.Feedback.Domain;
using TimeWarp.Architecture.Features.Feedback.Infrastructure;

/// <summary>
/// FeedbackItem is on PostgresDbContext: schema feedback, table feedback_items, TypedId key,
/// string kind, and the aggregate Version concurrency token.
/// </summary>
internal class Map
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Map>();

  public static async Task FeedbackItem_with_schema_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext db = CreateModelOnlyContext();

    IEntityType entityType = db.Model.FindEntityType(typeof(FeedbackItem))
      .ShouldNotBeNull("FeedbackItem must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(FeedbackItemEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(FeedbackItemEntityTypeConfiguration.TableName);

    IProperty id = entityType.FindProperty(nameof(FeedbackItem.Id)).ShouldNotBeNull();
    id.ClrType.ShouldBe(typeof(FeedbackItemId));
    id.GetValueConverter().ShouldNotBeNull("FeedbackItemId must convert to a store type (Guid)");

    IProperty kind = entityType.FindProperty(nameof(FeedbackItem.Kind)).ShouldNotBeNull();
    kind.GetMaxLength().ShouldBe(32);

    IProperty title = entityType.FindProperty(nameof(FeedbackItem.Title)).ShouldNotBeNull();
    title.GetMaxLength().ShouldBe(FeedbackItem.MaxTitleLength);

    IProperty body = entityType.FindProperty(nameof(FeedbackItem.Body)).ShouldNotBeNull();
    body.GetMaxLength().ShouldBe(FeedbackItem.MaxBodyLength);

    IProperty lastActivityAt = entityType.FindProperty(nameof(FeedbackItem.LastActivityAt)).ShouldNotBeNull();
    lastActivityAt.IsNullable.ShouldBeFalse();
    entityType.GetIndexes().ShouldContain(
      index => index.Properties.Count == 1 && index.Properties[0] == lastActivityAt,
      "ActivityFrom filters on LastActivityAt (task 520)");

    // Task 521: filing context columns are nullable so rows filed before them keep null.
    IProperty appVersion = entityType.FindProperty(nameof(FeedbackItem.AppVersion)).ShouldNotBeNull();
    appVersion.IsNullable.ShouldBeTrue();
    appVersion.GetMaxLength().ShouldBe(FeedbackItem.MaxAppVersionLength);
    IProperty pagePath = entityType.FindProperty(nameof(FeedbackItem.PagePath)).ShouldNotBeNull();
    pagePath.IsNullable.ShouldBeTrue();
    pagePath.GetMaxLength().ShouldBe(FeedbackItem.MaxPagePathLength);

    IProperty version = entityType.FindProperty(nameof(FeedbackItem.Version)).ShouldNotBeNull();
    version.IsConcurrencyToken.ShouldBeTrue();
    version.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  public static async Task Exposes_feedback_items_dbset()
  {
    await using PostgresDbContext db = CreateModelOnlyContext();
    db.FeedbackItems.ShouldNotBeNull();
    db.FeedbackAttachments.ShouldNotBeNull();
  }

  public static async Task FeedbackAttachment_with_nullable_item_and_no_concurrency_token()
  {
    await using PostgresDbContext db = CreateModelOnlyContext();

    IEntityType entityType = db.Model.FindEntityType(typeof(FeedbackAttachment))
      .ShouldNotBeNull("FeedbackAttachment must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(FeedbackItemEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(FeedbackAttachmentEntityTypeConfiguration.TableName);

    IProperty itemId = entityType.FindProperty(nameof(FeedbackAttachment.FeedbackItemId)).ShouldNotBeNull();
    itemId.IsNullable.ShouldBeTrue();
    itemId.GetValueConverter().ShouldNotBeNull("FeedbackItemId must convert to a store type (Guid)");

    IProperty version = entityType.FindProperty(nameof(FeedbackAttachment.Version)).ShouldNotBeNull();
    version.IsConcurrencyToken.ShouldBeFalse();
    version.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);

    IForeignKey foreignKey = entityType.GetForeignKeys().ShouldHaveSingleItem();
    foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(FeedbackItem));
    foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
  }

  private static PostgresDbContext CreateModelOnlyContext()
  {
    DbContextOptions<PostgresDbContext> options = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    return new PostgresDbContext(options);
  }
}
