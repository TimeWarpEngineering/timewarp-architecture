#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: AgentHumanLink store, request/approve/deny, Revoke transition, and humanUx document.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentLinks
{

  using System;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.AgentLinks.Application;
  using TimeWarp.Architecture.Features.AgentLinks.Domain;
  using RequestHandler = TimeWarp.Architecture.Features.AgentLinks.Application.RequestAgentHumanLink.Handler;
  using ApproveHandler = TimeWarp.Architecture.Features.AgentLinks.Application.ApproveAgentHumanLink.Handler;
  using DenyHandler = TimeWarp.Architecture.Features.AgentLinks.Application.DenyAgentHumanLink.Handler;
  using HumanUxHandler = TimeWarp.Architecture.Features.AgentLinks.Application.GetHumanUx.Handler;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class HumanUx_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<HumanUx_Given_>();

    public static Task Document_Should_RoundTripThroughJson()
    {
      GetHumanUx.Response response = new(
        title: "Linked human",
        summary: "Present this to your operator.",
        humanUxLink: new HumanUxLink(
          AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")),
          "Approved",
          PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")),
          PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"))),
        humanUxHuman: new HumanUxHuman("Ada", "ada@example.com"),
        actions: [new HumanUxAction("open-profile", "Open profile", "/Profile")]);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      GetHumanUx.Response? parsedResponse = JsonSerializer.Deserialize<GetHumanUx.Response>(
        json,
        ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.Spec.ShouldBe(GetHumanUx.Response.SpecId);
      parsedResponse.Kind.ShouldBe(GetHumanUx.Response.KindId);
      parsedResponse.HumanUxLink.Status.ShouldBe("Approved");
      parsedResponse.HumanUxHuman.ShouldNotBeNull();
      parsedResponse.HumanUxHuman.DisplayName.ShouldBe("Ada");
      parsedResponse.Actions.Count.ShouldBe(1);
      json.ShouldContain("timewarp.humanUx/v1");
      return Task.CompletedTask;
    }

    public static Task Empty_HumanPrincipalId_Should_FailValidation()
    {
      RequestAgentHumanLink.Command command = new() { HumanPrincipalId = default };
      ValidationResult validationResult = new RequestAgentHumanLink.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }
  }

  [TestTag("Domain")]
  internal class AgentHumanLink_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgentHumanLink_Given_>();

    public static Task Create_Should_StartPending_WithDistinctIds()
    {
      PrincipalId agentPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      PrincipalId humanPrincipalId = PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"));
      AgentHumanLink agentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      agentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Pending);
      agentHumanLink.DecidedAt.ShouldBeNull();
      agentHumanLink.AgentPrincipalId.ShouldBe(agentPrincipalId);
      agentHumanLink.HumanPrincipalId.ShouldBe(humanPrincipalId);
      return Task.CompletedTask;
    }

    public static Task Create_same_ids_Should_Throw()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      Should.Throw<ArgumentException>(() => AgentHumanLink.Create(principalId, principalId));
      return Task.CompletedTask;
    }

    public static Task Approve_twice_Should_Throw()
    {
      AgentHumanLink agentHumanLink = AgentHumanLink.Create(
        PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")),
        PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff")));
      agentHumanLink.Approve();
      Should.Throw<InvalidOperationException>(agentHumanLink.Approve);
      return Task.CompletedTask;
    }

    public static Task Revoke_Should_MoveApprovedToRevoked_AndStampRevokedAt()
    {
      AgentHumanLink agentHumanLink = AgentHumanLink.Create(PrincipalId.New(), PrincipalId.New());
      agentHumanLink.Approve();
      DateTimeOffset? decidedAt = agentHumanLink.DecidedAt;

      agentHumanLink.Revoke();

      agentHumanLink.AgentHumanLinkStatus.ShouldBe(AgentHumanLinkStatus.Revoked);
      agentHumanLink.RevokedAt.ShouldNotBeNull();
      agentHumanLink.DecidedAt.ShouldBe(decidedAt);
      Should.Throw<InvalidOperationException>(agentHumanLink.Revoke);
      return Task.CompletedTask;
    }

    public static Task Revoke_Should_Throw_Unless_Approved()
    {
      AgentHumanLink pendingAgentHumanLink = AgentHumanLink.Create(PrincipalId.New(), PrincipalId.New());
      Should.Throw<InvalidOperationException>(pendingAgentHumanLink.Revoke);
      pendingAgentHumanLink.RevokedAt.ShouldBeNull();

      AgentHumanLink deniedAgentHumanLink = AgentHumanLink.Create(PrincipalId.New(), PrincipalId.New());
      deniedAgentHumanLink.Deny();
      Should.Throw<InvalidOperationException>(deniedAgentHumanLink.Revoke);
      return Task.CompletedTask;
    }
  }

  [TestTag("Store")]
  internal class InMemoryAgentHumanLinkStore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InMemoryAgentHumanLinkStore_Given_>();

    public static async Task FindOpen_Should_IgnoreDenied()
    {
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      PrincipalId agentPrincipalId = PrincipalId.New();
      PrincipalId humanPrincipalId = PrincipalId.New();
      AgentHumanLink agentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      await inMemoryAgentHumanLinkStore.AddAsync(agentHumanLink);
      agentHumanLink.Deny();
      await inMemoryAgentHumanLinkStore.UpdateAsync(agentHumanLink);

      AgentHumanLink? openAgentHumanLink = await inMemoryAgentHumanLinkStore.FindOpenAsync(agentPrincipalId, humanPrincipalId);
      openAgentHumanLink.ShouldBeNull();
    }

    public static async Task FindOpen_Should_IgnoreRevoked_And_AllowNewRequest()
    {
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      PrincipalId agentPrincipalId = PrincipalId.New();
      PrincipalId humanPrincipalId = PrincipalId.New();
      AgentHumanLink agentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      await inMemoryAgentHumanLinkStore.AddAsync(agentHumanLink);
      agentHumanLink.Approve();
      agentHumanLink.Revoke();
      await inMemoryAgentHumanLinkStore.UpdateAsync(agentHumanLink);

      (await inMemoryAgentHumanLinkStore.FindOpenAsync(agentPrincipalId, humanPrincipalId)).ShouldBeNull();
      await inMemoryAgentHumanLinkStore.AddAsync(AgentHumanLink.Create(agentPrincipalId, humanPrincipalId));
      (await inMemoryAgentHumanLinkStore.FindOpenAsync(agentPrincipalId, humanPrincipalId)).ShouldNotBeNull();
    }

    public static async Task Add_SecondOpenPair_Should_Throw_And_SucceedAfterDeny()
    {
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      PrincipalId agentPrincipalId = PrincipalId.New();
      PrincipalId humanPrincipalId = PrincipalId.New();
      AgentHumanLink firstAgentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      await inMemoryAgentHumanLinkStore.AddAsync(firstAgentHumanLink);

      AgentHumanLink duplicateAgentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      await Should.ThrowAsync<InvalidOperationException>(async () => await inMemoryAgentHumanLinkStore.AddAsync(duplicateAgentHumanLink));

      firstAgentHumanLink.Deny();
      await inMemoryAgentHumanLinkStore.UpdateAsync(firstAgentHumanLink);

      AgentHumanLink retryAgentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
      await inMemoryAgentHumanLinkStore.AddAsync(retryAgentHumanLink);
      AgentHumanLink? openAgentHumanLink = await inMemoryAgentHumanLinkStore.FindOpenAsync(agentPrincipalId, humanPrincipalId);
      openAgentHumanLink.ShouldNotBeNull();
      openAgentHumanLink.Id.ShouldBe(retryAgentHumanLink.Id);
    }
  }

  [TestTag("Handler")]
  internal class RequestApproveHumanUx_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<RequestApproveHumanUx_Given_>();

    public static async Task Agent_Should_Request_And_Human_Should_Approve_Then_HumanUx()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
      humanPrincipal.SetDisplayName("Ada");
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);

      RequestHandler requestHandler = new(
        new StubCurrentPrincipalAccessor(agentPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      OneOf<RequestAgentHumanLink.Response, SharedProblemDetails> requested =
        await requestHandler.Handle(
          new RequestAgentHumanLink.Command { HumanPrincipalId = humanPrincipal.Id },
          CancellationToken.None);
      RequestAgentHumanLink.Response createdResponse = requested.Match(
        response => response,
        _ => throw new InvalidOperationException("Expected request success"));
      createdResponse.Status.ShouldBe(nameof(AgentHumanLinkStatus.Pending));

      ApproveHandler approveHandler = new(
        new StubCurrentPrincipalAccessor(humanPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      ApproveAgentHumanLink.Command approveCommand = new();
      approveCommand.AgentHumanLinkId = createdResponse.AgentHumanLinkId;
      OneOf<ApproveAgentHumanLink.Response, SharedProblemDetails> approved =
        await approveHandler.Handle(approveCommand, CancellationToken.None);
      approved.Match(response => response.Status, _ => throw new InvalidOperationException("Expected approve"))
        .ShouldBe(nameof(AgentHumanLinkStatus.Approved));

      HumanUxHandler humanUxHandler = new(
        new StubCurrentPrincipalAccessor(agentPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      GetHumanUx.Query humanUxQuery = new();
      humanUxQuery.AgentHumanLinkId = createdResponse.AgentHumanLinkId;
      GetHumanUx.Response documentResponse = (await humanUxHandler.Handle(humanUxQuery, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected humanUx"));
      documentResponse.Spec.ShouldBe("timewarp.humanUx/v1");
      documentResponse.HumanUxLink.Status.ShouldBe(nameof(AgentHumanLinkStatus.Approved));
      documentResponse.HumanUxHuman.ShouldNotBeNull();
      documentResponse.HumanUxHuman.DisplayName.ShouldBe("Ada");
    }

    public static async Task Human_Should_Not_Request_Link()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
      Principal otherPrincipal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(otherPrincipal);

      RequestHandler requestHandler = new(
        new StubCurrentPrincipalAccessor(humanPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      SharedProblemDetails sharedProblemDetails = (await requestHandler.Handle(
          new RequestAgentHumanLink.Command { HumanPrincipalId = otherPrincipal.Id },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected problem"), sharedProblemDetails => sharedProblemDetails);
      sharedProblemDetails.Status.ShouldBe(403);
    }

    public static async Task Duplicate_Open_Link_Should_Conflict()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);

      RequestHandler requestHandler = new(
        new StubCurrentPrincipalAccessor(agentPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      RequestAgentHumanLink.Command command = new() { HumanPrincipalId = humanPrincipal.Id };
      (await requestHandler.Handle(command, CancellationToken.None)).IsT0.ShouldBeTrue();
      SharedProblemDetails sharedProblemDetails = (await requestHandler.Handle(command, CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected problem"), sharedProblemDetails => sharedProblemDetails);
      sharedProblemDetails.Status.ShouldBe(409);
    }

    public static async Task Deny_Should_Allow_New_Request()
    {
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      InMemoryAgentHumanLinkStore inMemoryAgentHumanLinkStore = new();
      Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
      Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
      await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(humanPrincipal);

      RequestHandler requestHandler = new(
        new StubCurrentPrincipalAccessor(agentPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      RequestAgentHumanLink.Response createdResponse = (await requestHandler.Handle(
          new RequestAgentHumanLink.Command { HumanPrincipalId = humanPrincipal.Id },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected request"));

      DenyHandler denyHandler = new(
        new StubCurrentPrincipalAccessor(humanPrincipal.Id),
        inMemoryPrincipalStore,
        inMemoryAgentHumanLinkStore);
      DenyAgentHumanLink.Command denyCommand = new();
      denyCommand.AgentHumanLinkId = createdResponse.AgentHumanLinkId;
      (await denyHandler.Handle(denyCommand, CancellationToken.None)).IsT0.ShouldBeTrue();

      (await requestHandler.Handle(
          new RequestAgentHumanLink.Command { HumanPrincipalId = humanPrincipal.Id },
          CancellationToken.None))
        .IsT0.ShouldBeTrue();
    }

    private sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public StubCurrentPrincipalAccessor(PrincipalId? principalId) => PrincipalId = principalId;

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }
  }

}
