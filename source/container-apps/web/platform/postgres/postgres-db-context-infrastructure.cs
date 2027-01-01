#region Purpose
// Host PostgreSQL EF context: template seam that maps product aggregates and inherits the aggregate SaveChanges hook.
#endregion

#region Design
// Postgres plumbing (module and DbContext health check) ships with the postgres flag; the model
// is product-owned. Schema is applied by AppHost AddEFMigrations (committed migrations under
// platform/postgres/migrations/, task 147-007) — not by this host at startup.
// OnModelCreating seeds product roles and default permission grants through HasData.
// EF includes them in the initial schema and tracks subsequent changes in the snapshot.
// jobs.jobs is a shared-type table. A claim is a single conditional UPDATE, so job rows
// bypass IAggregateRoot version tracking. The EF transaction id ties a local wake to the
// marked write even when PostgresSave verifies a lost commit reply after transaction disposal.
// jobs.schedules uses a shared-type table because FOR UPDATE serializes occurrence writes
// and deadline changes without IAggregateRoot version tracking.
// ProfileAvatar (schema "profiles", table "profile_avatars") is the custom avatar bytes for one
// profile. It is not an aggregate. ProfileId is the primary key and a cascade foreign key, so
// deleting the profile deletes the picture. GetHashAsync reads the hash column only.
// Profile is the teaching IAggregateRoot — DbSet + IEntityTypeConfiguration discovered via
// ApplyConfigurationsFromAssembly (feature files ending in -infrastructure.cs compile into this
// assembly). AgentHumanLink is the optional agent↔human product aggregate (schema "agent_links").
// FeedbackItem is a filing aggregate (schema "feedback", table "feedback_items"): owner, kind,
// title, body, filed-at, triage status, and its owned activity thread (table
// "feedback_activity"); only status and new thread entries are ever written after filing.
// FeedbackAttachment (same schema, table
// "feedback_attachments") is the file row for that filing. It is not an aggregate: Version is
// mapped and is not a concurrency token. FeedbackItemId stays null until submit links it.
// FeedbackAttachmentBytes (same schema, table "feedback_attachment_bytes", task 352) holds the
// file bytes when no Azure Blob connection string is set; it is keyed by storage key.
// Identity Principal/Credential are also mapped here (schema "identity") as the first
// port-backed durable consumer (task 104-032); they are NOT IAggregateRoot — store-CAS lives in
// EfPrincipalStore, not AggregateDbContext's Version hook.
// PrincipalRoleAssignment (identity.principal_roles) is the durable IPrincipalRoleStore backend
// (task 147-006). Role (identity.roles, task 473) is an IAggregateRoot that owns its permission
// ids (identity.role_permissions) and agent scopes (identity.role_agent_scopes); the
// IRolePermissionStore and IRoleAgentScopeStore read ports project those owned rows.
// PrincipalAgentScopeGrant (identity.principal_agent_scopes) is the principal half of agent-scope
// approval (task 466). SiteSettings (identity.site_settings) is the
// durable ISiteSettingsStore backend (task 219-006) — singleton row, store-CAS, not IAggregateRoot.
// DataProtectionKey (schema "data_protection", table "keys") is the ASP.NET key ring. It is not an
// aggregate. PostgresDbModule persists keys here only when a connection string is configured.
// ProtectedSecret (schema "secrets", table "protected_secrets") is a named ciphertext row. The
// site chat target is one row. It is not an aggregate.
// Payment state (schema "payments", task 608): ConsumedPaymentReference (consumed_payment_references)
// is the consume-once record of spent MPP references, and CreditBalance (credit_balances),
// CreditReceipt (credit_receipts), and CreditDebit (credit_debits) are the prepaid credit ledger. None is an aggregate; the EF
// stores write them with single SQL statements (EfPaymentReferenceStore, EfCreditLedger).
// Connection setup lives in PostgresDbModule, not OnConfiguring, so the context stays
// configuration-agnostic.
// Aggregate enforcement (DomainInvariantsGuard, EntityVersion.Next, child→root resolution,
// Version PropertyAccessMode pin) lives in AggregateDbContext (TimeWarp.Foundation.Persistence) and
// only applies to IAggregateRoot types — Principal/Credential intentionally skip it.
// Overrides of OnModelCreating should still call base.OnModelCreating (EF convention hygiene),
// but the Version convention no longer depends on it: AggregateDbContext's ConfigureConventions is
// sealed and always registers AggregateVersionConvention, a model-finalizing convention that
// runs after OnModelCreating regardless of override order (task 121).
// This host customizes conventions via OnConfigureConventions (AggregateDbContext's virtual hook) —
// ConfigureConventions itself is sealed on AggregateDbContext and always registers the aggregate Version
// convention first; hosts cannot reach it to skip that registration. OnConfigureConventions here
// registers generated TypedId ValueConverters (ConfigureTypedIdConventions) so [TypedId] properties
// map to Guid without per-entity ceremony; Profile and identity configs also set conversion
// explicitly as exemplars. Its namespace arrives via an MSBuild <Using> in the csproj, NOT a using
// directive here: the literal would be sourceName-rewritten on dotnet-new while the generator's
// baked-in namespace is not (task 115 pattern).
// Concurrency is now a one-party contract for IAggregateRoot: AggregateVersionConvention
// configures IsConcurrencyToken + PropertyAccessMode.Property for every mapped root's Version
// automatically — ProfileEntityTypeConfiguration no longer calls .IsConcurrencyToken() itself.
// Port-backed identity entities (Principal/Credential) are not IAggregateRoot, so the convention
// skips them; they keep store-CAS + a manual .IsConcurrencyToken() without the aggregate auto-increment.
// RunDirectoryAsync takes a transaction-scoped advisory lock on the directory-sync key inside
// the caller's transaction. The app connection is the Neon transaction pooler, so a session
// advisory lock is forbidden: the pooler can hand that backend to the next client. The key
// integer in AdvisoryLockKeys stays fixed, because a rolling deploy still has a replica
// locking it. A new name hashes to its own key. A job lease is a row, not this lock.
// The queue and lock rules are skills/tw-background-jobs.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed partial class PostgresDbContext : AggregateDbContext, IDataProtectionKeyContext, IAdvisoryLock
{
  internal (Guid TransactionId, JobSignal Signal)? PendingJobWake { get; set; }

  internal void ConfirmJobWake([ExternalId("EF Core assigns the transaction identifier.")] Guid transactionId)
  {
    if (PendingJobWake is not { } wake || wake.TransactionId != transactionId) return;
    PendingJobWake = null;
    wake.Signal.Wake();
  }

  public PostgresDbContext(DbContextOptions<PostgresDbContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

  public DbSet<Profile> ProfilesDbSet => Set<Profile>();
  public DbSet<ProfileAvatar> ProfileAvatarsDbSet => Set<ProfileAvatar>();
  public DbSet<FeedbackItem> FeedbackItemsDbSet => Set<FeedbackItem>();
  public DbSet<FeedbackAttachment> FeedbackAttachmentsDbSet => Set<FeedbackAttachment>();
  public DbSet<FeedbackAttachmentBytes> FeedbackAttachmentBytesDbSet => Set<FeedbackAttachmentBytes>();
  public DbSet<AgentHumanLink> AgentHumanLinksDbSet => Set<AgentHumanLink>();
  public DbSet<AccountMerge> AccountMergesDbSet => Set<AccountMerge>();
  public DbSet<Principal> PrincipalsDbSet => Set<Principal>();
  public DbSet<Credential> CredentialsDbSet => Set<Credential>();
  public DbSet<PrincipalRoleAssignment> PrincipalRoleAssignmentsDbSet => Set<PrincipalRoleAssignment>();
  public DbSet<Role> RolesDbSet => Set<Role>();
  public DbSet<PrincipalAgentScopeGrant> PrincipalAgentScopeGrantsDbSet => Set<PrincipalAgentScopeGrant>();
  public DbSet<SiteSettings> SiteSettingsDbSet => Set<SiteSettings>();
  public DbSet<ProtectedSecret> ProtectedSecretsDbSet => Set<ProtectedSecret>();
  public DbSet<ConsumedPaymentReference> ConsumedPaymentReferencesDbSet => Set<ConsumedPaymentReference>();
  public DbSet<CreditBalance> CreditBalancesDbSet => Set<CreditBalance>();
  public DbSet<CreditReceipt> CreditReceiptsDbSet => Set<CreditReceipt>();
  public DbSet<CreditDebit> CreditDebitsDbSet => Set<CreditDebit>();

  protected override void OnConfigureConventions(ModelConfigurationBuilder modelConfigurationBuilder)
  {
    base.OnConfigureConventions(modelConfigurationBuilder);
    modelConfigurationBuilder.ConfigureTypedIdConventions();
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<AccountMerge>().ToTable("account_merges", "identity").HasKey(accountMerge => accountMerge.Id);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(PostgresDbContext).Assembly);
    modelBuilder.SharedTypeEntity<Dictionary<string, object>>("JobSchedule", scheduleEntityTypeBuilder =>
    {
      scheduleEntityTypeBuilder.ToTable("schedules", "jobs", tableBuilder =>
        tableBuilder.HasCheckConstraint("ck_schedule_policy", "missed_run IN ('once', 'skip')"));
      scheduleEntityTypeBuilder.IndexerProperty<Guid>("id");
      scheduleEntityTypeBuilder.HasKey("id");
      scheduleEntityTypeBuilder.IndexerProperty<string>("type_name").IsRequired();
      scheduleEntityTypeBuilder.IndexerProperty<int>("payload_version");
      scheduleEntityTypeBuilder.IndexerProperty<string>("payload").HasColumnType("jsonb").IsRequired();
      scheduleEntityTypeBuilder.IndexerProperty<string>("cron").IsRequired();
      scheduleEntityTypeBuilder.IndexerProperty<string>("time_zone").IsRequired();
      scheduleEntityTypeBuilder.IndexerProperty<string>("missed_run").IsRequired().HasDefaultValue("once");
      scheduleEntityTypeBuilder.IndexerProperty<bool>("paused").HasDefaultValue(false);
      scheduleEntityTypeBuilder.IndexerProperty<DateTimeOffset>("next_run_at");
      scheduleEntityTypeBuilder.HasIndex("next_run_at").HasFilter("NOT paused");
    });
    modelBuilder.SharedTypeEntity<Dictionary<string, object>>("BackgroundJob", jobEntityTypeBuilder =>
    {
      jobEntityTypeBuilder.ToTable("jobs", "jobs");
      jobEntityTypeBuilder.IndexerProperty<Guid>("id");
      jobEntityTypeBuilder.HasKey("id");
      jobEntityTypeBuilder.IndexerProperty<string>("type_name").IsRequired();
      jobEntityTypeBuilder.IndexerProperty<int>("payload_version");
      jobEntityTypeBuilder.IndexerProperty<string>("payload").HasColumnType("jsonb").IsRequired();
      jobEntityTypeBuilder.IndexerProperty<string>("status").IsRequired();
      jobEntityTypeBuilder.IndexerProperty<int>("attempt");
      jobEntityTypeBuilder.IndexerProperty<DateTimeOffset>("next_run_at");
      jobEntityTypeBuilder.IndexerProperty<DateTimeOffset?>("lease_until");
      jobEntityTypeBuilder.IndexerProperty<Guid?>("worker_id");
      jobEntityTypeBuilder.IndexerProperty<Guid?>("claim_token");
      jobEntityTypeBuilder.IndexerProperty<bool>("cancel_requested");
      jobEntityTypeBuilder.IndexerProperty<DateTimeOffset?>("finished_at");
      jobEntityTypeBuilder.IndexerProperty<string>("idempotency_key").IsRequired(false);
      jobEntityTypeBuilder.IndexerProperty<string>("singleton_key").IsRequired(false);
      jobEntityTypeBuilder.HasIndex("idempotency_key").IsUnique().HasFilter("idempotency_key IS NOT NULL");
      jobEntityTypeBuilder.HasIndex("singleton_key").IsUnique().HasFilter("singleton_key IS NOT NULL AND status IN ('pending', 'leased')");
      jobEntityTypeBuilder.HasIndex("next_run_at").HasFilter("status = 'pending'");
      jobEntityTypeBuilder.HasIndex("lease_until").HasFilter("status = 'leased'");
      jobEntityTypeBuilder.HasIndex("claim_token").IsUnique().HasFilter("claim_token IS NOT NULL");
    });
    modelBuilder.SharedTypeEntity<Dictionary<string, object>>("MailPreference", preferenceEntityTypeBuilder =>
    {
      preferenceEntityTypeBuilder.ToTable("preferences", "mail");
      preferenceEntityTypeBuilder.IndexerProperty<string>("address");
      preferenceEntityTypeBuilder.IndexerProperty<bool>("opt_out");
      preferenceEntityTypeBuilder.HasKey("address", "opt_out");
    });
    modelBuilder.SharedTypeEntity<Dictionary<string, object>>("DirectoryCheckpoint", checkpointEntityTypeBuilder =>
    {
      checkpointEntityTypeBuilder.ToTable("directory_sync", "identity");
      checkpointEntityTypeBuilder.IndexerProperty<string>("tenant");
      checkpointEntityTypeBuilder.IndexerProperty<string>("snapshot").IsRequired();
      checkpointEntityTypeBuilder.HasKey("tenant");
    });
    modelBuilder.Entity<Role>().HasData(ProductRoleSeed.Roles.Select(entry =>
      new { Id = entry.RoleId, entry.Name, entry.Description, Version = 0L }));
    modelBuilder.Entity<Role>().OwnsMany(role => role.Permissions).HasData(
      RolePermissionSeed.DefaultGrants.SelectMany(grantKeyValuePair =>
        grantKeyValuePair.Value.Select(permissionId => new { RoleId = grantKeyValuePair.Key, PermissionId = permissionId })));
  }

  public Task<bool> TryEnter(string name, CancellationToken cancellationToken = default)
  {
    if (Database.CurrentTransaction is null)
    {
      throw new InvalidOperationException("An advisory lock requires an open transaction.");
    }

    long key = AdvisoryLockKeys.For(name);
    return Database.SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock({key}) AS \"Value\"")
      .SingleAsync(cancellationToken);
  }

  public async Task<string?> ReadDirectoryAsync(string tenant, CancellationToken cancellationToken) =>
    await Database.SqlQuery<string>($"SELECT snapshot AS \"Value\" FROM identity.directory_sync WHERE tenant = {tenant}")
      .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);

  public Task RunDirectoryAsync(string tenant, Func<string?, Task<string?>> run, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(run);
    return PostgresSave.ExecuteAsync(this, async () =>
    {
      ChangeTracker.Clear();
      if (!await TryEnter(AdvisoryLockNames.DirectorySync, cancellationToken).ConfigureAwait(false))
      {
        throw new DirectoryBusyException();
      }

      string? snapshot = await run(await ReadDirectoryAsync(tenant, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
      if (snapshot is not null)
      {
        await Database.ExecuteSqlAsync(
          $"INSERT INTO identity.directory_sync (tenant, snapshot) VALUES ({tenant}, {snapshot}) ON CONFLICT (tenant) DO UPDATE SET snapshot = EXCLUDED.snapshot",
          cancellationToken).ConfigureAwait(false);
      }
    }, cancellationToken);
  }
}
