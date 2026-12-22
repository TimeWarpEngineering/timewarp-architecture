#region Purpose
// Domain aggregate for a role: name, description, and the permission ids and agent scopes it owns.
#endregion

#region Design
// Model-sourced (task 586, the task 580 pilot). roles-model.cs is the source of Role's structure:
// the generated partial (goldens/domain-model/roles/role.g.cs) holds the class header
// (Entity<RoleId>, IAggregateRoot), the private backing lists PermissionList and AgentScopeList,
// the private constructor EF binds by parameter name, Name and Description with private set, the
// Permissions navigation, partial declarations of AgentScopes and IsProductRole, and the four
// operation signatures. This file is the behavior, which the model does not state: the model is
// the source of structure, not of the rule set (task 580 Decision 4B). The four operations below
// are `partial` bodies of those signatures (task 596); TWA0040 checks the merged public methods
// against the contracts. Create stays wholly hand-written.
// Two fail-closed Create overloads: Create(name, description)
// mints a RoleId for an admin-created role; Create(RoleId, ...) is the fixed-id path the stores
// use for the four product roles and for snapshot copies. Empty RoleId is rejected.
// Named mutations only: UpdateDetails replaces Name and Description as a pair (UpdateRole sends
// both); SetPermissions and SetAgentScopes are full replace, matching the IIdempotentCommand PUTs
// that call them, so a retry leaves the same set. Duplicates collapse (ordinal). Permissions keep
// the requested order. AgentScopes reads back in RoleCatalog.AgentScopes order (the AgentScopes.All
// copy) whatever the requested order or the order EF loaded the owned rows in (task 478): every
// read wants catalog order, so the root sorts and the Roles handlers project it as is. A scope
// outside the catalog sorts last, so Invariants still sees it. A child already present is kept as the same instance and only missing values are
// new, so EF sees unchanged rows as unchanged and deletes/inserts only the difference.
// Children are generated value records (PermissionGrant, AgentScopeGrant) over the generated
// backing lists; the generated EF mapping uses field access on those names. Catalog membership is
// checked against RoleCatalog, the domain copy of PermissionIds.All and AgentScopes.All (see its
// Design for the agreement test); the value objects check shape only.
// Product-role delete guard is a domain rule here, not a store guard: IsProductRole reads
// RoleCatalog.ProductRoleIds, and EnsureRemovable throws for a product role. Both stores call
// EnsureRemovable inside RemoveAsync, so no path deletes Member/Operator/Administrator/Developer;
// the DeleteRole handler checks IsProductRole first and answers 409.
// Protected core (Administrator keeps admin.*) is not a domain rule: AdminLockoutGuards in the
// application layer owns it and answers 409 before SetPermissions runs.
// The nested private Invariants validator is the save-time half and the aggregate's full rule set
// (DomainInvariantsGuard runs it from the SaveChanges hook; TWA0011/TWA0012 enforce the shape).
// IsProductRole: True for the four product roles (RoleIds.All); those cannot be deleted.
// SetPermissions: Replace the permission ids (empty clears). Each id must be in the permission catalog.
// SetAgentScopes: Replace the agent scopes (empty clears). Each scope must be in the agent-scope catalog.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Domain;

public sealed partial class Role
{
  public partial IReadOnlyList<AgentScopeGrant> AgentScopes =>
    [.. AgentScopeList.OrderBy(agentScopeGrant => RoleCatalog.AgentScopeRank(agentScopeGrant.Scope))];

  public partial bool IsProductRole => RoleCatalog.IsProductRole(Id);

  public static Role Create(string name, string description)
  {
    EnsureDetails(name, description);
    return new Role(RoleId.New(), name, description);
  }

  public static Role Create(RoleId roleId, string name, string description)
  {
    if (roleId.IsEmpty)
    {
      throw new ArgumentException("RoleId must be non-empty.", nameof(roleId));
    }

    EnsureDetails(name, description);
    return new Role(roleId, name, description);
  }

  public partial void UpdateDetails(string name, string description)
  {
    EnsureDetails(name, description);
    Name = name;
    Description = description;
  }

  public partial void SetPermissions(IEnumerable<string> permissionIds)
  {
    ArgumentNullException.ThrowIfNull(permissionIds);
    List<string> requested = [.. permissionIds.Distinct(StringComparer.Ordinal)];
    foreach (string permissionId in requested)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(permissionId, nameof(permissionIds));
      if (!RoleCatalog.IsPermissionId(permissionId))
      {
        throw new ArgumentException($"'{permissionId}' is not a known permission id.", nameof(permissionIds));
      }
    }

    List<PermissionGrant> next =
    [
      .. requested.Select(permissionId =>
        PermissionList.Find(permissionGrant => permissionGrant.PermissionId.Equals(permissionId, StringComparison.Ordinal))
        ?? new PermissionGrant(permissionId))
    ];
    PermissionList.Clear();
    PermissionList.AddRange(next);
  }

  public partial void SetAgentScopes(IEnumerable<string> scopes)
  {
    ArgumentNullException.ThrowIfNull(scopes);
    List<string> requested = [.. scopes.Distinct(StringComparer.Ordinal)];
    foreach (string scope in requested)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(scope, nameof(scopes));
      if (!RoleCatalog.IsAgentScope(scope))
      {
        throw new ArgumentException($"'{scope}' is not a known agent scope.", nameof(scopes));
      }
    }

    List<AgentScopeGrant> next =
    [
      .. requested.Select(scope =>
        AgentScopeList.Find(agentScopeGrant => agentScopeGrant.Scope.Equals(scope, StringComparison.Ordinal))
        ?? new AgentScopeGrant(scope))
    ];
    AgentScopeList.Clear();
    AgentScopeList.AddRange(next);
  }

  public partial void EnsureRemovable()
  {
    if (IsProductRole)
    {
      throw new InvalidOperationException($"Role '{Id}' is a product role and cannot be deleted.");
    }
  }

  private static void EnsureDetails(string name, string description)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(description);
  }

  private sealed class Invariants : AbstractValidator<Role>
  {
    public Invariants()
    {
      RuleFor(role => role.Name).NotEmpty();
      RuleFor(role => role.Description).NotEmpty();
      RuleForEach(role => role.Permissions)
        .Must(permissionGrant => RoleCatalog.IsPermissionId(permissionGrant.PermissionId))
        .WithMessage("Each permission must be in the permission catalog.");
      RuleForEach(role => role.AgentScopes)
        .Must(agentScopeGrant => RoleCatalog.IsAgentScope(agentScopeGrant.Scope))
        .WithMessage("Each agent scope must be in the agent-scope catalog.");
    }
  }
}
