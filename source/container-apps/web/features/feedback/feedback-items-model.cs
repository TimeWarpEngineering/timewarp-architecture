#region Purpose
// Generate the feedback filing, its owned thread and their EF mapping.
#endregion

#region Design
// The owner index serves the filer list, status and filing time serve triage, and
// LastActivityAt supports polling. Enum names preserve meaning across numeric reordering.
// Only Sequence joins the owner id in the activity key. Concurrent appends at the same
// position collide. EF writes the list directly because Activity returns a sorted copy.
// Internal factories select valid activity shapes through the private constructor.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

internal static class FeedbackItemsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("feedback-items")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("FeedbackItem", static classBuilder => classBuilder
        .Apply(new DomainModel.DomainProfile.AggregateRoot(Table: "feedback_items", Schema: "feedback"))
        .Apply(new DomainModel.DomainProfile.Index("OwnerPrincipalId"))
        .Apply(new DomainModel.DomainProfile.Index("FeedbackStatus, FiledAt"))
        .Apply(new DomainModel.DomainProfile.Index("LastActivityAt"))
        .Attribute("Id", "FeedbackItemId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("OwnerPrincipalId", "PrincipalId", static ownerAttributeBuilder => ownerAttributeBuilder
          .Apply(new DomainModel.DomainProfile.Reference("principals", "Principal", "OwnerPrincipal", "Id", DomainModel.DomainProfile.ReferencePolicy.Logical)))
        .Attribute("FeedbackKind", "Domain.FeedbackKind", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("Title", "string", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 200)))
        .Attribute("Body", "string", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 8000)))
        .Attribute("FiledAt", "DateTimeOffset")
        .Attribute("AppVersion", "string", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 128)))
        .Attribute("PagePath", "string", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 512)))
        .Attribute("FeedbackStatus", "Domain.FeedbackStatus", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("FeedbackSeverity", "Domain.FeedbackSeverity", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("LastActivityAt", "DateTimeOffset")
        .Attribute("FiledByAgentPrincipalId", "PrincipalId", "0..1"))
      .Class("FeedbackActivity", static activityClassBuilder => activityClassBuilder
        .Apply(new DomainModel.DomainProfile.ValueObject(PrivateConstructor: true))
        .Attribute("Sequence", "int", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(Key: true)))
        .Attribute("FeedbackActivityKind", "Domain.FeedbackActivityKind", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("AuthorPrincipalId", "PrincipalId")
        .Attribute("Body", "string", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 4000)))
        .Attribute("FromFeedbackStatus", "Domain.FeedbackStatus", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("ToFeedbackStatus", "Domain.FeedbackStatus", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("FromFeedbackSeverity", "Domain.FeedbackSeverity", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("ToFeedbackSeverity", "Domain.FeedbackSeverity", "0..1", static columnAttributeBuilder => columnAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 32, EnumAsString: true)))
        .Attribute("At", "DateTimeOffset")
        .Attribute("ActingAgentPrincipalId", "PrincipalId", "0..1")
        .Attribute("ViaLinkedAgent", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived())
        .Attribute("IsVisibleToFiler", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived()))
      .Composition
      (
        "FeedbackItem", "Activity", "0..*",
        "FeedbackActivity", "FeedbackItem", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainModel.DomainProfile.Owned(Table: "feedback_activity", NavigationRead: DomainModel.DomainProfile.NavigationRead.Custom)),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Build();
}
