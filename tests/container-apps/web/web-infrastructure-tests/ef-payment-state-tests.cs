#region Purpose
// EF payment state against ephemeral Postgres: consume-once MPP references and the durable credit ledger (credits once per receipt, debits once per operation id), including concurrent callers on separate contexts.
#endregion

#region Design
// Task 608. Each test gets its own migrated database, so the committed AddPaymentState migration
// and the SQL text in EfPaymentReferenceStore and EfCreditLedger are exercised together. The
// concurrency cases give every caller its own PostgresDbContext (its own connection), the way two
// requests on two replicas would, and start them together behind one gate so they race on the
// database rather than on the test. An interactive host without Docker or a connection string
// soft-skips; CI fails instead (PostgresTestAvailability.IsCiEnvironment).
// Task 611 retry case: DroppedReplyInterceptor lets the consume statement run and commit, reads
// its answer, then throws a transient NpgsqlException (an IOException inner, which Npgsql marks
// transient) as if the connection dropped before the reply arrived. PostgresRetryPolicy replays the
// same statement with the same ConsumeId, so the test sees the real retry path, not a seam.
// CreateMigrated: CREATE DATABASE takes an identifier, which cannot be a parameter; the name is minted here from a Guid.
#endregion

namespace PaymentState_.Ef;

file static class EfPaymentStateDatabase
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_payment_state_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  public static bool IsAvailable
  {
    get
    {
      PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
      if (postgresTestAvailability.AdminConnectionString is not null)
      {
        return true;
      }

      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "EF payment state tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PaymentState_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static string CreateMigrated()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    string admin = postgresTestAvailability.AdminConnectionString
      ?? throw new InvalidOperationException(postgresTestAvailability.SkipReason ?? "Postgres is not available.");
    string databaseName = "ef_payment_" + Guid.NewGuid().ToString("N");
    string createDatabase = "CREATE DATABASE \"" + databaseName + "\"";
    using (PostgresDbContext adminPostgresDbContext = Context(admin))
    {
      adminPostgresDbContext.Database.ExecuteSqlRaw(createDatabase);
    }

    string connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = databaseName, Pooling = false }.ConnectionString;
    using PostgresDbContext postgresDbContext = Context(connectionString);
    postgresDbContext.Database.Migrate();
    return connectionString;
  }

  public static PostgresDbContext Context(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options);

  public static PostgresDbContext Context(
    string connectionString,
    Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor interceptor) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .AddInterceptors(interceptor)
      .Options);

  public static async Task<T[]> RaceAsync<T>(int count, Func<int, Task<T>> callAsync)
  {
    TaskCompletionSource startTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Task<T>[] tasks = [.. Enumerable.Range(0, count).Select(index => Task.Run(async () =>
    {
      await startTaskCompletionSource.Task.ConfigureAwait(false);
      return await callAsync(index).ConfigureAwait(false);
    }))];
    startTaskCompletionSource.SetResult();
    return await Task.WhenAll(tasks).ConfigureAwait(false);
  }
}

file sealed class DroppedReplyInterceptor : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
{
  public int Executions { get; private set; }

  public bool? FirstAttemptAnswer { get; private set; }

  public override async ValueTask<System.Data.Common.DbDataReader> ReaderExecutedAsync(
    System.Data.Common.DbCommand command,
    Microsoft.EntityFrameworkCore.Diagnostics.CommandExecutedEventData eventData,
    System.Data.Common.DbDataReader result,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(command);
    ArgumentNullException.ThrowIfNull(result);
    if (!command.CommandText.Contains("INSERT INTO payments.consumed_payment_references", StringComparison.Ordinal))
    {
      return result;
    }

    Executions++;
    if (Executions > 1)
    {
      return result;
    }

    (await result.ReadAsync(cancellationToken).ConfigureAwait(false)).ShouldBeTrue();
    FirstAttemptAnswer = result.GetBoolean(0);
    await result.DisposeAsync().ConfigureAwait(false);
    throw new NpgsqlException("Simulated connection drop after the consume insert committed.", new System.IO.IOException("Simulated drop."));
  }
}

internal class PaymentReferenceStore_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PaymentReferenceStore_Given_>();

  public static async Task First_spend_succeeds_and_replay_is_refused()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    const string reference = "evm:84532:0xabc123";
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      EfPaymentReferenceStore efPaymentReferenceStore = new(postgresDbContext, System.TimeProvider.System);
      (await efPaymentReferenceStore.IsConsumedAsync(reference)).ShouldBeFalse();
      (await efPaymentReferenceStore.TryConsumeAsync(reference)).ShouldBeTrue();
      (await efPaymentReferenceStore.IsConsumedAsync(reference)).ShouldBeTrue();
      (await efPaymentReferenceStore.TryConsumeAsync(reference)).ShouldBeFalse();
      (await efPaymentReferenceStore.TryConsumeAsync("lightning:ffee")).ShouldBeTrue();
    }

    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      (await new EfPaymentReferenceStore(postgresDbContext, System.TimeProvider.System).TryConsumeAsync(reference)).ShouldBeFalse();
      ConsumedPaymentReference[] rows = await postgresDbContext.ConsumedPaymentReferencesDbSet
        .AsNoTracking()
        .OrderBy(consumedPaymentReference => consumedPaymentReference.Reference)
        .ToArrayAsync();
      rows.Select(consumedPaymentReference => consumedPaymentReference.Method).ShouldBe(["evm", "lightning"]);
      rows.ShouldAllBe(consumedPaymentReference => consumedPaymentReference.ConsumedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
    }
  }

  public static async Task Concurrent_spends_of_one_reference_have_exactly_one_winner()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    bool[] results = await EfPaymentStateDatabase.RaceAsync(8, async _ =>
    {
      await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
      return await new EfPaymentReferenceStore(postgresDbContext, System.TimeProvider.System).TryConsumeAsync("lightning:0123abcd");
    });

    results.Count(static won => won).ShouldBe(1);
  }

  public static async Task Retried_insert_that_finds_its_own_row_is_this_calls_spend_and_a_foreign_call_is_refused()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    const string reference = "lightning:0611retry";
    DroppedReplyInterceptor droppedReplyInterceptor = new();
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString, droppedReplyInterceptor))
    {
      (await new EfPaymentReferenceStore(postgresDbContext, System.TimeProvider.System).TryConsumeAsync(reference)).ShouldBeTrue();
    }

    droppedReplyInterceptor.Executions.ShouldBe(2);
    droppedReplyInterceptor.FirstAttemptAnswer.ShouldBe(true);

    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      (await new EfPaymentReferenceStore(postgresDbContext, System.TimeProvider.System).TryConsumeAsync(reference)).ShouldBeFalse();
      ConsumedPaymentReference consumedPaymentReference = await postgresDbContext.ConsumedPaymentReferencesDbSet
        .AsNoTracking()
        .SingleAsync();
      consumedPaymentReference.Reference.ShouldBe(reference);
      consumedPaymentReference.ConsumeId.ShouldNotBeNull();
      consumedPaymentReference.ConsumeId.Value.IsEmpty.ShouldBeFalse();
    }
  }

  public static async Task Row_written_before_the_consume_id_column_is_never_this_calls_spend()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    const string reference = "evm:84532:0xlegacy";
    await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    await postgresDbContext.Database.ExecuteSqlRawAsync(
      """
      INSERT INTO payments.consumed_payment_references ("Reference", "Method", "ConsumedAt")
      VALUES ({0}, 'evm', now())
      """,
      reference);
    (await new EfPaymentReferenceStore(postgresDbContext, System.TimeProvider.System).TryConsumeAsync(reference)).ShouldBeFalse();
  }
}

internal class CreditLedger_Given_
{
  private static readonly PrincipalId AgentPrincipalId = PrincipalId.From(Guid.Parse("0192f0a0-0000-7000-8000-000000000608"));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CreditLedger_Given_>();

  public static async Task Credits_are_idempotent_by_receipt_and_survive_a_new_context()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
      (await efCreditLedger.GetBalanceAsync(AgentPrincipalId)).ShouldBe(0m);
      (await efCreditLedger.CreditAsync(AgentPrincipalId, 1.25m, "receipt-1")).ShouldBe(1.25m);
      (await efCreditLedger.CreditAsync(AgentPrincipalId, 1.25m, "receipt-1")).ShouldBe(1.25m);
      (await efCreditLedger.CreditAsync(AgentPrincipalId, 0.75m, "receipt-2")).ShouldBe(2.00m);
      (await efCreditLedger.DebitAsync(AgentPrincipalId, 0.5m, "op-1")).ShouldBe(1.50m);
    }

    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
      (await efCreditLedger.GetBalanceAsync(AgentPrincipalId)).ShouldBe(1.50m);
      (await efCreditLedger.CreditAsync(AgentPrincipalId, 9m, "receipt-2")).ShouldBe(1.50m);
      (await postgresDbContext.CreditReceiptsDbSet.CountAsync()).ShouldBe(2);
    }
  }

  public static async Task Debit_beyond_the_balance_throws_and_leaves_it_untouched()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
    InsufficientCreditException neverCreditedInsufficientCreditException =
      await Should.ThrowAsync<InsufficientCreditException>(() => efCreditLedger.DebitAsync(AgentPrincipalId, 0.01m));
    neverCreditedInsufficientCreditException.Available.ShouldBe(0m);

    await efCreditLedger.CreditAsync(AgentPrincipalId, 0.10m, "receipt-small");
    InsufficientCreditException insufficientCreditException =
      await Should.ThrowAsync<InsufficientCreditException>(() => efCreditLedger.DebitAsync(AgentPrincipalId, 0.11m));
    insufficientCreditException.Requested.ShouldBe(0.11m);
    insufficientCreditException.Available.ShouldBe(0.10m);
    (await efCreditLedger.GetBalanceAsync(AgentPrincipalId)).ShouldBe(0.10m);
  }

  public static async Task Concurrent_debits_never_take_the_balance_below_zero()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      await new EfCreditLedger(postgresDbContext, System.TimeProvider.System).CreditAsync(AgentPrincipalId, 0.05m, "receipt-pack");
    }

    bool[] results = await EfPaymentStateDatabase.RaceAsync(12, async index =>
    {
      await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
      try
      {
        await new EfCreditLedger(postgresDbContext, System.TimeProvider.System).DebitAsync(AgentPrincipalId, 0.01m, "op-" + index);
        return true;
      }
      catch (InsufficientCreditException)
      {
        return false;
      }
    });

    results.Count(static debited => debited).ShouldBe(5);
    await using PostgresDbContext readPostgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    (await new EfCreditLedger(readPostgresDbContext, System.TimeProvider.System).GetBalanceAsync(AgentPrincipalId)).ShouldBe(0m);
  }

  public static async Task Replayed_debit_with_one_operation_id_debits_once_on_a_new_context()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
      await efCreditLedger.CreditAsync(AgentPrincipalId, 0.50m, "receipt-replay");
      (await efCreditLedger.DebitAsync(AgentPrincipalId, 0.30m, "metered:receipt-replay")).ShouldBe(0.20m);
    }

    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
      (await efCreditLedger.DebitAsync(AgentPrincipalId, 0.30m, "metered:receipt-replay")).ShouldBe(0.20m);
      (await efCreditLedger.DebitAsync(AgentPrincipalId, 0.10m, "metered:receipt-replay")).ShouldBe(0.20m);
      (await efCreditLedger.GetBalanceAsync(AgentPrincipalId)).ShouldBe(0.20m);
      CreditDebit creditDebit = await postgresDbContext.CreditDebitsDbSet.AsNoTracking().SingleAsync();
      creditDebit.OperationId.ShouldBe("metered:receipt-replay");
      creditDebit.PrincipalId.ShouldBe(AgentPrincipalId);
      creditDebit.Amount.ShouldBe(0.30m);
    }
  }

  public static async Task Insufficient_debit_does_not_use_up_its_operation_id()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
    await efCreditLedger.CreditAsync(AgentPrincipalId, 0.10m, "receipt-short");
    await Should.ThrowAsync<InsufficientCreditException>(() => efCreditLedger.DebitAsync(AgentPrincipalId, 0.50m, "op-later"));
    (await postgresDbContext.CreditDebitsDbSet.CountAsync()).ShouldBe(0);

    await efCreditLedger.CreditAsync(AgentPrincipalId, 1.00m, "receipt-topup");
    (await efCreditLedger.DebitAsync(AgentPrincipalId, 0.50m, "op-later")).ShouldBe(0.60m);
  }

  public static async Task Concurrent_debits_with_one_operation_id_debit_once()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await using (PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString))
    {
      await new EfCreditLedger(postgresDbContext, System.TimeProvider.System).CreditAsync(AgentPrincipalId, 1.00m, "receipt-race");
    }

    decimal[] balances = await EfPaymentStateDatabase.RaceAsync(8, async _ =>
    {
      await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
      return await new EfCreditLedger(postgresDbContext, System.TimeProvider.System).DebitAsync(AgentPrincipalId, 0.25m, "op-raced");
    });

    balances.ShouldAllBe(static balance => balance == 0.75m);
    await using PostgresDbContext readPostgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    (await new EfCreditLedger(readPostgresDbContext, System.TimeProvider.System).GetBalanceAsync(AgentPrincipalId)).ShouldBe(0.75m);
    (await readPostgresDbContext.CreditDebitsDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task Concurrent_credits_with_one_receipt_credit_once()
  {
    if (!EfPaymentStateDatabase.IsAvailable)
    {
      return;
    }

    string connectionString = EfPaymentStateDatabase.CreateMigrated();
    await EfPaymentStateDatabase.RaceAsync(8, async _ =>
    {
      await using PostgresDbContext postgresDbContext = EfPaymentStateDatabase.Context(connectionString);
      return await new EfCreditLedger(postgresDbContext, System.TimeProvider.System).CreditAsync(AgentPrincipalId, 2m, "receipt-retried");
    });

    await using PostgresDbContext readPostgresDbContext = EfPaymentStateDatabase.Context(connectionString);
    (await new EfCreditLedger(readPostgresDbContext, System.TimeProvider.System).GetBalanceAsync(AgentPrincipalId)).ShouldBe(2m);
  }
}
