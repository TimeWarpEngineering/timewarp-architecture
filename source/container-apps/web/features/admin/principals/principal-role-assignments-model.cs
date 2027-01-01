#region Purpose
// Define the PrincipalRoleAssignment row and its PostgreSQL mapping.
#endregion

#region Design
// The replace-set store owns these grants independently of the packaged Principal.
// Task 729: this row stays the platform grant. It does not grow an organization column.
// Tenant membership is a different aggregate. See skills/tw-tenancy.
#endregion

namespace TimeWarp.Architecture.Features;

internal static class PrincipalRoleAssignmentsModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("principal-role-assignments")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("PrincipalRoleAssignment", static rowClassBuilder => rowClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "principal_roles", Schema: "identity"))
        .Attribute("PrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Column(Key: true)))
        .Attribute("RoleId", "Admin.Roles.RoleId", static roleIdAttributeBuilder => roleIdAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(Key: true))))
      .Build();
}
