#region Purpose
// Shared fakes for the permission evaluator runfiles: a held-scopes source and an evaluator factory.
#endregion

#region Design
// RoleGrantFixture: Writes role grants through the real Role aggregate: the grant read ports are
// views over InMemoryRoleStore, so a test changes a role the way SetRolePermissions does.
#endregion

namespace TimeWarp.Architecture.Authorization;
using BootstrapAdministratorOptions = TimeWarp.Architecture.Features.BootstrapAdministratorOptions;
using EffectiveRolesResolver = TimeWarp.Architecture.Features.EffectiveRolesResolver;
using InMemoryPrincipalStore = TimeWarp.Identity.InMemoryPrincipalStore;
using InMemoryRolePermissionStore = TimeWarp.Architecture.Features.Admin.Roles.Application.InMemoryRolePermissionStore;
using InMemoryRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.InMemoryRoleStore;
using IPrincipalRoleStore = TimeWarp.Architecture.Features.IPrincipalRoleStore;
using Options = Microsoft.Extensions.Options.Options;
using PrincipalId = TimeWarp.Identity.PrincipalId;
using Role = TimeWarp.Architecture.Features.Admin.Roles.Domain.Role;
using RoleId = TimeWarp.Architecture.Features.Admin.Roles.RoleId;

internal sealed class FakeAgentPermissionScopeSource : IAgentPermissionScopeSource
{
  public static FakeAgentPermissionScopeSource EmptyFakeAgentPermissionScopeSource { get; } = new(null, null);

  private readonly PrincipalId? AmbientPrincipalId;
  private readonly IReadOnlyList<string>? Scopes;

  private FakeAgentPermissionScopeSource(PrincipalId? ambientPrincipalId, IReadOnlyList<string>? scopes)
  {
    AmbientPrincipalId = ambientPrincipalId;
    Scopes = scopes;
  }

  public static FakeAgentPermissionScopeSource For(PrincipalId principalId, IReadOnlyList<string> scopes) =>
    new(principalId, scopes);

  public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId)
  {
    if (AmbientPrincipalId is null || Scopes is null || AmbientPrincipalId != principalId)
    {
      return null;
    }

    return Scopes;
  }
}

internal static class RoleGrantFixture
{
  internal static async Task SetPermissionsAsync(this InMemoryRoleStore inMemoryRoleStore, RoleId roleId, IEnumerable<string> permissionIds)
  {
    Role role = await inMemoryRoleStore.FindAsync(roleId) ?? throw new InvalidOperationException($"No role {roleId}.");
    role.SetPermissions(permissionIds);
    await inMemoryRoleStore.UpdateAsync(role);
  }

  internal static async Task SetAgentScopesAsync(this InMemoryRoleStore inMemoryRoleStore, RoleId roleId, IEnumerable<string> scopes)
  {
    Role role = await inMemoryRoleStore.FindAsync(roleId) ?? throw new InvalidOperationException($"No role {roleId}.");
    role.SetAgentScopes(scopes);
    await inMemoryRoleStore.UpdateAsync(role);
  }

  internal static InMemoryRolePermissionStore SeededPermissions() => new(new InMemoryRoleStore());
}

internal static class PermissionEvaluatorFactory
{
  internal static PermissionEvaluator CreateEvaluator(
    IPrincipalRoleStore principalRoleStore,
    IRolePermissionStore rolePermissionStore,
    string[] bootstrap,
    IAgentPermissionScopeSource? agentPermissionScopeSource = null)
  {
    Microsoft.Extensions.Options.IOptions<BootstrapAdministratorOptions> options = Options.Create(
      new BootstrapAdministratorOptions
      {
        BootstrapAdministratorPrincipalIds = bootstrap
      });
    EffectiveRolesResolver effectiveRolesResolver = new(principalRoleStore, options, new InMemoryPrincipalStore());
    return new PermissionEvaluator(
      effectiveRolesResolver,
      rolePermissionStore,
      agentPermissionScopeSource ?? FakeAgentPermissionScopeSource.EmptyFakeAgentPermissionScopeSource);
  }
}
