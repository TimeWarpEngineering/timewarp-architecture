#region Purpose
// CopyProfileAvatarPromptActionSet: writes the avatar prompt to the clipboard.
#endregion

#region Design
// The button only dispatches (TWA0026). This handler calls ClipboardJsModule. Success sets
// AvatarPromptCopied so the button reads "Copied". A denied write publishes a warning and
// clears the flag. The prompt text also stays in the page disclosure, so a blocked clipboard
// is not a dead end. Not on the command palette.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

partial class ProfileState
{
  public const string AvatarPromptCopyFailedTitle = "Couldn't copy the avatar prompt.";

  public static class CopyProfileAvatarPromptActionSet
  {
    [CommandPaletteOptOut("Copies the avatar prompt the profile page already shows.")]
    public sealed class Action : IBaseAction
    {
      public string Text { get; }

      public Action(string text)
      {
        Text = text ?? throw new ArgumentNullException(nameof(text));
      }
    }

    internal sealed class Handler : BaseHandler<Action>
    {
      private readonly IJSRuntime JsRuntime;
      private readonly IPublisher<ClientPipeline> Publisher;

      public Handler(IStore store, IJSRuntime jsRuntime, IPublisher<ClientPipeline> publisher) : base(store)
      {
        JsRuntime = jsRuntime;
        Publisher = publisher;
      }

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        switch (await ClipboardJsModule.TryWriteTextAsync(JsRuntime, action.Text, cancellationToken))
        {
          case ClipboardJsModule.WriteResult.Written:
            ProfileState.AvatarPromptCopied = true;
            break;
          case ClipboardJsModule.WriteResult.Denied:
            ProfileState.AvatarPromptCopied = false;
            await Publisher.Publish(
              new OutcomeNotification(MessageBarIntent.Warning, AvatarPromptCopyFailedTitle, ClipboardJsModule.DeniedBody),
              cancellationToken);
            break;
          case ClipboardJsModule.WriteResult.Cancelled:
            break;
        }
      }
    }
  }
}
