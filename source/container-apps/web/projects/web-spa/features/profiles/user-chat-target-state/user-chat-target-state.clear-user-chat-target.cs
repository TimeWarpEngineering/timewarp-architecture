#region Purpose
// ClearUserChatTarget: removes the stored personal key and refreshes the status.
#endregion

#region Design
// No key in the action. Opted out of the palette so a keystroke cannot clear the personal key.
// The handler overrides ApiHandler.ConfirmAsync, which runs before the per-state semaphore.
// No skips the delete: no request and no error notification. It sets ClearDeclined so the
// Ask reload does not treat the skip as a successful clear. Yes clears that flag and sends
// the delete. SaveFailed covers a refusal. Any dispatcher (page, palette, agent) hits the
// same question.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

using static ClearUserChatTarget;

partial class UserChatTargetState
{
  internal static class ClearUserChatTargetActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Clears the personal chat target from Profile.")]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      internal const string ConfirmTitle = "Clear your chat target?";
      internal const string ConfirmMessage = "Ask will stop using your key.";
      internal const string ConfirmLabel = "Clear key";
      internal const string CancelLabel = "Cancel";

      private readonly IConfirmationService ConfirmationService;

      public Handler(
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        IConfirmationService confirmationService,
        IValidator<Command>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null)
        : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
        ConfirmationService = confirmationService;
      }

      protected override async Task<bool> ConfirmAsync(Action action, CancellationToken cancellationToken)
      {
        _ = action;
        bool confirmed = await ConfirmationService.ConfirmAsync(
          ConfirmTitle,
          ConfirmMessage,
          ConfirmLabel,
          CancelLabel,
          cancellationToken);
        UserChatTargetState.ClearDeclined = !confirmed;
        return confirmed;
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        _ = action;
        _ = cancellationToken;
        return Task.FromResult<Command?>(new Command());
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        UserChatTargetState.Apply(response);
        await Publisher.Publish(
          new OutcomeNotification(MessageBarIntent.Success, "Chat target cleared."),
          cancellationToken);
      }

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        UserChatTargetState.SaveFailed = true;
        return base.HandleError(problem, cancellationToken);
      }
    }
  }
}
