#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free coverage of which source marks each approved agent scope, and the catalog order.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class AgentScopeApproval_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgentScopeApproval_Given_>();

    public static async Task MixedSources_Should_MarkDefaultRoleAndPrincipalInCatalogOrder()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      await SetScopesAsync(inMemoryRoleStore, RoleIds.Member, [AgentScopes.FeedbackRead]);
      await SetScopesAsync(
        inMemoryRoleStore,
        RoleIds.Developer,
        [AgentScopes.FeedbackRead, AgentScopes.IdentityRead, AgentScopes.DemoInvoke]);
      await SetScopesAsync(inMemoryRoleStore, RoleIds.Operator, [AgentScopes.FeedbackNote]);
      InMemoryRoleAgentScopeStore inMemoryRoleAgentScopeStore = new(inMemoryRoleStore);

      InMemoryPrincipalAgentScopeStore inMemoryPrincipalAgentScopeStore = new();
      PrincipalId principalId = PrincipalId.New();
      await inMemoryPrincipalAgentScopeStore.SetScopesAsync(
        principalId,
        [
          "not-a-scope",
          AgentScopes.CredentialManage,
          AgentScopes.FeedbackRead,
          AgentScopes.IdentityRead,
        ]);

      AgentScopeApproval agentScopeApproval = new(
        new FixedRoles([RoleIds.Member, RoleIds.Developer]),
        inMemoryRoleAgentScopeStore,
        inMemoryPrincipalAgentScopeStore);

      AgentScopeApprovalSnapshot agentScopeApprovalSnapshot = await agentScopeApproval.GetSnapshotAsync(principalId);

      agentScopeApprovalSnapshot.PrincipalGrants.ShouldBe(
      [
        AgentScopes.IdentityRead,
        AgentScopes.CredentialManage,
        AgentScopes.FeedbackRead,
      ]);

      agentScopeApprovalSnapshot.Effective.Select(static item => item.Scope).ShouldBe(
      [
        AgentScopes.IdentityRead,
        AgentScopes.DemoInvoke,
        AgentScopes.CredentialManage,
        AgentScopes.FeedbackRead,
      ]);

      ApprovedAgentScope identityApprovedAgentScope = agentScopeApprovalSnapshot.Effective[0];
      identityApprovedAgentScope.Sources.Count.ShouldBe(3);
      identityApprovedAgentScope.Sources[0].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Default);
      identityApprovedAgentScope.Sources[0].RoleId.ShouldBeNull();
      identityApprovedAgentScope.Sources[1].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Role);
      identityApprovedAgentScope.Sources[1].RoleId.ShouldBe(RoleIds.Developer);
      identityApprovedAgentScope.Sources[2].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Principal);
      identityApprovedAgentScope.Sources[2].RoleId.ShouldBeNull();

      ApprovedAgentScope demoApprovedAgentScope = agentScopeApprovalSnapshot.Effective[1];
      demoApprovedAgentScope.Sources.Count.ShouldBe(1);
      demoApprovedAgentScope.Sources[0].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Role);
      demoApprovedAgentScope.Sources[0].RoleId.ShouldBe(RoleIds.Developer);

      ApprovedAgentScope credentialApprovedAgentScope = agentScopeApprovalSnapshot.Effective[2];
      credentialApprovedAgentScope.Sources.Count.ShouldBe(1);
      credentialApprovedAgentScope.Sources[0].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Principal);
      credentialApprovedAgentScope.Sources[0].RoleId.ShouldBeNull();

      ApprovedAgentScope feedbackApprovedAgentScope = agentScopeApprovalSnapshot.Effective[3];
      feedbackApprovedAgentScope.Sources.Count.ShouldBe(3);
      feedbackApprovedAgentScope.Sources[0].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Role);
      feedbackApprovedAgentScope.Sources[0].RoleId.ShouldBe(RoleIds.Member);
      feedbackApprovedAgentScope.Sources[1].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Role);
      feedbackApprovedAgentScope.Sources[1].RoleId.ShouldBe(RoleIds.Developer);
      feedbackApprovedAgentScope.Sources[2].AgentScopeGrantKind.ShouldBe(AgentScopeGrantKind.Principal);
      feedbackApprovedAgentScope.Sources[2].RoleId.ShouldBeNull();
    }

    private static async Task SetScopesAsync(InMemoryRoleStore inMemoryRoleStore, Guid roleId, IReadOnlyList<string> scopes)
    {
      Role role = (await inMemoryRoleStore.FindAsync(RoleId.From(roleId))).ShouldNotBeNull();
      role.SetAgentScopes(scopes);
      await inMemoryRoleStore.UpdateAsync(role);
    }

    private sealed class FixedRoles : IEffectiveRolesResolver
    {
      private readonly IReadOnlyList<Guid> EffectiveRoleIds;

      public FixedRoles(IReadOnlyList<Guid> effectiveRoleIds)
      {
        EffectiveRoleIds = effectiveRoleIds;
      }

      public Task<IReadOnlyList<Guid>> GetEffectiveRoleIdsAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken = default)
      {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(EffectiveRoleIds);
      }
    }
  }

}
