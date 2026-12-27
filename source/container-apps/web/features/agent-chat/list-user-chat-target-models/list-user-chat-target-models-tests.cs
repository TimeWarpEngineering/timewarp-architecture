#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Personal model listing reuses a stored user key only when the requested endpoint matches, never the site key.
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
  using Handler = TimeWarp.Architecture.Features.AgentChats.Application.ListUserChatTargetModels.Handler;

  [TestTag("Unit")]
  internal class ListUserChatTargetModels_Given_
  {
    private const string StoredSecret = "xai-user-key-601-aaaa";
    private const string SiteSecret = "xai-site-key-601-ssss";
    private const string StoredEndpoint = "https://api.x.ai/v1";
    private const string OtherEndpoint = "https://api.openai.com/v1";
    private static readonly PrincipalId UserPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ListUserChatTargetModels_Given_>();

    public static async Task Stored_User_Key_Is_Not_Sent_To_Another_Host()
    {
      RecordingProbe recordingProbe = new();
      Handler handler = new(new FixedPrincipal(), new FixedKeys(), recordingProbe);

      OneOf<ListUserChatTargetModels.Response, SharedProblemDetails> mismatched = await handler.Handle(
        new ListUserChatTargetModels.Command { Endpoint = OtherEndpoint },
        CancellationToken.None);

      mismatched.IsT1.ShouldBeTrue();
      mismatched.AsT1.Detail.ShouldBe(ChatTargetModelListCopy.ApiKeyRequired);
      ChatTargetModelListCopy.ApiKeyRequired.ShouldNotContain(StoredSecret);
      ChatTargetModelListCopy.ApiKeyRequired.ShouldNotContain(SiteSecret);
      recordingProbe.ApiKeys.ShouldBeEmpty();
    }

    public static async Task Off_Refuses_The_List()
    {
      RecordingProbe recordingProbe = new();
      Handler handler = new(new FixedPrincipal(), new FixedKeys(visible: false, AiByokMode.Off), recordingProbe);

      OneOf<ListUserChatTargetModels.Response, SharedProblemDetails> listed = await handler.Handle(
        new ListUserChatTargetModels.Command { Endpoint = StoredEndpoint, ApiKey = StoredSecret },
        CancellationToken.None);

      listed.IsT1.ShouldBeTrue();
      listed.AsT1.Detail.ShouldBe("This site does not accept a personal chat API key.");
      recordingProbe.ApiKeys.ShouldBeEmpty();
    }

    private sealed class FixedPrincipal : ICurrentPrincipalAccessor
    {
      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult<PrincipalId?>(UserPrincipalId);
    }

    private sealed class FixedKeys : IUserChatTarget
    {
      private readonly bool Visible;
      private readonly AiByokMode AiByokMode;

      public FixedKeys(bool visible = true, AiByokMode aiByokMode = AiByokMode.Allow)
      {
        Visible = visible;
        AiByokMode = aiByokMode;
      }

      public Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> GetStatusAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken)
      {
        _ = principalId;
        _ = cancellationToken;
        return Task.FromResult<OneOf<UserChatTargetStatus, SharedProblemDetails>>(
          new UserChatTargetStatus(
            visible: Visible,
            aiByokMode: AiByokMode,
            configured: true,
            needsReplacement: false,
            canChange: Visible,
            storageAvailable: true,
            supersededByHost: false,
            suffix: "aaaa",
            endpoint: StoredEndpoint,
            model: "grok-4.7"));
      }

      public Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> SetAsync(
        PrincipalId principalId,
        string endpoint,
        string model,
        string apiKey,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> ClearAsync(
        PrincipalId principalId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task DeleteForPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      public Task<OneOf<UserChatTargetRead, SharedProblemDetails>> ReadAsync(PrincipalId principalId, CancellationToken cancellationToken)
      {
        _ = principalId;
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<OneOf<UserChatTargetRead, SharedProblemDetails>>(new UserChatTargetRead(new ChatTarget(StoredEndpoint, "grok-4.7", StoredSecret), null));
      }
    }

    private sealed class RecordingProbe : IChatTargetProbe
    {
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
        _ = endpoint;
        cancellationToken.ThrowIfCancellationRequested();
        ApiKeys.Add(apiKey);
        return Task.FromResult<OneOf<ChatTargetModelList, SharedProblemDetails>>(
          ChatTargetModelList.Loaded(["grok-4.7"]));
      }
    }
  }
}
