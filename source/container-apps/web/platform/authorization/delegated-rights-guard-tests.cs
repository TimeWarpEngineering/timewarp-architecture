#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:include caller-permission-check-fakes-tests.cs

#region Purpose
// Host-free proof that a delegated agent cannot change the rights of its own principal, the human
// it acts for, or a role it holds, while the same writes on other targets, or from the human's own
// session, are unchanged; plus the recurrence check that every admin rights write applies the rule.
#endregion

#region Design
// Real handlers and in-memory stores exercise both human and delegated callers. Refusals
// must return 403 delegated_self_escalation and leave the store unchanged.
// RightsWorld assigns Administrator to the human, Operator to the agent and Member to a third
// human. DeleteRole uses Operator because custom roles are ineffective and the guard runs
// before the product-role conflict. Neither party holds Developer or the custom role.
// Rights management handlers require DelegatedRightsGuard except CreateRole (no holders)
// and UpdateRole (metadata only). The reach test also rejects stale exceptions.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Authorization
{

  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Threading;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using CreateRoleContract = TimeWarp.Architecture.Features.Admin.Roles.CreateRole;
  using DeleteRoleContract = TimeWarp.Architecture.Features.Admin.Roles.DeleteRole;
  using DeleteRoleHandler = TimeWarp.Architecture.Features.Admin.Roles.Application.DeleteRole.Handler;
  using SetAccountLockContract = TimeWarp.Architecture.Features.Admin.Principals.SetAccountLock;
  using SetAccountLockHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.SetAccountLock.Handler;
  using SetPrincipalAgentScopesContract = TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalAgentScopes;
  using SetPrincipalAgentScopesHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.SetPrincipalAgentScopes.Handler;
  using SetPrincipalRolesContract = TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalRoles;
  using SetPrincipalRolesHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.SetPrincipalRoles.Handler;
  using SetRoleAgentScopesContract = TimeWarp.Architecture.Features.Admin.Roles.SetRoleAgentScopes;
  using SetRoleAgentScopesHandler = TimeWarp.Architecture.Features.Admin.Roles.Application.SetRoleAgentScopes.Handler;
  using SetRolePermissionsContract = TimeWarp.Architecture.Features.Admin.Roles.SetRolePermissions;
  using SetRolePermissionsHandler = TimeWarp.Architecture.Features.Admin.Roles.Application.SetRolePermissions.Handler;
  using UpdateRoleContract = TimeWarp.Architecture.Features.Admin.Roles.UpdateRole;

  [TestTag("Application")]
  internal class DelegatedRights_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<DelegatedRights_Given_>();

    public static Task Rule_Should_NameTheDelegationPrincipalsAndTheActorsRoles()
    {
      var actorPrincipalId = PrincipalId.New();
      var subjectPrincipalId = PrincipalId.New();

      DelegationRules.IsDelegationPrincipal(actorPrincipalId, subjectPrincipalId, actorPrincipalId).ShouldBeTrue();
      DelegationRules.IsDelegationPrincipal(actorPrincipalId, subjectPrincipalId, subjectPrincipalId).ShouldBeTrue();
      DelegationRules.IsDelegationPrincipal(actorPrincipalId, subjectPrincipalId, PrincipalId.New()).ShouldBeFalse();
      DelegationRules.IsActorRole([RoleIds.OperatorRoleId], RoleIds.OperatorRoleId).ShouldBeTrue();
      DelegationRules.IsActorRole([RoleIds.OperatorRoleId], RoleIds.DeveloperRoleId).ShouldBeFalse();
      DelegationRules.RightsManagement.ShouldBe([PermissionIds.AdminRolesManage, PermissionIds.AdminPrincipalsManage]);

      SharedProblemDetails sharedProblemDetails = DelegationRules.SelfEscalation("detail");
      sharedProblemDetails.Status.ShouldBe(403);
      sharedProblemDetails.Title.ShouldBe(DelegationRules.SelfEscalationTitle);
      DelegationRules.SelfEscalationTitle.ShouldBe("delegated_self_escalation");
      return Task.CompletedTask;
    }

    public static async Task DelegatedAgent_Should_OnlyLockAnotherAccountAndRecordBothPrincipals()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      var fixedAgentDelegationSource = FixedAgentDelegationSource.Granting(
        rightsWorld.AgentPrincipalId, rightsWorld.HumanPrincipalId, PermissionIds.AdminPrincipalsManage);
      var fixedCallerAccessor = FixedCallerAccessor.Delegated(
        rightsWorld.HumanPrincipalId, rightsWorld.AgentPrincipalId, fixedAgentDelegationSource.DelegationId);
      HumanPermissionGrants humanPermissionGrants = new HumanPermissionGrants().Grant(rightsWorld.HumanPrincipalId, PermissionIds.AdminPrincipalsManage);
      using MemoryMergeBoundary memoryMergeBoundary = new();
      InMemoryAccountLockStore inMemoryAccountLockStore = new(memoryMergeBoundary);
      AccountLockService accountLockService = new(inMemoryAccountLockStore, rightsWorld.InMemoryPrincipalStore, rightsWorld.EffectiveRolesResolver,
        rightsWorld.InMemoryRolePermissionStore, System.TimeProvider.System);
      SetAccountLockHandler setAccountLockHandler = new(accountLockService, new DelegatedRightsGuard(fixedCallerAccessor, rightsWorld.EffectiveRolesResolver), fixedCallerAccessor,
        CallerPermissionCheckFactory.Create(fixedCallerAccessor, humanPermissionGrants, NoHeldAgentScopes.SharedNoHeldAgentScopes, fixedAgentDelegationSource));

      foreach (PrincipalId principalId in new[] { rightsWorld.AgentPrincipalId, rightsWorld.HumanPrincipalId })
      {
        AssertRefused(await setAccountLockHandler.Handle(new SetAccountLockContract.Command { PrincipalId = principalId, IsLocked = true }, default));
        (await inMemoryAccountLockStore.HistoryAsync(principalId, default)).ShouldBeEmpty();
      }

      (await setAccountLockHandler.Handle(new SetAccountLockContract.Command { PrincipalId = rightsWorld.OtherPrincipalId, IsLocked = true }, default))
        .IsT0.ShouldBeTrue();
      AccountLockEntry accountLockEntry = (await inMemoryAccountLockStore.HistoryAsync(rightsWorld.OtherPrincipalId, default)).Single();
      accountLockEntry.ActorPrincipalId.ShouldBe(rightsWorld.AgentPrincipalId);
      accountLockEntry.SubjectPrincipalId.ShouldBe(rightsWorld.HumanPrincipalId);
      accountLockEntry.SyncName.ShouldBeNull();
    }

    public static async Task DelegatedAgent_OnItself_Should_Refuse()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      await rightsWorld.InMemoryPrincipalAgentScopeStore.SetScopesAsync(rightsWorld.AgentPrincipalId, [AgentScopes.IdentityRead]);
      RightsHandlers rightsHandlers = rightsWorld.Delegated();

      AssertRefused(await rightsHandlers.SetPrincipalAgentScopesHandler.Handle(
        new SetPrincipalAgentScopesContract.Command
        {
          PrincipalId = rightsWorld.AgentPrincipalId,
          Scopes = [AgentScopes.IdentityRead, AgentScopes.CredentialManage, AgentScopes.FeedbackStatus]
        },
        CancellationToken.None));
      AssertRefused(await rightsHandlers.SetPrincipalRolesHandler.Handle(
        new SetPrincipalRolesContract.Command
        {
          PrincipalId = rightsWorld.AgentPrincipalId,
          RoleIds = [RoleIds.OperatorRoleId, RoleIds.AdministratorRoleId]
        },
        CancellationToken.None));

      (await rightsWorld.InMemoryPrincipalAgentScopeStore.GetScopesAsync(rightsWorld.AgentPrincipalId)).ShouldBe([AgentScopes.IdentityRead]);
      (await rightsWorld.InMemoryPrincipalRoleStore.GetRoleIdsAsync(rightsWorld.AgentPrincipalId))
        .ShouldBe([RoleIds.OperatorRoleId]);
    }

    public static async Task DelegatedAgent_OnTheSubjectsRoles_Should_Refuse()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      RightsHandlers rightsHandlers = rightsWorld.Delegated();

      AssertRefused(await rightsHandlers.SetPrincipalRolesHandler.Handle(
        new SetPrincipalRolesContract.Command { PrincipalId = rightsWorld.HumanPrincipalId, RoleIds = [RoleIds.MemberRoleId] },
        CancellationToken.None));
      AssertRefused(await rightsHandlers.SetPrincipalRolesHandler.Handle(
        new SetPrincipalRolesContract.Command
        {
          PrincipalId = rightsWorld.HumanPrincipalId,
          RoleIds = [RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]
        },
        CancellationToken.None));
      AssertRefused(await rightsHandlers.SetPrincipalAgentScopesHandler.Handle(
        new SetPrincipalAgentScopesContract.Command { PrincipalId = rightsWorld.HumanPrincipalId, Scopes = [AgentScopes.IdentityRead] },
        CancellationToken.None));

      (await rightsWorld.InMemoryPrincipalRoleStore.GetRoleIdsAsync(rightsWorld.HumanPrincipalId)).ShouldBe([RoleIds.AdministratorRoleId]);
      (await rightsWorld.InMemoryPrincipalAgentScopeStore.GetScopesAsync(rightsWorld.HumanPrincipalId)).ShouldBeEmpty();
    }

    public static async Task DelegatedAgent_OnAnotherPrincipal_Should_Allow()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      RightsHandlers rightsHandlers = rightsWorld.Delegated();

      OneOf<SetPrincipalRolesContract.Response, SharedProblemDetails> rolesResult = await rightsHandlers.SetPrincipalRolesHandler.Handle(
        new SetPrincipalRolesContract.Command { PrincipalId = rightsWorld.OtherPrincipalId, RoleIds = [RoleIds.DeveloperRoleId] },
        CancellationToken.None);
      OneOf<SetPrincipalAgentScopesContract.Response, SharedProblemDetails> scopesResult = await rightsHandlers.SetPrincipalAgentScopesHandler.Handle(
        new SetPrincipalAgentScopesContract.Command { PrincipalId = rightsWorld.OtherPrincipalId, Scopes = [AgentScopes.FeedbackRead] },
        CancellationToken.None);

      rolesResult.IsT0.ShouldBeTrue();
      scopesResult.IsT0.ShouldBeTrue();
      (await rightsWorld.InMemoryPrincipalRoleStore.GetRoleIdsAsync(rightsWorld.OtherPrincipalId)).ShouldBe([RoleIds.DeveloperRoleId]);
      (await rightsWorld.InMemoryPrincipalAgentScopeStore.GetScopesAsync(rightsWorld.OtherPrincipalId)).ShouldBe([AgentScopes.FeedbackRead]);
    }

    public static async Task DelegatedAgent_OnARoleItHolds_Should_Refuse()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      RightsHandlers rightsHandlers = rightsWorld.Delegated();
      IReadOnlyList<string> operatorPermissionsBefore = await rightsWorld.PermissionsOfAsync(RoleIds.OperatorRoleId);
      IReadOnlyList<string> operatorScopesBefore = await rightsWorld.AgentScopesOfAsync(RoleIds.OperatorRoleId);

      AssertRefused(await rightsHandlers.SetRolePermissionsHandler.Handle(
        new SetRolePermissionsContract.Command
        {
          RoleId = RoleIds.OperatorRoleId,
          PermissionIds = [PermissionIds.AdminAccess, PermissionIds.AdminPrincipalsManage]
        },
        CancellationToken.None));
      AssertRefused(await rightsHandlers.SetRoleAgentScopesHandler.Handle(
        new SetRoleAgentScopesContract.Command
        {
          RoleId = RoleIds.OperatorRoleId,
          Scopes = [AgentScopes.IdentityRead, AgentScopes.CredentialManage]
        },
        CancellationToken.None));
      AssertRefused(await rightsHandlers.DeleteRoleHandler.Handle(
        new DeleteRoleContract.Command { RoleId = RoleIds.OperatorRoleId },
        CancellationToken.None));

      (await rightsWorld.PermissionsOfAsync(RoleIds.OperatorRoleId)).ShouldBe(operatorPermissionsBefore);
      (await rightsWorld.AgentScopesOfAsync(RoleIds.OperatorRoleId)).ShouldBe(operatorScopesBefore);
      (await rightsWorld.InMemoryRoleStore.FindAsync(RoleIds.OperatorRoleId)).ShouldNotBeNull();
    }

    public static async Task DelegatedAgent_OnARoleHeldThroughBootstrap_Should_Refuse()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync(agentIsBootstrapAdministrator: true);
      RightsHandlers rightsHandlers = rightsWorld.Delegated();

      AssertRefused(await rightsHandlers.SetRoleAgentScopesHandler.Handle(
        new SetRoleAgentScopesContract.Command { RoleId = RoleIds.AdministratorRoleId, Scopes = [AgentScopes.IdentityRead] },
        CancellationToken.None));
    }

    public static async Task DelegatedAgent_OnARoleItDoesNotHold_Should_Allow()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      RightsHandlers rightsHandlers = rightsWorld.Delegated();

      OneOf<SetRolePermissionsContract.Response, SharedProblemDetails> permissionsResult = await rightsHandlers.SetRolePermissionsHandler.Handle(
        new SetRolePermissionsContract.Command { RoleId = RoleIds.DeveloperRoleId, PermissionIds = [PermissionIds.DeveloperAccess] },
        CancellationToken.None);
      OneOf<SetRoleAgentScopesContract.Response, SharedProblemDetails> scopesResult = await rightsHandlers.SetRoleAgentScopesHandler.Handle(
        new SetRoleAgentScopesContract.Command { RoleId = RoleIds.DeveloperRoleId, Scopes = [AgentScopes.DemoInvoke] },
        CancellationToken.None);
      OneOf<DeleteRoleContract.Response, SharedProblemDetails> deleteResult = await rightsHandlers.DeleteRoleHandler.Handle(
        new DeleteRoleContract.Command { RoleId = rightsWorld.CustomRoleId },
        CancellationToken.None);

      permissionsResult.IsT0.ShouldBeTrue();
      scopesResult.IsT0.ShouldBeTrue();
      deleteResult.IsT0.ShouldBeTrue();
      (await rightsWorld.PermissionsOfAsync(RoleIds.DeveloperRoleId)).ShouldBe([PermissionIds.DeveloperAccess]);
      (await rightsWorld.AgentScopesOfAsync(RoleIds.DeveloperRoleId)).ShouldBe([AgentScopes.DemoInvoke]);
      (await rightsWorld.InMemoryRoleStore.FindAsync(rightsWorld.CustomRoleId)).ShouldBeNull();
    }

    public static async Task HumanSession_OnTheSameTargets_Should_Allow()
    {
      RightsWorld rightsWorld = await RightsWorld.CreateAsync();
      RightsHandlers rightsHandlers = rightsWorld.HumanSession();

      (await rightsHandlers.SetPrincipalAgentScopesHandler.Handle(
          new SetPrincipalAgentScopesContract.Command { PrincipalId = rightsWorld.AgentPrincipalId, Scopes = [AgentScopes.FeedbackRead] },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
      (await rightsHandlers.SetPrincipalRolesHandler.Handle(
          new SetPrincipalRolesContract.Command { PrincipalId = rightsWorld.AgentPrincipalId, RoleIds = [RoleIds.DeveloperRoleId] },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
      (await rightsHandlers.SetPrincipalRolesHandler.Handle(
          new SetPrincipalRolesContract.Command
          {
            PrincipalId = rightsWorld.HumanPrincipalId,
            RoleIds = [RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]
          },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
      (await rightsHandlers.SetRolePermissionsHandler.Handle(
          new SetRolePermissionsContract.Command { RoleId = RoleIds.OperatorRoleId, PermissionIds = [PermissionIds.ProfileRead] },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
      (await rightsHandlers.SetRoleAgentScopesHandler.Handle(
          new SetRoleAgentScopesContract.Command { RoleId = RoleIds.OperatorRoleId, Scopes = [AgentScopes.DemoInvoke] },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
      OneOf<DeleteRoleContract.Response, SharedProblemDetails> deleteOperatorResult = await rightsHandlers.DeleteRoleHandler.Handle(
        new DeleteRoleContract.Command { RoleId = RoleIds.OperatorRoleId },
        CancellationToken.None);
      deleteOperatorResult.AsT1.Status.ShouldBe(409);
      (await rightsHandlers.DeleteRoleHandler.Handle(
          new DeleteRoleContract.Command { RoleId = rightsWorld.CustomRoleId },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();

      (await rightsWorld.InMemoryPrincipalAgentScopeStore.GetScopesAsync(rightsWorld.AgentPrincipalId)).ShouldBe([AgentScopes.FeedbackRead]);
      (await rightsWorld.InMemoryPrincipalRoleStore.GetRoleIdsAsync(rightsWorld.HumanPrincipalId))
        .ShouldBe([RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId], ignoreOrder: true);
      (await rightsWorld.PermissionsOfAsync(RoleIds.OperatorRoleId)).ShouldBe([PermissionIds.ProfileRead]);
      (await rightsWorld.InMemoryRoleStore.FindAsync(rightsWorld.CustomRoleId)).ShouldBeNull();
    }

    private static void AssertRefused<TResponse>(OneOf<TResponse, SharedProblemDetails> result)
    {
      result.IsT1.ShouldBeTrue("A delegated write on the delegation's own rights must be refused.");
      result.AsT1.Status.ShouldBe(403);
      result.AsT1.Title.ShouldBe(DelegationRules.SelfEscalationTitle);
    }
  }

  [TestTag("Contracts")]
  internal class DelegatedRightsReach_Given_
  {
    private static readonly Type[] RightsNeutral =
    [
      typeof(CreateRoleContract),
      typeof(UpdateRoleContract),
    ];

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<DelegatedRightsReach_Given_>();

    public static Task RightsWrite_Should_TakeTheDelegatedRightsGuard()
    {
      List<Type> rightsContracts = [.. RightsManagementContracts()];
      List<string> unguarded = [];
      List<Type> guarded = [];
      foreach (Type contractType in rightsContracts)
      {
        List<Type> handlerTypes = [.. HandlersFor(contractType)];
        handlerTypes.ShouldNotBeEmpty($"{contractType.FullName} has a rights-manage policy and no handler in web-application.");
        if (RightsNeutral.Contains(contractType))
        {
          continue;
        }

        foreach (Type handlerType in handlerTypes)
        {
          bool takesGuard = handlerType
            .GetConstructors()
            .Any(static constructorInfo => constructorInfo.GetParameters()
              .Any(static parameterInfo => parameterInfo.ParameterType == typeof(DelegatedRightsGuard)));
          if (takesGuard)
          {
            guarded.Add(contractType);
          }
          else
          {
            unguarded.Add(handlerType.FullName ?? handlerType.Name);
          }
        }
      }

      unguarded.ShouldBeEmpty(
        "A write whose policy is in DelegationRules.RightsManagement changes a principal's or a role's rights, so its "
        + "handler must take DelegatedRightsGuard and call it before writing (or be listed in RightsNeutral).");
      foreach (Type neutralContractType in RightsNeutral)
      {
        rightsContracts.ShouldContain(neutralContractType);
      }

      guarded.ShouldContain(typeof(SetAccountLockContract));
      guarded.ShouldContain(typeof(SetPrincipalRolesContract));
      guarded.ShouldContain(typeof(SetPrincipalAgentScopesContract));
      guarded.ShouldContain(typeof(SetRolePermissionsContract));
      guarded.ShouldContain(typeof(SetRoleAgentScopesContract));
      guarded.ShouldContain(typeof(DeleteRoleContract));
      return Task.CompletedTask;
    }

    private static IEnumerable<Type> RightsManagementContracts()
    {
      foreach (Type contractType in typeof(PermissionIds).Assembly.GetTypes())
      {
        System.Attribute? attribute = System.Attribute.GetCustomAttributes(contractType, inherit: false)
          .SingleOrDefault(static attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
        string? policy = (string?)attribute?.GetType().GetProperty("Policy")?.GetValue(attribute);
        if (policy is not null && DelegationRules.RightsManagement.Contains(policy))
        {
          yield return contractType;
        }
      }
    }

    private static IEnumerable<Type> HandlersFor(Type contractType)
    {
      foreach (Type candidateType in typeof(DelegatedRightsGuard).Assembly.GetTypes())
      {
        bool handlesContract = candidateType
          .GetInterfaces()
          .Any(interfaceType => interfaceType.IsGenericType
            && interfaceType.GetGenericTypeDefinition().Name == "IRequestHandler`2"
            && interfaceType.GetGenericArguments()[0].DeclaringType == contractType);
        if (handlesContract)
        {
          yield return candidateType;
        }
      }
    }
  }

  internal sealed class RightsHandlers
  {
    public RightsHandlers(RightsWorld rightsWorld, ICurrentPrincipalAccessor currentPrincipalAccessor)
    {
      DelegatedRightsGuard delegatedRightsGuard = new(currentPrincipalAccessor, rightsWorld.EffectiveRolesResolver);
      SetPrincipalRolesHandler = new SetPrincipalRolesHandler(
        rightsWorld.InMemoryPrincipalStore,
        rightsWorld.InMemoryPrincipalRoleStore,
        rightsWorld.EffectiveRolesResolver,
        rightsWorld.InMemoryRolePermissionStore,
        rightsWorld.BootstrapOptions,
        delegatedRightsGuard);
      SetPrincipalAgentScopesHandler = new SetPrincipalAgentScopesHandler(
        rightsWorld.InMemoryPrincipalStore,
        rightsWorld.InMemoryPrincipalAgentScopeStore,
        delegatedRightsGuard);
      SetRolePermissionsHandler = new SetRolePermissionsHandler(rightsWorld.InMemoryRoleStore, delegatedRightsGuard,
        rightsWorld.InMemoryPrincipalStore, rightsWorld.EffectiveRolesResolver, rightsWorld.InMemoryRolePermissionStore);
      SetRoleAgentScopesHandler = new SetRoleAgentScopesHandler(rightsWorld.InMemoryRoleStore, delegatedRightsGuard);
      DeleteRoleHandler = new DeleteRoleHandler(rightsWorld.InMemoryRoleStore, delegatedRightsGuard);
    }

    public SetPrincipalRolesHandler SetPrincipalRolesHandler { get; }
    public SetPrincipalAgentScopesHandler SetPrincipalAgentScopesHandler { get; }
    public SetRolePermissionsHandler SetRolePermissionsHandler { get; }
    public SetRoleAgentScopesHandler SetRoleAgentScopesHandler { get; }
    public DeleteRoleHandler DeleteRoleHandler { get; }
  }

  internal sealed class RightsWorld
  {
    private RightsWorld(
      PrincipalId humanPrincipalId,
      PrincipalId agentPrincipalId,
      PrincipalId otherPrincipalId,
      RoleId customRoleId,
      IOptions<BootstrapAdministratorOptions> bootstrapOptions)
    {
      HumanPrincipalId = humanPrincipalId;
      AgentPrincipalId = agentPrincipalId;
      OtherPrincipalId = otherPrincipalId;
      CustomRoleId = customRoleId;
      BootstrapOptions = bootstrapOptions;
      InMemoryRolePermissionStore = new InMemoryRolePermissionStore(InMemoryRoleStore);
      EffectiveRolesResolver = new EffectiveRolesResolver(InMemoryPrincipalRoleStore, bootstrapOptions, InMemoryPrincipalStore);
    }

    public PrincipalId HumanPrincipalId { get; }
    public PrincipalId AgentPrincipalId { get; }
    public PrincipalId OtherPrincipalId { get; }
    public RoleId CustomRoleId { get; }
    public IOptions<BootstrapAdministratorOptions> BootstrapOptions { get; }
    public InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
    public InMemoryPrincipalRoleStore InMemoryPrincipalRoleStore { get; } = new();
    public InMemoryPrincipalAgentScopeStore InMemoryPrincipalAgentScopeStore { get; } = new();
    public InMemoryRoleStore InMemoryRoleStore { get; } = new();
    public InMemoryRolePermissionStore InMemoryRolePermissionStore { get; }
    public EffectiveRolesResolver EffectiveRolesResolver { get; }

    public static async Task<RightsWorld> CreateAsync(bool agentIsBootstrapAdministrator = false)
    {
      var humanPrincipal = Principal.Create(PrincipalKind.Human);
      var agentPrincipal = Principal.Create(PrincipalKind.Agent);
      var otherPrincipal = Principal.Create(PrincipalKind.Human);
      var customRole = Role.Create("Reviewers", "Held by nobody in the delegation.");
      IOptions<BootstrapAdministratorOptions> bootstrapOptions = Options.Create(
        new BootstrapAdministratorOptions
        {
          BootstrapAdministratorPrincipalIds = agentIsBootstrapAdministrator ? [agentPrincipal.Id.Value.ToString()] : []
        });

      RightsWorld rightsWorld = new(
        humanPrincipal.Id,
        agentPrincipal.Id,
        otherPrincipal.Id,
        customRole.Id,
        bootstrapOptions);
      await rightsWorld.InMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);
      await rightsWorld.InMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      await rightsWorld.InMemoryPrincipalStore.AddPrincipalAsync(otherPrincipal);
      await rightsWorld.InMemoryRoleStore.AddAsync(customRole);
      await rightsWorld.InMemoryPrincipalRoleStore.SetRoleIdsAsync(humanPrincipal.Id, [RoleIds.AdministratorRoleId]);
      await rightsWorld.InMemoryPrincipalRoleStore.SetRoleIdsAsync(agentPrincipal.Id, [RoleIds.OperatorRoleId]);
      await rightsWorld.InMemoryPrincipalRoleStore.SetRoleIdsAsync(otherPrincipal.Id, [RoleIds.MemberRoleId]);
      return rightsWorld;
    }

    public RightsHandlers Delegated() =>
      new(this, FixedCallerAccessor.Delegated(HumanPrincipalId, AgentPrincipalId, DelegationId.New()));

    public RightsHandlers HumanSession() =>
      new(this, new FixedCallerAccessor(new CurrentCaller(HumanPrincipalId, HumanPrincipalId, DelegationId: null)));

    public async Task<IReadOnlyList<string>> PermissionsOfAsync(RoleId roleId)
    {
      Role role = (await InMemoryRoleStore.FindAsync(roleId)).ShouldNotBeNull();
      return [.. role.Permissions.Select(static permissionGrant => permissionGrant.PermissionId)];
    }

    public async Task<IReadOnlyList<string>> AgentScopesOfAsync(RoleId roleId)
    {
      Role role = (await InMemoryRoleStore.FindAsync(roleId)).ShouldNotBeNull();
      return [.. role.AgentScopes.Select(static agentScopeGrant => agentScopeGrant.Scope)];
    }
  }
}
