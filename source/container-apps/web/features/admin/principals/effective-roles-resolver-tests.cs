#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free coverage of EffectiveRolesResolver + InMemoryPrincipalRoleStore first-admin claim
// and fail-closed wrapping of role-store read failures (task 160).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features
{

  using System.Threading.Tasks;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class EffectiveRolesResolver_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<EffectiveRolesResolver_Given_>();

    public static async Task EmptyStore_Should_YieldMemberOnly()
    {
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        principalRoleStore: new InMemoryPrincipalRoleStore(),
        bootstrap: []);
      PrincipalId principalId = PrincipalId.New();

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.MemberRoleId]);
    }

    public static async Task NonEmptyStore_Should_UseExactlyStoredRoles()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]);

      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, bootstrap: []);
      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]);
      roles.ShouldNotContain(RoleIds.MemberRoleId);
    }

    public static async Task Bootstrap_lookup_uses_one_batch_without_listing_accounts()
    {
      PrincipalId principalId = PrincipalId.New();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);
      ThrowingGetPrincipalStore throwingGetPrincipalStore = new();
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, [principalId.Value.ToString()], throwingGetPrincipalStore);
      for (int i = 0; i < 2; i++)
      {
        (await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId)).ShouldContain(RoleIds.AdministratorRoleId);
      }

      throwingGetPrincipalStore.Lookups.ShouldBe(1);
    }

    public static async Task Bootstrap_Should_UnionAdministratorAndMember()
    {
      PrincipalId principalId = PrincipalId.New();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId]);

      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, bootstrap: [principalId.Value.ToString()]);
      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.MemberRoleId, RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]);
    }

    public static async Task BootstrapEmptyStore_Should_YieldMemberAndAdministrator()
    {
      PrincipalId principalId = PrincipalId.New();
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        new InMemoryPrincipalRoleStore(),
        bootstrap: [principalId.Value.ToString()]);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
    }

    public static async Task InvalidBootstrapGuid_Should_BeIgnored()
    {
      PrincipalId principalId = PrincipalId.New();
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        new InMemoryPrincipalRoleStore(),
        bootstrap: ["not-a-guid", Guid.Empty.ToString()]);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.MemberRoleId]);
    }

    public static async Task Ordering_Should_FollowRoleIdsAll()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(
        principalId,
        [RoleIds.DeveloperRoleId, RoleIds.MemberRoleId, RoleIds.OperatorRoleId, RoleIds.AdministratorRoleId]);

      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, bootstrap: []);
      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe(RoleIds.All);
    }

    public static async Task RolelessHuman_Should_YieldMemberOnly()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(new InMemoryPrincipalRoleStore(), [], inMemoryPrincipalStore);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(humanPrincipal.Id);

      roles.ShouldBe([RoleIds.MemberRoleId]);
    }

    public static async Task RolelessAgent_Should_YieldNoRoles()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(new InMemoryPrincipalRoleStore(), [], inMemoryPrincipalStore);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(agentPrincipal.Id);

      roles.ShouldBeEmpty();
    }

    public static async Task RolelessService_Should_YieldNoRoles()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal servicePrincipal = Principal.Create(PrincipalKind.Service);
      await inMemoryPrincipalStore.AddPrincipalAsync(servicePrincipal);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(new InMemoryPrincipalRoleStore(), [], inMemoryPrincipalStore);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(servicePrincipal.Id);

      roles.ShouldBeEmpty();
    }

    public static async Task AgentWithStoredRole_Should_KeepThatRoleOnly()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(agentPrincipal.Id, [RoleIds.DeveloperRoleId]);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, [], inMemoryPrincipalStore);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(agentPrincipal.Id);

      roles.ShouldBe([RoleIds.DeveloperRoleId]);
    }

    public static async Task BootstrapAgent_Should_UnionAdministratorAndMember()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        new InMemoryPrincipalRoleStore(),
        [agentPrincipal.Id.Value.ToString()],
        inMemoryPrincipalStore);

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(agentPrincipal.Id);

      roles.ShouldBe([RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
    }

    public static async Task PrincipalStoreFailure_WhenUnassigned_Should_ThrowRoleResolutionFailedException()
    {
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        new InMemoryPrincipalRoleStore(),
        [],
        new ThrowingGetPrincipalStore());

      RoleResolutionFailedException roleResolutionFailedException = await Should.ThrowAsync<RoleResolutionFailedException>(
        () => effectiveRolesResolver.GetEffectiveRoleIdsAsync(PrincipalId.New()));

      roleResolutionFailedException.InnerException.ShouldBeOfType<InvalidOperationException>();
      roleResolutionFailedException.InnerException!.Message.ShouldBe(ThrowingGetPrincipalStore.FailureMessage);
    }

    public static async Task AssignedRoles_Should_IgnorePrincipalStoreFailure()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId]);
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(inMemoryPrincipalRoleStore, [], new ThrowingGetPrincipalStore());

      IReadOnlyList<RoleId> roles = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId);

      roles.ShouldBe([RoleIds.DeveloperRoleId]);
    }

    public static async Task StoreReadFailure_Should_ThrowRoleResolutionFailedException()
    {
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        principalRoleStore: new ThrowingGetPrincipalRoleStore(),
        bootstrap: []);
      PrincipalId principalId = PrincipalId.New();

      RoleResolutionFailedException roleResolutionFailedException = await Should.ThrowAsync<RoleResolutionFailedException>(
        () => effectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId));

      roleResolutionFailedException.InnerException.ShouldBeOfType<InvalidOperationException>();
      roleResolutionFailedException.InnerException!.Message.ShouldBe(ThrowingGetPrincipalRoleStore.FailureMessage);
    }

    public static async Task Cancellation_Should_NotWrapAsRoleResolutionFailed()
    {
      EffectiveRolesResolver effectiveRolesResolver = CreateResolver(
        principalRoleStore: new CancelledGetPrincipalRoleStore(),
        bootstrap: []);
      using CancellationTokenSource cancellationTokenSource = new();
      cancellationTokenSource.Cancel();

      await Should.ThrowAsync<OperationCanceledException>(
        () => effectiveRolesResolver.GetEffectiveRoleIdsAsync(PrincipalId.New(), cancellationTokenSource.Token));
    }

    private static EffectiveRolesResolver CreateResolver(
      IPrincipalRoleStore principalRoleStore,
      string[] bootstrap,
      IPrincipalStore? principalStore = null)
    {
      IOptions<BootstrapAdministratorOptions> options = Options.Create(
        new BootstrapAdministratorOptions
        {
          BootstrapAdministratorPrincipalIds = bootstrap
        });
      return new EffectiveRolesResolver(principalRoleStore, options, principalStore ?? new InMemoryPrincipalStore());
    }

    private sealed class ThrowingGetPrincipalRoleStore : IPrincipalRoleStore
    {
      public const string FailureMessage = "simulated role-store failure";

      public Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException(FailureMessage);

      public Task SetRoleIdsAsync(
        PrincipalId principalId,
        IReadOnlyList<RoleId> roleIds,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

      public Task<bool> TrySetRoleIdsAsync(
        PrincipalId principalId,
        IReadOnlyList<RoleId> roleIds,
        Func<Task<bool>> canWrite,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

      public Task<bool> TryClaimFirstAdministratorAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
    }

    private sealed class CancelledGetPrincipalRoleStore : IPrincipalRoleStore
    {
      public Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default)
      {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<RoleId>>([]);
      }

      public Task SetRoleIdsAsync(
        PrincipalId principalId,
        IReadOnlyList<RoleId> roleIds,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

      public Task<bool> TrySetRoleIdsAsync(
        PrincipalId principalId,
        IReadOnlyList<RoleId> roleIds,
        Func<Task<bool>> canWrite,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

      public Task<bool> TryClaimFirstAdministratorAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
    }

    private sealed class ThrowingGetPrincipalStore : IPrincipalStore
    {
      public const string FailureMessage = "simulated principal-store failure";
      public int Lookups { get; private set; }

      public Task<IReadOnlyDictionary<PrincipalId, PrincipalId>> ResolveSuccessorsAsync(
        IReadOnlyCollection<PrincipalId> ids, CancellationToken cancellationToken = default)
      {
        Lookups++;
        return Task.FromResult<IReadOnlyDictionary<PrincipalId, PrincipalId>>(ids.ToDictionary(principalId => principalId));
      }

      public Task<Principal?> GetPrincipalAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException(FailureMessage);

      public Task AddPrincipalAsync(Principal principal, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task UpdatePrincipalAsync(Principal principal, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task<IReadOnlyList<Principal>> ListPrincipalsAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task AddCredentialAsync(Credential credential, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task<Credential?> GetCredentialAsync(
        CredentialId credentialId,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task<Credential?> FindCredentialByHandleAsync(
        CredentialType credentialType,
        byte[] handle,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task<IReadOnlyList<Credential>> ListCredentialsAsync(
        PrincipalId principalId,
        bool includeRevoked = false,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task UpdateCredentialAsync(Credential credential, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public Task MergePrincipalAsync(
        PrincipalId sourcePrincipalId,
        PrincipalId targetPrincipalId,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    }
  }

  [TestTag("Application")]
  internal class InMemoryPrincipalRoleStore_FirstAdministrator_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InMemoryPrincipalRoleStore_FirstAdministrator_Given_>();

    public static async Task EmptyStore_FirstClaim_Should_AssignAdministratorAndMember()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId firstPrincipalId = PrincipalId.New();

      bool claimed = await inMemoryPrincipalRoleStore.TryClaimFirstAdministratorAsync(firstPrincipalId);

      claimed.ShouldBeTrue();
      IReadOnlyList<RoleId> roles = await inMemoryPrincipalRoleStore.GetRoleIdsAsync(firstPrincipalId);
      roles.ShouldBe([RoleIds.AdministratorRoleId, RoleIds.MemberRoleId], ignoreOrder: true);
    }

    public static async Task SecondClaim_Should_NotBecomeAdministrator()
    {
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      PrincipalId firstPrincipalId = PrincipalId.New();
      PrincipalId secondPrincipalId = PrincipalId.New();

      (await inMemoryPrincipalRoleStore.TryClaimFirstAdministratorAsync(firstPrincipalId)).ShouldBeTrue();
      (await inMemoryPrincipalRoleStore.TryClaimFirstAdministratorAsync(secondPrincipalId)).ShouldBeFalse();

      (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(secondPrincipalId)).ShouldBeEmpty();
      EffectiveRolesResolver effectiveRolesResolver = new(
        inMemoryPrincipalRoleStore,
        Options.Create(new BootstrapAdministratorOptions()),
        new InMemoryPrincipalStore());
      IReadOnlyList<RoleId> secondEffective = await effectiveRolesResolver.GetEffectiveRoleIdsAsync(secondPrincipalId);
      secondEffective.ShouldBe([RoleIds.MemberRoleId]);
    }
  }
}
