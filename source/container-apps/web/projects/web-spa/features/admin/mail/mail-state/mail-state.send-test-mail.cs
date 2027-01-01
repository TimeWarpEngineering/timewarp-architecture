#region Purpose
// Send a transactional mail test.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

using static TimeWarp.Architecture.Features.Admin.Mail.SendTestMail;

partial class MailState
{
  internal static class SendTestMailActionSet
  {
    [CatalogAction(Description = "Send a transactional mail test.", Permissions = [PermissionIds.AdminAccess], Visibility = ActionVisibility.Human)]
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public Action(string recipient)
      {
        Recipient = recipient;
      }

      public string Recipient { get; }
    }

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService,
      ILogger<Handler> logger, IPublisher<ClientPipeline> publisher)
      : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override bool HandleRequestExceptions => true;

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Command?>(new Command { Recipient = action.Recipient });

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        if (MailState.SummaryResponse is { } summaryResponse)
        {
          MailState.SummaryResponse = summaryResponse with { LastResponse = response };
        }

        MailState.Error = null;
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        MailState.Error = sharedProblemDetails.Title ?? "Mail request failed.";
        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
