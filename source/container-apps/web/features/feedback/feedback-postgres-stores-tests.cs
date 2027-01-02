#region Purpose
// Postgres-backed feedback stores for the feedback runfiles: one fresh, migrated database per world.
#endregion

#region Design
// Task 522 removed the in-memory feedback stores, so the handler runfiles run on the EF stores.
// Postgres comes from PostgresTestAvailability (an env connection string, else Testcontainers).
// The first world in a process migrates a template database once; every world then gets its own
// database cloned from it (CREATE DATABASE ... TEMPLATE), so list and count assertions never see
// another test's rows and a world costs a clone, not a migration. The pools are cleared after the
// migration because Postgres refuses to clone a template that has open connections, and clones
// are serialized for the same reason. A clone's connection string turns pooling off: a pool lives
// per connection string for the process, so one pool per world would hold an idle connection to
// every world's database and exhaust Postgres's max_connections in the family aggregator run.
// The database is created on the first store call, so a world is still built with `new` and the
// test bodies do not change. Each store call opens its own PostgresDbContext and disposes it, the
// same unit of work a request scope gives the handler in the app; a context shared across calls
// would keep tracked rows that the next Update attaches over.
// Generated apps compile this file only with the postgres flag (template.json excludes the
// feedback slice otherwise).
// ExecuteAsync: Raw SQL because CREATE DATABASE takes an identifier, which cannot be a parameter.
// The name is minted from a Guid in this class, never caller input.
#endregion

namespace TimeWarp.Architecture.Features.Feedback
{
  using static Microsoft.EntityFrameworkCore.NpgsqlDbContextOptionsBuilderExtensions;
  using static Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions;
  using EfFeedbackAttachmentStore = TimeWarp.Architecture.Features.Feedback.Infrastructure.EfFeedbackAttachmentStore;
  using EfFeedbackStore = TimeWarp.Architecture.Features.Feedback.Infrastructure.EfFeedbackStore;
  using FeedbackAttachment = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackAttachment;
  using FeedbackItem = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackItem;
  using FeedbackListFilter = TimeWarp.Architecture.Features.Feedback.Application.FeedbackListFilter;
  using FeedbackPage = TimeWarp.Architecture.Features.Feedback.Application.FeedbackPage;
  using BlobName = TimeWarp.Architecture.Blobs.BlobName;
  using BlobPutPolicy = TimeWarp.Architecture.Blobs.BlobPutPolicy;
  using BlobPutResult = TimeWarp.Architecture.Blobs.BlobPutResult;
  using IBlobStore = TimeWarp.Architecture.Blobs.IBlobStore;
  using IFeedbackAttachmentStore = TimeWarp.Architecture.Features.Feedback.Application.IFeedbackAttachmentStore;
  using IFeedbackStore = TimeWarp.Architecture.Features.Feedback.Application.IFeedbackStore;
  using NpgsqlConnection = Npgsql.NpgsqlConnection;
  using NpgsqlConnectionStringBuilder = Npgsql.NpgsqlConnectionStringBuilder;
  using PostgresBlobStore = TimeWarp.Architecture.Blobs.PostgresBlobStore;
  using PostgresDbContext = TimeWarp.Architecture.Persistence.PostgresDbContext;
  using PostgresRetryPolicy = TimeWarp.Architecture.Persistence.PostgresRetryPolicy;
  using PostgresTestAvailability = TimeWarp.Architecture.Testing.PostgresTestAvailability;
  using PrincipalId = TimeWarp.Identity.PrincipalId;

  internal static class FeedbackTestDatabase
  {
    private static readonly Lazy<Task<string>> TemplateLazy =
      new(CreateTemplateAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly SemaphoreSlim CloneGateSemaphoreSlim = new(1, 1);

    public static async Task<string> CreateAsync()
    {
      string template = await TemplateLazy.Value.ConfigureAwait(false);
      string admin = await AdminConnectionStringAsync().ConfigureAwait(false);
      string name = "feedback_" + Guid.NewGuid().ToString("N");
      await CloneGateSemaphoreSlim.WaitAsync().ConfigureAwait(false);
      try
      {
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\" TEMPLATE \"{template}\"").ConfigureAwait(false);
      }
      finally
      {
        CloneGateSemaphoreSlim.Release();
      }

      return new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString;
    }

    public static PostgresDbContext Context(string connectionString) =>
      new(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<PostgresDbContext>()
        .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
        .Options);

    private static async Task<string> CreateTemplateAsync()
    {
      string admin = await AdminConnectionStringAsync().ConfigureAwait(false);
      string name = "feedback_template_" + Guid.NewGuid().ToString("N");
      await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"").ConfigureAwait(false);
      string connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
      await using (PostgresDbContext postgresDbContext = Context(connectionString))
      {
        await postgresDbContext.Database.MigrateAsync().ConfigureAwait(false);
      }

      NpgsqlConnection.ClearAllPools();
      return name;
    }

    private static async Task<string> AdminConnectionStringAsync()
    {
      PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value.ConfigureAwait(false);
      return postgresTestAvailability.AdminConnectionString;
    }

    private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
      new(() => PostgresTestAvailability.ResolveAsync("timewarp_feedback_runfiles"), LazyThreadSafetyMode.ExecutionAndPublication);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
      await using PostgresDbContext postgresDbContext = Context(connectionString);
      await postgresDbContext.Database.ExecuteSqlRawAsync(sql).ConfigureAwait(false);
    }
  }

  internal sealed class FeedbackTestStores
  {
    private readonly Lazy<Task<string>> ConnectionStringLazy =
      new(FeedbackTestDatabase.CreateAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    public FeedbackTestStores()
    {
      PostgresFeedbackTestStore = new PostgresFeedbackTestStore(this);
      PostgresFeedbackAttachmentTestStore = new PostgresFeedbackAttachmentTestStore(this);
      PostgresFeedbackAttachmentBlobTestStore = new PostgresFeedbackAttachmentBlobTestStore(this);
    }

    public PostgresFeedbackTestStore PostgresFeedbackTestStore { get; }
    public PostgresFeedbackAttachmentTestStore PostgresFeedbackAttachmentTestStore { get; }
    public PostgresFeedbackAttachmentBlobTestStore PostgresFeedbackAttachmentBlobTestStore { get; }

    public async Task<PostgresDbContext> ContextAsync() =>
      FeedbackTestDatabase.Context(await ConnectionStringLazy.Value.ConfigureAwait(false));
  }

  internal sealed class PostgresFeedbackTestStore(FeedbackTestStores feedbackTestStores) : IFeedbackStore
  {
    public async Task AddAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new EfFeedbackStore(postgresDbContext).AddAsync(feedbackItem, cancellationToken).ConfigureAwait(false);
    }

    public async Task<FeedbackItem?> FindAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackStore(postgresDbContext).FindAsync(feedbackItemId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FeedbackItem>> ListByOwnerAsync(
      PrincipalId ownerPrincipalId,
      CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackStore(postgresDbContext).ListByOwnerAsync(ownerPrincipalId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<FeedbackPage> ListAllAsync(FeedbackListFilter feedbackListFilter, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackStore(postgresDbContext).ListAllAsync(feedbackListFilter, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> UpdateAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackStore(postgresDbContext).UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false);
    }

    public async Task RemoveAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new EfFeedbackStore(postgresDbContext).RemoveAsync(feedbackItemId, cancellationToken).ConfigureAwait(false);
    }
  }

  internal sealed class PostgresFeedbackAttachmentTestStore(FeedbackTestStores feedbackTestStores) : IFeedbackAttachmentStore
  {
    public async Task AddAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new EfFeedbackAttachmentStore(postgresDbContext).AddAsync(feedbackAttachment, cancellationToken).ConfigureAwait(false);
    }

    public async Task<FeedbackAttachment?> FindAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackAttachmentStore(postgresDbContext).FindAsync(feedbackAttachmentId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
      FeedbackItemId feedbackItemId,
      CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackAttachmentStore(postgresDbContext).ListByItemAsync(feedbackItemId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> CountUnlinkedByOwnerAsync(PrincipalId ownerPrincipalId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackAttachmentStore(postgresDbContext).CountUnlinkedByOwnerAsync(ownerPrincipalId, cancellationToken)
        .ConfigureAwait(false);
    }

    public async Task<bool> TryLinkAsync(
      FeedbackAttachmentId feedbackAttachmentId,
      PrincipalId ownerPrincipalId,
      FeedbackItemId feedbackItemId,
      CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackAttachmentStore(postgresDbContext).TryLinkAsync(feedbackAttachmentId, ownerPrincipalId, feedbackItemId, cancellationToken)
        .ConfigureAwait(false);
    }

    public async Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new EfFeedbackAttachmentStore(postgresDbContext).UnlinkAllAsync(feedbackItemId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
      PrincipalId ownerPrincipalId,
      DateTimeOffset uploadedBefore,
      CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new EfFeedbackAttachmentStore(postgresDbContext)
        .RemoveExpiredUnlinkedAsync(ownerPrincipalId, uploadedBefore, cancellationToken)
        .ConfigureAwait(false);
    }

    public async Task RemoveAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new EfFeedbackAttachmentStore(postgresDbContext).RemoveAsync(feedbackAttachmentId, cancellationToken).ConfigureAwait(false);
    }
  }

  internal sealed class PostgresFeedbackAttachmentBlobTestStore(FeedbackTestStores feedbackTestStores) : IBlobStore
  {
    public Task<BlobPutResult> PutAsync(string key, byte[] content, string contentType) =>
      PutAsync(Application.FeedbackAttachmentContent.Name(key), new MemoryStream(content),
        new BlobPutPolicy(content.Length, contentType, static (_, _) => true));

    public Task DeleteAsync(string key) => DeleteAsync(Application.FeedbackAttachmentContent.Name(key));

    public Task<Stream?> OpenReadAsync(string key) => OpenReadAsync(Application.FeedbackAttachmentContent.Name(key));

    public string Slice => "feedback";

    public async Task<BlobPutResult> PutAsync(BlobName key, Stream content, BlobPutPolicy policy,
      CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new PostgresBlobStore(postgresDbContext, Slice, System.TimeProvider.System).PutAsync(key, content, policy, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Stream?> OpenReadAsync(BlobName key, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new PostgresBlobStore(postgresDbContext, Slice, System.TimeProvider.System).OpenReadAsync(key, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> ExistsAsync(BlobName key, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      return await new PostgresBlobStore(postgresDbContext, Slice, System.TimeProvider.System).ExistsAsync(key, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(BlobName key, CancellationToken cancellationToken = default)
    {
      await using PostgresDbContext postgresDbContext = await feedbackTestStores.ContextAsync().ConfigureAwait(false);
      await new PostgresBlobStore(postgresDbContext, Slice, System.TimeProvider.System).DeleteAsync(key, cancellationToken).ConfigureAwait(false);
    }
  }
}
