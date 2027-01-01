#region Purpose
// Exercise durable jobs against the migrated queue, including commit ambiguity and worker sleeps.
#endregion

namespace JobStore_;

internal partial class Durable_jobs
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Durable_jobs>();

  private sealed record Request(string Key) : IJobRequest;
  private static readonly Guid Worker = Guid.NewGuid();
  private static JobStore Queue(PostgresDbContext postgresDbContext, int version = 1) =>
    new(postgresDbContext, new JobSignal(), [new JobReader<Request>(version)]);

  private static async Task InsertAsync(string connection, params int[] versions)
  {
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connection).Options);
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await postgresDbContext.Database.BeginTransactionAsync();
    foreach (int version in versions)
    {
      (await Queue(postgresDbContext).EnqueueAsync(new Request("blob/key"), version)).ShouldBeTrue();
    }

    await dbContextTransaction.CommitAsync();
  }

  private static Task<int> CountAsync(PostgresDbContext postgresDbContext, string status) =>
    postgresDbContext.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM jobs.jobs WHERE status = {status}").SingleAsync();

  public static async Task Duplicate_preserves_domain_commit_and_dead_releases_singleton()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connection).Options);
    JobSignal jobSignal = new();
    JobStore jobStore = new(postgresDbContext, jobSignal, []);
    Request request = new("blob/key");
    await Should.ThrowAsync<InvalidOperationException>(() => jobStore.EnqueueAsync(request, 1));
    await Should.ThrowAsync<InvalidOperationException>(() => new JobStore(null, jobSignal, []).EnqueueAsync(request, 1));
    await using (Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await postgresDbContext.Database.BeginTransactionAsync())
    {
      (await jobStore.EnqueueAsync(request, 1, "once", "group")).ShouldBeTrue();
      (await jobStore.EnqueueAsync(request, 1, "once")).ShouldBeFalse();
      (await jobStore.EnqueueAsync(request, 1, singletonKey: "group")).ShouldBeFalse();
      postgresDbContext.ChangeTracker.Entries().ShouldBeEmpty();
      await new EfRoleStore(postgresDbContext).AddAsync(Role.Create("Queue auditor", "Reads jobs"));
      await dbContextTransaction.CommitAsync();
    }

    (await postgresDbContext.RolesDbSet.AnyAsync(role => role.Name == "Queue auditor")).ShouldBeTrue();
    await postgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET status = 'dead', finished_at = now(), attempt = 8");
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction secondDbContextTransaction = await postgresDbContext.Database.BeginTransactionAsync();
    (await jobStore.EnqueueAsync(request, 1, singletonKey: "group")).ShouldBeTrue();
    await secondDbContextTransaction.CommitAsync();
    ListJobs.JobRow deadJobRow = (await jobStore.ListAsync("dead", 0, default)).Jobs.Single();
    (await jobStore.ApplyAsync(deadJobRow.Key, ManageJob.JobOperation.Retry, default)).ShouldBeFalse();
    (await jobStore.ListAsync("dead", 0, default)).Jobs.Single().ShouldBe(deadJobRow);
    (await CountAsync(postgresDbContext, "pending")).ShouldBe(1);
  }

  public static async Task Dead_jobs_show_the_most_recent_finish_first()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1, 2);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    await postgresDbContext.Database.ExecuteSqlAsync($"""
      UPDATE jobs.jobs SET status = 'dead', finished_at = now() - payload_version * interval '1 hour',
        next_run_at = now() - payload_version * interval '1 hour'
      """);

    ListJobs.Response response = await Queue(postgresDbContext).ListAsync("dead", 0, default);
    response.Jobs.Length.ShouldBe(2);
    response.Jobs[0].FinishedAt.ShouldNotBeNull().ShouldBeGreaterThan(response.Jobs[1].FinishedAt.ShouldNotBeNull());
  }

  private sealed class LostReply(string connection, bool replace) : DbTransactionInterceptor
  {
    public int Commits { get; private set; }
    public override async Task TransactionCommittedAsync(DbTransaction dbTransaction, TransactionEndEventData transactionEndEventData,
      CancellationToken cancellationToken = default)
    {
      await base.TransactionCommittedAsync(dbTransaction, transactionEndEventData, cancellationToken);
      if (++Commits != 1) return;
      if (replace)
      {
        await using PostgresDbContext otherPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
        await otherPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET claim_token = gen_random_uuid() WHERE status = 'leased'", cancellationToken);
      }

      throw new NpgsqlException("Lost commit reply", new IOException());
    }
  }

  public static async Task Lost_reply_verifies_ownership_without_a_second_claim()
  {
    foreach (bool replace in new[] { false, true })
    {
      string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
      await InsertAsync(connection, 1, 1);
      LostReply lostReply = new(connection, replace);
      await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
        .UseNpgsql(connection, PostgresRetryPolicy.Configure).AddInterceptors(lostReply).Options);
      JobLease? jobLease = (await Queue(postgresDbContext).ClaimAsync(Worker, default)).Lease;
      (jobLease is null).ShouldBe(replace);
      lostReply.Commits.ShouldBe(1);
      (await CountAsync(postgresDbContext, "leased")).ShouldBe(1);
      (await CountAsync(postgresDbContext, "pending")).ShouldBe(1);
    }
  }

  public static async Task Versions_and_cancellation_are_conditional()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 2, 1, 3);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    JobStore jobStore = Queue(postgresDbContext);
    JobLease jobLease = (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
    jobLease.Version.ShouldBe(1);
    (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldBeNull();
    (await CountAsync(postgresDbContext, "pending")).ShouldBe(2);
    JobLease newerJobLease = (await Queue(postgresDbContext, 2).ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
    newerJobLease.Version.ShouldBe(2);
    Guid pending = await postgresDbContext.Database.SqlQuery<Guid>($"SELECT id AS \"Value\" FROM jobs.jobs WHERE status = 'pending'").SingleAsync();
    (await jobStore.CancelAsync(JobId.From(pending), false, default)).ShouldBeTrue();
    (await jobStore.ApplyAsync(jobLease.Key, ManageJob.JobOperation.CancelPending, default)).ShouldBeFalse();
    (await jobStore.CompleteAsync(jobLease with { Token = Guid.NewGuid() }, JobOutcome.Success, default)).ShouldBeFalse();
    (await jobStore.CancelAsync(JobId.From(jobLease.Key), true, default)).ShouldBeTrue();
    (await jobStore.HeartbeatAsync(jobLease, default)).ShouldBe(true);
    (await jobStore.CompleteAsync(jobLease, JobOutcome.Failure, default)).ShouldBeTrue();
    (await jobStore.CompleteAsync(jobLease, JobOutcome.Success, default)).ShouldBeFalse();
    (await jobStore.CompleteAsync(newerJobLease, JobOutcome.Success, default)).ShouldBeTrue();
    (await jobStore.ApplyAsync(newerJobLease.Key, ManageJob.JobOperation.CancelLeased, default)).ShouldBeFalse();
    (await CountAsync(postgresDbContext, "cancelled")).ShouldBe(2);
    (await CountAsync(postgresDbContext, "succeeded")).ShouldBe(1);
  }

  public static async Task Operators_retry_only_dead_jobs_and_pause_only_the_selected_schedule()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    JobStore jobStore = Queue(postgresDbContext);
    await postgresDbContext.Database.ExecuteSqlAsync($"""
      UPDATE jobs.jobs SET status = 'dead', attempt = 8, finished_at = now(), cancel_requested = true,
        next_run_at = now() + interval '1 day'
      """);
    Guid key = Guid.NewGuid();
    await postgresDbContext.Database.ExecuteSqlAsync($"""
      INSERT INTO jobs.schedules (id, type_name, payload_version, payload, cron, time_zone, next_run_at)
      VALUES ({key}, 'future', 1, jsonb_build_object(), '0 0 1 1 *', 'UTC', now() + interval '1 day')
      """);
    ListJobs.Response response = await jobStore.ListAsync("dead", 0, default);
    Guid job = response.Jobs.Single().Key;
    DateTimeOffset next = response.Schedules.Single().NextRunAt;
    (await jobStore.ApplyAsync(job, ManageJob.JobOperation.Retry, default)).ShouldBeTrue();
    (await jobStore.ApplyAsync(job, ManageJob.JobOperation.Retry, default)).ShouldBeFalse();
    (await jobStore.ApplyAsync(key, ManageJob.JobOperation.Pause, default)).ShouldBeTrue();
    response = await jobStore.ListAsync("pending", 0, default);
    response.Jobs.Single().Attempt.ShouldBe(0);
    response.Jobs.Single().CancelRequested.ShouldBeFalse();
    response.Schedules.Single().Paused.ShouldBeTrue();
    (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull().Key.ShouldBe(job);
    (await jobStore.ApplyAsync(key, ManageJob.JobOperation.Resume, default)).ShouldBeTrue();
    response = await jobStore.ListAsync("pending", 0, default);
    response.Jobs.ShouldBeEmpty();
    response.Schedules.Single().Paused.ShouldBeFalse();
    response.Schedules.Single().NextRunAt.ShouldBe(next);
  }

  public static async Task Eight_expirations_stop_dispatch_without_a_failure_update()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    JobStore jobStore = Queue(postgresDbContext);
    for (int attempt = 0; attempt < 8; attempt++)
    {
      (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
      await postgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET lease_until = now() - interval '1 second'");
    }

    (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldBeNull();
    (await CountAsync(postgresDbContext, "dead")).ShouldBe(1);
    (await postgresDbContext.Database.SqlQuery<int>($"SELECT attempt AS \"Value\" FROM jobs.jobs WHERE claim_token IS NULL").SingleAsync()).ShouldBe(8);
  }

  private sealed class Clock(Commands? commands = null) : TimeProvider
  {
    public readonly global::System.Threading.Channels.Channel<(TimeSpan Delay, Action Fire)> TimerChannel =
      global::System.Threading.Channels.Channel.CreateUnbounded<(TimeSpan, Action)>();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
      int baseline = commands?.Count ?? 0;
      TimerChannel.Writer.TryWrite((dueTime, () =>
      {
        commands?.Count.ShouldBe(baseline);
        callback(state);
      }));
      return new IdleTimer();
    }

    public async Task<(TimeSpan Delay, Action Fire)> NextAsync() =>
      await TimerChannel.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(15));

    private sealed class IdleTimer : ITimer
    {
      public bool Change(TimeSpan dueTime, TimeSpan period) => true;
      public void Dispose() { }
      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
  }

  private sealed class Reader(bool failFirst) : IJobReader
  {
    public string TypeName => typeof(Request).FullName!;
    public int Version => 1;
    public int Calls { get; private set; }
    public Task DispatchAsync(IServiceProvider serviceProvider, string payload, CancellationToken cancellationToken)
    {
      if (++Calls == 1 && failFirst) throw new InvalidOperationException("Retry");
      return Task.CompletedTask;
    }
  }

  private sealed class Commands : DbCommandInterceptor
  {
    public Func<Task>? BeforeClaim { get; set; }
    private int CommandCount;
    public int Count => Volatile.Read(ref CommandCount);

    private void Record(DbCommand dbCommand)
    {
      if (dbCommand.CommandText.Contains("jobs.", StringComparison.Ordinal)) Interlocked.Increment(ref CommandCount);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand dbCommand,
      CommandEventData commandEventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
      Record(dbCommand);
      return base.NonQueryExecutingAsync(dbCommand, commandEventData, result, cancellationToken);
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand dbCommand,
      CommandEventData commandEventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
      Record(dbCommand);
      if (BeforeClaim is { } cancel && dbCommand.CommandText.Contains("WITH candidate AS", StringComparison.Ordinal))
      {
        BeforeClaim = null;
        await cancel();
      }

      return await base.ReaderExecutingAsync(dbCommand, commandEventData, result, cancellationToken);
    }
  }

  public static Task Retry_wakes_without_polling() => RunWorkerAsync(false, true);
  public static Task Survivor_discovers_another_replicas_expired_lease() => RunWorkerAsync(true, false);
  public static Task Unsupported_overdue_row_does_not_hide_supported_deadline() => RunWorkerAsync(false, false);

  private static ServiceProvider BuildWorker(string connection, IJobReader jobReader, Commands commands)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<IJobReader>(jobReader);
    serviceCollection.AddSingleton<JobSignal>();
    serviceCollection.AddScoped<IPendingMigrationsProbe, EfPendingMigrationsProbe>();
    serviceCollection.AddDbContext<PostgresDbContext>(dbContextOptionsBuilder => dbContextOptionsBuilder.UseNpgsql(connection).AddInterceptors(commands));
    serviceCollection.AddScoped<JobStore>();
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class StoppingReader(bool observeCancellation) : IJobReader
  {
    public string TypeName => typeof(Request).FullName!;
    public int Version => 1;
    public TaskCompletionSource StartedTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task DispatchAsync(IServiceProvider serviceProvider, string payload, CancellationToken cancellationToken)
    {
      TaskCompletionSource cancelledTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      await using CancellationTokenRegistration cancellationTokenRegistration = cancellationToken.Register(() => cancelledTaskCompletionSource.TrySetResult());
      StartedTaskCompletionSource.TrySetResult();
      await cancelledTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(15), CancellationToken.None);
      if (observeCancellation) cancellationToken.ThrowIfCancellationRequested();
    }
  }

  public static Task Success_during_shutdown_stays_succeeded() => StopHandlerAsync(false, false);
  public static Task Shutdown_cancellation_requeues_without_an_attempt() => StopHandlerAsync(true, false);
  public static Task Success_after_a_failed_heartbeat_stays_succeeded() => StopHandlerAsync(false, true);

  private static async Task StopHandlerAsync(bool observeCancellation, bool failHeartbeat)
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    if (failHeartbeat)
    {
      await postgresDbContext.Database.ExecuteSqlAsync($"""
        CREATE FUNCTION fail_heartbeat() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN RAISE EXCEPTION 'Heartbeat failed'; END $$;
        CREATE TRIGGER reject_heartbeat BEFORE UPDATE ON jobs.jobs FOR EACH ROW
          WHEN (OLD.status = 'leased' AND NEW.status = 'leased') EXECUTE FUNCTION fail_heartbeat()
        """);
    }

    StoppingReader stoppingReader = new(observeCancellation);
    Clock clock = new();
    await using ServiceProvider serviceProvider = BuildWorker(connection, stoppingReader, new Commands());
    JobPump jobPump = new(serviceProvider.GetRequiredService<IServiceScopeFactory>(), serviceProvider.GetRequiredService<JobSignal>(),
      clock, [stoppingReader], NullLogger<JobPump>.Instance);
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task loopTask = jobPump.RunAsync(stopCancellationTokenSource.Token);
    try
    {
      await stoppingReader.StartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(15));
      if (failHeartbeat)
      {
        (TimeSpan delay, Action fire) = await clock.NextAsync();
        delay.ShouldBe(TimeSpan.FromSeconds(20));
        fire();
        (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromSeconds(5));
        (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromMinutes(15));
      }
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      try { await loopTask; }
      catch (OperationCanceledException) when (stopCancellationTokenSource.IsCancellationRequested) { }
    }

    (await CountAsync(postgresDbContext, observeCancellation ? "pending" : "succeeded")).ShouldBe(1);
    (await postgresDbContext.Database.SqlQuery<int>($"SELECT attempt AS \"Value\" FROM jobs.jobs").SingleAsync()).ShouldBe(0);
  }

  private static async Task RunWorkerAsync(bool discover, bool retry)
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext writerPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    await InsertAsync(connection, 2, 1);
    if (!retry)
    {
      await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET next_run_at = now() + interval '3 minutes' WHERE payload_version = 1");
    }

    if (discover)
    {
      await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET next_run_at = now() + interval '1 hour' WHERE payload_version = 1");
    }

    Reader reader = new(retry);
    Commands commands = new();
    Clock clock = new(commands);
    await using ServiceProvider serviceProvider = BuildWorker(connection, reader, commands);
    JobPump jobPump = new(serviceProvider.GetRequiredService<IServiceScopeFactory>(), serviceProvider.GetRequiredService<JobSignal>(),
      clock, [reader], NullLogger<JobPump>.Instance);
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task loopTask = jobPump.RunAsync(stopCancellationTokenSource.Token);
    try
    {
      if (retry) (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromSeconds(20));
      (TimeSpan delay, Action fire) = await clock.NextAsync();
      if (discover)
      {
        delay.ShouldBe(TimeSpan.FromMinutes(15));
        await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET next_run_at = now() WHERE payload_version = 1");
        (await Queue(writerPostgresDbContext).ClaimAsync(Guid.NewGuid(), default)).Lease.ShouldNotBeNull();
        await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET lease_until = now() - interval '1 second' WHERE status = 'leased'");
      }
      else
      {
        delay.ShouldBeGreaterThan(retry ? TimeSpan.Zero : TimeSpan.FromMinutes(2));
        delay.ShouldBeLessThanOrEqualTo(retry ? TimeSpan.FromSeconds(4) : TimeSpan.FromMinutes(3));
        await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.jobs SET next_run_at = now() WHERE payload_version = 1");
      }

      reader.Calls.ShouldBe(retry ? 1 : 0);
      fire();
      (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromSeconds(20));
      (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromMinutes(15));
      reader.Calls.ShouldBe(retry ? 2 : 1);
      (await CountAsync(writerPostgresDbContext, "succeeded")).ShouldBe(1);
      (await CountAsync(writerPostgresDbContext, "pending")).ShouldBe(1);
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      try { await loopTask; }
      catch (OperationCanceledException) when (stopCancellationTokenSource.IsCancellationRequested) { }
    }
  }

  public static async Task Cancel_racing_success_leaves_one_terminal_state()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1);
    await using PostgresDbContext firstPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    await using PostgresDbContext secondPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    JobStore jobStore = Queue(firstPostgresDbContext);
    JobLease jobLease = (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
    Task<bool> cancelTask = Queue(secondPostgresDbContext).CancelAsync(JobId.From(jobLease.Key), true, default);
    Task<bool> successTask = jobStore.CompleteAsync(jobLease, JobOutcome.Success, default);
    bool[] results = await Task.WhenAll(cancelTask, successTask);
    results[1].ShouldBeTrue();
    (await CountAsync(firstPostgresDbContext, results[0] ? "cancelled" : "succeeded")).ShouldBe(1);
    (await jobStore.CompleteAsync(jobLease, JobOutcome.Shutdown, default)).ShouldBeFalse();
  }

  public static async Task Shutdown_requeues_unless_cancel_requested()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await InsertAsync(connection, 1);
    await using PostgresDbContext postgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    JobStore jobStore = Queue(postgresDbContext);
    JobLease firstJobLease = (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
    (await jobStore.CompleteAsync(firstJobLease, JobOutcome.Shutdown, default)).ShouldBeTrue();
    JobLease secondJobLease = (await jobStore.ClaimAsync(Worker, default)).Lease.ShouldNotBeNull();
    secondJobLease.Token.ShouldNotBe(firstJobLease.Token);
    (await jobStore.CancelAsync(JobId.From(secondJobLease.Key), true, default)).ShouldBeTrue();
    (await jobStore.CompleteAsync(secondJobLease, JobOutcome.Shutdown, default)).ShouldBeTrue();
    (await postgresDbContext.Database.SqlQuery<int>($"""
      SELECT attempt AS "Value" FROM jobs.jobs WHERE status = 'cancelled' AND worker_id IS NULL
        AND claim_token IS NULL AND lease_until IS NULL AND NOT cancel_requested
      """).SingleAsync()).ShouldBe(0);
  }

  public static async Task Only_committed_enqueues_signal_the_worker()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    JobSignal jobSignal = new();
    Clock clock = new();
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connection).AddInterceptors(jobSignal).Options);
    JobStore jobStore = new(postgresDbContext, jobSignal, []);
    Task wakeTask = jobSignal.WaitAsync(TimeSpan.FromMinutes(15), clock, default);
    await using (Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await postgresDbContext.Database.BeginTransactionAsync())
    {
      await jobStore.EnqueueAsync(new Request("discard"), 1);
      await dbContextTransaction.RollbackAsync();
    }

    (await CountAsync(postgresDbContext, "pending")).ShouldBe(0);
    await using (Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await postgresDbContext.Database.BeginTransactionAsync())
    {
      await jobStore.EnqueueAsync(new Request("keep"), 1);
      wakeTask.IsCompleted.ShouldBeFalse();
      await dbContextTransaction.CommitAsync();
    }

    await wakeTask.WaitAsync(TimeSpan.FromSeconds(5));
    (await CountAsync(postgresDbContext, "pending")).ShouldBe(1);

    LostReply lostReply = new(connection, false);
    await using PostgresDbContext retryPostgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connection, PostgresRetryPolicy.Configure).AddInterceptors(lostReply, jobSignal).Options);
    JobStore retryJobStore = new(retryPostgresDbContext, jobSignal, []);
    Task verifiedWakeTask = jobSignal.WaitAsync(TimeSpan.FromMinutes(15), clock, default);
    await retryPostgresDbContext.RunDirectoryAsync("jobs", async _ =>
    {
      await retryJobStore.EnqueueAsync(new Request("lost reply"), 1);
      verifiedWakeTask.IsCompleted.ShouldBeFalse();
      return null;
    }, default);
    await verifiedWakeTask.WaitAsync(TimeSpan.FromSeconds(5));
    lostReply.Commits.ShouldBe(1);
    (await CountAsync(postgresDbContext, "pending")).ShouldBe(2);
  }
}
