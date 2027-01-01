#region Purpose
// Exercise recurring occurrences, missed runs and the schedule deadline after a lost claim.
#endregion

namespace JobStore_;

internal partial class Durable_jobs
{
  public static async Task Cron_resolves_local_dates_gaps_and_overlaps()
  {
    DateTimeOffset start = new(2026, 3, 8, 5, 0, 0, TimeSpan.Zero);
    JobCron.Next("30 2 * * *", "America/New_York", start).ShouldBe(new DateTimeOffset(2026, 3, 9, 6, 30, 0, TimeSpan.Zero));
    JobCron.Next("30 1 1 11 *", "America/New_York", start).ShouldBe(new DateTimeOffset(2026, 11, 1, 6, 30, 0, TimeSpan.Zero));
    JobCron.Next("*/15 5-7 * 3 1,7", "UTC", start).ShouldBe(start.AddMinutes(15));
    Should.Throw<FormatException>(() => JobCron.Next("0 0 0 * * *", "UTC", start));
    Should.Throw<FormatException>(() => JobCron.Next("*/0 * * * *", "UTC", start));
    await Task.CompletedTask;
  }

  public static async Task Downtime_coalesces_once_skips_late_and_preserves_conflicting_deadline()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext writerPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    var key = Guid.NewGuid();
    DateTimeOffset due = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
    await writerPostgresDbContext.Database.ExecuteSqlAsync($"""
      INSERT INTO jobs.schedules (id, type_name, payload_version, payload, cron, time_zone, missed_run, next_run_at)
      VALUES ({key}, 'future', 2, jsonb_build_object(), '0 0 1 1 *', 'UTC', DEFAULT, {(object)due}),
             ({Guid.NewGuid()}, 'future', 2, jsonb_build_object(), '0 0 1 1 *', 'UTC', 'skip', {(object)due})
      """);
    Reader reader = new(false);
    Clock clock = new();
    await using ServiceProvider serviceProvider = BuildWorker(connection, reader, new Commands());
    JobSignal jobSignal = serviceProvider.GetRequiredService<JobSignal>();
    PauseLogger pauseLogger = new();
    JobPump jobPump = new(serviceProvider.GetRequiredService<IServiceScopeFactory>(), jobSignal, clock, [reader], pauseLogger);
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task loopTask = jobPump.RunAsync(stopCancellationTokenSource.Token);
    try
    {
      (TimeSpan delay, Action fire) = await clock.NextAsync();
      delay.ShouldBeGreaterThan(TimeSpan.Zero);
      (await writerPostgresDbContext.Database.SqlQuery<string>($"SELECT idempotency_key AS \"Value\" FROM jobs.jobs").SingleAsync())
        .ShouldBe(FormattableString.Invariant($"{key:D}:{due:O}"));
      (await writerPostgresDbContext.Database.SqlQuery<int>($"""
        SELECT count(*)::int AS "Value" FROM jobs.schedules WHERE next_run_at > {(object)due} AND NOT paused
        """).SingleAsync()).ShouldBe(2);
      await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.schedules SET next_run_at = {(object)due} WHERE id = {key}");
      await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.schedules SET paused = true WHERE id <> {key}");
      fire();
      (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromMinutes(15));
      (await CountAsync(writerPostgresDbContext, "pending")).ShouldBe(1);
      (await writerPostgresDbContext.Database.SqlQuery<DateTimeOffset>($"""
        SELECT next_run_at AS "Value" FROM jobs.schedules WHERE id = {key} AND paused
        """).SingleAsync()).ShouldBe(due);
      pauseLogger.Entries.Single().Message.ShouldContain($"Occurrence key {key:D}:{due:O} already exists.");
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      try { await loopTask; }
      catch (OperationCanceledException) when (stopCancellationTokenSource.IsCancellationRequested) { }
    }
  }

  private sealed class PauseLogger : ILogger<JobPump>
  {
    public List<(LogLevel Level, string Message)> Entries { get; } = [];
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
      Entries.Add((logLevel, formatter(state, exception)));
  }

  public static async Task Invalid_cron_pauses_without_advancing_and_logs_once()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext writerPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    var key = Guid.NewGuid();
    DateTimeOffset due = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
    await writerPostgresDbContext.Database.ExecuteSqlAsync($"""
      INSERT INTO jobs.schedules (id, type_name, payload_version, payload, cron, time_zone, next_run_at)
      VALUES ({key}, 'future', 2, jsonb_build_object(), 'bad cron', 'UTC', {(object)due})
      """);
    Reader reader = new(false);
    Clock clock = new();
    PauseLogger pauseLogger = new();
    await using ServiceProvider serviceProvider = BuildWorker(connection, reader, new Commands());
    JobPump jobPump = new(serviceProvider.GetRequiredService<IServiceScopeFactory>(), serviceProvider.GetRequiredService<JobSignal>(),
      clock, [reader], pauseLogger);
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task loopTask = jobPump.RunAsync(stopCancellationTokenSource.Token);
    try
    {
      (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromMinutes(15));
      (await writerPostgresDbContext.Database.SqlQuery<DateTimeOffset>($"""
        SELECT next_run_at AS "Value" FROM jobs.schedules WHERE id = {key} AND paused
        """).SingleAsync()).ShouldBe(due);
      (await CountAsync(writerPostgresDbContext, "pending")).ShouldBe(0);
      (LogLevel logLevel, string message) = pauseLogger.Entries.Single();
      logLevel.ShouldBe(LogLevel.Error);
      message.ShouldContain(key.ToString());
      message.ShouldContain("Expected five cron fields.");
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      try { await loopTask; }
      catch (OperationCanceledException) when (stopCancellationTokenSource.IsCancellationRequested) { }
    }
  }

  public static Task Startup_delays_until_unpaused_schedule() => ScheduleAsync(false);
  public static Task Empty_claim_preserves_skip_occurrence() => ScheduleAsync(true);

  private static async Task ScheduleAsync(bool cancel)
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext writerPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    if (cancel) await InsertAsync(connection, 1);
    Reader reader = new(false);
    await writerPostgresDbContext.Database.ExecuteSqlAsync($"""
      INSERT INTO jobs.schedules (id, type_name, payload_version, payload, cron, time_zone, missed_run, paused, next_run_at)
      VALUES ({Guid.NewGuid()}, {reader.TypeName}, 1, jsonb_build_object(), '0 * * * *', 'UTC', 'skip', true, now()),
             ({Guid.NewGuid()}, {reader.TypeName}, 1, jsonb_build_object(), '0 * * * *', 'UTC', 'skip', false, now() + interval '1 minute')
      """);
    Commands commands = new();
    if (cancel)
    {
      commands.BeforeClaim = async () =>
      {
        (await writerPostgresDbContext.Database.ExecuteSqlAsync($"""
          UPDATE jobs.jobs SET status = 'cancelled', finished_at = now() WHERE status = 'pending'
          """)).ShouldBe(1);
      };
    }

    Clock clock = new(commands);
    await using ServiceProvider serviceProvider = BuildWorker(connection, reader, commands);
    JobPump jobPump = new(serviceProvider.GetRequiredService<IServiceScopeFactory>(), serviceProvider.GetRequiredService<JobSignal>(),
      clock, [reader], NullLogger<JobPump>.Instance);
    using CancellationTokenSource stopCancellationTokenSource = new();
    Task loopTask = jobPump.RunAsync(stopCancellationTokenSource.Token);
    try
    {
      (TimeSpan delay, Action fire) = await clock.NextAsync();
      delay.ShouldBeGreaterThan(TimeSpan.FromSeconds(50));
      delay.ShouldBeLessThanOrEqualTo(TimeSpan.FromMinutes(1));
      (await CountAsync(writerPostgresDbContext, "cancelled")).ShouldBe(cancel ? 1 : 0);
      (await CountAsync(writerPostgresDbContext, "pending")).ShouldBe(0);
      await writerPostgresDbContext.Database.ExecuteSqlAsync($"UPDATE jobs.schedules SET next_run_at = now() WHERE NOT paused");
      fire();
      (await clock.NextAsync()).Delay.ShouldBe(TimeSpan.FromSeconds(20));
      await clock.NextAsync();
      reader.Calls.ShouldBe(1);
      (await CountAsync(writerPostgresDbContext, "succeeded")).ShouldBe(1);
    }
    finally
    {
      await stopCancellationTokenSource.CancelAsync();
      try { await loopTask; }
      catch (OperationCanceledException) when (stopCancellationTokenSource.IsCancellationRequested) { }
    }
  }
}
