#region Purpose
// Preserve the database default for severity and application-assigned activity sequences.
#endregion

#region Design
// The generated mapping owns the tables, keys and conversions. The profile supports boolean
// defaults and SQL expressions. EF snapshots the converted enum default as a literal string.
// Npgsql infers an identity column for the integer part of an owned key. Append assigns each
// sequence within its filing, so the database must never generate it.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackItemValueGenerationEntityTypeConfiguration : IEntityTypeConfiguration<FeedbackItem>
{
  public void Configure(EntityTypeBuilder<FeedbackItem> builder)
  {
    builder.Property(item => item.FeedbackSeverity).HasDefaultValue(Domain.FeedbackSeverity.Unset);
    builder.OwnsMany(item => item.Activity)
      .Property(entry => entry.Sequence).ValueGeneratedNever();
  }
}
