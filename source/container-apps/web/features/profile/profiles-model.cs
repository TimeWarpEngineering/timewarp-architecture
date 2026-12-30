#region Purpose
// Generate Profile's structure and EF Core mapping from the same class model.
#endregion

#region Design
// EF binds the private constructor by name and sets Email and Notifications after construction.
// New profiles start with no email and notifications disabled. AggregateDbContext configures
// Version for optimistic concurrency. The separate avatar row shares the generated SchemaName.
// The domain partial owns the factories, mutations and save-time invariants.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

internal static class ProfilesModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("profiles")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("Profile", static profileClassBuilder => profileClassBuilder
        .Apply(new DomainModel.DomainProfile.AggregateRoot(Table: "profiles", Schema: "profiles"))
        .Attribute("Id", "Domain.ProfileId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("DisplayName", "string", static displayNameAttributeBuilder => displayNameAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 100)))
        .Attribute("ProfileNameSource", "Domain.ProfileNameSource", static nameSourceAttributeBuilder => nameSourceAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(OmitFromConstructor: true)))
        .Attribute("Email", "string", "0..1", static emailAttributeBuilder => emailAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 254, OmitFromConstructor: true)))
        .Attribute("Language", "string", static languageAttributeBuilder => languageAttributeBuilder.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Region", "string", static regionAttributeBuilder => regionAttributeBuilder.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Theme", "string", static themeAttributeBuilder => themeAttributeBuilder.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Notifications", "bool", static notificationsAttributeBuilder => notificationsAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(OmitFromConstructor: true))))
      .Class("ProfileAvatar", static avatarClassBuilder => avatarClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "profile_avatars", Schema: "profiles"))
        .Apply(new DomainModel.DomainProfile.RowForeignKey("Profile", DomainModel.DomainProfile.DeleteBehavior.Cascade, UsePrincipalMapping: true))
        .Attribute("ProfileId", "Domain.ProfileId", static keyAttributeBuilder => keyAttributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("ContentType", "string", static contentTypeAttributeBuilder => contentTypeAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: ProfileAvatarLimits.ContentTypeMaxLength)))
        .Attribute("Hash", "string", static hashAttributeBuilder => hashAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: ProfileAvatarLimits.HashHexLength)))
        .Attribute("Bytes", "byte[]")
        .Attribute("UpdatedAtUtc", "DateTimeOffset"))
      .Build();
}
