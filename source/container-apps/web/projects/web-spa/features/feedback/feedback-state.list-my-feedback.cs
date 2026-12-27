#region Purpose
// ListMyFeedbackActionSet: loads the filer's items and whether an email copy can be offered.
#endregion

#region Design
// Parameterless and Visibility Both, so it is a Ctrl-K command and a read-only agent tool.
// It does not clear LastReceipt. Success sets FilingsLoaded, including when the filer has no
// rows yet. The palette routes to the page, which loads its own list.
// [UntrustedAgentResult]: the agent result is the filer's own items, text a person wrote.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

using static ListMyFeedback;

partial class FeedbackState
{
  public static class ListMyFeedbackActionSet
  {
    [CatalogAction
    (
      Description = "List the feedback you have filed.",
      Permissions = [PermissionIds.FeedbackFileSelf],
      Visibility = ActionVisibility.Both
    )]
    [TrackAction]
    [UntrustedAgentResult]
    public sealed class Action : IBaseAction;

    internal sealed class Handler : DefaultApiHandler<Action, Query, Response>
    {
      private readonly AgentCallOutcome AgentCallOutcome;

      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        AgentCallOutcome agentCallOutcome,
        IValidator<Query>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null
      ) : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
        AgentCallOutcome = agentCallOutcome;
      }

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        _ = action;
        return Task.FromResult<Query?>(new Query());
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        FeedbackState.Items = response.Items;
        FeedbackState.FilingsLoaded = true;
        FeedbackState.EmailCopyAvailable = response.EmailCopyAvailable;
        AgentCallOutcome.Set(response);
        return Task.CompletedTask;
      }
    }
  }
}
