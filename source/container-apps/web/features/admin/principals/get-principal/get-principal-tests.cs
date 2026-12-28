#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include ../../../../platform/authorization/caller-permission-check-fakes-tests.cs
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: GetPrincipal contract round-trip, validator, endpoint policy, and handler
// behavior over in-memory stores with the real PermissionEvaluator: the profile appears only
// for a caller holding admin.profiles.read, is null for a principal with no profile row (and
// no row is created), and a missing principal is 404. HTTP 401/403 proofs live in
// web-server-integration-tests (principals-authorization-*-tests).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Principals
{

  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using System.Reflection;
  using System.Text.Json;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using GetHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.GetPrincipal.Handler;
  using DomainProfile = TimeWarp.Architecture.Features.Profiles.Domain.Profile;

  [TestTag("Contracts")]
  internal class GetPrincipalContract_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetPrincipalContract_Given_>();

    public static Task Response_Should_RoundTripThroughJson()
    {
      PrincipalId principalId = PrincipalId.New();
      GetPrincipal.Response response = new(new GetPrincipal.PrincipalDetailDto(
        principalId,
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isLocked: false,
        roleIds: [RoleIds.MemberRoleId, RoleIds.DeveloperRoleId],
        principalProfileDto: new GetPrincipal.PrincipalProfileDto("Ada", "ada@example.com", "en-US", "US", "dark", notifications: true)));

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      GetPrincipal.Response parsedResponse = JsonSerializer
        .Deserialize<GetPrincipal.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();

      parsedResponse.PrincipalDetailDto.PrincipalId.ShouldBe(principalId);
      parsedResponse.PrincipalDetailDto.PrincipalKind.ShouldBe(PrincipalKind.Human);
      parsedResponse.PrincipalDetailDto.RoleIds.ShouldBe([RoleIds.MemberRoleId, RoleIds.DeveloperRoleId]);
      parsedResponse.PrincipalDetailDto.PrincipalProfileDto.ShouldNotBeNull();
      parsedResponse.PrincipalDetailDto.PrincipalProfileDto.DisplayName.ShouldBe("Ada");
      parsedResponse.PrincipalDetailDto.PrincipalProfileDto.Email.ShouldBe("ada@example.com");
      parsedResponse.PrincipalDetailDto.PrincipalProfileDto.Theme.ShouldBe("dark");
      parsedResponse.PrincipalDetailDto.PrincipalProfileDto.Notifications.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Response_WithNoProfile_Should_RoundTripNull()
    {
      GetPrincipal.Response response = new(new GetPrincipal.PrincipalDetailDto(
        PrincipalId.New(), PrincipalKind.Agent, TrustTier.Provisional, true, false, [RoleIds.MemberRoleId]));
      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      JsonSerializer.Deserialize<GetPrincipal.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull().PrincipalDetailDto.PrincipalProfileDto.ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task Validator_Should_RejectEmptyPrincipalId()
    {
      GetPrincipal.Validator validator = new();
      validator.Validate(new GetPrincipal.Query { PrincipalId = default }).IsValid.ShouldBeFalse();
      validator.Validate(new GetPrincipal.Query { PrincipalId = PrincipalId.New() }).IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Route_Should_CarryThePrincipalId()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      new GetPrincipal.Query { PrincipalId = principalId }.GetRoute().ShouldEndWith($"api/admin/principals/{principalId.Value}");
      return Task.CompletedTask;
    }

    public static Task MockFactory_Should_EchoTheRequestedId()
    {
      PrincipalId principalId = PrincipalId.New();
      GetPrincipal.GetMockResponseFactory()(new GetPrincipal.Query { PrincipalId = principalId })
        .PrincipalDetailDto.PrincipalId.ShouldBe(principalId);
      return Task.CompletedTask;
    }

    public static Task Contract_Should_RequireAdminPrincipalsRead()
    {
      Attribute attribute = typeof(GetPrincipal).GetCustomAttributes()
        .Single(attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
      ((string?)attribute.GetType().GetProperty("Policy")!.GetValue(attribute)).ShouldBe(PermissionIds.AdminPrincipalsRead);
      return Task.CompletedTask;
    }
  }

  [TestTag("Handler")]
  internal class GetPrincipalHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetPrincipalHandler_Given_>();

    public static async Task MergedPrincipal_Should_ShowOnlyTheFinalAccountAndGateItsName()
    {
      foreach (bool grant in new[] { true, false })
      {
        GetWorld getWorld = new(grantProfilesRead: grant);
        Principal firstPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
        Principal middlePrincipal = await getWorld.AddAsync(PrincipalKind.Human);
        Principal finalPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
        await getWorld.AddProfileAsync(finalPrincipal, "Grace", "grace@example.com");
        await getWorld.InMemoryPrincipalStore.MergePrincipalAsync(firstPrincipal.Id, middlePrincipal.Id);
        await getWorld.InMemoryPrincipalStore.MergePrincipalAsync(middlePrincipal.Id, finalPrincipal.Id);

        GetPrincipal.PrincipalDetailDto originalPrincipalDetailDto = (await getWorld.GetAsync(firstPrincipal.Id)).AsT0.PrincipalDetailDto;
        (await getWorld.GetAsync(finalPrincipal.Id)).AsT0.PrincipalDetailDto.SurvivingAccount.ShouldBeNull();
        originalPrincipalDetailDto.PrincipalId.ShouldBe(firstPrincipal.Id);
        originalPrincipalDetailDto.SurvivingAccount.ShouldBe(new SurvivingAccount(finalPrincipal.Id, grant ? "Grace" : null));
      }
    }

    public static async Task Admin_Should_SeeRolesStatusAndFullProfile()
    {
      GetWorld getWorld = new();
      Principal adaPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      await getWorld.AddProfileAsync(adaPrincipal, "Ada Lovelace", "ada@example.com");

      GetPrincipal.PrincipalDetailDto principalDetailDto = (await getWorld.GetAsync(adaPrincipal.Id)).AsT0.PrincipalDetailDto;

      principalDetailDto.PrincipalId.Value.ShouldBe(adaPrincipal.Id.Value);
      principalDetailDto.PrincipalKind.ShouldBe(PrincipalKind.Human);
      principalDetailDto.IsActive.ShouldBeTrue();
      principalDetailDto.IsLocked.ShouldBeFalse();
      principalDetailDto.RoleIds.ShouldBe([RoleIds.MemberRoleId]);
      principalDetailDto.PrincipalProfileDto.ShouldNotBeNull();
      principalDetailDto.PrincipalProfileDto.DisplayName.ShouldBe("Ada Lovelace");
      principalDetailDto.PrincipalProfileDto.Email.ShouldBe("ada@example.com");
      principalDetailDto.PrincipalProfileDto.Language.ShouldBe("en-US");
      principalDetailDto.PrincipalProfileDto.Region.ShouldBe("US");
      principalDetailDto.PrincipalProfileDto.Theme.ShouldBe("system");
      principalDetailDto.PrincipalProfileDto.Notifications.ShouldBeFalse();
    }

    public static async Task PrincipalWithoutProfile_Should_HaveNullProfileAndCreateNone()
    {
      GetWorld getWorld = new();
      Principal agentPrincipal = await getWorld.AddAsync(PrincipalKind.Agent);

      (await getWorld.GetAsync(agentPrincipal.Id)).AsT0.PrincipalDetailDto.PrincipalProfileDto.ShouldBeNull();
      (await getWorld.GetAsync(agentPrincipal.Id)).AsT0.PrincipalDetailDto.RoleIds.ShouldBeEmpty();
      (await getWorld.InMemoryProfileStore.FindAsync(ProfileId.From(agentPrincipal.Id.Value))).ShouldBeNull("opening a principal never creates a profile");
    }

    public static async Task CallerWithoutProfilesRead_Should_GetNullProfile()
    {
      GetWorld getWorld = new(grantProfilesRead: false);
      Principal adaPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      await getWorld.AddProfileAsync(adaPrincipal, "Ada Lovelace", "ada@example.com");

      GetPrincipal.PrincipalDetailDto principalDetailDto = (await getWorld.GetAsync(adaPrincipal.Id)).AsT0.PrincipalDetailDto;

      principalDetailDto.PrincipalId.Value.ShouldBe(adaPrincipal.Id.Value);
      principalDetailDto.PrincipalProfileDto.ShouldBeNull();
    }

    public static async Task AccountLocks_Should_KeepHistoryAndRejectUnauthorizedOrMergedTargets()
    {
      GetWorld getWorld = new();
      Principal humanPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      Principal survivorPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      await getWorld.InMemoryPrincipalStore.MergePrincipalAsync(humanPrincipal.Id, survivorPrincipal.Id);
      foreach (bool isLocked in new[] { true, false })
      {
        (await getWorld.AccountLockService.SetFromSyncAsync(humanPrincipal.Id, isLocked, "Directory"))!.Status.ShouldBe(409);
      }

      var command = new SetAccountLock.Command { PrincipalId = survivorPrincipal.Id, IsLocked = true };
      (await getWorld.LockHandler(false).Handle(command, CancellationToken.None)).AsT1.Status.ShouldBe(403);
      DateTimeOffset before = DateTimeOffset.UtcNow;
      (await getWorld.LockHandler(true).Handle(command, CancellationToken.None)).AsT0.IsLocked.ShouldBeTrue();
      DateTimeOffset after = DateTimeOffset.UtcNow;
      (await getWorld.AccountLockService.SetFromSyncAsync(survivorPrincipal.Id, true, "Directory")).ShouldBeNull();
      (await getWorld.AccountLockService.SetFromSyncAsync(survivorPrincipal.Id, false, "Directory")).ShouldBeNull();

      GetPrincipal.PrincipalDetailDto principalDetailDto = (await getWorld.GetAsync(survivorPrincipal.Id)).AsT0.PrincipalDetailDto;
      principalDetailDto.IsActive.ShouldBeTrue();
      principalDetailDto.LockHistory.Count.ShouldBe(2);
      principalDetailDto.LockHistory[0].Actor.ShouldBe("Sync Directory");
      principalDetailDto.LockHistory[0].IsLocked.ShouldBeFalse();
      principalDetailDto.LockHistory[1].Actor.ShouldBe($"Principal {getWorld.ActorPrincipalId.Value}");
      principalDetailDto.LockHistory[1].ChangedAt.ShouldBeInRange(before, after);
      principalDetailDto.LockHistory[1].IsLocked.ShouldBeTrue();
    }

    public static async Task ConcurrentLocks_Should_LeaveOneActiveAdministrator()
    {
      GetWorld getWorld = new();
      Principal firstPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      Principal secondPrincipal = await getWorld.AddAsync(PrincipalKind.Human);
      await getWorld.InMemoryPrincipalRoleStore.SetRoleIdsAsync(firstPrincipal.Id, [RoleIds.AdministratorRoleId]);
      (await getWorld.AccountLockService.SetFromSyncAsync(firstPrincipal.Id, true, "Directory"))!.Status.ShouldBe(409);
      await getWorld.InMemoryPrincipalRoleStore.SetRoleIdsAsync(secondPrincipal.Id, [RoleIds.AdministratorRoleId]);
      TaskCompletionSource startTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      async Task<SharedProblemDetails?> LockAsync(PrincipalId principalId)
      {
        await startTaskCompletionSource.Task;
        return await getWorld.AccountLockService.SetFromSyncAsync(principalId, true, "Directory");
      }

      Task<SharedProblemDetails?> first = LockAsync(firstPrincipal.Id);
      Task<SharedProblemDetails?> second = LockAsync(secondPrincipal.Id);
      startTaskCompletionSource.SetResult();
      SharedProblemDetails?[] results = await Task.WhenAll(first, second);
      results.Count(sharedProblemDetails => sharedProblemDetails is null).ShouldBe(1);
      results.Single(sharedProblemDetails => sharedProblemDetails is not null)!.Status.ShouldBe(409);
      (await getWorld.InMemoryPrincipalStore.ListPrincipalsAsync()).Count(principal => principal.IsActive).ShouldBe(1);
    }

    public static async Task MissingPrincipal_Should_Be404()
    {
      GetWorld getWorld = new();

      SharedProblemDetails sharedProblemDetails = (await getWorld.GetAsync(PrincipalId.New())).AsT1;

      sharedProblemDetails.Status.ShouldBe(404);
    }
  }

  internal sealed class GetWorld
  {
    public InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
    private readonly GetHandler Handler;
    public PrincipalId ActorPrincipalId { get; } = PrincipalId.New();
    public InMemoryPrincipalRoleStore InMemoryPrincipalRoleStore { get; }
    public AccountLockService AccountLockService { get; }
    private readonly EffectiveRolesResolver EffectiveRolesResolver;

    public Application.SetAccountLock.Handler LockHandler(bool allowed)
    {
      FixedCaller fixedCaller = new(ActorPrincipalId);
      HumanPermissionGrants humanPermissionGrants = new();
      if (allowed) humanPermissionGrants.Grant(ActorPrincipalId, PermissionIds.AdminPrincipalsManage);
      return new(AccountLockService, new DelegatedRightsGuard(fixedCaller, EffectiveRolesResolver), fixedCaller,
        CallerPermissionCheckFactory.Create(fixedCaller, humanPermissionGrants, new NoAgentScopes()));
    }

    public GetWorld(bool grantProfilesRead = true)
    {
      var callerPrincipalId = PrincipalId.New();
      MemoryMergeBoundary memoryMergeBoundary = new();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new(memoryMergeBoundary);
      InMemoryPrincipalRoleStore = inMemoryPrincipalRoleStore;
      inMemoryPrincipalRoleStore.SetRoleIdsAsync(callerPrincipalId, [RoleIds.AdministratorRoleId]).GetAwaiter().GetResult();
      InMemoryRoleStore roleAggregatesInMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(roleAggregatesInMemoryRoleStore);
      if (!grantProfilesRead)
      {
        Role administratorRole = roleAggregatesInMemoryRoleStore.FindAsync(RoleIds.AdministratorRoleId).GetAwaiter().GetResult()!;
        administratorRole.SetPermissions(
          RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].Where(static id => id != PermissionIds.AdminProfilesRead));
        roleAggregatesInMemoryRoleStore.UpdateAsync(administratorRole).GetAwaiter().GetResult();
      }

      EffectiveRolesResolver effectiveRolesResolver = new(
        inMemoryPrincipalRoleStore,
        Options.Create(new BootstrapAdministratorOptions { BootstrapAdministratorPrincipalIds = [] }),
        InMemoryPrincipalStore);
      PermissionEvaluator permissionEvaluator = new(effectiveRolesResolver, inMemoryRolePermissionStore, new NoAgentScopes());
      AgentScopeApproval agentScopeApproval = new(effectiveRolesResolver, new InMemoryRoleAgentScopeStore(roleAggregatesInMemoryRoleStore), new InMemoryPrincipalAgentScopeStore());
      FixedCaller fixedCaller = new(callerPrincipalId);
      EffectiveRolesResolver = effectiveRolesResolver;
      InMemoryAccountLockStore inMemoryAccountLockStore = new(memoryMergeBoundary);
      AccountLockService = new(inMemoryAccountLockStore, InMemoryPrincipalStore, effectiveRolesResolver,
        inMemoryRolePermissionStore, System.TimeProvider.System);
      Handler = new GetHandler(
        InMemoryPrincipalStore,
        effectiveRolesResolver,
        CallerPermissionCheckFactory.Create(fixedCaller, permissionEvaluator, new NoAgentScopes()),
        new ProfileDirectory(InMemoryProfileStore),
        agentScopeApproval, inMemoryAccountLockStore);
    }

    public InMemoryProfileStore InMemoryProfileStore { get; } = new();

    public async Task<Principal> AddAsync(PrincipalKind principalKind)
    {
      Principal principal = Principal.Create(principalKind);
      await InMemoryPrincipalStore.AddPrincipalAsync(principal);
      return principal;
    }

    public async Task AddProfileAsync(Principal principal, string displayName, string email)
    {
      DomainProfile profile = DomainProfile.Create(ProfileId.From(principal.Id.Value), displayName, "en-US", "US", "system");
      profile.SetEmail(email);
      await InMemoryProfileStore.AddAsync(profile);
    }

    public async Task<OneOf.OneOf<GetPrincipal.Response, SharedProblemDetails>> GetAsync(PrincipalId principalId) =>
      await Handler.Handle(new GetPrincipal.Query { PrincipalId = principalId }, CancellationToken.None);

    private sealed class FixedCaller : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId PrincipalId;

      public FixedCaller(PrincipalId principalId) => PrincipalId = principalId;

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult<PrincipalId?>(PrincipalId);
    }

    private sealed class NoAgentScopes : IAgentPermissionScopeSource
    {
      public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) => null;
    }
  }
}
