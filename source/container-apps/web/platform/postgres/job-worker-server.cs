#region Purpose
// Bind the durable job loop to web-server shutdown.
#endregion

#if postgres
namespace TimeWarp.Architecture.Persistence;

internal sealed class JobWorker(JobPump jobPump) : BackgroundService
{
  protected override Task ExecuteAsync(CancellationToken stoppingCancellationToken) => jobPump.RunAsync(stoppingCancellationToken);
}
#endif
