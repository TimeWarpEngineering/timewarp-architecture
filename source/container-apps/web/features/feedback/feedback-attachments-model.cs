#region Purpose
// Generate FeedbackAttachment's structure and the length limits shared with its EF mapping.
#endregion

#region Design
// The attachment is an entity with an optional item id. FeedbackAttachmentEntityTypeConfiguration
// owns the nullable conversion and indexes and calls the generated relationship mapping. Create, Link and Unlink enforce the domain rules.
// Link and Unlink stay hand-written because Ramani requires a model classifier or scalar
// for operation parameters, and FeedbackItemId is an external typed id (CM009).
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

internal static class FeedbackAttachmentsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("feedback-attachments")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("FeedbackAttachment", static attachmentClassBuilder => attachmentClassBuilder
        .Apply(new DomainModel.DomainProfile.Entity())
        .Attribute("Id", "FeedbackAttachmentId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("OwnerPrincipalId", "PrincipalId", static ownerAttributeBuilder => ownerAttributeBuilder
          .Apply(new DomainModel.DomainProfile.Reference("principals", "Principal", "OwnerPrincipal", "Id", DomainModel.DomainProfile.ReferencePolicy.Logical)))
        .Attribute("FeedbackItemId", "FeedbackItemId", "0..1", static itemAttributeBuilder => itemAttributeBuilder
          .Apply(new DomainModel.DomainProfile.Reference("feedback-items", "FeedbackItem", "FeedbackItem", "Id", DomainModel.DomainProfile.ReferencePolicy.CascadeWhileLinked)))
        .Attribute("FileName", "string", static fileNameAttributeBuilder => fileNameAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 200)))
        .Attribute("ContentType", "string", static contentTypeAttributeBuilder => contentTypeAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 127)))
        .Attribute("Size", "long")
        .Attribute("StorageKey", "string")
        .Attribute("UploadedAt", "DateTimeOffset"))
      .Build();
}
