#region Purpose
// Mediator pipeline behavior that reports metered agent-plane calls to IUsageMeter: the api-server metering seam.
#endregion

#region Design
// Task 309 replaced the logging placeholder (GenericPipelineBehavior) with this seam for paid
// agent-plane endpoints (task 118). Registered before FluentValidationBehavior (registration order
// is execution order), so a call that fails validation is recorded as not succeeded.
// The operation name is read once per closed request type from its [Operation] attribute. A
// request with no [Operation], or one not listed in MeteringOptions:Operations, goes straight to
// next with no allocation and no timing. A metered call is timed with Stopwatch timestamps and
// recorded after the handler: Succeeded is false when it threw (the exception still propagates)
// or answered with SharedProblemDetails. A meter that throws fails the call, so a billing meter
// cannot drop a record silently; a meter that must not fail calls catches inside itself.
// Internal: only this assembly registers it (MediatorBehavior on mediator-behaviors.cs).
#endregion

namespace TimeWarp.Architecture.Api.Server;

internal sealed class MeteringPipelineBehavior<TRequest, TResponse>(IUsageMeter usageMeter, IOptions<MeteringOptions> meteringOptions)
  : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull
{
  private static readonly string? OperationName =
    typeof(TRequest).GetCustomAttribute<TimeWarp.Contracts.OperationAttribute>()?.Name;

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    if (OperationName is null || !meteringOptions.Value.Operations.Contains(OperationName, StringComparer.Ordinal))
    {
      return await next(request, cancellationToken).ConfigureAwait(false);
    }

    long startTimestamp = Stopwatch.GetTimestamp();
    bool succeeded = false;
    try
    {
      TResponse response = await next(request, cancellationToken).ConfigureAwait(false);
      succeeded = !(response is IOneOf oneOf && oneOf.Value is SharedProblemDetails);
      return response;
    }
    finally
    {
      await usageMeter
        .RecordAsync(new MeteredCall(OperationName, typeof(TRequest).Name, succeeded, Stopwatch.GetElapsedTime(startTimestamp)), cancellationToken)
        .ConfigureAwait(false);
    }
  }
}
