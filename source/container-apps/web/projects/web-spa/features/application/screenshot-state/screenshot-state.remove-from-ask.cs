#region Purpose
// RemoveFromAsk: take the screenshot thumbnail off Ask's composer before it is sent.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class ScreenshotState
{
  internal static class RemoveFromAskActionSet
  {
    internal sealed class Action : IBaseAction
    {
      public int CaptureId { get; }

      public Action(int captureId)
      {
        CaptureId = captureId;
      }
    }

    internal sealed class Handler
    (
      IStore store
    ) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (ScreenshotState.AskAttachedScreenshotCapture?.Id == action.CaptureId)
        {
          ScreenshotState.AskAttachedScreenshotCapture = null;
        }

        return ValueTask.CompletedTask;
      }
    }
  }
}
