#region Purpose
// Define durable, session-independent mediator requests and their version-specific readers.
#endregion

#region Design
// Register one IJobReader for each supported request and wire version. File requests carry
// a blob storage key. Only registered readers can dispatch, never a type resolved from JSON.
#endregion

namespace TimeWarp.Architecture.Persistence;

public interface IJobRequest : IRequest;

public interface IJobStore
{
  Task<bool> EnqueueAsync<TRequest>(TRequest request, int version, string? idempotencyKey = null,
    string? singletonKey = null, CancellationToken cancellationToken = default) where TRequest : IJobRequest;
}

public interface IJobReader
{
  string TypeName { get; }
  int Version { get; }
  Task DispatchAsync(IServiceProvider serviceProvider, string payload, CancellationToken cancellationToken);
}

public sealed class JobReader<TRequest>(int version, Func<string, TRequest>? read = null) : IJobReader
  where TRequest : IJobRequest
{
  public string TypeName => typeof(TRequest).FullName!;
  public int Version => version;

  public async Task DispatchAsync(IServiceProvider serviceProvider, string payload, CancellationToken cancellationToken)
  {
    TRequest request = read is null ? JsonSerializer.Deserialize<TRequest>(payload) ?? throw new JsonException() : read(payload);
    await serviceProvider.GetRequiredService<ISender>().Send(request, cancellationToken).ConfigureAwait(false);
  }
}
