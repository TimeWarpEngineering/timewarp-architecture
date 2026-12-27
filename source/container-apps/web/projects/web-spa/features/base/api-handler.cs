#region Purpose
// Template-method base for action handlers that call the Web API: build request, send, dispatch the OneOf result.
#endregion

#region Design
// A per-state semaphore serializes the request + network phase only
// (GetRequest → ValidateRequestAsync → ApiService.GetResponse). HandleApiResponseAsync
// (HandleSuccess / HandleError / HandleFileResponse) runs after release so an accidental
// nested dispatch on the same state waits instead of deadlocking. Handlers still must not
// dispatch another action (pages sequence); the narrowed lock makes a miss slow, not fatal.
// The semaphore is one per (store, state type), shared across every handler type through
// ApiHandlerSemaphores. Authentication is opt-in via the nullable
// AuthenticationStateProvider: when supplied, actions from anonymous users are silently
// dropped rather than surfacing a 401 round-trip. ConfirmAsync runs after that auth check
// and before AcquireSemaphoreAsync. The default answer is yes. A handler that must ask
// (ClearChatTarget) overrides it and calls IConfirmationService. No returns immediately:
// no GetRequest, no error notification, and the per-state lock is never taken, so a
// person answering cannot stall another action on the same state (a status fetch, for
// example). GetRequest returning null remains the sanctioned skip once the lock is held.
// Cancellation maps to a synthetic 499 SharedProblemDetails so HandleError stays the
// single failure path; validation failures throw instead, since they indicate a
// client-side coding bug.
// An item loader can opt into the normal problem path for a thrown request. Rethrowing
// would roll back its state transaction and restore the previous item.
// Dispose: Defensive: ApiHandlerSemaphores never disposes its semaphores today.
#endregion

namespace TimeWarp.Architecture.Features;

internal abstract class ApiHandler<TAction, TRequest, TResponse> : BaseHandler<TAction>
  where TAction : IBaseAction
  where TRequest : IApiRequest
  where TResponse : class
{
  private readonly AuthenticationStateProvider? AuthenticationStateProvider;
  private readonly IApiService ApiService;
  private readonly ILogger<ApiHandler<TAction, TRequest, TResponse>> Logger;
  protected readonly IPublisher<ClientPipeline> Publisher;
  private readonly IValidator<TRequest>? Validator;
  protected virtual bool HandleRequestExceptions => false;
  private bool RequiresAuthentication => AuthenticationStateProvider is not null;

  protected ApiHandler
  (
    IStore store,
    IApiService apiService,
    ILogger<ApiHandler<TAction, TRequest, TResponse>> logger,
    IPublisher<ClientPipeline> publisher,
    IValidator<TRequest>? validator = null,
    AuthenticationStateProvider? authenticationStateProvider = null
  ) : base(store)
  {
    AuthenticationStateProvider = authenticationStateProvider;
    ApiService = apiService;
    Logger = logger;
    Publisher = publisher;
    Validator = validator;
  }

  public sealed override async ValueTask Handle(TAction action, CancellationToken cancellationToken)
  {
    if (RequiresAuthentication && !await IsUserAuthenticatedAsync()) return;

    if (!await ConfirmAsync(action, cancellationToken)) return;

    Type currentType = typeof(TAction).GetEnclosingStateType();

    OneOf<TResponse, FileResponse, SharedProblemDetails>? apiResponse = null;
    try
    {
      using SemaphoreGuard semaphoreGuard = await AcquireSemaphoreAsync(currentType, cancellationToken);
      if (!semaphoreGuard.Acquired) return;

      TRequest? request = await GetRequest(action, cancellationToken);
      if (request is null) return;

      await ValidateRequestAsync(request);

      apiResponse = await ApiService.GetResponse<TResponse>(request, cancellationToken);
    }
    catch (OperationCanceledException)
    {
      apiResponse = new SharedProblemDetails
      {
        Title = "Operation Cancelled",
        Status = 499,
        Detail = "The request was cancelled."
      };
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Unexpected error occurred while handling {ActionType}", typeof(TAction).Name);
      if (!HandleRequestExceptions) throw;

      apiResponse = new SharedProblemDetails { Status = 500, Title = "The request failed." };
    }

    if (apiResponse is { } response)
    {
      await HandleApiResponseAsync(response, cancellationToken);
    }
  }

  private async Task<SemaphoreGuard> AcquireSemaphoreAsync(Type stateType, CancellationToken cancellationToken)
  {
    SemaphoreSlim semaphoreSlim = ApiHandlerSemaphores.Get(Store, stateType);

    try
    {
      await semaphoreSlim.WaitAsync(cancellationToken);
      return new SemaphoreGuard(semaphoreSlim, true);
    }
    catch (OperationCanceledException)
    {
      return new SemaphoreGuard(semaphoreSlim, false);
    }
  }

  private async Task ValidateRequestAsync(TRequest request)
  {
    if (Validator != null)
    {
      ValidationResult? validationResult = await Validator.ValidateAsync(request);
      if (!validationResult.IsValid)
      {
        throw new ValidationException(validationResult.Errors);
      }
    }
  }

  private async Task HandleApiResponseAsync
  (
    OneOf<TResponse, FileResponse, SharedProblemDetails> apiResponse,
    CancellationToken cancellationToken
  )
  {
    await apiResponse.Match(
      response => HandleSuccess(response, cancellationToken),
      fileResponse => HandleFileResponse(fileResponse, cancellationToken),
      sharedProblemDetails => HandleError(sharedProblemDetails, cancellationToken)
    );
  }

  private readonly struct SemaphoreGuard : IDisposable
  {
    private readonly SemaphoreSlim? SemaphoreSlim;
    public bool Acquired { get; }

    public SemaphoreGuard(SemaphoreSlim? semaphoreSlim, bool acquired)
    {
      SemaphoreSlim = semaphoreSlim;
      Acquired = acquired;
    }

    public void Dispose()
    {
      if (Acquired && SemaphoreSlim is not null)
      {
        try
        {
          SemaphoreSlim.Release();
        }
        catch (ObjectDisposedException)
        {
        }
      }
    }
  }

  private async Task<bool> IsUserAuthenticatedAsync()
  {
#pragma warning disable BL0013
    AuthenticationState authAuthenticationState = await AuthenticationStateProvider!.GetAuthenticationStateAsync();
#pragma warning restore BL0013
    ClaimsPrincipal userClaimsPrincipal = authAuthenticationState.User;
    return userClaimsPrincipal.Identity?.IsAuthenticated ?? false;
  }

  protected virtual Task<bool> ConfirmAsync(TAction action, CancellationToken cancellationToken)
  {
    _ = action;
    _ = cancellationToken;
    return Task.FromResult(true);
  }

  protected abstract Task<TRequest?> GetRequest(TAction action, CancellationToken cancellationToken);
  protected abstract Task HandleSuccess(TResponse response, CancellationToken cancellationToken);
  protected abstract Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken);
  protected abstract Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken);
}
