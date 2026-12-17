#region Purpose
// EF Core mapping for a feedback filing: schema, TypedId key, kind as a string, owner index.
#endregion

#region Design
// Schema-per-slice on PostgresDbContext: schema "feedback", table "feedback_items". Kind is stored
// as the enum name so a numeric reorder cannot change meaning. Version's concurrency token comes
// from AggregateVersionConvention; this configuration does not call IsConcurrencyToken.
// The owner index serves the filer's list. The (Status, FiledAt) index serves the admin
// cross-owner list, which filters by status and orders newest first (task 314); the other
// admin sorts (Title, Kind, Status, task 327) add no index, see EfFeedbackStore. Status is
// stored as the enum name like Kind; existing rows default to New in the migration.
// Severity is stored as the enum name. Existing rows default to Unset ("not reviewed").
// A severity activity row stores From/To severity and leaves status null; a status row does the reverse.
// LastActivityAt (task 520) is required and indexed alone: the poll filter ActivityFrom is a range
// on it, and the LastActivityAt sort reads it. The migration backfills it from the last thread entry.
// AppVersion and PagePath (task 521) are optional filing columns, bounded by the domain lengths.
// No index: nothing filters on them. Rows filed before the migration keep null.
// The thread is OwnsMany into "feedback_activity", keyed by (FeedbackItemId, Sequence) so two
// writers appending the same position collide. Field access on ActivityList because the
// Activity getter returns a sorted copy. IsVisibleToFiler is derived and not mapped.
// FiledByAgentPrincipalId and the activity's ActingAgentPrincipalId (task 409) are nullable: a
// linked agent acting for the owner or author. Existing rows read null (made directly).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

using DomainSeverity = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackSeverity;

public sealed class FeedbackItemEntityTypeConfiguration : IEntityTypeConfiguration<FeedbackItem>
{
  public const string SchemaName = "feedback";
  public const string TableName = "feedback_items";
  public const string ActivityTableName = "feedback_activity";
  private const string FeedbackItemIdColumn = "FeedbackItemId";

  public void Configure(EntityTypeBuilder<FeedbackItem> builder)
  {
    builder.ToTable(TableName, SchemaName);
    builder.HasKey(item => item.Id);

    builder.Property(item => item.Id)
      .HasConversion(
        id => id.Value,
        value => FeedbackItemId.From(value))
      .ValueGeneratedNever();

    builder.Property(item => item.OwnerPrincipalId).IsRequired();
    builder.HasIndex(item => item.OwnerPrincipalId);

    builder.Property(item => item.FeedbackKind)
      .HasConversion<string>()
      .HasMaxLength(32)
      .IsRequired();

    builder.Property(item => item.Title)
      .HasMaxLength(FeedbackItem.MaxTitleLength)
      .IsRequired();

    builder.Property(item => item.Body)
      .HasMaxLength(FeedbackItem.MaxBodyLength)
      .IsRequired();

    builder.Property(item => item.FiledAt).IsRequired();
    builder.Property(item => item.AppVersion).HasMaxLength(FeedbackItem.MaxAppVersionLength);
    builder.Property(item => item.PagePath).HasMaxLength(FeedbackItem.MaxPagePathLength);
    builder.Property(item => item.LastActivityAt).IsRequired();
    builder.HasIndex(item => item.LastActivityAt);
    builder.Property(item => item.FiledByAgentPrincipalId);

    builder.Property(item => item.FeedbackStatus)
      .HasConversion<string>()
      .HasMaxLength(32)
      .IsRequired();
    builder.Property(item => item.FeedbackSeverity)
      .HasConversion<string>()
      .HasMaxLength(32)
      .HasDefaultValue(DomainSeverity.Unset)
      .IsRequired();
    builder.HasIndex(item => new { item.FeedbackStatus, item.FiledAt });

    builder.OwnsMany(item => item.Activity, activity =>
    {
      activity.ToTable(ActivityTableName, SchemaName);
      activity.WithOwner().HasForeignKey(FeedbackItemIdColumn);
      activity.Property<FeedbackItemId>(FeedbackItemIdColumn)
        .HasConversion(
          id => id.Value,
          value => FeedbackItemId.From(value));
      activity.HasKey(FeedbackItemIdColumn, nameof(FeedbackActivity.Sequence));
      activity.Property(entry => entry.Sequence).ValueGeneratedNever();
      activity.Property(entry => entry.FeedbackActivityKind)
        .HasConversion<string>()
        .HasMaxLength(32)
        .IsRequired();
      activity.Property(entry => entry.AuthorPrincipalId).IsRequired();
      activity.Property(entry => entry.Body).HasMaxLength(FeedbackItem.MaxMessageLength);
      activity.Property(entry => entry.FromFeedbackStatus).HasConversion<string>().HasMaxLength(32);
      activity.Property(entry => entry.ToFeedbackStatus).HasConversion<string>().HasMaxLength(32);
      activity.Property(entry => entry.FromFeedbackSeverity).HasConversion<string>().HasMaxLength(32);
      activity.Property(entry => entry.ToFeedbackSeverity).HasConversion<string>().HasMaxLength(32);
      activity.Property(entry => entry.At).IsRequired();
      activity.Property(entry => entry.ActingAgentPrincipalId);
      activity.Ignore(entry => entry.IsVisibleToFiler);
      activity.Ignore(entry => entry.ViaLinkedAgent);
    });
    builder.Navigation(item => item.Activity)
      .HasField("ActivityList")
      .UsePropertyAccessMode(PropertyAccessMode.Field);

    builder.Property(item => item.Version)
      .UsePropertyAccessMode(PropertyAccessMode.Property);
  }
}
