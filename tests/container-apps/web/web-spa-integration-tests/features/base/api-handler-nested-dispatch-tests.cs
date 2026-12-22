#region Purpose
// Prove update-then-fetch through the real ApiHandler base completes when HandleSuccess
// accidentally dispatches another action on the same state (fake IApiService, no host).
#endregion

#region Design
// The per-state semaphore covers GetRequest → network only, then releases before
// HandleApiResponseAsync. Nested dispatch on the same state used to deadlock (Principals
// Save). This probe's Update HandleSuccess Sends Fetch; both are ApiHandler subclasses
// sharing ApiHandler's per-store state semaphore. Completing within the timeout means the lock is no longer
// held across HandleSuccess. Handlers in product code still must not nest; pages sequence.
#endregion

namespace ApiHandlerNestedDispatch_;

[TestTag("Unit")]
internal class ApiHandler_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ApiHandler_Should_>();

  [Timeout(5000)]
  public static async Task Complete_Nested_Fetch_When_Update_HandleSuccess_Dispatches()
  {
    using NestedDispatchSpaTestApplication nestedDispatchSpaTestApplication = new();
    using IServiceScope serviceScope = nestedDispatchSpaTestApplication.ServiceProvider.CreateScope();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();

    store.GetState<NestedDispatchProbeState>().Initialize();

    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(4));
    await sender.Send(new NestedDispatchProbeState.UpdateActionSet.Action(), cancellationTokenSource.Token);

    NestedDispatchProbeState nestedDispatchProbeState = store.GetState<NestedDispatchProbeState>();
    nestedDispatchProbeState.UpdateCompleted.ShouldBeTrue();
    nestedDispatchProbeState.FetchCompleted.ShouldBeTrue();
    nestedDispatchSpaTestApplication.CompletingApiService.CallCount.ShouldBe(2);
  }
}

internal sealed partial class NestedDispatchProbeState : State<NestedDispatchProbeState>
{
  public bool UpdateCompleted { get; private set; }
  public bool FetchCompleted { get; private set; }

  public override void Initialize()
  {
    UpdateCompleted = false;
    FetchCompleted = false;
  }

  internal void MarkUpdateCompleted() => UpdateCompleted = true;

  internal void MarkFetchCompleted() => FetchCompleted = true;

  internal static class UpdateActionSet
  {
    internal sealed class Action : IBaseAction;

    [AllowActionSend("Probe proves ApiHandler releases the per-state semaphore before HandleSuccess; product handlers must not nest.")]
    internal sealed class Handler : ApiHandler<Action, NestedDispatchProbeRequest, NestedDispatchProbeResponse>
    {
      private readonly ISender<ClientPipeline> Sender;

      public Handler
      (
        IStore store,
        IApiService apiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        ISender<ClientPipeline> sender
      ) : base(store, apiService, logger, publisher)
      {
        Sender = sender;
      }

      protected override Task<NestedDispatchProbeRequest?> GetRequest(
        Action action,
        CancellationToken cancellationToken) =>
        Task.FromResult<NestedDispatchProbeRequest?>(new NestedDispatchProbeRequest());

      protected override async Task HandleSuccess(
        NestedDispatchProbeResponse response,
        CancellationToken cancellationToken)
      {
        _ = response;
        Store.GetState<NestedDispatchProbeState>().MarkUpdateCompleted();
        await Sender.Send(new FetchActionSet.Action(), cancellationToken);
      }

      protected override Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken)
      {
        _ = fileResponse;
        _ = cancellationToken;
        return Task.CompletedTask;
      }

      protected override Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        _ = sharedProblemDetails;
        _ = cancellationToken;
        return Task.CompletedTask;
      }
    }
  }

  internal static class FetchActionSet
  {
    internal sealed class Action : IBaseAction;

    internal sealed class Handler : ApiHandler<Action, NestedDispatchProbeRequest, NestedDispatchProbeResponse>
    {
      public Handler
      (
        IStore store,
        IApiService apiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher
      ) : base(store, apiService, logger, publisher)
      {
      }

      protected override Task<NestedDispatchProbeRequest?> GetRequest(
        Action action,
        CancellationToken cancellationToken) =>
        Task.FromResult<NestedDispatchProbeRequest?>(new NestedDispatchProbeRequest());

      protected override Task HandleSuccess(
        NestedDispatchProbeResponse response,
        CancellationToken cancellationToken)
      {
        _ = response;
        _ = cancellationToken;
        Store.GetState<NestedDispatchProbeState>().MarkFetchCompleted();
        return Task.CompletedTask;
      }

      protected override Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken)
      {
        _ = fileResponse;
        _ = cancellationToken;
        return Task.CompletedTask;
      }

      protected override Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        _ = sharedProblemDetails;
        _ = cancellationToken;
        return Task.CompletedTask;
      }
    }
  }
}

[System.Text.Json.Serialization.JsonSerializable(typeof(NestedDispatchProbeState))]
internal sealed partial class NestedDispatchProbeJsonContext : System.Text.Json.Serialization.JsonSerializerContext;

internal sealed class NestedDispatchProbeRequest : IApiRequest
{
  public string GetRoute() => "probe";
  public HttpVerb GetHttpVerb() => HttpVerb.Post;
}

internal sealed class NestedDispatchProbeResponse;

internal sealed class CompletingApiService : IApiService
{
  public int CallCount { get; private set; }

  public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class
  {
    _ = apiRequest;
    _ = cancellationToken;
    CallCount++;
    TResponse response = Activator.CreateInstance<TResponse>();
    return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response);
  }
}

internal sealed class NestedDispatchSpaTestApplication : IDisposable
{
  public IServiceProvider ServiceProvider { get; }
  public CompletingApiService CompletingApiService { get; }

  public NestedDispatchSpaTestApplication()
  {
    CompletingApiService = new CompletingApiService();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddTimeWarpState(
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies =
        [
          typeof(NestedDispatchProbeState).Assembly
        ];
      });
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddSingleton<IApiService>(CompletingApiService);
    serviceCollection.AddSingleton<IPublisher<ClientPipeline>, NoOpPublisher>();
    serviceCollection.AddScoped<NestedDispatchProbeState.UpdateActionSet.Handler>();
    serviceCollection.AddScoped<NestedDispatchProbeState.FetchActionSet.Handler>();
    serviceCollection.AddScoped<ISender<ClientPipeline>, ProbeSender>();
    ServiceProvider = serviceCollection.BuildServiceProvider();
  }

  public void Dispose()
  {
    if (ServiceProvider is IDisposable disposable)
    {
      disposable.Dispose();
    }
  }
}

internal sealed class NoOpPublisher : IPublisher<ClientPipeline>
{
  public ValueTask Publish(object notification, CancellationToken cancellationToken = default) =>
    ValueTask.CompletedTask;

  public ValueTask Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
    where TNotification : INotification =>
    ValueTask.CompletedTask;
}

internal sealed class ProbeSender(IServiceProvider ServiceProvider) : ISender<ClientPipeline>
{
  public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    where TRequest : IRequest
  {
    if (request is NestedDispatchProbeState.UpdateActionSet.Action updateAction)
    {
      return ServiceProvider
        .GetRequiredService<NestedDispatchProbeState.UpdateActionSet.Handler>()
        .Handle(updateAction, cancellationToken);
    }

    if (request is NestedDispatchProbeState.FetchActionSet.Action fetchAction)
    {
      return ServiceProvider
        .GetRequiredService<NestedDispatchProbeState.FetchActionSet.Handler>()
        .Handle(fetchAction, cancellationToken);
    }

    throw new InvalidOperationException($"Unexpected request type {typeof(TRequest).FullName}.");
  }

  public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException();

  public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException();
}
