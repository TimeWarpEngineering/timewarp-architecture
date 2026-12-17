#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:include ../../platform/authorization/permission-evaluator-fakes-tests.cs

#region Purpose
// Host-free proof of the delegation rule: a linked agent's rights are the human's current
// permissions ∩ the grant − never-delegable, checked on every call against the live link.
#endregion

#region Design
// Task 409. Real AgentHumanLink, InMemoryAgentHumanLinkStore, AgentLinkDelegationSource, and
// DelegatedPermissionEvaluator over a real PermissionEvaluator (roles from InMemoryRoleStore, so
// a test removes a right the way SetRolePermissions does). ManualTimeProvider moves the clock to
// prove expiry. The HTTP path (token issuance, bearer, cookie mix) is
// tests/.../agent-links/agent-link-delegation-tests.cs.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentLinks
{

  using System;
  using System.Collections.Generic;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.AgentLinks.Application;
  using TimeWarp.Architecture.Features.AgentLinks.Domain;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Authorization.PermissionEvaluatorFactory;

  [TestTag("Application")]
  internal class AgentLinkDelegation_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgentLinkDelegation_Given_>();

    public static async Task ChosenGrant_Should_AllowOnlyTheGrantedPermission()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(false, [PermissionIds.ProfileWrite], null, delegationWorld.ManualTimeProvider.Now);

      IReadOnlyList<string> permissions = await delegationWorld.PermissionsAsync();

      permissions.ShouldBe([PermissionIds.ProfileWrite]);
      permissions.ShouldNotContain(PermissionIds.FeedbackFileSelf);
    }

    public static async Task AllGrant_Should_NeverIncludeCredentialOrLinkManagement()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);

      IReadOnlyList<string> permissions = await delegationWorld.PermissionsAsync();

      permissions.ShouldContain(PermissionIds.ProfileWrite);
      permissions.ShouldContain(PermissionIds.FeedbackFileSelf);
      permissions.ShouldNotContain(PermissionIds.CredentialManageSelf);
      permissions.ShouldNotContain(PermissionIds.AgentLinkManageSelf);
    }

    public static Task NeverDelegable_Should_BeRefusedAsAGrant()
    {
      SetAgentHumanLinkGrantRules.AreGrantable([PermissionIds.ProfileWrite]).ShouldBeTrue();
      SetAgentHumanLinkGrantRules.AreGrantable([PermissionIds.CredentialManageSelf]).ShouldBeFalse();
      SetAgentHumanLinkGrantRules.AreGrantable([PermissionIds.AgentLinkManageSelf]).ShouldBeFalse();
      SetAgentHumanLinkGrantRules.AreGrantable(["not.a.permission"]).ShouldBeFalse();
      DelegationRules.Effective(
          [PermissionIds.CredentialManageSelf, PermissionIds.ProfileWrite],
          allPermissions: false,
          [PermissionIds.CredentialManageSelf, PermissionIds.ProfileWrite])
        .ShouldBe([PermissionIds.ProfileWrite]);
      return Task.CompletedTask;
    }

    public static async Task HumanLosesARight_Should_DropItOnTheNextCall()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);
      (await delegationWorld.PermissionsAsync()).ShouldContain(PermissionIds.ProfileWrite);

      await delegationWorld.InMemoryRoleStore.SetPermissionsAsync(RoleIds.MemberRoleId, [PermissionIds.ProfileRead]);

      IReadOnlyList<string> permissions = await delegationWorld.PermissionsAsync();
      permissions.ShouldBe([PermissionIds.ProfileRead]);
    }

    public static async Task Expiry_Should_EndTheDelegation()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      DateTimeOffset now = delegationWorld.ManualTimeProvider.Now;
      delegationWorld.AgentHumanLink.SetGrant(false, [PermissionIds.ProfileWrite], now.AddHours(1), now);
      (await delegationWorld.PermissionsAsync()).ShouldBe([PermissionIds.ProfileWrite]);

      delegationWorld.ManualTimeProvider.Now = now.AddHours(2);

      (await delegationWorld.PermissionsAsync()).ShouldBeEmpty();
      (await delegationWorld.AgentLinkDelegationSource.FindActiveAsync(
          delegationWorld.AgentHumanLink.AgentPrincipalId,
          delegationWorld.AgentHumanLink.HumanPrincipalId))
        .ShouldBeNull();
    }

    public static async Task Revoke_Should_EndTheDelegationAndClearTheGrant()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);

      delegationWorld.AgentHumanLink.Revoke();

      delegationWorld.AgentHumanLink.HasGrant.ShouldBeFalse();
      (await delegationWorld.PermissionsAsync()).ShouldBeEmpty();
    }

    public static async Task ClearedGrant_Should_EndTheDelegation()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);

      delegationWorld.AgentHumanLink.SetGrant(false, [], null, delegationWorld.ManualTimeProvider.Now);

      (await delegationWorld.PermissionsAsync()).ShouldBeEmpty();
    }

    public static async Task NoLinkOrNoGrant_Should_FindNoDelegation()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();

      (await delegationWorld.AgentLinkDelegationSource.FindActiveAsync(
          delegationWorld.AgentHumanLink.AgentPrincipalId,
          delegationWorld.AgentHumanLink.HumanPrincipalId))
        .ShouldBeNull();
      (await delegationWorld.AgentLinkDelegationSource.FindActiveAsync(PrincipalId.New(), PrincipalId.New()))
        .ShouldBeNull();
      (await delegationWorld.AgentLinkDelegationSource.GetActiveAsync(DelegationId.New())).ShouldBeNull();
    }

    public static async Task MismatchedActor_Should_YieldNoPermissions()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);

      IReadOnlyList<string> permissions = await delegationWorld.DelegatedPermissionEvaluator.GetPermissionsAsync(
        PrincipalId.New(),
        delegationWorld.AgentHumanLink.HumanPrincipalId,
        DelegationId.From(delegationWorld.AgentHumanLink.Id.Value));

      permissions.ShouldBeEmpty();
    }

    public static Task SetGrant_Should_RefuseAPendingLinkAndAPastExpiry()
    {
      var pendingAgentHumanLink = AgentHumanLink.Create(PrincipalId.New(), PrincipalId.New());
      Should.Throw<InvalidOperationException>(() =>
        pendingAgentHumanLink.SetGrant(true, [], null, DateTimeOffset.UtcNow));

      pendingAgentHumanLink.Approve();
      Should.Throw<ArgumentException>(() =>
        pendingAgentHumanLink.SetGrant(true, [], DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow));
      Should.Throw<ArgumentException>(() =>
        pendingAgentHumanLink.SetGrant(true, [PermissionIds.ProfileWrite], null, DateTimeOffset.UtcNow));
      return Task.CompletedTask;
    }

    public static async Task RecordUse_Should_StampOncePerInterval()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);
      DelegationId delegationId = DelegationId.From(delegationWorld.AgentHumanLink.Id.Value);

      AgentDelegation? firstAgentDelegation = await delegationWorld.AgentLinkDelegationSource.GetActiveAsync(delegationId);
      await delegationWorld.AgentLinkDelegationSource.RecordUseAsync(firstAgentDelegation!);
      DateTimeOffset firstUse = delegationWorld.AgentHumanLink.LastDelegatedUseAt!.Value;

      delegationWorld.ManualTimeProvider.Now = delegationWorld.ManualTimeProvider.Now.AddMinutes(1);
      AgentDelegation? secondAgentDelegation = await delegationWorld.AgentLinkDelegationSource.GetActiveAsync(delegationId);
      await delegationWorld.AgentLinkDelegationSource.RecordUseAsync(secondAgentDelegation!);

      delegationWorld.AgentHumanLink.LastDelegatedUseAt.ShouldBe(firstUse);
    }
  }

  internal sealed class ManualTimeProvider : TimeProvider
  {
    public DateTimeOffset Now { get; set; } = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
  }

  internal sealed class DelegationWorld
  {
    private DelegationWorld(
      AgentHumanLink agentHumanLink,
      InMemoryRoleStore inMemoryRoleStore,
      ManualTimeProvider manualTimeProvider,
      AgentLinkDelegationSource agentLinkDelegationSource,
      DelegatedPermissionEvaluator delegatedPermissionEvaluator)
    {
      AgentHumanLink = agentHumanLink;
      InMemoryRoleStore = inMemoryRoleStore;
      ManualTimeProvider = manualTimeProvider;
      AgentLinkDelegationSource = agentLinkDelegationSource;
      DelegatedPermissionEvaluator = delegatedPermissionEvaluator;
    }

    public AgentHumanLink AgentHumanLink { get; }
    public InMemoryRoleStore InMemoryRoleStore { get; }
    public ManualTimeProvider ManualTimeProvider { get; }
    public AgentLinkDelegationSource AgentLinkDelegationSource { get; }
    public DelegatedPermissionEvaluator DelegatedPermissionEvaluator { get; }

    public static async Task<DelegationWorld> CreateAsync()
    {
      PrincipalId agentPrincipalId = PrincipalId.New();
      PrincipalId humanPrincipalId = PrincipalId.New();
      InMemoryRoleStore inMemoryRoleStore = new();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(humanPrincipalId, [RoleIds.MemberRoleId]);
      PermissionEvaluator permissionEvaluator = CreateEvaluator(
        inMemoryPrincipalRoleStore,
        new InMemoryRolePermissionStore(inMemoryRoleStore),
        bootstrap: []);

      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      var agentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      agentHumanLink.Approve();
      await inMemoryAgentHumanLinkStore.AddAsync(agentHumanLink);

      ManualTimeProvider manualTimeProvider = new();
      AgentLinkDelegationSource agentLinkDelegationSource = new(inMemoryAgentHumanLinkStore, manualTimeProvider);
      DelegatedPermissionEvaluator delegatedPermissionEvaluator = new(permissionEvaluator, agentLinkDelegationSource);
      return new DelegationWorld(
        agentHumanLink,
        inMemoryRoleStore,
        manualTimeProvider,
        agentLinkDelegationSource,
        delegatedPermissionEvaluator);
    }

    public Task<IReadOnlyList<string>> PermissionsAsync() =>
      DelegatedPermissionEvaluator.GetPermissionsAsync(
        AgentHumanLink.AgentPrincipalId,
        AgentHumanLink.HumanPrincipalId,
        DelegationId.From(AgentHumanLink.Id.Value));
  }
}
