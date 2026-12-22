#region Purpose
// Preserve the database default for feedback severity.
#endregion

#region Design
// The generated mapping owns the tables, keys and conversions. The profile supports boolean
// defaults and SQL expressions. EF snapshots the converted enum default as a literal string.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackItemValueGenerationEntityTypeConfiguration : IEntityTypeConfiguration<FeedbackItem>
{
  public void Configure(EntityTypeBuilder<FeedbackItem> builder)
  {
    builder.Property(feedbackItem => feedbackItem.FeedbackSeverity).HasDefaultValue(Domain.FeedbackSeverity.Unset);
  }
}
