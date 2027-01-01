#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);postgres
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
// AgentLinkDelegationReach_Given_ (task 409 review M2) is the structural check for requirement
// 6: a grant offers every delegable permission the human holds, so every contract whose policy
// is a delegable permission id must list the agent scheme. The in-app assistant's contracts
// (AgentChats) are out of scope by the task (the human's own tool) and are skipped by namespace.
// Task 719 requires the three directory operations to check settings.write in a browser session only.
// Mail administration also requires a browser session and checks admin.access.
// Assert the policy and scheme for every exception and keep settings.write agent-reachable.
// The feedback permissions are expected reachable only under `postgres`: a generated app without
// it has no feedback contracts (template.json excludes features/feedback), task 633.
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
  using System.Linq;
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
      await delegationWorld.SaveAsync();

      IReadOnlyList<string> permissions = await delegationWorld.PermissionsAsync();

      permissions.ShouldBe([PermissionIds.ProfileWrite]);
      permissions.ShouldNotContain(PermissionIds.FeedbackFileSelf);
    }

    public static async Task AllGrant_Should_NeverIncludeCredentialOrLinkManagement()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);
      await delegationWorld.SaveAsync();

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
      await delegationWorld.SaveAsync();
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
      await delegationWorld.SaveAsync();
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
      await delegationWorld.SaveAsync();

      delegationWorld.AgentHumanLink.Revoke();
      await delegationWorld.SaveAsync();

      delegationWorld.AgentHumanLink.HasGrant.ShouldBeFalse();
      (await delegationWorld.PermissionsAsync()).ShouldBeEmpty();
    }

    public static async Task ClearedGrant_Should_EndTheDelegation()
    {
      DelegationWorld delegationWorld = await DelegationWorld.CreateAsync();
      delegationWorld.AgentHumanLink.SetGrant(true, [], null, delegationWorld.ManualTimeProvider.Now);
      await delegationWorld.SaveAsync();

      delegationWorld.AgentHumanLink.SetGrant(false, [], null, delegationWorld.ManualTimeProvider.Now);
      await delegationWorld.SaveAsync();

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
      await delegationWorld.SaveAsync();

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
      await delegationWorld.SaveAsync();
      var delegationId = DelegationId.From(delegationWorld.AgentHumanLink.Id.Value);

      AgentDelegation? firstAgentDelegation = await delegationWorld.AgentLinkDelegationSource.GetActiveAsync(delegationId);
      await delegationWorld.AgentLinkDelegationSource.RecordUseAsync(firstAgentDelegation!);
      DateTimeOffset firstUse = (await delegationWorld.ReadAsync()).LastDelegatedUseAt!.Value;

      delegationWorld.ManualTimeProvider.Now = delegationWorld.ManualTimeProvider.Now.AddMinutes(1);
      AgentDelegation? secondAgentDelegation = await delegationWorld.AgentLinkDelegationSource.GetActiveAsync(delegationId);
      await delegationWorld.AgentLinkDelegationSource.RecordUseAsync(secondAgentDelegation!);

      (await delegationWorld.ReadAsync()).LastDelegatedUseAt.ShouldBe(firstUse);
    }
  }

  [TestTag("Contracts")]
  internal class AgentLinkDelegationReach_Given_
  {
    private static readonly string[] AssistantNamespaces =
    [
      "TimeWarp.Architecture.Features.AgentChats",
    ];

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgentLinkDelegationReach_Given_>();

    public static Task DelegablePolicy_Should_AcceptTheAgentScheme()
    {
      Dictionary<Type, string> browserOnly = new()
      {
        [typeof(Admin.DirectorySync.ReadDirectory)] = PermissionIds.SettingsWrite,
        [typeof(Admin.DirectorySync.PreviewDirectory)] = PermissionIds.SettingsWrite,
        [typeof(Admin.DirectorySync.ApplyDirectory)] = PermissionIds.SettingsWrite,
        [typeof(Admin.Mail.ReadMail)] = PermissionIds.AdminAccess,
        [typeof(Admin.Mail.SendTestMail)] = PermissionIds.AdminAccess
      };
      List<string> sessionOnly = [];
      HashSet<string> reachable = [with(StringComparer.Ordinal)];
      foreach ((Type contractType, string policy, string schemes) in PermissionContracts())
      {
        if (browserOnly.Remove(contractType, out string? expectedPolicy))
        {
          policy.ShouldBe(expectedPolicy);
          schemes.ShouldBe(AuthenticationSchemeNames.IdentitySession);
          continue;
        }

        if (!PermissionIds.All.Contains(policy) || !DelegationRules.IsDelegable(policy))
        {
          continue;
        }

        if (AssistantNamespaces.Contains(contractType.Namespace))
        {
          continue;
        }

        if (schemes.Split(',').Contains(AuthenticationSchemeNames.AgentToken))
        {
          reachable.Add(policy);
        }
        else
        {
          sessionOnly.Add($"{contractType.FullName} ({policy}: {schemes})");
        }
      }

      browserOnly.ShouldBeEmpty("All browser-only contracts must declare their authorization policy.");
      sessionOnly.ShouldBeEmpty(
        "A grant can list every delegable permission, so a contract whose policy is one must accept the agent scheme "
        + "(AuthenticationSchemeNames.SessionOrAgentToken).");
      string[] expectedReachable =
      [
        PermissionIds.ProfileRead, PermissionIds.ProfileWrite, PermissionIds.SettingsRead, PermissionIds.SettingsWrite,
        PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage, PermissionIds.AdminPrincipalsRead,
        PermissionIds.AdminPrincipalsManage,
#if postgres
        PermissionIds.AdminFeedbackManage, PermissionIds.FeedbackFileSelf,
#endif
      ];
      foreach (string permissionId in expectedReachable)
      {
        reachable.ShouldContain(permissionId);
      }

      return Task.CompletedTask;
    }

    private static IEnumerable<(Type ContractType, string Policy, string Schemes)> PermissionContracts()
    {
      foreach (Type contractType in typeof(PermissionIds).Assembly.GetTypes())
      {
        System.Attribute? attribute = System.Attribute.GetCustomAttributes(contractType, inherit: false)
          .SingleOrDefault(static attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
        if (attribute is null)
        {
          continue;
        }

        string? policy = (string?)attribute.GetType().GetProperty("Policy")?.GetValue(attribute);
        string? schemes = (string?)attribute.GetType().GetProperty("AuthenticationSchemes")?.GetValue(attribute);
        if (policy is not null)
        {
          yield return (contractType, policy, schemes ?? string.Empty);
        }
      }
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
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore,
      InMemoryRoleStore inMemoryRoleStore,
      ManualTimeProvider manualTimeProvider,
      AgentLinkDelegationSource agentLinkDelegationSource,
      DelegatedPermissionEvaluator delegatedPermissionEvaluator)
    {
      AgentHumanLink = agentHumanLink;
      InMemoryAgentHumanLinkStore = inMemoryAgentHumanLinkStore;
      InMemoryRoleStore = inMemoryRoleStore;
      ManualTimeProvider = manualTimeProvider;
      AgentLinkDelegationSource = agentLinkDelegationSource;
      DelegatedPermissionEvaluator = delegatedPermissionEvaluator;
    }

    public AgentHumanLink AgentHumanLink { get; }
    private InMemoryAgentHumanLinkStore InMemoryAgentHumanLinkStore { get; }

    public Task SaveAsync() => InMemoryAgentHumanLinkStore.UpdateAsync(AgentHumanLink);

    public async Task<AgentHumanLink> ReadAsync() =>
      (await InMemoryAgentHumanLinkStore.FindAsync(AgentHumanLink.Id)).ShouldNotBeNull();

    public InMemoryRoleStore InMemoryRoleStore { get; }
    public ManualTimeProvider ManualTimeProvider { get; }
    public AgentLinkDelegationSource AgentLinkDelegationSource { get; }
    public DelegatedPermissionEvaluator DelegatedPermissionEvaluator { get; }

    public static async Task<DelegationWorld> CreateAsync()
    {
      var agentPrincipalId = PrincipalId.New();
      var humanPrincipalId = PrincipalId.New();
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
        inMemoryAgentHumanLinkStore,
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
