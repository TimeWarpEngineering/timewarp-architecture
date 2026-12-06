#region Purpose
// OpenPrincipal action: loads one principal (status, roles, gated profile) for the detail page.
#endregion

#region Design
// Task 328. Opening a different principal first clears Current and LoadError, so the previous
// principal's profile and role editor never show under the new id while it loads or after it
// fails. A 404 clears Current and sets a non-revealing LoadError; any other failure with no
// principal loaded sets a generic LoadError, so the page never renders an empty Status section.
// Both still publish the problem. Success stores the detail and does not keep role or
// agent-scope drafts. PrincipalDetailPage copies those sets from the detail.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

using static GetPrincipal;

partial class PrincipalState
{
  public static class OpenPrincipalActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(PrincipalId principalId)
      {
        PrincipalId = principalId;
      }

      public PrincipalId PrincipalId { get; }
    }

    internal class Handler
    (
      IStore store,
      IWebServerApiService webServerApiService,
      ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher
    ) : DefaultApiHandler<Action, Query, Response>(store, webServerApiService, logger, publisher)
    {
      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        if (PrincipalState.CurrentPrincipalDetailDto?.PrincipalId != action.PrincipalId)
        {
          PrincipalState.CurrentPrincipalDetailDto = null;
          PrincipalState.LoadError = null;
        }

        return Task.FromResult<Query?>(new Query { PrincipalId = action.PrincipalId });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        PrincipalState.CurrentPrincipalDetailDto = response.PrincipalDetailDto;
        PrincipalState.LoadError = null;
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        if (sharedProblemDetails.Status == 404)
        {
          PrincipalState.CurrentPrincipalDetailDto = null;
          PrincipalState.LoadError = "This principal is not available.";
        }
        else if (PrincipalState.CurrentPrincipalDetailDto is null)
        {
          PrincipalState.LoadError = "This principal could not be loaded.";
        }

        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
