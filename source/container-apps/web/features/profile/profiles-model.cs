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
      .Class("Profile", static profile => profile
        .Apply(new DomainModel.DomainProfile.AggregateRoot(Table: "profiles", Schema: "profiles"))
        .Attribute("Id", "Domain.ProfileId", static id => id.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("DisplayName", "string", static displayName => displayName.Apply(new DomainModel.DomainProfile.Column(MaxLength: 100)))
        .Attribute("Email", "string", "0..1", static email => email.Apply(new DomainModel.DomainProfile.Column(MaxLength: 254, OmitFromConstructor: true)))
        .Attribute("Language", "string", static language => language.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Region", "string", static region => region.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Theme", "string", static theme => theme.Apply(new DomainModel.DomainProfile.Column()))
        .Attribute("Notifications", "bool", static notifications => notifications.Apply(new DomainModel.DomainProfile.Column(OmitFromConstructor: true))))
      .Build();
}
