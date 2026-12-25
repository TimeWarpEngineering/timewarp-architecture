#region Purpose
// EF fixture for the shared IPrincipalStore contract over ephemeral Postgres.
#endregion

#region Design
// CreateStore mints an independent database so multi-store cases stay isolated.
// CI fails closed when neither Docker nor a connection string is available; an interactive
// host soft-skips through ShouldSkip. Jaribu discovers static methods only, so each concrete
// class re-surfaces an instance case as a static that runs a fresh instance.
#endregion

namespace PrincipalStoreContract_.Ef;

internal sealed class EfPrincipalStoreFactory : IPrincipalStoreFactory
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_identity_store_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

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
          "EfPrincipalStore contract tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PrincipalStoreContract_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public IPrincipalStore CreateStore() => new EfPrincipalStore(CreateContext());

  public static PostgresDbContext CreateContext()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      throw new InvalidOperationException(
        postgresTestAvailability.SkipReason ?? "Postgres is not available for EfPrincipalStore contract tests.");
    }

    string databaseName = "ef_principal_" + Guid.NewGuid().ToString("N");
    CreateDatabase(postgresTestAvailability.AdminConnectionString, databaseName);
    string connectionString = new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;

    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    PostgresDbContext postgresDbContext = new(dbContextOptions);
    postgresDbContext.Database.Migrate();
    return postgresDbContext;
  }

  private static void CreateDatabase(string adminConnectionString, string databaseName)
  {
    if (databaseName.Length != 45
        || !databaseName.StartsWith("ef_principal_", StringComparison.Ordinal)
        || !databaseName.AsSpan(13).ToString().All(static c => char.IsAsciiHexDigitLower(c)))
    {
      throw new ArgumentException("Database name must be the CreateStore-minted form.", nameof(databaseName));
    }

    using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    npgsqlConnection.Open();
    using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // Identifier validated above; CREATE DATABASE cannot take parameters
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    npgsqlCommand.ExecuteNonQuery();
  }
}

internal static class EfFixture
{
  public static readonly EfPrincipalStoreFactory EfPrincipalStoreFactory = new();
  public static bool ShouldSkip() => !EfPrincipalStoreFactory.IsAvailable;
}

internal class Principals
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Principals>();

  private sealed class Suite : PrincipalStoreContract_.Principals
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Add_and_get_round_trips() => new Suite().Add_and_get_round_trips();
  public static Task Duplicate_principal_id_fails() => new Suite().Duplicate_principal_id_fails();
  public static Task Update_persists_display_name_and_tier() => new Suite().Update_persists_display_name_and_tier();
  public static Task Update_missing_principal_fails() => new Suite().Update_missing_principal_fails();
  public static Task List_principals_returns_snapshots_ordered_by_created_at() =>
    new Suite().List_principals_returns_snapshots_ordered_by_created_at();
  public static Task List_principals_empty_store_returns_empty() =>
    new Suite().List_principals_empty_store_returns_empty();
}

internal class Credentials
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Credentials>();

  private sealed class Suite : PrincipalStoreContract_.Credentials
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task First_credential_promotes_provisional_to_keyed() =>
    new Suite().First_credential_promotes_provisional_to_keyed();
  public static Task First_credential_promotes_to_keyed_even_when_quarantined() =>
    new Suite().First_credential_promotes_to_keyed_even_when_quarantined();
  public static Task Multi_credential_per_principal_is_allowed() =>
    new Suite().Multi_credential_per_principal_is_allowed();
  public static Task Find_by_handle_returns_match() => new Suite().Find_by_handle_returns_match();
  public static Task Find_by_handle_returns_revoked_credential() =>
    new Suite().Find_by_handle_returns_revoked_credential();
  public static Task Duplicate_type_and_handle_fails() => new Suite().Duplicate_type_and_handle_fails();
  public static Task Same_handle_different_type_is_allowed() =>
    new Suite().Same_handle_different_type_is_allowed();
  public static Task Missing_principal_fails_credential_add() =>
    new Suite().Missing_principal_fails_credential_add();
  public static Task List_excludes_revoked_by_default() => new Suite().List_excludes_revoked_by_default();
  public static Task Get_credential_by_id() => new Suite().Get_credential_by_id();
  public static Task Nickname_and_registered_with_round_trip_through_update() =>
    new Suite().Nickname_and_registered_with_round_trip_through_update();
  public static Task Update_missing_credential_fails() => new Suite().Update_missing_credential_fails();
  public static Task Update_rejects_PrincipalId_reparent() => new Suite().Update_rejects_PrincipalId_reparent();
  public static Task Lists_in_ascending_CreatedAt_order() => new Suite().Lists_in_ascending_CreatedAt_order();
}

internal class SnapshotSemantics
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SnapshotSemantics>();

  private sealed class Suite : PrincipalStoreContract_.SnapshotSemantics
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Get_twice_returns_distinct_but_equal_instances() =>
    new Suite().Get_twice_returns_distinct_but_equal_instances();
  public static Task Mutating_a_snapshot_is_invisible_until_update() =>
    new Suite().Mutating_a_snapshot_is_invisible_until_update();
  public static Task Credential_byte_arrays_are_independent_across_snapshots() =>
    new Suite().Credential_byte_arrays_are_independent_across_snapshots();
  public static Task Version_is_zero_after_create_and_one_after_update() =>
    new Suite().Version_is_zero_after_create_and_one_after_update();
}

internal class AddPersistsVersionAsIs
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddPersistsVersionAsIs>();

  private sealed class Suite : PrincipalStoreContract_.AddPersistsVersionAsIs
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Add_of_nonzero_version_snapshot_persists_that_version() =>
    new Suite().Add_of_nonzero_version_snapshot_persists_that_version();
}

internal class StalePrincipalUpdate
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<StalePrincipalUpdate>();

  private sealed class Suite : PrincipalStoreContract_.StalePrincipalUpdate
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Conflicting_update_throws_with_expected_and_actual_versions() =>
    new Suite().Conflicting_update_throws_with_expected_and_actual_versions();
  public static Task Retry_after_reGet_succeeds() => new Suite().Retry_after_reGet_succeeds();
}

internal class CallerAheadConflict
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CallerAheadConflict>();

  private sealed class Suite : PrincipalStoreContract_.CallerAheadConflict
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Ahead_of_store_throws_with_expected_greater_than_actual() =>
    new Suite().Ahead_of_store_throws_with_expected_greater_than_actual();
}

internal class RevokeResurrectionRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RevokeResurrectionRace>();

  private sealed class Suite : PrincipalStoreContract_.RevokeResurrectionRace
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Stale_update_after_revoke_throws_and_store_stays_revoked() =>
    new Suite().Stale_update_after_revoke_throws_and_store_stays_revoked();
}

internal class QuarantineLossRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<QuarantineLossRace>();

  private sealed class Suite : PrincipalStoreContract_.QuarantineLossRace
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Stale_update_throws_and_store_stays_quarantined() =>
    new Suite().Stale_update_throws_and_store_stays_quarantined();
}

internal class TierDemotionRace
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TierDemotionRace>();

  private sealed class Suite : PrincipalStoreContract_.TierDemotionRace
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Stale_update_throws_and_store_stays_at_promoted_tier() =>
    new Suite().Stale_update_throws_and_store_stays_at_promoted_tier();
}

internal class AttachBumpsPrincipalVersion
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AttachBumpsPrincipalVersion>();

  private sealed class Suite : PrincipalStoreContract_.AttachBumpsPrincipalVersion
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Pre_attach_snapshot_update_conflicts_after_first_credential() =>
    new Suite().Pre_attach_snapshot_update_conflicts_after_first_credential();
  public static Task Second_credential_add_does_not_bump_version_again() =>
    new Suite().Second_credential_add_does_not_bump_version_again();
}

internal class CallerInstanceNotAdvanced
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CallerInstanceNotAdvanced>();

  private sealed class Suite : PrincipalStoreContract_.CallerInstanceNotAdvanced
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Version_unchanged_on_callers_instance_after_successful_update() =>
    new Suite().Version_unchanged_on_callers_instance_after_successful_update();
  public static Task Second_update_with_same_instance_throws() =>
    new Suite().Second_update_with_same_instance_throws();
}

internal class Merge
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Merge>();

  private sealed class Suite : PrincipalStoreContract_.Merge
  {
    protected override IPrincipalStoreFactory PrincipalStoreFactory => EfFixture.EfPrincipalStoreFactory;
    protected override bool ShouldSkip() => EfFixture.ShouldSkip();
  }

  public static Task Retired_account_refuses_a_late_credential() =>
    new Suite().Retired_account_refuses_a_late_credential();

  public static Task Moves_active_credentials_and_retires_source() =>
    new Suite().Moves_active_credentials_and_retires_source();
  public static Task Target_trust_is_max_and_empty_display_name_is_copied() =>
    new Suite().Target_trust_is_max_and_empty_display_name_is_copied();
  public static Task Second_merge_of_same_source_fails() =>
    new Suite().Second_merge_of_same_source_fails();
  public static Task Stale_source_update_after_merge_conflicts() =>
    new Suite().Stale_source_update_after_merge_conflicts();
  public static Task Same_id_is_rejected() =>
    new Suite().Same_id_is_rejected();
}
