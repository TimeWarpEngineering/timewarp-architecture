#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Site model listing reuses a stored key only when the requested endpoint matches, never returns the key,
// and refuses a host-managed deployment before any key leaves the server.
#endregion

#region Design
// No NoWarn preamble. The test class is internal, so CA1707 does not see the Jaribu underscores.
// FixedKeys uses a block-body constructor (IDE0021). The other canonical preamble ids do not fire
// on this file.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using Handler = TimeWarp.Architecture.Features.AgentChats.Application.ListChatTargetModels.Handler;

  [TestTag("Unit")]
  internal class ListChatTargetModels_Given_
  {
    private const string StoredSecret = "xai-stored-key-601-aaaa";
    private const string PastedSecret = "xai-pasted-key-601-bbbb";
    private const string StoredEndpoint = "https://api.x.ai/v1";
    private const string OtherEndpoint = "https://api.openai.com/v1";
    private static readonly PrincipalId AdminPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ListChatTargetModels_Given_>();

    public static async Task Stored_Key_Is_Used_Only_When_The_Endpoint_Matches()
    {
      RecordingProbe recordingProbe = new();
      Handler handler = Create(recordingProbe, stored: true);

      OneOf<ListChatTargetModels.Response, SharedProblemDetails> matched = await handler.Handle(
        new ListChatTargetModels.Command { Endpoint = StoredEndpoint + "/" },
        CancellationToken.None);

      matched.IsT0.ShouldBeTrue();
      matched.AsT0.Models.ShouldBe(["grok-4.7"]);
      JsonHasNoKey(matched.AsT0);
      recordingProbe.ApiKeys.ShouldBe([StoredSecret]);
      recordingProbe.Endpoints.ShouldBe([StoredEndpoint + "/"]);

      recordingProbe.ApiKeys.Clear();
      OneOf<ListChatTargetModels.Response, SharedProblemDetails> mismatched = await handler.Handle(
        new ListChatTargetModels.Command { Endpoint = OtherEndpoint },
        CancellationToken.None);

      mismatched.IsT1.ShouldBeTrue();
      mismatched.AsT1.Detail.ShouldBe(ChatTargetModelListCopy.ApiKeyRequired);
      ChatTargetModelListCopy.ApiKeyRequired.ShouldNotContain(StoredSecret);
      recordingProbe.ApiKeys.ShouldBeEmpty();
    }

    public static async Task Pasted_Key_Is_Sent_To_A_New_Endpoint()
    {
      RecordingProbe recordingProbe = new();
      Handler handler = Create(recordingProbe, stored: true);

      OneOf<ListChatTargetModels.Response, SharedProblemDetails> listed = await handler.Handle(
        new ListChatTargetModels.Command { Endpoint = OtherEndpoint, ApiKey = PastedSecret },
        CancellationToken.None);

      listed.IsT0.ShouldBeTrue();
      recordingProbe.ApiKeys.ShouldBe([PastedSecret]);
      recordingProbe.ApiKeys.ShouldNotContain(StoredSecret);
      JsonHasNoKey(listed.AsT0);
    }

    public static async Task Host_Managed_Target_Refuses_Without_Calling_The_Probe()
    {
      RecordingProbe recordingProbe = new();
      Handler handler = Create(recordingProbe, stored: true, managedByHost: true);

      OneOf<ListChatTargetModels.Response, SharedProblemDetails> listed = await handler.Handle(
        new ListChatTargetModels.Command { Endpoint = OtherEndpoint, ApiKey = PastedSecret },
        CancellationToken.None);

      listed.IsT1.ShouldBeTrue();
      listed.AsT1.Status.ShouldBe(ChatTargetProblems.HostManaged().Status);
      listed.AsT1.Detail.ShouldBe(ChatTargetProblems.HostManaged().Detail);
      recordingProbe.Endpoints.ShouldBeEmpty();
      recordingProbe.ApiKeys.ShouldBeEmpty();
    }

    public static Task Discovery_Does_Not_Reuse_A_Mismatched_Stored_Key()
    {
      ChatTarget storedChatTarget = new(StoredEndpoint, "grok-4.7", StoredSecret);
      OneOf<string, SharedProblemDetails> resolved = ChatTargetModelDiscovery.ResolveApiKey(
        OtherEndpoint,
        pastedApiKey: null,
        storedChatTarget);
      resolved.IsT1.ShouldBeTrue();
      resolved.AsT1.Detail.ShouldBe(ChatTargetModelListCopy.ApiKeyRequired);
      ChatTargetModelListCopy.ApiKeyRequired.ShouldNotContain(StoredSecret);
      return Task.CompletedTask;
    }

    private static void JsonHasNoKey(ListChatTargetModels.Response response)
    {
      string json = System.Text.Json.JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldNotContain(StoredSecret);
      json.ShouldNotContain(PastedSecret);
      json.ShouldNotContain("apiKey");
    }

    private static Handler Create(RecordingProbe recordingProbe, bool stored, bool managedByHost = false)
    {
      ChatTarget? storedChatTarget = stored ? new ChatTarget(StoredEndpoint, "grok-4.7", StoredSecret) : null;
      return new Handler(new FixedPrincipal(), new FixedKeys(storedChatTarget, managedByHost), recordingProbe);
    }

    private sealed class FixedPrincipal : ICurrentPrincipalAccessor
    {
      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult<PrincipalId?>(AdminPrincipalId);
    }

    private sealed class FixedKeys : ISiteChatTarget
    {
      private readonly ChatTarget? StoredChatTarget;
      private readonly bool ManagedByHost;

      public FixedKeys(ChatTarget? storedChatTarget, bool managedByHost)
      {
        StoredChatTarget = storedChatTarget;
        ManagedByHost = managedByHost;
      }

      public bool StorageAvailable => true;

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        return Task.FromResult<OneOf<SiteChatTargetStatus, SharedProblemDetails>>(
          new SiteChatTargetStatus(
            ManagedByHost: ManagedByHost,
            Configured: StoredChatTarget is not null,
            StorageAvailable: true,
            CanChange: !ManagedByHost,
            NeedsReplacement: false,
            Suffix: StoredChatTarget?.Suffix,
            Endpoint: StoredChatTarget?.Endpoint,
            Model: StoredChatTarget?.Model,
            SetAt: null,
            SetByPrincipalId: null));
      }

      public Task<ChatTarget?> ResolveAsync(CancellationToken cancellationToken) =>
        Task.FromResult(StoredChatTarget);

      public Task<ChatTarget?> ReadStoredAsync(CancellationToken cancellationToken) =>
        Task.FromResult(StoredChatTarget);

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
        string endpoint,
        string model,
        string apiKey,
        PrincipalId setByPrincipalId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> ClearAsync(
        PrincipalId setByPrincipalId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    }

    private sealed class RecordingProbe : IChatTargetProbe
    {
      public List<string> Endpoints { get; } = [];

      public List<string> ApiKeys { get; } = [];

      public Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(
        string endpoint,
        string apiKey,
        CancellationToken cancellationToken)
      {
        _ = endpoint;
        _ = apiKey;
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<OneOf<bool, SharedProblemDetails>>(true);
      }

      public Task<OneOf<ChatTargetModelList, SharedProblemDetails>> ListModelsAsync(
        string endpoint,
        string apiKey,
        CancellationToken cancellationToken)
      {
        cancellationToken.ThrowIfCancellationRequested();
        Endpoints.Add(endpoint);
        ApiKeys.Add(apiKey);
        return Task.FromResult<OneOf<ChatTargetModelList, SharedProblemDetails>>(
          ChatTargetModelList.Loaded(["grok-4.7"]));
      }
    }
  }
}
