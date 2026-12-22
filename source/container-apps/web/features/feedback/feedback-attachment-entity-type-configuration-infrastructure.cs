#region Purpose
// EF Core mapping for a feedback attachment: schema, nullable item link, and indexes.
#endregion

#region Design
// Same schema as FeedbackItem ("feedback"), table "feedback_attachments". The attachment is
// not an aggregate, so Version is mapped for the column and is not a concurrency token.
// FeedbackItemId stays null until submit links the row. Deleting the item cascades to its
// files. The owner index serves the pending-draft count. Columns stay PascalCase.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackAttachmentEntityTypeConfiguration : IEntityTypeConfiguration<FeedbackAttachment>
{
  public const string TableName = "feedback_attachments";

  public const int StorageKeyMaxLength = FeedbackAttachmentBytes.StorageKeyMaxLength;

  public void Configure(EntityTypeBuilder<FeedbackAttachment> builder)
  {
    builder.ToTable(TableName, FeedbackItemEntityTypeConfiguration.SchemaName);
    builder.HasKey(feedbackAttachment => feedbackAttachment.Id);

    builder.Property(feedbackAttachment => feedbackAttachment.Id)
      .HasConversion(
        feedbackAttachmentId => feedbackAttachmentId.Value,
        value => FeedbackAttachmentId.From(value))
      .ValueGeneratedNever();

    builder.Property(feedbackAttachment => feedbackAttachment.OwnerPrincipalId).IsRequired();
    builder.HasIndex(feedbackAttachment => feedbackAttachment.OwnerPrincipalId);

    builder.Property(feedbackAttachment => feedbackAttachment.FeedbackItemId)
      .HasConversion(
        feedbackItemId => feedbackItemId.HasValue ? feedbackItemId.Value.Value : (Guid?)null,
        value => value.HasValue ? FeedbackItemId.From(value.Value) : null);
    builder.HasIndex(feedbackAttachment => feedbackAttachment.FeedbackItemId);

    builder.HasOne<FeedbackItem>()
      .WithMany()
      .HasForeignKey(feedbackAttachment => feedbackAttachment.FeedbackItemId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.Property(feedbackAttachment => feedbackAttachment.FileName)
      .HasMaxLength(FeedbackAttachment.FileNameMaxLength)
      .IsRequired();

    builder.Property(feedbackAttachment => feedbackAttachment.ContentType)
      .HasMaxLength(FeedbackAttachment.ContentTypeMaxLength)
      .IsRequired();

    builder.Property(feedbackAttachment => feedbackAttachment.Size).IsRequired();

    builder.Property(feedbackAttachment => feedbackAttachment.StorageKey)
      .HasMaxLength(StorageKeyMaxLength)
      .IsRequired();

    builder.Property(feedbackAttachment => feedbackAttachment.UploadedAt).IsRequired();

    builder.Property(feedbackAttachment => feedbackAttachment.Version)
      .UsePropertyAccessMode(PropertyAccessMode.Property);
  }
}
