#region Purpose
// Inspect mail delivery settings.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

using static TimeWarp.Architecture.Features.Admin.Mail.ReadMail;

partial class MailState
{
  internal static class ReadMailActionSet
  {
    [CatalogAction(Description = "Inspect mail delivery settings.", Permissions = [PermissionIds.AdminAccess], Visibility = ActionVisibility.Human)]
    [TrackAction]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService,
      ILogger<Handler> logger, IPublisher<ClientPipeline> publisher)
      : DefaultApiHandler<Action, Query, Response>(store, webServerApiService, logger, publisher)
    {
      protected override bool HandleRequestExceptions => true;

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Query?>(new Query());

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        MailState.SummaryResponse = response;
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
