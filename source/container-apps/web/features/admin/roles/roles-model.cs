#region Purpose
// The Role aggregate's class model: the source of Role's structure, its two value objects and its
// EF Core mapping.
#endregion

#region Design
// Task 586, the model-sourced pilot of task 580 (Decisions 3C, 4B, 5, 6; Q2 (a)). The TimeWarp
// domain profile is applied and Ramani's own record emitter is off, so the architecture generators
// own the code: DomainModelSourceGenerator emits Role's structural partial, PermissionGrant and
// AgentScopeGrant in web-domain, and EntityTypeConfigurationSourceGenerator emits
// RoleEntityTypeConfiguration in web-infrastructure when postgres is on. The checked-in copy of
// that output is goldens/domain-model/roles (dev regenerate-generated).
// The model is the source of structure, not of the rule set. Factories, the four operation
// bodies, the AgentScopes catalog order, IsProductRole and Invariants are hand-written in
// role-domain.cs. The four operations are untyped signatures here (task 596): UpdateDetails,
// SetPermissions, SetAgentScopes and EnsureRemovable. SetPermissions and SetAgentScopes take
// string with multiplicity 0..*, which the domain generator emits as IEnumerable<string> so the
// partials match the methods that already exist (CM009 rejects IEnumerable<string> as TypeName).
// Create stays hand-written.
// Every fact below reproduces the hand-written mapping of task 473 with no schema change:
// Role is «AggregateRoot» on identity.roles with a RoleId key ([TypedId], web-ids) stored as Guid.
// Name and Description are required text with no length (the contracts cap neither).
// IsProductRole is derived from RoleCatalog, so it is not mapped.
// PermissionGrant and AgentScopeGrant are «ValueObject»s with one non-blank string each, 128 and
// 64 long: the lengths the identity.role_permissions and identity.role_agent_scopes columns had
// before the aggregate existed. Each is owned by Role on its table, keyed by RoleId plus the
// value, with no surrogate id; the owner key RoleId is a foreign key to identity.roles (cascade).
// The backing lists keep their 473 names, PermissionList and AgentScopeList (the «Owned» default
// would be PermissionsList), because EF binds them by name. AgentScopes is NavigationRead.Custom:
// it reads back in catalog order (task 478), which role-domain.cs writes.
// The permission child is named PermissionGrant, not RolePermission: CA1711 reserves the
// Permission suffix for System.Security permission types.
// identity.principal_roles gets no foreign key to identity.roles: its RoleId is a raw Guid owned
// by the principals slice, SetPrincipalRoles accepts only RoleIds.All, and product roles cannot
// be deleted, so a principal_roles row cannot point at a deleted role through the API.
// The roles and grant tables share one model. The pending-model check verifies that
// the latest migration snapshot includes its schema and foreign keys.
// The holder is internal: this -model.cs file compiles into web-domain and web-infrastructure
// (sharedLayers, task 584). web-domain-tests runs Definition() through InternalsVisibleTo.
// Ramani types are fully qualified, as in DomainProfile's Design, so Ramani's Profile type never
// meets the Profiles slice. DomainProfile is named DomainModel.DomainProfile, relative to the
// TimeWarp.Architecture root, because a using of its namespace would be a global using (TW0007).
// The holder's namespace is the slice's, so the generated types land in its Domain and
// Infrastructure namespaces and RoleId binds with no using.
// Task 729: Role stays this deployment catalog. A tenant membership does not store a RoleId
// and does not opt this file into strict ownership. See skills/tw-tenancy.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

internal static class RolesModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("roles")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("Role", static roleClassBuilder => roleClassBuilder
        .Apply(new DomainModel.DomainProfile.AggregateRoot(Table: "roles", Schema: "identity"))
        .Attribute("Id", "RoleId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.Id()))
        .Attribute("Name", "string")
        .Attribute("Description", "string")
        .Attribute("IsProductRole", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived())
        .Operation("UpdateDetails", static updateDetailsOperationSignatureBuilder => updateDetailsOperationSignatureBuilder
          .Parameter("name", "string")
          .Parameter("description", "string"))
        .Operation("SetPermissions", static setPermissionsOperationSignatureBuilder => setPermissionsOperationSignatureBuilder
          .Parameter("permissionIds", "string", "0..*"))
        .Operation("SetAgentScopes", static setAgentScopesOperationSignatureBuilder => setAgentScopesOperationSignatureBuilder
          .Parameter("scopes", "string", "0..*"))
        .Operation("EnsureRemovable", static _ => { }))
      .Class("PermissionGrant", static grantClassBuilder => grantClassBuilder
        .Apply(new DomainModel.DomainProfile.ValueObject())
        .Attribute("PermissionId", "string", static permissionIdAttributeBuilder => permissionIdAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 128, NonBlank: true))))
      .Class("AgentScopeGrant", static grantClassBuilder => grantClassBuilder
        .Apply(new DomainModel.DomainProfile.ValueObject())
        .Attribute("Scope", "string", static scopeAttributeBuilder => scopeAttributeBuilder.Apply(new DomainModel.DomainProfile.Column(MaxLength: 64, NonBlank: true))))
      .Composition
      (
        "Role", "Permissions", "0..*",
        "PermissionGrant", "Role", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainModel.DomainProfile.Owned(Table: "role_permissions", Field: "PermissionList")),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Composition
      (
        "Role", "AgentScopes", "0..*",
        "AgentScopeGrant", "Role", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new DomainModel.DomainProfile.Owned(Table: "role_agent_scopes", Field: "AgentScopeList", NavigationRead: DomainModel.DomainProfile.NavigationRead.Custom)),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Build();
}
