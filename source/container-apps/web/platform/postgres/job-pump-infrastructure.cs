#region Purpose
// Drain one supported job at a time and sleep until the next database deadline or local commit.
#endregion

#region Design
// Postgres computes relative durations so host clock skew cannot move eligibility. Advance due
// schedules before claiming jobs and recompute deadlines after each advance. An empty claim
// filters only overdue job minima and always reads the unpaused schedule minimum again.
// Recovery from an unavailable database uses discovery cadence. A failed heartbeat cancels the handler and leaves unfinished work for reclamation.
// A normal return still attempts completion even during shutdown or heartbeat failure. The
// claim token fences that update if another worker has already reclaimed the lease.
#endregion

namespace TimeWarp.Architecture.Persistence;

internal static class JobMetrics
{
  private const string Name = TimeWarp.Foundation.Configuration.JobTelemetry.Name;
  private static readonly System.Diagnostics.Metrics.Meter Meter = new(Name);
  internal static readonly System.Diagnostics.ActivitySource ActivitySource = new(Name);
  internal static readonly System.Diagnostics.Metrics.Counter<long> ClaimedCounter = Meter.CreateCounter<long>("jobs.claimed");
  internal static readonly System.Diagnostics.Metrics.Counter<long> SucceededCounter = Meter.CreateCounter<long>("jobs.succeeded");
  internal static readonly System.Diagnostics.Metrics.Counter<long> DeadCounter = Meter.CreateCounter<long>("jobs.dead");
  internal static readonly System.Diagnostics.Metrics.Counter<long> ExpiredCounter = Meter.CreateCounter<long>("jobs.lease_expired");
}

public sealed partial class JobPump(IServiceScopeFactory serviceScopeFactory, JobSignal jobSignal, TimeProvider timeProvider,
  IEnumerable<IJobReader> readers, ILogger<JobPump> logger)
{
  private static readonly TimeSpan Discovery = TimeSpan.FromMinutes(15);
  private readonly Guid Worker = Guid.NewGuid();
  private readonly Dictionary<(string, int), IJobReader> Readers = readers.ToDictionary(jobReader => (jobReader.TypeName, jobReader.Version));

  public async Task RunAsync(CancellationToken cancellationToken)
  {
    bool futureOnly = false;
    while (!cancellationToken.IsCancellationRequested)
    {
      TimeSpan delay = Discovery;
      try
      {
        await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
        IPendingMigrationsProbe pendingMigrationsProbe = asyncServiceScope.ServiceProvider.GetRequiredService<IPendingMigrationsProbe>();
        if ((await pendingMigrationsProbe.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Count == 0)
        {
          JobStore jobStore = asyncServiceScope.ServiceProvider.GetRequiredService<JobStore>();
          await jobStore.PruneAsync(cancellationToken).ConfigureAwait(false);
          JobStore.Deadlines deadlines = await jobStore.ReadDeadlinesAsync(futureOnly, cancellationToken).ConfigureAwait(false);
          futureOnly = false;
          if (deadlines.Schedule <= TimeSpan.Zero)
          {
            JobStore.SchedulePause? schedulePause = await jobStore.AdvanceScheduleAsync(cancellationToken).ConfigureAwait(false);
            if (schedulePause is not null) SchedulePaused(logger, schedulePause.Key, schedulePause.Reason);
            continue;
          }

          if (deadlines.Earliest is { } due && due < Discovery)
          {
            if (due <= TimeSpan.Zero)
            {
              (JobLease? jobLease, bool changed) = await jobStore.ClaimAsync(Worker, cancellationToken).ConfigureAwait(false);
              futureOnly = !changed;
              if (jobLease is not null) await ExecuteAsync(jobStore, jobLease, cancellationToken).ConfigureAwait(false);
              continue;
            }

            delay = due;
          }
        }
      }
      catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
      {
        WorkerError(logger, exception);
        futureOnly = false;
      }

      await jobSignal.WaitAsync(delay, timeProvider, cancellationToken).ConfigureAwait(false);
    }
  }

  private async Task ExecuteAsync(JobStore jobStore, JobLease jobLease, CancellationToken stoppingCancellationToken)
  {
    using System.Diagnostics.Activity? activity = JobMetrics.ActivitySource.StartActivity("jobs.execute");
    using var handlerCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingCancellationToken);
    using CancellationTokenSource doneCancellationTokenSource = new();
    Task<bool> heartbeatTask = MonitorAsync(jobLease, handlerCancellationTokenSource.CancelAsync, doneCancellationTokenSource.Token);
    JobOutcome jobOutcome = JobOutcome.Success;
    try
    {
      await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
      await Readers[(jobLease.TypeName, jobLease.Version)].DispatchAsync(asyncServiceScope.ServiceProvider, jobLease.Payload, handlerCancellationTokenSource.Token)
        .ConfigureAwait(false);
    }
    catch (Exception exception)
    {
      jobOutcome = JobOutcome.Failure;
      if (!handlerCancellationTokenSource.IsCancellationRequested) HandlerError(logger, exception);
    }
    finally
    {
      await doneCancellationTokenSource.CancelAsync().ConfigureAwait(false);
    }

    bool heartbeatSucceeded = await heartbeatTask.ConfigureAwait(false);
    if (jobOutcome == JobOutcome.Failure)
    {
      if (!heartbeatSucceeded) return;
      if (stoppingCancellationToken.IsCancellationRequested) jobOutcome = JobOutcome.Shutdown;
    }

    await jobStore.CompleteAsync(jobLease, jobOutcome, CancellationToken.None).ConfigureAwait(false);
  }

  private async Task<bool> MonitorAsync(JobLease jobLease, Func<Task> cancelHandler, CancellationToken doneCancellationToken)
  {
    try
    {
      while (true)
      {
        await Task.Delay(TimeSpan.FromSeconds(20), timeProvider, doneCancellationToken).ConfigureAwait(false);
        await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
        using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(5), timeProvider);
        bool? cancel = await asyncServiceScope.ServiceProvider.GetRequiredService<JobStore>().HeartbeatAsync(jobLease, timeoutCancellationTokenSource.Token)
          .ConfigureAwait(false);
        if (cancel == false) continue;
        await cancelHandler().ConfigureAwait(false);
        return cancel == true;
      }
    }
    catch (OperationCanceledException operationCanceledException) when (operationCanceledException.CancellationToken == doneCancellationToken)
    {
      return true;
    }
    catch (Exception exception)
    {
      WorkerError(logger, exception);
      await cancelHandler().ConfigureAwait(false);
      return false;
    }
  }

  [LoggerMessage(Level = LogLevel.Error, Message = "Paused schedule {ScheduleId}. {Reason}")]
  private static partial void SchedulePaused(ILogger logger, Guid scheduleId, string reason);

  [LoggerMessage(Level = LogLevel.Error, Message = "Postgres job worker operation failed.")]
  private static partial void WorkerError(ILogger logger, Exception exception);

  [LoggerMessage(Level = LogLevel.Error, Message = "Background job handler failed.")]
  private static partial void HandlerError(ILogger logger, Exception exception);
}
