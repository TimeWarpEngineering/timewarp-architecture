#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include permission-evaluator-fakes-tests.cs

#region Purpose
// Host-free coverage of agent-token permission expansion: ambient caller, held scopes, unions, and never granting admin.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using TimeWarp.Architecture.Features;

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Authorization.PermissionEvaluatorFactory;

  [TestTag("Application")]
  internal class PermissionEvaluatorAgentToken_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<PermissionEvaluatorAgentToken_Given_>();

    public static async Task AgentToken_WithoutAmbientCaller_Should_YieldEmptyEvenWithAdminRoles()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.EmptyFakeAgentPermissionScopeSource);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.AgentToken);

      permissions.ShouldBeEmpty();
      (await permissionEvaluator.HasPermissionAsync(
          principalId,
          AuthenticationSchemeNames.AgentToken,
          PermissionIds.AdminAccess))
        .ShouldBeFalse();
    }

    public static async Task AgentToken_WithScopes_Should_GrantMappedOnly()
    {
      PrincipalId principalId = PrincipalId.New();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.For(principalId, [AgentScopes.IdentityRead]));

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.AgentToken);

      permissions.ShouldBe(
      [
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.IdentityRead,
      ]);
      (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.AgentToken, PermissionIds.IdentityRead))
        .ShouldBeTrue();
      (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.AgentToken, PermissionIds.AdminAccess))
        .ShouldBeFalse();
      (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.AgentToken, PermissionIds.CredentialManageSelf))
        .ShouldBeFalse();
    }

    public static async Task AgentToken_MultipleScopes_Should_UnionPermissions()
    {
      PrincipalId principalId = PrincipalId.New();
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        new InMemoryPrincipalRoleStore(),
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.For(
          principalId,
          [AgentScopes.IdentityRead, AgentScopes.DemoInvoke, AgentScopes.CredentialManage]));

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.AgentToken);

      permissions.ShouldBe(
      [
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.IdentityRead,
        PermissionIds.CredentialManageSelf,
        PermissionIds.DemoInvoke,
      ]);
    }

    public static async Task AgentToken_UnknownScope_Should_BeIgnored()
    {
      PrincipalId principalId = PrincipalId.New();
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        new InMemoryPrincipalRoleStore(),
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.For(
          principalId,
          ["not-a-real-scope", AgentScopes.DemoInvoke]));

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.AgentToken);

      permissions.ShouldBe([PermissionIds.DemoInvoke]);
    }

    public static async Task AgentToken_PrincipalMismatch_Should_YieldEmpty()
    {
      PrincipalId requestedPrincipalId = PrincipalId.New();
      PrincipalId ambientPrincipalId = PrincipalId.New();
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        new InMemoryPrincipalRoleStore(),
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.For(
          ambientPrincipalId,
          [AgentScopes.IdentityRead]));

      (await permissionEvaluator.GetPermissionsAsync(requestedPrincipalId, AuthenticationSchemeNames.AgentToken))
        .ShouldBeEmpty();
    }

    public static async Task AgentToken_NeverGrantsAdmin_EvenWithAdminRolesInStore()
    {
      PrincipalId principalId = PrincipalId.New();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [],
        agentPermissionScopeSource: FakeAgentPermissionScopeSource.For(
          principalId,
          [AgentScopes.IdentityRead, AgentScopes.CredentialManage, AgentScopes.DemoInvoke]));

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.AgentToken);

      foreach (string adminPermission in RolePermissionSeed.AdminPermissions)
      {
        permissions.ShouldNotContain(adminPermission);
      }

      permissions.ShouldBe(
      [
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.IdentityRead,
        PermissionIds.CredentialManageSelf,
        PermissionIds.DemoInvoke,
      ]);
    }
  }
}
