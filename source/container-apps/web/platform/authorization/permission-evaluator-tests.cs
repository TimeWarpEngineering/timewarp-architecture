#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include permission-evaluator-fakes-tests.cs

#region Purpose
// Host-free coverage of role→permission expansion, scheme gates, bootstrap admin, seed invariants, and single-flight caching.
#endregion

#region Design
// ConcurrentChecks_Should_SingleFlightStoreExpansion: Every check is issued before any store query
// may finish, so the first flight cannot complete (and be evicted) before the later checks join it
// — deterministic under load.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Authorization.PermissionEvaluatorFactory;

  [TestTag("Application")]
  internal class PermissionEvaluator_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<PermissionEvaluator_Given_>();

    public static async Task EmptyPrincipalStore_Should_ExpandMemberSelfService()
    {
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        principalRoleStore: new InMemoryPrincipalRoleStore(),
        rolePermissionStore: RoleGrantFixture.SeededPermissions(),
        bootstrap: []);
      PrincipalId principalId = PrincipalId.New();

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldBe(
      [
        PermissionIds.ProfileRead,
        PermissionIds.ProfileWrite,
        PermissionIds.SettingsRead,
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.CredentialManageSelf,
        PermissionIds.FeedbackFileSelf,
      ]);
      (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.ProfileRead))
        .ShouldBeTrue();
      (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminAccess))
        .ShouldBeFalse();
    }

    public static async Task Administrator_Should_ExpandAdminAndSelfService()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldContain(PermissionIds.AdminAccess);
      permissions.ShouldContain(PermissionIds.AdminRolesRead);
      permissions.ShouldContain(PermissionIds.AdminRolesManage);
      permissions.ShouldContain(PermissionIds.AdminPrincipalsRead);
      permissions.ShouldContain(PermissionIds.AdminPrincipalsManage);
      permissions.ShouldContain(PermissionIds.AdminProfilesRead);
      permissions.ShouldContain(PermissionIds.ProfileRead);
      permissions.ShouldContain(PermissionIds.SettingsRead);
      permissions.ShouldContain(PermissionIds.SettingsWrite);
      permissions.ShouldContain(PermissionIds.CredentialManageSelf);
      permissions.ShouldNotContain(PermissionIds.DeveloperAccess);
    }

    public static async Task Member_Should_NotHaveAdminPermissions()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.MockIdentitySession);

      permissions.ShouldBe(
      [
        PermissionIds.ProfileRead,
        PermissionIds.ProfileWrite,
        PermissionIds.SettingsRead,
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.CredentialManageSelf,
        PermissionIds.FeedbackFileSelf,
      ]);
      foreach (string adminPermission in RolePermissionSeed.AdminPermissions)
      {
        permissions.ShouldNotContain(adminPermission);
        (await permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.MockIdentitySession, adminPermission))
          .ShouldBeFalse();
      }
    }

    public static async Task ReadManage_SeedSets_Should_DifferAndBeSeparable()
    {
      PermissionIds.AdminRolesRead.ShouldNotBe(PermissionIds.AdminRolesManage);
      PermissionIds.AdminPrincipalsRead.ShouldNotBe(PermissionIds.AdminPrincipalsManage);
      RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId]
        .ShouldContain(PermissionIds.AdminRolesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId]
        .ShouldContain(PermissionIds.AdminRolesManage);

      InMemoryRoleStore inMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(inMemoryRoleStore);
      await inMemoryRoleStore.SetPermissionsAsync(
        RoleIds.AdministratorRoleId,
        [
          PermissionIds.AdminAccess,
          PermissionIds.AdminRolesRead,
          PermissionIds.AdminPrincipalsRead,
          PermissionIds.ProfileRead,
          PermissionIds.SettingsRead,
          PermissionIds.CredentialManageSelf,
        ]);

      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        inMemoryRolePermissionStore,
        bootstrap: []);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldContain(PermissionIds.AdminRolesRead);
      permissions.ShouldContain(PermissionIds.AdminPrincipalsRead);
      permissions.ShouldNotContain(PermissionIds.AdminRolesManage);
      permissions.ShouldNotContain(PermissionIds.AdminPrincipalsManage);
    }

    public static async Task NullOrUnknownScheme_Should_YieldEmptyPermissions()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      (await permissionEvaluator.GetPermissionsAsync(principalId, authenticationScheme: null)).ShouldBeEmpty();
      (await permissionEvaluator.GetPermissionsAsync(principalId, "some-other-scheme")).ShouldBeEmpty();
    }

    public static async Task BootstrapAdministrator_Should_UnionAdminPermissions()
    {
      PrincipalId principalId = PrincipalId.New();
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        new InMemoryPrincipalRoleStore(),
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [principalId.Value.ToString()]);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldContain(PermissionIds.AdminAccess);
      permissions.ShouldContain(PermissionIds.AdminRolesManage);
      permissions.ShouldContain(PermissionIds.ProfileRead);
      permissions.ShouldContain(PermissionIds.CredentialManageSelf);
    }

    public static async Task Developer_Should_ExpandDeveloperSet()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await permissionEvaluator.GetPermissionsAsync(
        principalId,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldBe(
      [
        PermissionIds.DeveloperAccess,
        PermissionIds.DeveloperClaimsRead,
        PermissionIds.ProfileRead,
        PermissionIds.ProfileWrite,
        PermissionIds.SettingsRead,
        PermissionIds.AgentLinkManageSelf,
        PermissionIds.CredentialManageSelf,
        PermissionIds.FeedbackFileSelf,
      ]);
      permissions.ShouldNotContain(PermissionIds.AdminAccess);
    }

    public static async Task PermissionPolicyRegistration_Should_ExposeAllPermissionIds()
    {
      await Task.CompletedTask;
      PermissionPolicyRegistration.AllPermissionPolicyNames.ShouldBe(PermissionIds.All);
    }

    public static async Task AgentScopeSeed_Should_NotIntersectAdminPermissions()
    {
      await Task.CompletedTask;
      HashSet<string> admin = new(RolePermissionSeed.AdminPermissions, StringComparer.Ordinal);
      foreach ((string scope, IReadOnlyList<string> permissions) in AgentScopePermissionSeed.DefaultGrants)
      {
        foreach (string permissionId in permissions)
        {
          admin.Contains(permissionId).ShouldBeFalse(
            $"Agent scope '{scope}' must not grant admin permission '{permissionId}'.");
        }
      }
    }

    public static async Task ConcurrentChecks_Should_SingleFlightStoreExpansion()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);

      CountingRolePermissionStore countingRolePermissionStore = new(RoleGrantFixture.SeededPermissions());
      PermissionEvaluator permissionEvaluator = CreateEvaluator(inMemoryPrincipalRoleStore, countingRolePermissionStore, bootstrap: []);

      Task<bool>[] checks =
      [
        permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminRolesRead),
        permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminAccess),
        permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.SettingsRead),
        permissionEvaluator.HasPermissionAsync(principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.ProfileRead),
      ];
      countingRolePermissionStore.ReleaseGets();
      bool[] results = await Task.WhenAll(checks);

      results.ShouldAllBe(static granted => granted);
      countingRolePermissionStore.MaxConcurrentGets.ShouldBe(1,
        "Concurrent permission checks must not overlap store queries (scoped DbContext is single-flight only).");
      countingRolePermissionStore.TotalGets.ShouldBe(1,
        "All concurrent checks for one principal must share a single expansion.");
    }

    public static async Task AfterRoleGrantChange_Should_ReExpand()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      (await permissionEvaluator.HasPermissionAsync(
          principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.DeveloperAccess))
        .ShouldBeFalse();

      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.DeveloperRoleId]);

      (await permissionEvaluator.HasPermissionAsync(
          principalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.DeveloperAccess))
        .ShouldBeTrue(
          "Completed expansions must not stick on the scoped evaluator (circuit-lifetime cache hides nav after SetPrincipalRoles).");
    }

    private sealed class CountingRolePermissionStore : IRolePermissionStore
    {
      private readonly InMemoryRolePermissionStore InnerInMemoryRolePermissionStore;
      private readonly TaskCompletionSource GateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      private int InFlight;

      public CountingRolePermissionStore(InMemoryRolePermissionStore innerInMemoryRolePermissionStore) => InnerInMemoryRolePermissionStore = innerInMemoryRolePermissionStore;

      public int TotalGets;
      public int MaxConcurrentGets;

      public void ReleaseGets() => GateTaskCompletionSource.TrySetResult();

      public async Task<IReadOnlyList<string>> GetPermissionIdsForRoleAsync(
        RoleId roleId,
        CancellationToken cancellationToken = default)
      {
        Interlocked.Increment(ref TotalGets);
        int concurrent = Interlocked.Increment(ref InFlight);
        InterlockedExtensions.Max(ref MaxConcurrentGets, concurrent);
        try
        {
          await GateTaskCompletionSource.Task.WaitAsync(cancellationToken);
          return await InnerInMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(roleId, cancellationToken);
        }
        finally
        {
          Interlocked.Decrement(ref InFlight);
        }
      }
    }

    private static class InterlockedExtensions
    {
      public static void Max(ref int location, int value)
      {
        int current;
        while ((current = Volatile.Read(ref location)) < value
          && Interlocked.CompareExchange(ref location, value, current) != current)
        {
        }
      }
    }
  }

  [TestTag("Application")]
  internal class InMemoryRolePermissionStore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InMemoryRolePermissionStore_Given_>();

    public static async Task NewRoleStore_Should_ReadDefaultGrants()
    {
      InMemoryRolePermissionStore inMemoryRolePermissionStore = RoleGrantFixture.SeededPermissions();

      foreach ((RoleId roleId, IReadOnlyList<string> expected) in RolePermissionSeed.DefaultGrants)
      {
        IReadOnlyList<string> actual = await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(roleId);
        actual.ShouldBe(expected, ignoreOrder: true);
      }
    }

    public static async Task RoleWrite_Should_ReplaceAndClearWhatTheReadPortSees()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(inMemoryRoleStore);
      RoleId roleId = RoleIds.OperatorRoleId;

      await inMemoryRoleStore.SetPermissionsAsync(roleId, [PermissionIds.AdminAccess]);
      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(roleId)).ShouldBe([PermissionIds.AdminAccess]);

      await inMemoryRoleStore.SetPermissionsAsync(roleId, []);
      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(roleId)).ShouldBeEmpty();
      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(RoleId.New())).ShouldBeEmpty();
    }
  }
}
