#region Purpose
// Check the migrated feedback catalog and both directions of deletion through real application mappings.
#endregion

#region Design
// Reopen without retries so each explicit rollback is one database transaction. A fresh database
// per mode keeps the stale principal and unrelated upload observable without filters on shared data.
#endregion

namespace PrincipalStoreContract_.Ef;

internal class FeedbackDeletion
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FeedbackDeletion>();

  private static PostgresDbContext Open(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connectionString).Options);

  public static async Task Catalog_should_only_cascade_linked_rows_and_activity()
  {
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    List<string> constraints = await postgresDbContext.Database.SqlQueryRaw<string>("""
      SELECT conrelid::regclass::text || ':' || confrelid::regclass::text || ':' || confdeltype::text AS "Value"
      FROM pg_constraint
      WHERE contype = 'f' AND (conrelid IN ('feedback.feedback_attachments'::regclass,
        'feedback.feedback_items'::regclass, 'feedback.feedback_activity'::regclass)
        OR (conrelid = 'identity.principals'::regclass AND confrelid IN
          ('feedback.feedback_items'::regclass, 'feedback.feedback_attachments'::regclass)))
      ORDER BY 1
      """).ToListAsync();
    constraints.ShouldBe(["feedback.feedback_activity:feedback.feedback_items:c", "feedback.feedback_attachments:feedback.feedback_items:c"]);
    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(FeedbackAttachment)).ShouldNotBeNull();
    IForeignKey foreignKey = entityType.GetForeignKeys().ShouldHaveSingleItem();
    foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(FeedbackItem));
    foreignKey.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(FeedbackAttachment.FeedbackItemId));
    foreignKey.IsRequired.ShouldBeFalse();
    foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    postgresDbContext.Model.FindEntityType(typeof(FeedbackItem)).ShouldNotBeNull().GetForeignKeys().ShouldBeEmpty();
  }

  public static async Task Only_still_linked_attachments_follow_item_deletion()
  {
    foreach (string mode in new[] { "loaded", "unloaded", "bulk", "sql" })
    {
      await using PostgresDbContext setupPostgresDbContext = EfPrincipalStoreFactory.CreateContext();
      string connectionString = setupPostgresDbContext.Database.GetConnectionString().ShouldNotBeNull();
      Principal principal = Principal.Create(PrincipalKind.Human);
      await new EfPrincipalStore(setupPostgresDbContext).AddPrincipalAsync(principal);
      PrincipalId stalePrincipalId = PrincipalId.New();
      DateTimeOffset now = DateTimeOffset.UtcNow;
      FeedbackItem feedbackItem = FeedbackItem.File(principal.Id, FeedbackKind.Complaint, "Delete", "Body", now);
      feedbackItem.AddFilerReply(principal.Id, "Reply", now);
      FeedbackItem otherFeedbackItem = FeedbackItem.File(stalePrincipalId, FeedbackKind.Complaint, "Keep", "Body", now);
      var linkedFeedbackAttachment = FeedbackAttachment.Create(principal.Id, "linked.txt", "text/plain", 1, now);
      var unlinkedFeedbackAttachment = FeedbackAttachment.Create(principal.Id, "unlinked.txt", "text/plain", 1, now);
      var pendingFeedbackAttachment = FeedbackAttachment.Create(principal.Id, "pending.txt", "text/plain", 1, now);
      var otherFeedbackAttachment = FeedbackAttachment.Create(stalePrincipalId, "other.txt", "text/plain", 1, now);
      linkedFeedbackAttachment.Link(feedbackItem.Id);
      unlinkedFeedbackAttachment.Link(feedbackItem.Id);
      otherFeedbackAttachment.Link(otherFeedbackItem.Id);
      setupPostgresDbContext.AddRange(feedbackItem, otherFeedbackItem, linkedFeedbackAttachment, unlinkedFeedbackAttachment, pendingFeedbackAttachment, otherFeedbackAttachment);
      await setupPostgresDbContext.SaveChangesAsync();
      unlinkedFeedbackAttachment.Unlink(feedbackItem.Id);
      await setupPostgresDbContext.SaveChangesAsync();

      await using (PostgresDbContext rollbackPostgresDbContext = Open(connectionString))
      {
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await rollbackPostgresDbContext.Database.BeginTransactionAsync();
        await rollbackPostgresDbContext.FeedbackItemsDbSet.Where(recordFeedbackItem => recordFeedbackItem.Id == feedbackItem.Id).ExecuteDeleteAsync();
        (await rollbackPostgresDbContext.FeedbackAttachmentsDbSet.AnyAsync(feedbackAttachment => feedbackAttachment.Id == linkedFeedbackAttachment.Id)).ShouldBeFalse();
        await dbContextTransaction.RollbackAsync();
      }

      await using (PostgresDbContext deletePostgresDbContext = Open(connectionString))
      {
        (await deletePostgresDbContext.FeedbackAttachmentsDbSet.AnyAsync(feedbackAttachment => feedbackAttachment.Id == linkedFeedbackAttachment.Id)).ShouldBeTrue();
        IQueryable<FeedbackItem> items = deletePostgresDbContext.FeedbackItemsDbSet.Where(recordFeedbackItem => recordFeedbackItem.Id == feedbackItem.Id);
        switch (mode)
        {
          case "bulk":
            (await items.ExecuteDeleteAsync()).ShouldBe(1);
            break;
          case "sql":
            (await deletePostgresDbContext.Database.ExecuteSqlAsync($"DELETE FROM feedback.feedback_items WHERE \"Id\" = {feedbackItem.Id.Value}")).ShouldBe(1);
            break;
          default:
            if (mode == "loaded")
            {
              await deletePostgresDbContext.FeedbackAttachmentsDbSet.LoadAsync();
            }

            FeedbackItem trackedFeedbackItem = await items.SingleAsync();
            trackedFeedbackItem.Activity.Count.ShouldBe(1);
            deletePostgresDbContext.Remove(trackedFeedbackItem);
            await deletePostgresDbContext.SaveChangesAsync();
            break;
        }
      }

      await using (PostgresDbContext readPostgresDbContext = Open(connectionString))
      {
        (await readPostgresDbContext.FeedbackItemsDbSet.SingleAsync()).OwnerPrincipalId.ShouldBe(stalePrincipalId);
        (await readPostgresDbContext.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM feedback.feedback_activity").SingleAsync()).ShouldBe(0);
        List<FeedbackAttachment> attachments = await readPostgresDbContext.FeedbackAttachmentsDbSet.ToListAsync();
        attachments.Count.ShouldBe(3);
        attachments.Single(feedbackAttachment => feedbackAttachment.Id == unlinkedFeedbackAttachment.Id).FeedbackItemId.ShouldBeNull();
        attachments.Single(feedbackAttachment => feedbackAttachment.Id == pendingFeedbackAttachment.Id).FeedbackItemId.ShouldBeNull();
        attachments.Single(feedbackAttachment => feedbackAttachment.Id == otherFeedbackAttachment.Id).FeedbackItemId.ShouldBe(otherFeedbackItem.Id);
        (await readPostgresDbContext.PrincipalsDbSet.AnyAsync(storedPrincipal => storedPrincipal.Id == principal.Id)).ShouldBeTrue();
        readPostgresDbContext.Remove(attachments.Single(feedbackAttachment => feedbackAttachment.Id == otherFeedbackAttachment.Id));
        await readPostgresDbContext.SaveChangesAsync();
      }

      await using PostgresDbContext finalPostgresDbContext = Open(connectionString);
      (await finalPostgresDbContext.FeedbackItemsDbSet.SingleAsync()).Id.ShouldBe(otherFeedbackItem.Id);
      (await finalPostgresDbContext.FeedbackAttachmentsDbSet.CountAsync()).ShouldBe(2);
    }
  }

  public static async Task Principal_deletion_preserves_required_historical_ids()
  {
    foreach (string mode in new[] { "loaded", "unloaded", "bulk", "sql" })
    {
      await using PostgresDbContext setupPostgresDbContext = EfPrincipalStoreFactory.CreateContext();
      string connectionString = setupPostgresDbContext.Database.GetConnectionString().ShouldNotBeNull();
      Principal principal = Principal.Create(PrincipalKind.Human);
      await new EfPrincipalStore(setupPostgresDbContext).AddPrincipalAsync(principal);
      DateTimeOffset now = DateTimeOffset.UtcNow;
      FeedbackItem feedbackItem = FeedbackItem.File(principal.Id, FeedbackKind.Complaint, "Keep", "Body", now);
      var feedbackAttachment = FeedbackAttachment.Create(principal.Id, "keep.txt", "text/plain", 1, now);
      feedbackAttachment.Link(feedbackItem.Id);
      setupPostgresDbContext.AddRange(feedbackItem, feedbackAttachment);
      await setupPostgresDbContext.SaveChangesAsync();

      await using (PostgresDbContext deletePostgresDbContext = Open(connectionString))
      {
        IQueryable<Principal> principals = deletePostgresDbContext.PrincipalsDbSet.Where(storedPrincipal => storedPrincipal.Id == principal.Id);
        switch (mode)
        {
          case "bulk":
            (await principals.ExecuteDeleteAsync()).ShouldBe(1);
            break;
          case "sql":
            (await deletePostgresDbContext.Database.ExecuteSqlAsync($"DELETE FROM identity.principals WHERE \"Id\" = {principal.Id.Value}")).ShouldBe(1);
            break;
          default:
            if (mode == "loaded")
            {
              await deletePostgresDbContext.FeedbackItemsDbSet.LoadAsync();
              await deletePostgresDbContext.FeedbackAttachmentsDbSet.LoadAsync();
            }

            deletePostgresDbContext.Remove(await principals.SingleAsync());
            await deletePostgresDbContext.SaveChangesAsync();
            break;
        }
      }

      await using PostgresDbContext readPostgresDbContext = Open(connectionString);
      (await readPostgresDbContext.PrincipalsDbSet.AnyAsync(storedPrincipal => storedPrincipal.Id == principal.Id)).ShouldBeFalse();
      (await readPostgresDbContext.FeedbackItemsDbSet.SingleAsync()).OwnerPrincipalId.ShouldBe(principal.Id);
      FeedbackAttachment survivingFeedbackAttachment = await readPostgresDbContext.FeedbackAttachmentsDbSet.SingleAsync();
      survivingFeedbackAttachment.OwnerPrincipalId.ShouldBe(principal.Id);
      survivingFeedbackAttachment.FeedbackItemId.ShouldBe(feedbackItem.Id);
    }
  }
}
