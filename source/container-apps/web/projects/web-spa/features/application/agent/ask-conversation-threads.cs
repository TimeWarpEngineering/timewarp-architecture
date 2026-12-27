#region Purpose
// Hands the Ask panel the transcript for the current conversation generation.
#endregion

#region Design
// Scoped to the WASM app, so the transcript outlives the panel (Close) and TimeWarpPage (navigation
// remounts it). It is keyed by AgentSurfaceState.ConversationGeneration: a new generation (New
// conversation) gets a new, empty thread and the previous one is dropped. Every agent the panel
// builds for the same generation shares one thread.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class AskConversationThreads
{
  private AskConversationThread? CurrentAskConversationThread;
  private int Generation;

  public void Clear() => CurrentAskConversationThread = null;

  public AskConversationThread For(int generation)
  {
    if (CurrentAskConversationThread is null || Generation != generation)
    {
      CurrentAskConversationThread = new AskConversationThread();
      Generation = generation;
    }

    return CurrentAskConversationThread;
  }
}
