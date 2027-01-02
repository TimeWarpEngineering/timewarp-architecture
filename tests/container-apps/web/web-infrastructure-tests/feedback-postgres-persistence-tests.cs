#region Purpose
// Feedback items, attachments, and blobs round-trip in Postgres, including a stale update and SQL
// paging.
#endregion

#region Design
// TitlesAsync: Postgres uuid order is byte order, which differs from .NET Guid order, so the test reads the tiebreak from the store and only checks it is the same both times and both directions.
#endregion

namespace Feedback_Postgres_Persistence_;

using DownloadQuery = TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment.Query;
using DownloadResponse = TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment.Response;
using FeedbackListSortColumn = TimeWarp.Architecture.Features.Feedback.FeedbackListSortColumn;
using RemoveCommand = TimeWarp.Architecture.Features.Feedback.RemoveFeedbackAttachment.Command;
using UploadCommand = TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment.Command;
using UploadResponse = TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment.Response;

internal class Round_Trip
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_feedback_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Round_Trip>();

  public static async Task Migrate_creates_feedback_items_and_round_trips()
  {
    await using PostgresDbContext writePostgresDbContext = await CreateContextAsync();
    await writePostgresDbContext.Database.MigrateAsync();

    PrincipalId ownerPrincipalId = PrincipalId.New();
    var filedAt = new DateTimeOffset(2026, 10, 9, 2, 0, 0, TimeSpan.Zero);
    FeedbackItem feedbackItem = FeedbackItem.File(
      ownerPrincipalId,
      FeedbackKind.Complaint,
      "Export failed",
      "Nothing came back.",
      filedAt);
    FeedbackItemId feedbackItemId = feedbackItem.Id;
    writePostgresDbContext.FeedbackItemsDbSet.Add(feedbackItem);
    await writePostgresDbContext.SaveChangesAsync();
    feedbackItem.Version.ShouldBe(0);

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    FeedbackItem reloadedFeedbackItem = await readPostgresDbContext.FeedbackItemsDbSet.SingleAsync(feedbackItem => feedbackItem.Id == feedbackItemId);
    reloadedFeedbackItem.OwnerPrincipalId.ShouldBe(ownerPrincipalId);
    reloadedFeedbackItem.FeedbackKind.ShouldBe(FeedbackKind.Complaint);
    reloadedFeedbackItem.Title.ShouldBe("Export failed");
    reloadedFeedbackItem.Body.ShouldBe("Nothing came back.");
    reloadedFeedbackItem.FiledAt.ShouldBe(filedAt);
    reloadedFeedbackItem.Version.ShouldBe(0);
  }

  public static async Task Attachment_store_links_conditionally_and_expires_pending_rows()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    EfFeedbackStore itemsEfFeedbackStore = new(postgresDbContext);
    EfFeedbackAttachmentStore efFeedbackAttachmentStore = new(postgresDbContext);

    PrincipalId ownerPrincipalId = PrincipalId.New();
    DateTimeOffset now = DateTimeOffset.UtcNow;
    FeedbackItem feedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "With files", "Body", now);
    await itemsEfFeedbackStore.AddAsync(feedbackItem);
    FeedbackItem otherFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "Second", "Body", now);
    await itemsEfFeedbackStore.AddAsync(otherFeedbackItem);

    var pendingFeedbackAttachment = FeedbackAttachment.Create(ownerPrincipalId, "notes.txt", "text/plain", 5, now);
    var expiredFeedbackAttachment = FeedbackAttachment.Create(ownerPrincipalId, "lost.txt", "text/plain", 5, now.AddDays(-2));
    await efFeedbackAttachmentStore.AddAsync(pendingFeedbackAttachment);
    await efFeedbackAttachmentStore.AddAsync(expiredFeedbackAttachment);

    (await efFeedbackAttachmentStore.TryLinkAsync(pendingFeedbackAttachment.Id, PrincipalId.New(), feedbackItem.Id)).ShouldBeFalse();
    (await efFeedbackAttachmentStore.TryLinkAsync(pendingFeedbackAttachment.Id, ownerPrincipalId, feedbackItem.Id)).ShouldBeTrue();
    (await efFeedbackAttachmentStore.TryLinkAsync(pendingFeedbackAttachment.Id, ownerPrincipalId, otherFeedbackItem.Id)).ShouldBeFalse();
    (await efFeedbackAttachmentStore.FindAsync(pendingFeedbackAttachment.Id))!.FeedbackItemId.ShouldBe(feedbackItem.Id);

    var secondFeedbackAttachment = FeedbackAttachment.Create(ownerPrincipalId, "second.txt", "text/plain", 5, now);
    await efFeedbackAttachmentStore.AddAsync(secondFeedbackAttachment);
    (await efFeedbackAttachmentStore.TryLinkAsync(secondFeedbackAttachment.Id, ownerPrincipalId, feedbackItem.Id)).ShouldBeTrue();

    await efFeedbackAttachmentStore.UnlinkAllAsync(otherFeedbackItem.Id);
    (await efFeedbackAttachmentStore.FindAsync(pendingFeedbackAttachment.Id))!.FeedbackItemId.ShouldBe(feedbackItem.Id);
    await efFeedbackAttachmentStore.UnlinkAllAsync(feedbackItem.Id);
    (await efFeedbackAttachmentStore.FindAsync(pendingFeedbackAttachment.Id))!.FeedbackItemId.ShouldBeNull();
    (await efFeedbackAttachmentStore.FindAsync(secondFeedbackAttachment.Id))!.FeedbackItemId.ShouldBeNull();

    IReadOnlyList<FeedbackAttachment> removed = await efFeedbackAttachmentStore.RemoveExpiredUnlinkedAsync(ownerPrincipalId, now.AddDays(-1));
    removed.ShouldHaveSingleItem().Id.ShouldBe(expiredFeedbackAttachment.Id);
    (await efFeedbackAttachmentStore.FindAsync(expiredFeedbackAttachment.Id)).ShouldBeNull();
    (await efFeedbackAttachmentStore.CountUnlinkedByOwnerAsync(ownerPrincipalId)).ShouldBe(2);

    await itemsEfFeedbackStore.RemoveAsync(otherFeedbackItem.Id);
    (await itemsEfFeedbackStore.FindAsync(otherFeedbackItem.Id)).ShouldBeNull();
    (await itemsEfFeedbackStore.FindAsync(feedbackItem.Id)).ShouldNotBeNull();
  }

  public static async Task Update_appends_the_thread_and_rejects_a_stale_copy()
  {
    await using PostgresDbContext setupPostgresDbContext = await CreateContextAsync();
    await setupPostgresDbContext.Database.MigrateAsync();
    PrincipalId ownerPrincipalId = PrincipalId.New();
    PrincipalId adminPrincipalId = PrincipalId.New();
    DateTimeOffset now = DateTimeOffset.UtcNow;
    FeedbackItem filedFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Triage me", "Body", now);
    await new EfFeedbackStore(setupPostgresDbContext).AddAsync(filedFeedbackItem);

    await using PostgresDbContext firstPostgresDbContext = await CreateContextAsync();
    await using PostgresDbContext stalePostgresDbContext = await CreateContextAsync();
    EfFeedbackStore firstEfFeedbackStore = new(firstPostgresDbContext);
    EfFeedbackStore staleEfFeedbackStore = new(stalePostgresDbContext);
    FeedbackItem copyFeedbackItem = (await firstEfFeedbackStore.FindAsync(filedFeedbackItem.Id)).ShouldNotBeNull();
    FeedbackItem staleCopyFeedbackItem = (await staleEfFeedbackStore.FindAsync(filedFeedbackItem.Id)).ShouldNotBeNull();

    copyFeedbackItem.ChangeStatus(FeedbackStatus.Planned, adminPrincipalId, now.AddMinutes(1));
    copyFeedbackItem.AddAdminReply(adminPrincipalId, "On the roadmap.", now.AddMinutes(2));
    copyFeedbackItem.AddInternalNote(adminPrincipalId, "Secret note", now.AddMinutes(3));
    (await firstEfFeedbackStore.UpdateAsync(copyFeedbackItem)).ShouldBeTrue();

    staleCopyFeedbackItem.ChangeStatus(FeedbackStatus.Declined, adminPrincipalId, now.AddMinutes(4));
    (await staleEfFeedbackStore.UpdateAsync(staleCopyFeedbackItem)).ShouldBeFalse();

    await using PostgresDbContext appendPostgresDbContext = await CreateContextAsync();
    EfFeedbackStore appendEfFeedbackStore = new(appendPostgresDbContext);
    FeedbackItem reloadedFeedbackItem = (await appendEfFeedbackStore.FindAsync(filedFeedbackItem.Id)).ShouldNotBeNull();
    reloadedFeedbackItem.FeedbackStatus.ShouldBe(FeedbackStatus.Planned);
    reloadedFeedbackItem.FeedbackSeverity.ShouldBe(FeedbackSeverity.Unset);
    reloadedFeedbackItem.Activity.Select(feedbackActivity => feedbackActivity.FeedbackActivityKind).ShouldBe(
      [FeedbackActivityKind.StatusChange, FeedbackActivityKind.AdminReply, FeedbackActivityKind.InternalNote]);
    reloadedFeedbackItem.SetSeverity(FeedbackSeverity.High, adminPrincipalId, now.AddMinutes(4));
    reloadedFeedbackItem.AddFilerReply(ownerPrincipalId, "Thank you!", now.AddMinutes(5));
    (await appendEfFeedbackStore.UpdateAsync(reloadedFeedbackItem)).ShouldBeTrue();

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    FeedbackItem finalFeedbackItem = (await new EfFeedbackStore(readPostgresDbContext).FindAsync(filedFeedbackItem.Id)).ShouldNotBeNull();
    finalFeedbackItem.Activity.Select(feedbackActivity => feedbackActivity.Sequence).ShouldBe([1, 2, 3, 4, 5]);
    finalFeedbackItem.FeedbackStatus.ShouldBe(FeedbackStatus.Planned);
    finalFeedbackItem.FeedbackSeverity.ShouldBe(FeedbackSeverity.High);
    finalFeedbackItem.Activity.ShouldContain(feedbackActivity =>
      feedbackActivity.FeedbackActivityKind == FeedbackActivityKind.SeverityChange && feedbackActivity.ToFeedbackSeverity == FeedbackSeverity.High && feedbackActivity.ToFeedbackStatus == null);
    finalFeedbackItem.Activity[^1].FeedbackActivityKind.ShouldBe(FeedbackActivityKind.FilerReply);
    finalFeedbackItem.Title.ShouldBe("Triage me");
  }

  public static async Task ListAll_filters_by_status_kind_and_window_and_pages_newest_first()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    EfFeedbackStore efFeedbackStore = new(postgresDbContext);
    DateTimeOffset start = new DateTimeOffset(2090, 1, 1, 0, 0, 0, TimeSpan.Zero)
      .AddMinutes(System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 5_000_000) * 10);
    PrincipalId ownerPrincipalId = PrincipalId.New();
    PrincipalId adminPrincipalId = PrincipalId.New();
    FeedbackItem oldestFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Oldest", "Body", start.AddMinutes(1));
    FeedbackItem middleFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Middle", "Body", start.AddMinutes(2));
    FeedbackItem newestFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Newest", "Body", start.AddMinutes(3));
    FeedbackItem otherKindFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "Other kind", "Body", start.AddMinutes(4));
    FeedbackItem closedFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Closed", "Body", start.AddMinutes(5));
    foreach (FeedbackItem feedbackItem in new[] { oldestFeedbackItem, middleFeedbackItem, newestFeedbackItem, otherKindFeedbackItem, closedFeedbackItem })
    {
      await efFeedbackStore.AddAsync(feedbackItem);
    }

    FeedbackItem closingFeedbackItem = (await efFeedbackStore.FindAsync(closedFeedbackItem.Id)).ShouldNotBeNull();
    closingFeedbackItem.ChangeStatus(FeedbackStatus.Completed, adminPrincipalId, start.AddMinutes(6));
    (await efFeedbackStore.UpdateAsync(closingFeedbackItem)).ShouldBeTrue();

    FeedbackStatus[] open = [FeedbackStatus.New, FeedbackStatus.UnderReview, FeedbackStatus.Planned, FeedbackStatus.InProgress];
    FeedbackPage firstFeedbackPage = await efFeedbackStore.ListAllAsync(
      new FeedbackListFilter(open, FeedbackKind.BugReport, start, start.AddMinutes(10), Skip: 0, Take: 2));
    firstFeedbackPage.TotalCount.ShouldBe(3);
    firstFeedbackPage.Items.Select(feedbackItem => feedbackItem.Title).ShouldBe(["Newest", "Middle"]);

    FeedbackPage secondFeedbackPage = await efFeedbackStore.ListAllAsync(
      new FeedbackListFilter(open, FeedbackKind.BugReport, start, start.AddMinutes(10), Skip: 2, Take: 2));
    secondFeedbackPage.Items.Select(feedbackItem => feedbackItem.Title).ShouldBe(["Oldest"]);

    FeedbackPage closedOnlyFeedbackPage = await efFeedbackStore.ListAllAsync(
      new FeedbackListFilter([FeedbackStatus.Completed], null, start, start.AddMinutes(10), Skip: 0, Take: 10));
    closedOnlyFeedbackPage.Items.ShouldHaveSingleItem().Id.ShouldBe(closedFeedbackItem.Id);
  }

  public static async Task ListAll_sorts_in_sql_before_paging_with_an_id_tiebreaker()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    EfFeedbackStore efFeedbackStore = new(postgresDbContext);
    DateTimeOffset start = new DateTimeOffset(2091, 1, 1, 0, 0, 0, TimeSpan.Zero)
      .AddMinutes(System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 5_000_000) * 10);
    PrincipalId ownerPrincipalId = PrincipalId.New();
    FeedbackItem alphaFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Other, "Alpha", "Body", start.AddMinutes(2));
    FeedbackItem bravoFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.BugReport, "Bravo", "Body", start.AddMinutes(3));
    FeedbackItem charlieFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "Charlie", "Body", start.AddMinutes(1));
    FeedbackItem charlieTwinFeedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "Charlie", "Body", start.AddMinutes(1));
    foreach (FeedbackItem feedbackItem in new[] { alphaFeedbackItem, bravoFeedbackItem, charlieFeedbackItem, charlieTwinFeedbackItem })
    {
      await efFeedbackStore.AddAsync(feedbackItem);
    }

    async Task<string[]> TitlesAsync(FeedbackListSortColumn feedbackListSortColumn, bool descending, int skip = 0, int take = 10) =>
      [
        .. (await efFeedbackStore.ListAllAsync(new FeedbackListFilter(
            null, null, start, start.AddMinutes(10), skip, take, feedbackListSortColumn, descending)))
          .Items.Select(feedbackItem => feedbackItem.Title)
      ];

    (await TitlesAsync(FeedbackListSortColumn.Title, descending: false)).ShouldBe(["Alpha", "Bravo", "Charlie", "Charlie"]);
    (await TitlesAsync(FeedbackListSortColumn.Title, descending: true)).ShouldBe(["Charlie", "Charlie", "Bravo", "Alpha"]);
    (await TitlesAsync(FeedbackListSortColumn.Kind, descending: false)).ShouldBe(["Bravo", "Charlie", "Charlie", "Alpha"]);
    (await TitlesAsync(FeedbackListSortColumn.FiledAt, descending: false)).ShouldBe(["Charlie", "Charlie", "Alpha", "Bravo"]);
    (await TitlesAsync(FeedbackListSortColumn.Title, descending: false, skip: 2, take: 2)).ShouldBe(["Charlie", "Charlie"]);

    FeedbackListFilter twinsFeedbackListFilter = new(null, null, start, start.AddMinutes(10), 0, 10, FeedbackListSortColumn.Title, SortDescending: true);
    FeedbackItemId[] first = [.. (await efFeedbackStore.ListAllAsync(twinsFeedbackListFilter)).Items.Take(2).Select(feedbackItem => feedbackItem.Id)];
    FeedbackItemId[] ascending = [.. (await efFeedbackStore.ListAllAsync(twinsFeedbackListFilter with { SortDescending = false })).Items.Skip(2).Select(feedbackItem => feedbackItem.Id)];
    first.ShouldBe(ascending, "the id tiebreaker is ascending in both directions");
  }

  public static async Task Attachment_bytes_survive_a_fresh_context_and_go_with_remove()
  {
    await using (PostgresDbContext setupPostgresDbContext = await CreateContextAsync())
    {
      await setupPostgresDbContext.Database.MigrateAsync();
    }

    PrincipalId ownerPrincipalId = PrincipalId.New();
    byte[] content = "durable attachment bytes"u8.ToArray();
    FeedbackAttachmentId feedbackAttachmentId;
    string storageKey;
    await using (PostgresDbContext uploadPostgresDbContext = await CreateContextAsync())
    {
      UploadFeedbackAttachment.Handler uploadHandler = new(
        new StubCurrentPrincipalAccessor(ownerPrincipalId),
        new EfFeedbackAttachmentStore(uploadPostgresDbContext),
        new PostgresBlobStore(uploadPostgresDbContext, "feedback", System.TimeProvider.System),
        NullLogger<UploadFeedbackAttachment.Handler>.Instance);
      UploadResponse response = (await uploadHandler.Handle(
          new UploadCommand { FileName = "notes.txt", ContentType = "text/plain", ContentStream = new MemoryStream(content) },
          CancellationToken.None))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException(sharedProblemDetails.Detail));
      feedbackAttachmentId = response.FeedbackAttachmentId;
      storageKey = (await new EfFeedbackAttachmentStore(uploadPostgresDbContext).FindAsync(feedbackAttachmentId))!
        .StorageKey;
    }

    await using (PostgresDbContext downloadPostgresDbContext = await CreateContextAsync())
    {
      DownloadResponse downloadResponse = (await DownloadHandler(downloadPostgresDbContext, ownerPrincipalId).Handle(
          new DownloadQuery { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException(sharedProblemDetails.Detail));
      await using Stream stream = downloadResponse.ContentStream;
      await using MemoryStream copyMemoryStream = new();
      await stream.CopyToAsync(copyMemoryStream);
      copyMemoryStream.ToArray().ShouldBe(content);
      downloadResponse.ContentType.ShouldBe("text/plain");
    }

    await using (PostgresDbContext removePostgresDbContext = await CreateContextAsync())
    {
      RemoveFeedbackAttachment.Handler removeHandler = new(
        new StubCurrentPrincipalAccessor(ownerPrincipalId),
        new EfFeedbackAttachmentStore(removePostgresDbContext),
        new PostgresBlobStore(removePostgresDbContext, "feedback", System.TimeProvider.System));
      (await removeHandler.Handle(new RemoveCommand { FeedbackAttachmentId = feedbackAttachmentId }, CancellationToken.None)).IsT0.ShouldBeTrue();
    }

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    (await new EfFeedbackAttachmentStore(readPostgresDbContext).FindAsync(feedbackAttachmentId)).ShouldBeNull();
    (await new PostgresBlobStore(readPostgresDbContext, "feedback", System.TimeProvider.System).OpenReadAsync(FeedbackAttachmentContent.Name(storageKey))).ShouldBeNull();
    (await readPostgresDbContext.FeedbackAttachmentBytesDbSet.CountAsync(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == storageKey && feedbackAttachmentBytes.Content.Length > 0)).ShouldBe(0);
  }

  public static async Task Legacy_blob_reads_and_retires_under_its_original_key()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    PostgresBlobStore postgresBlobStore = new(postgresDbContext, "feedback", System.TimeProvider.System);
    var blobName = BlobName.Create($"{Guid.NewGuid():N}", $"{Guid.NewGuid():N}");
    string key = $"{blobName.Scope}/{blobName.Name}";
    byte[] body = [42];
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"INSERT INTO feedback.feedback_attachment_bytes (\"StorageKey\", \"Content\") VALUES ({key}, {body})");
    await using Stream? stream = await postgresBlobStore.OpenReadAsync(blobName);
    stream.ShouldNotBeNull();
    stream.ReadByte().ShouldBe(42);
    await postgresBlobStore.DeleteAsync(blobName);
    (await postgresBlobStore.OpenReadAsync(blobName)).ShouldBeNull();
    await using MemoryStream memoryStream = new(body);
    (await postgresBlobStore.PutAsync(blobName, memoryStream, new BlobPutPolicy(1, "text/plain", static (_, _) => true)))
      .ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists));
  }

  public static async Task Blob_store_preserves_receipts_and_retires_deleted_names()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    PostgresBlobStore postgresBlobStore = new(postgresDbContext, "feedback", System.TimeProvider.System);
    var blobName = BlobName.Create($"{Guid.NewGuid():N}", $"{Guid.NewGuid():N}");
    BlobPutPolicy blobPutPolicy = new(10, "image/png", static (_, _) => true);
    async Task<BlobPutResult> PutAsync(byte[] content)
    {
      await using MemoryStream memoryStream = new(content);
      return await postgresBlobStore.PutAsync(blobName, memoryStream, blobPutPolicy);
    }

    (await PutAsync([1, 2, 3])).ShouldBeOfType<BlobPutResult.Accepted>();
    (await PutAsync([4, 5])).ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists));
    postgresDbContext.ChangeTracker.Entries().ShouldBeEmpty("put leaves no bytes tracked on a scoped context");

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    await using (Stream? stream = await new PostgresBlobStore(readPostgresDbContext, "feedback", System.TimeProvider.System).OpenReadAsync(blobName))
    {
      stream.ShouldNotBeNull();
      await using MemoryStream copyMemoryStream = new();
      await stream.CopyToAsync(copyMemoryStream);
      copyMemoryStream.ToArray().ShouldBe(new byte[] { 1, 2, 3 });
    }

    await postgresBlobStore.DeleteAsync(blobName);
    await postgresBlobStore.DeleteAsync(blobName);
    (await new PostgresBlobStore(readPostgresDbContext, "feedback", System.TimeProvider.System).OpenReadAsync(blobName)).ShouldBeNull();
    (await PutAsync([6])).ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists));
  }

  public static async Task Download_of_a_row_without_bytes_is_a_404_no_longer_available()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    PrincipalId ownerPrincipalId = PrincipalId.New();
    var orphanFeedbackAttachment = FeedbackAttachment.Create(ownerPrincipalId, "pasted.png", "image/png", 10, DateTimeOffset.UtcNow);
    await new EfFeedbackAttachmentStore(postgresDbContext).AddAsync(orphanFeedbackAttachment);

    SharedProblemDetails sharedProblemDetails = (await DownloadHandler(postgresDbContext, ownerPrincipalId).Handle(
        new DownloadQuery { FeedbackAttachmentId = orphanFeedbackAttachment.Id },
        CancellationToken.None))
      .Match(_ => throw new InvalidOperationException("Expected a problem"), sharedProblemDetails => sharedProblemDetails);
    sharedProblemDetails.Status.ShouldBe(404);
    sharedProblemDetails.Title.ShouldBe("Attachment no longer available");
    (await new EfFeedbackAttachmentStore(postgresDbContext).FindAsync(orphanFeedbackAttachment.Id)).ShouldNotBeNull("the orphan row is left as it is");
  }

  private static DownloadFeedbackAttachment.Handler DownloadHandler(PostgresDbContext postgresDbContext, PrincipalId principalId)
  {
    StubCurrentPrincipalAccessor stubCurrentPrincipalAccessor = new(principalId);
    NoPermissions noPermissions = new();
    return new(
      stubCurrentPrincipalAccessor,
      new EfFeedbackAttachmentStore(postgresDbContext),
      new PostgresBlobStore(postgresDbContext, "feedback", System.TimeProvider.System),
      new CallerPermissionCheck(
        stubCurrentPrincipalAccessor,
        noPermissions,
        new NoAgentScopes(),
        new DelegatedPermissionEvaluator(noPermissions, new NoAgentDelegations())));
  }

  private sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
  {
    private readonly PrincipalId PrincipalId;

    public StubCurrentPrincipalAccessor(PrincipalId principalId) => PrincipalId = principalId;

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(PrincipalId);
  }

  private sealed class NoAgentScopes : IAgentPermissionScopeSource
  {
    public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) => null;
  }

  private sealed class NoAgentDelegations : IAgentDelegationSource
  {
    public Task<AgentDelegation?> FindActiveAsync(
      PrincipalId actorPrincipalId,
      PrincipalId subjectPrincipalId,
      CancellationToken cancellationToken = default) => Task.FromResult<AgentDelegation?>(null);

    public Task<AgentDelegation?> GetActiveAsync(DelegationId delegationId, CancellationToken cancellationToken = default) =>
      Task.FromResult<AgentDelegation?>(null);

    public Task RecordUseAsync(AgentDelegation agentDelegation, CancellationToken cancellationToken = default) =>
      Task.CompletedTask;
  }

  private sealed class NoPermissions : IPermissionEvaluator
  {
    public Task<bool> HasPermissionAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      string permissionId,
      CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task<IReadOnlyList<string>> GetPermissionsAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);
  }

  private static async Task<PostgresDbContext> CreateContextAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(postgresTestAvailability.ConnectionString, PostgresRetryPolicy.Configure)
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
