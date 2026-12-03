#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include permission-evaluator-fakes-tests.cs

// Co-located Jaribu tests for PermissionEvaluator + AgentScopePermissionSeed (182-001 / 182-006).
// Run standalone:  dotnet run source/container-apps/web/platform/authorization/permission-evaluator-tests.cs

#region Purpose
// Host-free coverage of role→permission expansion, scheme gates, bootstrap admin, seed invariants, and single-flight caching.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using TimeWarp.Architecture.Features;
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
      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles: new InMemoryPrincipalRoleStore(),
        rolePermissions: RoleGrantFixture.SeededPermissions(),
        bootstrap: []);
      PrincipalId id = PrincipalId.New();

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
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
      (await evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.ProfileRead))
        .ShouldBeTrue();
      (await evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminAccess))
        .ShouldBeFalse();
    }

    public static async Task Administrator_Should_ExpandAdminAndSelfService()
    {
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Administrator]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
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
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Member]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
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
        (await evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.MockIdentitySession, adminPermission))
          .ShouldBeFalse();
      }
    }

    public static async Task ReadManage_SeedSets_Should_DifferAndBeSeparable()
    {
      // Registry ids are distinct (1:1 policy names); seed Administrator carries both halves.
      PermissionIds.AdminRolesRead.ShouldNotBe(PermissionIds.AdminRolesManage);
      PermissionIds.AdminPrincipalsRead.ShouldNotBe(PermissionIds.AdminPrincipalsManage);
      RolePermissionSeed.DefaultGrants[RoleIds.Administrator]
        .ShouldContain(PermissionIds.AdminRolesRead);
      RolePermissionSeed.DefaultGrants[RoleIds.Administrator]
        .ShouldContain(PermissionIds.AdminRolesManage);

      // Store can grant read without manage (rebundle without a new product role Guid).
      // EffectiveRolesResolver only emits RoleIds.All entries, so rebundle Administrator grants.
      InMemoryRoleStore roles = new();
      InMemoryRolePermissionStore rolePermissions = new(roles);
      await roles.SetPermissionsAsync(
        RoleIds.Administrator,
        [
          PermissionIds.AdminAccess,
          PermissionIds.AdminRolesRead,
          PermissionIds.AdminPrincipalsRead,
          PermissionIds.ProfileRead,
          PermissionIds.SettingsRead,
          PermissionIds.CredentialManageSelf,
        ]);

      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Administrator]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        rolePermissions,
        bootstrap: []);

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldContain(PermissionIds.AdminRolesRead);
      permissions.ShouldContain(PermissionIds.AdminPrincipalsRead);
      permissions.ShouldNotContain(PermissionIds.AdminRolesManage);
      permissions.ShouldNotContain(PermissionIds.AdminPrincipalsManage);
    }

    public static async Task NullOrUnknownScheme_Should_YieldEmptyPermissions()
    {
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Administrator]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      (await evaluator.GetPermissionsAsync(id, authenticationScheme: null)).ShouldBeEmpty();
      (await evaluator.GetPermissionsAsync(id, "some-other-scheme")).ShouldBeEmpty();
    }

    public static async Task BootstrapAdministrator_Should_UnionAdminPermissions()
    {
      PrincipalId id = PrincipalId.New();
      PermissionEvaluator evaluator = CreateEvaluator(
        new InMemoryPrincipalRoleStore(),
        RoleGrantFixture.SeededPermissions(),
        bootstrap: [id.Value.ToString()]);

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
        AuthenticationSchemeNames.IdentitySession);

      permissions.ShouldContain(PermissionIds.AdminAccess);
      permissions.ShouldContain(PermissionIds.AdminRolesManage);
      permissions.ShouldContain(PermissionIds.ProfileRead);
      permissions.ShouldContain(PermissionIds.CredentialManageSelf);
    }

    public static async Task Developer_Should_ExpandDeveloperSet()
    {
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Developer]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      IReadOnlyList<string> permissions = await evaluator.GetPermissionsAsync(
        id,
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
      // Task 183: Blazor SSR evaluates several policies concurrently in one request scope; the
      // scoped evaluator must share ONE sequential store expansion or concurrent queries race the
      // scoped PostgresDbContext ("A second operation was started on this context" → page 500).
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Administrator]);

      CountingRolePermissionStore countingStore = new(RoleGrantFixture.SeededPermissions());
      PermissionEvaluator evaluator = CreateEvaluator(principalRoles, countingStore, bootstrap: []);

      Task<bool>[] checks =
      [
        evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminRolesRead),
        evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminAccess),
        evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.SettingsRead),
        evaluator.HasPermissionAsync(id, AuthenticationSchemeNames.IdentitySession, PermissionIds.ProfileRead),
      ];
      // Every check is issued before any store query may finish, so the first flight cannot
      // complete (and be evicted) before the later checks join it — deterministic under load.
      countingStore.ReleaseGets();
      bool[] results = await Task.WhenAll(checks);

      results.ShouldAllBe(static granted => granted);
      countingStore.MaxConcurrentGets.ShouldBe(1,
        "Concurrent permission checks must not overlap store queries (scoped DbContext is single-flight only).");
      countingStore.TotalGets.ShouldBe(1,
        "All concurrent checks for one principal must share a single expansion.");
    }

    public static async Task AfterRoleGrantChange_Should_ReExpand()
    {
      InMemoryPrincipalRoleStore principalRoles = new();
      PrincipalId id = PrincipalId.New();
      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Member]);

      PermissionEvaluator evaluator = CreateEvaluator(
        principalRoles,
        RoleGrantFixture.SeededPermissions(),
        bootstrap: []);

      (await evaluator.HasPermissionAsync(
          id, AuthenticationSchemeNames.IdentitySession, PermissionIds.DeveloperAccess))
        .ShouldBeFalse();

      await principalRoles.SetRoleIdsAsync(id, [RoleIds.Member, RoleIds.Developer]);

      (await evaluator.HasPermissionAsync(
          id, AuthenticationSchemeNames.IdentitySession, PermissionIds.DeveloperAccess))
        .ShouldBeTrue(
          "Completed expansions must not stick on the scoped evaluator (circuit-lifetime cache hides nav after SetPrincipalRoles).");
    }

    private sealed class CountingRolePermissionStore : IRolePermissionStore
    {
      private readonly InMemoryRolePermissionStore Inner;
      private readonly TaskCompletionSource Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
      private int InFlight;

      public CountingRolePermissionStore(InMemoryRolePermissionStore inner) => Inner = inner;

      public int TotalGets;
      public int MaxConcurrentGets;

      // Holds every store query open until the test has issued all of its concurrent checks.
      public void ReleaseGets() => Gate.TrySetResult();

      public async Task<IReadOnlyList<string>> GetPermissionIdsForRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
      {
        Interlocked.Increment(ref TotalGets);
        int concurrent = Interlocked.Increment(ref InFlight);
        InterlockedExtensions.Max(ref MaxConcurrentGets, concurrent);
        try
        {
          await Gate.Task.WaitAsync(cancellationToken);
          return await Inner.GetPermissionIdsForRoleAsync(roleId, cancellationToken);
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
      InMemoryRolePermissionStore store = RoleGrantFixture.SeededPermissions();

      foreach ((Guid roleId, IReadOnlyList<string> expected) in RolePermissionSeed.DefaultGrants)
      {
        IReadOnlyList<string> actual = await store.GetPermissionIdsForRoleAsync(roleId);
        actual.ShouldBe(expected, ignoreOrder: true);
      }
    }

    public static async Task RoleWrite_Should_ReplaceAndClearWhatTheReadPortSees()
    {
      InMemoryRoleStore roles = new();
      InMemoryRolePermissionStore store = new(roles);
      Guid roleId = RoleIds.Operator;

      await roles.SetPermissionsAsync(roleId, [PermissionIds.AdminAccess]);
      (await store.GetPermissionIdsForRoleAsync(roleId)).ShouldBe([PermissionIds.AdminAccess]);

      await roles.SetPermissionsAsync(roleId, []);
      (await store.GetPermissionIdsForRoleAsync(roleId)).ShouldBeEmpty();
      (await store.GetPermissionIdsForRoleAsync(Guid.NewGuid())).ShouldBeEmpty();
    }
  }
}
