#region Purpose
// Define the PostgreSQL payload row written by the feedback attachment blob store.
#endregion

#region Design
// The metadata mapping also uses the generated StorageKeyMaxLength. Upload enforces
// FeedbackAttachmentRules.MaxBytes before the store writes the bytea column.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

internal static class FeedbackAttachmentBytesModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("feedback-attachment-bytes")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("FeedbackAttachmentBytes", static bytesClassBuilder => bytesClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "feedback_attachment_bytes", Schema: "feedback"))
        .Attribute("StorageKey", "string", static keyAttributeBuilder => keyAttributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true, MaxLength: 162))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Content", "byte[]", static contentAttributeBuilder => contentAttributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly())))
      .Build();
}
