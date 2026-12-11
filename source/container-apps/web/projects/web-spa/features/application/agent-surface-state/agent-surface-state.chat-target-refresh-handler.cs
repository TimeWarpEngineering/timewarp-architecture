#region Purpose
// Reloads Ask readiness after an admin or a user sets or clears an xAI API key.
#endregion

#region Design
// Task 398, review M5. Action handlers never dispatch actions (TWS0002), so the follow-up lives
// here, in the post-pipeline notification shape (AssistantIdentityRefreshHandler): it runs after
// the action's pipeline finishes. A successful set or clear changes whether Ask has a key. An
// open tab would otherwise keep the readiness it loaded at sign-in. The same reload follows a
// Profile set or clear of the personal key. A failed save (SaveFailed)
// skips the reload. A declined clear (ClearDeclined) skips it too: the key did not change.
// LoadChatConfiguration's own notification matches neither filter, so there is no loop.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AgentSurfaceState
{
  [CrossSliceReference(typeof(ChatTargetState), "An admin set or clear changes whether Ask has a key, so the shell reloads chat configuration.")]
  [CrossSliceReference(typeof(UserChatTargetState), "A user set or clear changes whether Ask has a key, so the shell reloads chat configuration.")]
  internal sealed class ChatTargetRefreshHandler(IStore store) : INotificationHandler<PostPipelineNotification>
  {
    public async ValueTask Handle(PostPipelineNotification postPipelineNotification, CancellationToken cancellationToken)
    {
      bool refresh = postPipelineNotification.Request switch
      {
        ChatTargetState.SetChatTargetActionSet.Action => !store.GetState<ChatTargetState>().SaveFailed,
        ChatTargetState.ClearChatTargetActionSet.Action =>
          !store.GetState<ChatTargetState>().SaveFailed
          && !store.GetState<ChatTargetState>().ClearDeclined,
        UserChatTargetState.SetUserChatTargetActionSet.Action => !store.GetState<UserChatTargetState>().SaveFailed,
        UserChatTargetState.ClearUserChatTargetActionSet.Action =>
          !store.GetState<UserChatTargetState>().SaveFailed
          && !store.GetState<UserChatTargetState>().ClearDeclined,
        _ => false,
      };

      if (refresh)
      {
        await store.GetState<AgentSurfaceState>().LoadChatConfiguration(cancellationToken);
      }
    }
  }
}
