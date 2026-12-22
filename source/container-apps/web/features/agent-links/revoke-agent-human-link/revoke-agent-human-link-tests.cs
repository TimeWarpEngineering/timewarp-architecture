#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Jaribu runfile: RevokeAgentHumanLink handler — who may revoke, the humanUx cut-off, and the
// key-revoke rule (only when no other human holds an approved link to the agent).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentLinks
{

  using System;
  using System.Threading;
  using System.Threading.Tasks;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.AgentLinks.Application;
  using TimeWarp.Architecture.Features.AgentLinks.Domain;
  using RequestHandler = TimeWarp.Architecture.Features.AgentLinks.Application.RequestAgentHumanLink.Handler;
  using HumanUxHandler = TimeWarp.Architecture.Features.AgentLinks.Application.GetHumanUx.Handler;
  using RevokeHandler = TimeWarp.Architecture.Features.AgentLinks.Application.RevokeAgentHumanLink.Handler;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Handler")]
  internal class RevokeAgentHumanLink_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<RevokeAgentHumanLink_Given_>();

    public static async Task LinkedHuman_Should_Revoke_Then_HumanUx_Fails_And_Pair_Can_Request_Again()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);

      RevokeAgentHumanLink.Response response = (await fixture.RevokeAsync(fixture.HumanPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: false))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException("Expected revoke, got " + sharedProblemDetails.Detail));
      response.Status.ShouldBe(nameof(AgentHumanLinkStatus.Revoked));
      response.RevokedAgentKeyCount.ShouldBe(0);

      AgentHumanLink? storedAgentHumanLink = await fixture.InMemoryAgentHumanLinkStore.FindAsync(agentHumanLink.Id);
      storedAgentHumanLink.ShouldNotBeNull().AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Revoked);
      storedAgentHumanLink.RevokedAt.ShouldNotBeNull();
      (await fixture.ActiveAgentKeyCountAsync()).ShouldBe(2);

      HumanUxHandler humanUxHandler = new(
        new StubCurrentPrincipalAccessor(fixture.AgentPrincipal.Id),
        fixture.InMemoryPrincipalStore,
        fixture.InMemoryAgentHumanLinkStore);
      GetHumanUx.Query humanUxQuery = new();
      humanUxQuery.AgentHumanLinkId = agentHumanLink.Id;
      SharedProblemDetails humanUxSharedProblemDetails = (await humanUxHandler.Handle(humanUxQuery, CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected humanUx to fail after revoke"), sharedProblemDetails => sharedProblemDetails);
      humanUxSharedProblemDetails.Status.ShouldBe(409);

      RequestHandler requestHandler = new(
        new StubCurrentPrincipalAccessor(fixture.AgentPrincipal.Id),
        fixture.InMemoryPrincipalStore,
        fixture.InMemoryAgentHumanLinkStore);
      (await requestHandler.Handle(
          new RequestAgentHumanLink.Command { HumanPrincipalId = fixture.HumanPrincipal.Id },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
    }

    public static async Task OtherHuman_Should_Get403_And_Link_Stays_Approved()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);

      SharedProblemDetails sharedProblemDetails = await fixture.RevokeProblemAsync(fixture.OtherHumanPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: true);

      sharedProblemDetails.Status.ShouldBe(403);
      (await fixture.InMemoryAgentHumanLinkStore.FindAsync(agentHumanLink.Id)).ShouldNotBeNull().AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Approved);
      (await fixture.ActiveAgentKeyCountAsync()).ShouldBe(2);
    }

    public static async Task Agent_Should_Get403()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);

      (await fixture.RevokeProblemAsync(fixture.AgentPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: false)).Status.ShouldBe(403);
    }

    public static async Task Unknown_Link_Should_Get404_And_Unauthenticated_401()
    {
      Fixture fixture = await Fixture.CreateAsync();

      (await fixture.RevokeProblemAsync(fixture.HumanPrincipal.Id, AgentHumanLinkId.New(), revokeAgentKeys: false)).Status.ShouldBe(404);
      (await fixture.RevokeProblemAsync(null, AgentHumanLinkId.New(), revokeAgentKeys: false)).Status.ShouldBe(401);
    }

    public static async Task Pending_Link_Should_Get409()
    {
      Fixture fixture = await Fixture.CreateAsync();
      var pendingAgentHumanLink = AgentHumanLink.Create(fixture.AgentPrincipal.Id, fixture.HumanPrincipal.Id);
      await fixture.InMemoryAgentHumanLinkStore.AddAsync(pendingAgentHumanLink);

      (await fixture.RevokeProblemAsync(fixture.HumanPrincipal.Id, pendingAgentHumanLink.Id, revokeAgentKeys: false)).Status.ShouldBe(409);
      (await fixture.InMemoryAgentHumanLinkStore.FindAsync(pendingAgentHumanLink.Id)).ShouldNotBeNull().AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
    }

    public static async Task RevokeAgentKeys_Should_Revoke_Every_Active_AgentKey()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);

      RevokeAgentHumanLink.Response response = (await fixture.RevokeAsync(fixture.HumanPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: true))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException("Expected revoke, got " + sharedProblemDetails.Detail));

      response.Status.ShouldBe(nameof(AgentHumanLinkStatus.Revoked));
      response.RevokedAgentKeyCount.ShouldBe(2);
      (await fixture.ActiveAgentKeyCountAsync()).ShouldBe(0);
      (await fixture.InMemoryPrincipalStore.ListCredentialsAsync(fixture.OtherHumanPrincipal.Id, includeRevoked: false)).Count.ShouldBe(1);
    }

    public static async Task RevokeAgentKeys_Given_Another_Approved_Human_Should_Get409_And_Change_Nothing()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);
      await fixture.ApprovedLinkAsync(fixture.OtherHumanPrincipal);

      SharedProblemDetails sharedProblemDetails = await fixture.RevokeProblemAsync(fixture.HumanPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: true);

      sharedProblemDetails.Status.ShouldBe(409);
      sharedProblemDetails.Title.ShouldBe("Agent is linked to another person");
      (await fixture.InMemoryAgentHumanLinkStore.FindAsync(agentHumanLink.Id)).ShouldNotBeNull().AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Approved);
      (await fixture.ActiveAgentKeyCountAsync()).ShouldBe(2);
    }

    public static async Task RevokeAgentKeys_Given_Other_Human_Already_Revoked_Should_Succeed()
    {
      Fixture fixture = await Fixture.CreateAsync();
      AgentHumanLink agentHumanLink = await fixture.ApprovedLinkAsync(fixture.HumanPrincipal);
      AgentHumanLink otherAgentHumanLink = await fixture.ApprovedLinkAsync(fixture.OtherHumanPrincipal);
      (await fixture.RevokeAsync(fixture.OtherHumanPrincipal.Id, otherAgentHumanLink.Id, revokeAgentKeys: false)).IsT0.ShouldBeTrue();

      RevokeAgentHumanLink.Response response = (await fixture.RevokeAsync(fixture.HumanPrincipal.Id, agentHumanLink.Id, revokeAgentKeys: true))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException("Expected revoke, got " + sharedProblemDetails.Detail));

      response.RevokedAgentKeyCount.ShouldBe(2);
      (await fixture.ActiveAgentKeyCountAsync()).ShouldBe(0);
    }

    private sealed class Fixture
    {
      public InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
      public InMemoryAgentHumanLinkStore InMemoryAgentHumanLinkStore { get; } = new();
      public Principal AgentPrincipal { get; } = Principal.Create(PrincipalKind.Agent);
      public Principal HumanPrincipal { get; } = Principal.Create(PrincipalKind.Human);
      public Principal OtherHumanPrincipal { get; } = Principal.Create(PrincipalKind.Human);

      public static async Task<Fixture> CreateAsync()
      {
        Fixture fixture = new();
        await fixture.InMemoryPrincipalStore.AddPrincipalAsync(fixture.AgentPrincipal);
        await fixture.InMemoryPrincipalStore.AddPrincipalAsync(fixture.HumanPrincipal);
        await fixture.InMemoryPrincipalStore.AddPrincipalAsync(fixture.OtherHumanPrincipal);
        await fixture.InMemoryPrincipalStore.AddCredentialAsync(Credential.Create(fixture.AgentPrincipal.Id, CredentialType.AgentKey, [1], [1]));
        await fixture.InMemoryPrincipalStore.AddCredentialAsync(Credential.Create(fixture.AgentPrincipal.Id, CredentialType.AgentKey, [2], [2]));
        await fixture.InMemoryPrincipalStore.AddCredentialAsync(Credential.Create(fixture.OtherHumanPrincipal.Id, CredentialType.Passkey, [3], [3]));
        return fixture;
      }

      public async Task<AgentHumanLink> ApprovedLinkAsync(Principal humanPrincipal)
      {
        var agentHumanLink = AgentHumanLink.Create(AgentPrincipal.Id, humanPrincipal.Id);
        await InMemoryAgentHumanLinkStore.AddAsync(agentHumanLink);
        agentHumanLink.Approve();
        await InMemoryAgentHumanLinkStore.UpdateAsync(agentHumanLink);
        return agentHumanLink;
      }

      public async Task<OneOf<RevokeAgentHumanLink.Response, SharedProblemDetails>> RevokeAsync(
        PrincipalId? callerPrincipalId,
        AgentHumanLinkId agentHumanLinkId,
        bool revokeAgentKeys)
      {
        RevokeHandler revokeHandler = new(new StubCurrentPrincipalAccessor(callerPrincipalId), InMemoryPrincipalStore, InMemoryAgentHumanLinkStore);
        RevokeAgentHumanLink.Command command = new();
        command.AgentHumanLinkId = agentHumanLinkId;
        command.RevokeAgentKeys = revokeAgentKeys;
        return await revokeHandler.Handle(command, CancellationToken.None);
      }

      public async Task<SharedProblemDetails> RevokeProblemAsync(
        PrincipalId? callerPrincipalId,
        AgentHumanLinkId agentHumanLinkId,
        bool revokeAgentKeys) =>
        (await RevokeAsync(callerPrincipalId, agentHumanLinkId, revokeAgentKeys))
          .Match(_ => throw new InvalidOperationException("Expected a problem"), sharedProblemDetails => sharedProblemDetails);

      public async Task<int> ActiveAgentKeyCountAsync() =>
        (await InMemoryPrincipalStore.ListCredentialsAsync(AgentPrincipal.Id, includeRevoked: false)).Count;
    }

    private sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public StubCurrentPrincipalAccessor(PrincipalId? principalId)
      {
        PrincipalId = principalId;
      }

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }
  }

}
