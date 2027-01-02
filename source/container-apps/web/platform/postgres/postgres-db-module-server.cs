#region Purpose
// Bundles every PostgreSQL registration (DbContext and health check) behind one opt-in module.
#endregion

#region Design
// IModule keeps Program.ConfigureServices a single gated call site (the postgres template feature
// flag compiles the call in or out); all Postgres coupling lives here.
// Connection string resolution has two sources, checked in order:
//   1. The PostgresDbOptions:ConnectionString configuration section — the non-Aspire hosting path
//      (a consumer wiring Postgres by hand via appsettings, environment, or user secrets).
//   2. The Aspire-injected ConnectionStrings key, whose name IS the database resource name
//      (constants.cs PostgresDatabaseResourceName); Aspire sets it on every run via WithReference.
// Register JobSignal and scoped IJobStore before checking the connection so callers can resolve
// the store and get InvalidOperationException on enqueue when Postgres is unconfigured.
// With a connection, the hosted JobWorker runs the singleton JobPump against scoped JobStore.
// Without one, the module returns after the first two registrations. The Web.Server
// integration tests direct-host the app WITHOUT Aspire (no injected string), and a template consumer
// who has the postgres flag but no configured database must still get a running app rather than a
// startup failure. Under Aspire the string is always present, so the real registrations always run.
// Skip-mode also keeps InMemoryIdentityStoresModule's singleton InMemoryPrincipalStore — only when a
// connection is present do we Replace the IPrincipalStore registration with scoped EfPrincipalStore
// (task 104-032). Same dual-mode for IPrincipalRoleStore → EfPrincipalRoleStore (task 147-006),
// IRoleStore → EfRoleStore with the role grant read ports IRolePermissionStore →
// EfRolePermissionStore and IRoleAgentScopeStore → EfRoleAgentScopeStore (task 473),
// IPrincipalAgentScopeStore → EfPrincipalAgentScopeStore (task 466), IProfileStore → EfProfileStore
// (task 148 D4), IProfileAvatarStore → EfProfileAvatarStore. Feedback has no in-memory store (task 522): IFeedbackStore → EfFeedbackStore and
// IFeedbackAttachmentStore → EfFeedbackAttachmentStore replace FeedbackModule's
// UnavailableFeedbackStorage. Durable metadata requires durable blob storage.
// Payment state (task 608): IPaymentReferenceStore → EfPaymentReferenceStore and ICreditLedger →
// EfCreditLedger, so every replica shares one consume-once set and one balance per principal.
// WebServerPaymentServices runs after this module and TryAdds the in-memory singletons, so it
// keeps these. Challenge/token stores stay in-memory either way.
// Schema: AppHost AddEFMigrations applies committed migrations (platform/postgres/migrations/)
// via RunDatabaseUpdateOnStart (task 147-007). There is NO wait edge between web-server and the
// migration resource (task 155 — WaitFor deadlocked dashboard restarts, WaitForCompletion broke
// DCP under Aspire.Hosting.Testing; re-confirmed on Aspire 13.6 by task 270). On a fresh volume
// or after a new migration the boot seed waits instead: this module registers
// EfPendingMigrationsProbe (task 363), which SiteSettingsSeedHostedService asks before its first
// EF read, and that seed runs before Kestrel starts. This module never EnsureCreated / Migrate at startup.
// Tests call Database.Migrate() against ephemeral DBs.
// The connection string is read once and reused for both Configure<PostgresDbOptions> and
// AddDbContext, so the bound options and the context cannot drift.
// AddDbContextCheck<PostgresDbContext> probes CanConnectAsync when a health endpoint that includes
// untagged checks is requested. It is not a process-start gate.
// Resilience (task 255): UseNpgsql applies PostgresRetryPolicy (EnableRetryOnFailure, 4 retries,
// 2s max delay) so a pool of connections killed by a Postgres restart / `dev db reset` recovers on
// the next request instead of surfacing 57P01. Bounds and the concurrency-exception carve-out are
// recorded on PostgresRetryPolicy; explicit transactions must run inside the execution strategy
// (EfPrincipalRoleStore.TryClaimFirstAdministratorAsync).
// aca-neon (task 317) sets Postgres:RetryCount and Postgres:RetryDelaySeconds on web-server only.
// PostgresRetryPolicy.Resolve reads them. RetryDelaySeconds is the maximum back-off, not a fixed
// pause. An unset or unparsable value keeps the policy default. The default and the override both
// call PostgresRetryPolicy.Configure with those bounds. Every other target leaves both unset.
// The connection Timeout stays in the connection string, not here. The design-time factory still
// does not use this retry.
// Data protection keys are stored on PostgresDbContext (schema data_protection, table keys) when a
// connection string is present. The application name is DataProtectionDefaults.ApplicationName, the
// template source name, so every replica of one generated app shares a ring and two apps do not.
// An unconfigured connection leaves the ASP.NET file-system ring. The key XML is not wrapped with
// a certificate or Key Vault.
// Task 398: the same gate registers EfProtectedSecretStore over the unavailable store. The site
// chat target is protected with this ring. No connection means Admin → AI cannot store a target.
// Logging (task 358): this module never calls LogTo or EnableSensitiveDataLogging. EF Core SQL
// (Microsoft.EntityFrameworkCore.Database.Command) is Warning in every committed appsettings file;
// a developer opts in per machine with Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command
// =Information in user secrets or the environment. Sensitive-data logging, if ever added, must be
// gated on IsDevelopment() (LoggingBaseline guard in aspire-tests).
// ConfigureServices: Durable principal + principal→role + profile stores only when EF is registered
// (skip-mode keeps in-memory).
// ConfigureServices: attachment bytes live next to their rows unless Azure Blob Storage is configured.
// NpgsqlOptions: The default retry, unless Postgres:RetryCount or Postgres:RetryDelaySeconds is set
// (aca-neon). RetryDelaySeconds is the maximum back-off. An unparsable value is ignored.
#endregion

namespace TimeWarp.Architecture.Modules;

public sealed partial class PostgresDbModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    string? connectionString =
      configuration["PostgresDbOptions:ConnectionString"]
      ?? configuration.GetConnectionString(PostgresDatabaseResourceName);

    serviceCollection.AddSingleton<JobSignal>();
    serviceCollection.AddScoped<JobStore>(serviceProvider => new JobStore(serviceProvider.GetService<PostgresDbContext>(),
      serviceProvider.GetRequiredService<JobSignal>(), serviceProvider.GetServices<IJobReader>()));
    serviceCollection.AddScoped<IJobStore>(serviceProvider => serviceProvider.GetRequiredService<JobStore>());
    serviceCollection.AddScoped<TimeWarp.Architecture.Features.Admin.Jobs.IJobAdministration>(serviceProvider => serviceProvider.GetRequiredService<JobStore>());
    if (string.IsNullOrWhiteSpace(connectionString))
    {
      return;
    }

    serviceCollection.AddScoped<IAdvisoryLock>(serviceProvider => serviceProvider.GetRequiredService<PostgresDbContext>());
    serviceCollection.Configure<PostgresDbOptions>(postgresDbOptions => postgresDbOptions.ConnectionString = connectionString);

    _ = serviceCollection.AddDbContext<PostgresDbContext>
    (
      (serviceProvider, dbContextOptionsBuilder) => dbContextOptionsBuilder.UseNpgsql(connectionString, NpgsqlOptions(configuration))
        .AddInterceptors(serviceProvider.GetRequiredService<JobSignal>())
    );

    serviceCollection
      .AddDataProtection()
      .SetApplicationName(DataProtectionDefaults.ApplicationName)
      .PersistKeysToDbContext<PostgresDbContext>();
    serviceCollection.AddSingleton<MailKeyRing>();

    serviceCollection.RemoveAll<IEmailSuppressionStore>();
    serviceCollection.RemoveAll<IEmailOptOutStore>();
    serviceCollection.AddScoped<IEmailSuppressionStore, EfMailPreferences>();
    serviceCollection.AddScoped<IEmailOptOutStore, EfMailPreferences>();

    EfMergeBoundary.ConfigureDurableMerge(serviceCollection);
    serviceCollection.RemoveAll<IPrincipalStore>();
    serviceCollection.AddScoped<IPrincipalStore, EfPrincipalStore>();

    serviceCollection.RemoveAll<IAccountLockStore>();
    serviceCollection.AddScoped<IAccountLockStore, EfAccountLockStore>();
    serviceCollection.RemoveAll<IPrincipalRoleStore>();
    serviceCollection.AddScoped<IPrincipalRoleStore, EfPrincipalRoleStore>();

    serviceCollection.RemoveAll<IRoleStore>();
    serviceCollection.AddScoped<IRoleStore, EfRoleStore>();
    serviceCollection.RemoveAll<IRolePermissionStore>();
    serviceCollection.AddScoped<IRolePermissionStore, EfRolePermissionStore>();
    serviceCollection.RemoveAll<IRoleAgentScopeStore>();
    serviceCollection.AddScoped<IRoleAgentScopeStore, EfRoleAgentScopeStore>();

    serviceCollection.RemoveAll<IPrincipalAgentScopeStore>();
    serviceCollection.AddScoped<IPrincipalAgentScopeStore, EfPrincipalAgentScopeStore>();

    serviceCollection.RemoveAll<IProfileStore>();
    serviceCollection.AddScoped<IProfileStore, EfProfileStore>();
    serviceCollection.AddScoped<IProfileNameBackfill, EfProfileNameBackfill>();
    serviceCollection.RemoveAll<IProfileAvatarStore>();
    serviceCollection.AddScoped<IProfileAvatarStore, EfProfileAvatarStore>();

    serviceCollection.RemoveAll<IFeedbackStore>();
    serviceCollection.AddScoped<IFeedbackStore, EfFeedbackStore>();
    serviceCollection.RemoveAll<IFeedbackAttachmentStore>();
    serviceCollection.AddScoped<IFeedbackAttachmentStore, EfFeedbackAttachmentStore>();

    var blobProvider = BlobProvider.Select(configuration, durableMetadata: true);
    if (blobProvider.ConnectionString is null && blobProvider.Root is null)
    {
      serviceCollection.RemoveAllKeyed<IBlobStore>(FeedbackAttachmentContent.Slice);
      serviceCollection.AddKeyedScoped<IBlobStore>(FeedbackAttachmentContent.Slice, static (serviceProvider, _) =>
        new PostgresBlobStore(serviceProvider.GetRequiredService<PostgresDbContext>(), FeedbackAttachmentContent.Slice, TimeProvider.System));
    }

    serviceCollection.AddHostedService<FeedbackBlobStartupCheck>();

    serviceCollection.RemoveAll<IAgentHumanLinkStore>();
    serviceCollection.AddScoped<IAgentHumanLinkStore, EfAgentHumanLinkStore>();

    serviceCollection.RemoveAll<ISiteSettingsStore>();
    serviceCollection.AddScoped<ISiteSettingsStore, EfSiteSettingsStore>();

    serviceCollection.RemoveAll<IProtectedSecretStore>();
    serviceCollection.AddScoped<IProtectedSecretStore, EfProtectedSecretStore>();
    serviceCollection.AddScoped<IPendingMigrationsProbe, EfPendingMigrationsProbe>();
#if postgres
    serviceCollection.AddSingleton<JobPump>();
    serviceCollection.AddHostedService<JobWorker>();
#endif

    serviceCollection.RemoveAll<IPaymentReferenceStore>();
    serviceCollection.AddScoped<IPaymentReferenceStore, EfPaymentReferenceStore>();
    serviceCollection.RemoveAll<ICreditLedger>();
    serviceCollection.AddScoped<ICreditLedger, EfCreditLedger>();

    IHealthChecksBuilder healthChecksBuilder = serviceCollection.AddHealthChecks();
    healthChecksBuilder.AddDbContextCheck<PostgresDbContext>
    (
        name: nameof(PostgresDbContext),
        HealthStatus.Unhealthy,
        null,
        PerformPostgresHealthCheck()
    );
  }

  private static Action<NpgsqlDbContextOptionsBuilder> NpgsqlOptions(IConfiguration configuration)
  {
    (int count, TimeSpan maximumDelay) = PostgresRetryPolicy.Resolve(
      configuration["Postgres:RetryCount"],
      configuration["Postgres:RetryDelaySeconds"]);
    return npgsqlDbContextOptionsBuilder => PostgresRetryPolicy.Configure(npgsqlDbContextOptionsBuilder, count, maximumDelay);
  }

  private static Func<PostgresDbContext, CancellationToken, Task<bool>> PerformPostgresHealthCheck() =>
      async (postgresDbContext, cancellationToken) =>
      {
        try
        {
          return await postgresDbContext.Database.CanConnectAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (Exception)
        {
          return false;
        }
      };
}
