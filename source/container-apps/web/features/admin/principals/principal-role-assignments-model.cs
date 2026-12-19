#region Purpose
// Define the PrincipalRoleAssignment row and its PostgreSQL mapping.
#endregion

#region Design
// The replace-set store owns these grants independently of the packaged Principal.
#endregion

namespace TimeWarp.Architecture.Features;

internal static class PrincipalRoleAssignmentsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("principal-role-assignments")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("PrincipalRoleAssignment", static row => row
        .Apply(new DomainModel.DomainProfile.Row(Table: "principal_roles", Schema: "identity"))
        .Attribute("PrincipalId", "PrincipalId", static id => id.Apply(new DomainModel.DomainProfile.Column(Key: true)))
        .Attribute("RoleId", "Admin.Roles.RoleId", static roleId => roleId.Apply(new DomainModel.DomainProfile.Column(Key: true))))
      .Build();
}
