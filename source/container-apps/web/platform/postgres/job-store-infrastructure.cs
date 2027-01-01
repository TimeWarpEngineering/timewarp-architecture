#region Purpose
// Persist jobs in the caller's transaction and fence every lease transition by its claim token.
#endregion

#region Design
// Pair arrays are zipped by unnest. Both discovery and claim use the same registered readers.
// PostgresSave verifies ambiguous commits. Even a verified commit needs a fresh ownership read.
// Skip allows the occurrence minute for timer and database latency. Once advances from now,
// so even years of downtime produce one job. Pause invalid or conflicting rows without moving
// the deadline so operators can repair them and other schedules and jobs can still run.
// A terminal reclaim changed the queue, unlike an empty SKIP LOCKED result.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed record JobLease(Guid Key, Guid Worker, Guid Token, string TypeName, int Version, string Payload);

public enum JobOutcome { Success, Failure, Shutdown }

public sealed class JobStore(PostgresDbContext? postgresDbContext, JobSignal jobSignal, IEnumerable<IJobReader> readers) : IJobStore, IJobAdministration
{
  private readonly IJobReader[] Readers = [.. readers];
  private PostgresDbContext RequiredPostgresDbContext => postgresDbContext ?? throw new InvalidOperationException("Jobs require Postgres.");

  public async Task<bool> EnqueueAsync<TRequest>(TRequest request, int version, string? idempotencyKey = null,
    string? singletonKey = null, CancellationToken cancellationToken = default) where TRequest : IJobRequest
  {
    ArgumentNullException.ThrowIfNull(request);
    if (string.IsNullOrWhiteSpace(RequiredPostgresDbContext.Database.GetConnectionString()) ||
        RequiredPostgresDbContext.Database.CurrentTransaction is not { } dbContextTransaction)
    {
      throw new InvalidOperationException("Enqueue requires an open Postgres transaction.");
    }

    int inserted = await RequiredPostgresDbContext.Database.ExecuteSqlAsync($"""
      INSERT INTO jobs.jobs (id, type_name, payload_version, payload, idempotency_key, singleton_key,
                             status, attempt, next_run_at, cancel_requested)
      VALUES ({Guid.NewGuid()}, {request.GetType().FullName}, {version}, {JsonSerializer.Serialize(request, request.GetType())}::jsonb,
              {idempotencyKey}, {singletonKey}, 'pending', 0, now(), false)
      ON CONFLICT DO NOTHING
      """, cancellationToken).ConfigureAwait(false);
    if (inserted > 0) RequiredPostgresDbContext.PendingJobWake = (dbContextTransaction.TransactionId, jobSignal);
    return inserted > 0;
  }

  internal sealed record Deadlines(TimeSpan? Job, TimeSpan? Schedule)
  {
    internal TimeSpan? Earliest => Job is null || Schedule < Job ? Schedule : Job;
  }

  internal async Task<Deadlines> ReadDeadlinesAsync(bool futureOnly, CancellationToken cancellationToken)
  {
    return await RequiredPostgresDbContext.Database.SqlQuery<Deadlines>($"""
      SELECT least(min(next_run_at) FILTER (WHERE status = 'pending' AND (NOT {futureOnly} OR next_run_at > now())),
                   min(lease_until) FILTER (WHERE status = 'leased' AND (NOT {futureOnly} OR lease_until > now()))) - now() AS "Job",
             (SELECT min(next_run_at) FROM jobs.schedules WHERE NOT paused) - now() AS "Schedule"
      FROM jobs.jobs
      WHERE status IN ('pending','leased') AND (type_name, payload_version) IN
        (SELECT * FROM unnest({Names}, {Versions}))
      """).SingleAsync(cancellationToken).ConfigureAwait(false);
  }

  private sealed record Occurrence(Guid Key, string Cron, string Zone, DateTimeOffset Due, DateTimeOffset Current, bool Enqueue);

  internal sealed record SchedulePause(Guid Key, string Reason);

  internal async Task<SchedulePause?> AdvanceScheduleAsync(CancellationToken cancellationToken)
  {
    SchedulePause? schedulePause = null;
    await PostgresSave.ExecuteAsync(RequiredPostgresDbContext, async () =>
    {
      schedulePause = null;
      Occurrence? occurrence = (await RequiredPostgresDbContext.Database.SqlQuery<Occurrence>($"""
        SELECT id AS "Key", cron AS "Cron", time_zone AS "Zone", next_run_at AS "Due", now() AS "Current",
               missed_run = 'once' OR now() < next_run_at + interval '1 minute' AS "Enqueue"
        FROM jobs.schedules WHERE NOT paused AND next_run_at <= now()
        ORDER BY next_run_at, id LIMIT 1 FOR UPDATE
        """).ToListAsync(cancellationToken).ConfigureAwait(false)).SingleOrDefault();
      if (occurrence is null) return;

      DateTimeOffset next;
      try
      {
        next = JobCron.Next(occurrence.Cron, occurrence.Zone, occurrence.Current);
      }
      catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException
        or TimeZoneNotFoundException or InvalidTimeZoneException)
      {
        await PauseAsync(occurrence, cancellationToken).ConfigureAwait(false);
        schedulePause = new(occurrence.Key, exception.Message);
        return;
      }

      if (occurrence.Enqueue)
      {
        string key = FormattableString.Invariant($"{occurrence.Key:D}:{occurrence.Due:O}");
        int inserted = await RequiredPostgresDbContext.Database.ExecuteSqlAsync($"""
          INSERT INTO jobs.jobs (id, type_name, payload_version, payload, idempotency_key,
                                 status, attempt, next_run_at, cancel_requested)
          SELECT {Guid.NewGuid()}, type_name, payload_version, payload, {key}, 'pending', 0, now(), false
          FROM jobs.schedules WHERE id = {occurrence.Key}
          ON CONFLICT DO NOTHING
          """, cancellationToken).ConfigureAwait(false);
        if (inserted == 0)
        {
          await PauseAsync(occurrence, cancellationToken).ConfigureAwait(false);
          schedulePause = new(occurrence.Key, $"Occurrence key {key} already exists.");
          return;
        }
      }

      await RequiredPostgresDbContext.Database.ExecuteSqlAsync($"""
        UPDATE jobs.schedules SET next_run_at = {(object)next} WHERE id = {occurrence.Key}
        """, cancellationToken).ConfigureAwait(false);
    }, cancellationToken).ConfigureAwait(false);
    return schedulePause;
  }

  private Task<int> PauseAsync(Occurrence occurrence, CancellationToken cancellationToken) =>
    RequiredPostgresDbContext.Database.ExecuteSqlAsync(
      $"UPDATE jobs.schedules SET paused = true WHERE id = {occurrence.Key}", cancellationToken);

  private string[] Names => Readers.Select(jobReader => jobReader.TypeName).ToArray();
  private int[] Versions => Readers.Select(jobReader => jobReader.Version).ToArray();

  private sealed record Transition(string Status, bool Reclaimed);

  public async Task<(JobLease? Lease, bool Changed)> ClaimAsync(Guid worker, CancellationToken cancellationToken)
  {
    var token = Guid.NewGuid();
    Transition? transition = null;
    await PostgresSave.ExecuteAsync(RequiredPostgresDbContext, async () =>
    {
      transition = (await RequiredPostgresDbContext.Database.SqlQuery<Transition>($"""
        WITH candidate AS (
          SELECT id, status = 'leased' AS reclaim, cancel_requested,
                 attempt + CASE WHEN status = 'leased' AND NOT cancel_requested THEN 1 ELSE 0 END AS tries
          FROM jobs.jobs
          WHERE ((status = 'pending' AND next_run_at <= now()) OR (status = 'leased' AND lease_until <= now()))
            AND (type_name, payload_version) IN (SELECT * FROM unnest({Names}, {Versions}))
          ORDER BY next_run_at, id FOR UPDATE SKIP LOCKED LIMIT 1
        ), decision AS (
          SELECT *, CASE WHEN cancel_requested THEN 'cancelled' WHEN tries >= 8 THEN 'dead' ELSE 'leased' END AS target
          FROM candidate
        )
        UPDATE jobs.jobs j SET status = d.target, attempt = d.tries, cancel_requested = false,
          worker_id = CASE WHEN target = 'leased' THEN {worker} END,
          claim_token = CASE WHEN target = 'leased' THEN {token} END,
          lease_until = CASE WHEN target = 'leased' THEN now() + interval '60 seconds' END,
          finished_at = CASE WHEN target <> 'leased' THEN now() END
        FROM decision d WHERE j.id = d.id RETURNING j.status AS "Status", d.reclaim AS "Reclaimed"
        """).ToListAsync(cancellationToken).ConfigureAwait(false)).SingleOrDefault();
    }, cancellationToken).ConfigureAwait(false);

    if (transition is null) return (null, false);
    if (transition.Reclaimed) JobMetrics.ExpiredCounter.Add(1);
    if (transition.Status == "dead") JobMetrics.DeadCounter.Add(1);
    if (transition.Status != "leased") return (null, true);
    JobMetrics.ClaimedCounter.Add(1);
    JobLease? jobLease = await RequiredPostgresDbContext.Database.SqlQuery<JobLease>($"""
      SELECT id AS "Key", worker_id AS "Worker", claim_token AS "Token",
             type_name AS "TypeName", payload_version AS "Version", payload::text AS "Payload"
      FROM jobs.jobs WHERE claim_token = {token} AND worker_id = {worker} AND status = 'leased' AND lease_until > now()
      """).SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    return (jobLease, jobLease is not null);
  }

  public async Task<bool> CancelAsync(JobId jobId, bool leased, CancellationToken cancellationToken)
  {
    FormattableString updateFormattableString = leased
      ? (FormattableString)$"UPDATE jobs.jobs SET cancel_requested = true WHERE id = {jobId.Value} AND status = 'leased'"
      : $"""
        UPDATE jobs.jobs SET status = 'cancelled', finished_at = now(), cancel_requested = false,
          worker_id = NULL, claim_token = NULL, lease_until = NULL WHERE id = {jobId.Value} AND status = 'pending'
        """;
    return await TransitionAsync(updateFormattableString, cancellationToken).ConfigureAwait(false);
  }

  public async Task<ListJobs.Response> ListAsync(string status, int offset, CancellationToken cancellationToken)
  {
    List<ListJobs.JobRow> rows = await RequiredPostgresDbContext.Database.SqlQuery<ListJobs.JobRow>($"""
      SELECT id AS "Key", type_name AS "TypeName", status AS "Status", attempt AS "Attempt",
             next_run_at AS "NextRunAt", finished_at AS "FinishedAt", cancel_requested AS "CancelRequested"
      FROM jobs.jobs WHERE status = {status}
      ORDER BY CASE WHEN status IN ('pending', 'leased') THEN next_run_at END,
               CASE WHEN status IN ('succeeded', 'cancelled', 'dead') THEN finished_at END DESC NULLS LAST,
               id LIMIT {ListJobs.PageSize + 1} OFFSET {offset}
      """).ToListAsync(cancellationToken).ConfigureAwait(false);
    ListJobs.ScheduleRow[] schedules = await RequiredPostgresDbContext.Database.SqlQuery<ListJobs.ScheduleRow>($"""
      SELECT id AS "Key", type_name AS "TypeName", cron AS "Cron", time_zone AS "TimeZone",
             next_run_at AS "NextRunAt", paused AS "Paused"
      FROM jobs.schedules ORDER BY next_run_at, id
      """).ToArrayAsync(cancellationToken).ConfigureAwait(false);
    return new ListJobs.Response
    {
      Jobs = [.. rows.Take(ListJobs.PageSize)],
      HasMore = rows.Count > ListJobs.PageSize,
      Schedules = schedules
    };
  }

  public Task<bool> ApplyAsync(Guid key, ManageJob.JobOperation jobOperation, CancellationToken cancellationToken) =>
    jobOperation switch
    {
      ManageJob.JobOperation.CancelPending => CancelAsync(JobId.From(key), false, cancellationToken),
      ManageJob.JobOperation.CancelLeased => CancelAsync(JobId.From(key), true, cancellationToken),
      ManageJob.JobOperation.Retry => RetryAsync(key, cancellationToken),
      ManageJob.JobOperation.Pause or ManageJob.JobOperation.Resume => TransitionAsync($"""
        UPDATE jobs.schedules SET paused = {jobOperation == ManageJob.JobOperation.Pause}
        WHERE id = {key} AND paused = {jobOperation == ManageJob.JobOperation.Resume}
        """, cancellationToken),
      _ => throw new ArgumentOutOfRangeException(nameof(jobOperation))
    };

  private async Task<bool> RetryAsync(Guid key, CancellationToken cancellationToken)
  {
    try
    {
      return await TransitionAsync($"""
        UPDATE jobs.jobs SET status = 'pending', attempt = 0, next_run_at = now(), finished_at = NULL, cancel_requested = false
        WHERE id = {key} AND status = 'dead'
        """, cancellationToken).ConfigureAwait(false);
    }
    catch (Npgsql.PostgresException postgresException) when (
      postgresException.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation && postgresException.ConstraintName == "IX_jobs_singleton_key")
    {
      return false;
    }
  }

  private async Task<bool> TransitionAsync(FormattableString updateFormattableString, CancellationToken cancellationToken)
  {
    int changed = await RequiredPostgresDbContext.Database.ExecuteSqlAsync(updateFormattableString, cancellationToken).ConfigureAwait(false);
    if (changed > 0)
    {
      if (RequiredPostgresDbContext.Database.CurrentTransaction is { } dbContextTransaction) RequiredPostgresDbContext.PendingJobWake = (dbContextTransaction.TransactionId, jobSignal);
      else jobSignal.Wake();
    }

    return changed > 0;
  }

  public async Task<bool> CompleteAsync(JobLease jobLease, JobOutcome jobOutcome, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(jobLease);
    bool failed = jobOutcome == JobOutcome.Failure;
    string? status = (await RequiredPostgresDbContext.Database.SqlQuery<string>($"""
      UPDATE jobs.jobs SET
        status = CASE WHEN cancel_requested THEN 'cancelled' WHEN {jobOutcome == JobOutcome.Success} THEN 'succeeded'
                      WHEN {failed} AND attempt + 1 >= 8 THEN 'dead' ELSE 'pending' END,
        finished_at = CASE WHEN cancel_requested OR {jobOutcome == JobOutcome.Success} OR ({failed} AND attempt + 1 >= 8) THEN now() END,
        attempt = attempt + CASE WHEN {failed} AND NOT cancel_requested THEN 1 ELSE 0 END,
        next_run_at = CASE WHEN {failed} AND NOT cancel_requested AND attempt + 1 < 8
          THEN now() + random() * least(900, 2 * power(2, attempt + 1)) * interval '1 second' ELSE now() END,
        worker_id = NULL, claim_token = NULL, lease_until = NULL, cancel_requested = false
      WHERE id = {jobLease.Key} AND worker_id = {jobLease.Worker} AND claim_token = {jobLease.Token} AND status = 'leased'
      RETURNING status AS "Value"
      """).ToListAsync(cancellationToken).ConfigureAwait(false)).SingleOrDefault();
    if (status == "succeeded") JobMetrics.SucceededCounter.Add(1);
    if (status == "dead") JobMetrics.DeadCounter.Add(1);
    return status is not null;
  }

  public async Task<bool?> HeartbeatAsync(JobLease jobLease, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(jobLease);
    await using Npgsql.NpgsqlConnection npgsqlConnection = new(RequiredPostgresDbContext.Database.GetConnectionString());
    await npgsqlConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using Npgsql.NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
    npgsqlCommand.CommandTimeout = 5;
    npgsqlCommand.CommandText = """
      UPDATE jobs.jobs SET lease_until = now() + interval '60 seconds'
      WHERE id = $1 AND worker_id = $2 AND claim_token = $3 AND status = 'leased' AND lease_until > now()
      RETURNING cancel_requested
      """;
    npgsqlCommand.Parameters.AddWithValue(jobLease.Key);
    npgsqlCommand.Parameters.AddWithValue(jobLease.Worker);
    npgsqlCommand.Parameters.AddWithValue(jobLease.Token);
    return (bool?)await npgsqlCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
  }

  public Task PruneAsync(CancellationToken cancellationToken) =>
    RequiredPostgresDbContext.Database.ExecuteSqlAsync($"""
      DELETE FROM jobs.jobs WHERE id IN (
        SELECT id FROM jobs.jobs WHERE (status IN ('succeeded','cancelled') AND finished_at < now() - interval '14 days')
          OR (status = 'dead' AND finished_at < now() - interval '30 days') LIMIT 100 FOR UPDATE SKIP LOCKED)
      """, cancellationToken);
}
