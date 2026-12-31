#region Purpose
// Republishes every completed request/response pair as a PostPipelineNotification.
#endregion

#region Design
// Fan-out for decoupled observation after an action finishes. IPipelineBehavior so the
// generated mediator weaves it via [assembly: MediatorBehavior]. Parameter must be named
// next. ResetStore cancels the outgoing state lifetime during next. Its observers load
// public data into the new store and must not inherit the cancelled token.
#endregion

namespace TimeWarp.Architecture.Pipeline.NotificationPostProcessor;

internal class PostPipelineNotificationRequestPostProcessor<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull
{
  private readonly ILogger Logger;
  private readonly IPublisher<ClientPipeline> Publisher;

  public PostPipelineNotificationRequestPostProcessor
  (
    ILogger<PostPipelineNotificationRequestPostProcessor<TRequest, TResponse>> logger,
    IPublisher<ClientPipeline> publisher
  )
  {
    Logger = logger;
    Publisher = publisher;
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    TResponse response = await next(request, cancellationToken);

    var postPipelineNotification = new PostPipelineNotification
    {
      Request = request,
      Response = response
    };

    Logger.LogDebug("PostPipelineNotificationRequestPostProcessor");
    CancellationToken notificationCancellationToken = request is ApplicationState.ResetStoreActionSet.Action
      ? CancellationToken.None
      : cancellationToken;
    await Publisher.Publish(postPipelineNotification, notificationCancellationToken);
    return response;
  }
}
