#region Purpose
// Shared fakes for the permission evaluator runfiles: a held-scopes source and an evaluator factory.
#endregion

#region Design
// RoleGrantFixture: Writes role grants through the real Role aggregate: the grant read ports are
// views over InMemoryRoleStore, so a test changes a role the way SetRolePermissions does.
#endregion

namespace TimeWarp.Architecture.Authorization
{

  using Microsoft.Extensions.Options;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Identity;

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
    internal static async Task SetPermissionsAsync(this InMemoryRoleStore inMemoryRoleStore, Guid roleId, IEnumerable<string> permissionIds)
    {
      Role role = await inMemoryRoleStore.FindAsync(RoleId.From(roleId)) ?? throw new InvalidOperationException($"No role {roleId}.");
      role.SetPermissions(permissionIds);
      await inMemoryRoleStore.UpdateAsync(role);
    }

    internal static async Task SetAgentScopesAsync(this InMemoryRoleStore inMemoryRoleStore, Guid roleId, IEnumerable<string> scopes)
    {
      Role role = await inMemoryRoleStore.FindAsync(RoleId.From(roleId)) ?? throw new InvalidOperationException($"No role {roleId}.");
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
      IOptions<BootstrapAdministratorOptions> options = Options.Create(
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
}
