#region Purpose
// Exercise the production retry strategy after Postgres commits but the caller loses the reply.
#endregion

namespace PostgresSaveRetry_;

internal class Postgres_save_retry
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Postgres_save_retry>();

  private sealed class LostReplyInterceptor : DbTransactionInterceptor
  {
    public int Commits { get; private set; }

    public override Task TransactionCommittedAsync(
      DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
      if (++Commits == 1)
      {
        throw new NpgsqlException("Lost commit reply", new IOException());
      }

      return base.TransactionCommittedAsync(transaction, eventData, cancellationToken);
    }
  }

  private static async Task LoseReplyAsync(string connection, Func<PostgresDbContext, Task> write)
  {
    LostReplyInterceptor lostReplyInterceptor = new();
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connection, PostgresRetryPolicy.Configure)
      .AddInterceptors(lostReplyInterceptor)
      .Options);
    await write(postgresDbContext);
    lostReplyInterceptor.Commits.ShouldBe(1);
  }

  public static async Task Blob_put_returns_the_original_receipt_after_a_lost_reply()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    var blobName = BlobName.Create("owner", "lost");
    await LoseReplyAsync(connection, async postgresDbContext =>
    {
      PostgresBlobStore postgresBlobStore = new(postgresDbContext, "feedback", System.TimeProvider.System);
      await using MemoryStream memoryStream = new([1]);
      (await postgresBlobStore.PutAsync(blobName, memoryStream, new BlobPutPolicy(1, "text/plain", static (_, _) => true)))
        .ShouldBeOfType<BlobPutResult.Accepted>();
    });
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    (await readPostgresDbContext.FeedbackAttachmentBytesDbSet.SingleAsync()).StorageKey.ShouldBe("feedback/owner/lost");
  }

  public static async Task Feedback_is_filed_once()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    FeedbackItem feedbackItem = FeedbackItem.File(PrincipalId.New(), FeedbackKind.Complaint, "Title", "Body", DateTimeOffset.UtcNow);
    await LoseReplyAsync(connection, postgresDbContext => new EfFeedbackStore(postgresDbContext).AddAsync(feedbackItem));
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    (await readPostgresDbContext.FeedbackItemsDbSet.SingleAsync()).Id.ShouldBe(feedbackItem.Id);
    FeedbackItem staleFeedbackItem = (await new EfFeedbackStore(readPostgresDbContext).FindAsync(feedbackItem.Id)).ShouldNotBeNull();
    feedbackItem.AddFilerReply(feedbackItem.OwnerPrincipalId, "Follow up", DateTimeOffset.UtcNow);
    await LoseReplyAsync(connection, async postgresDbContext => (await new EfFeedbackStore(postgresDbContext).UpdateAsync(feedbackItem)).ShouldBeTrue());
    EfFeedbackStore efFeedbackStore = new(readPostgresDbContext);
    FeedbackItem savedFeedbackItem = (await efFeedbackStore.FindAsync(feedbackItem.Id)).ShouldNotBeNull();
    savedFeedbackItem.Version.ShouldBe(1);
    savedFeedbackItem.Activity.Count.ShouldBe(1);
    staleFeedbackItem.AddFilerReply(feedbackItem.OwnerPrincipalId, "Follow up", DateTimeOffset.UtcNow);
    (await efFeedbackStore.UpdateAsync(staleFeedbackItem)).ShouldBeFalse();
    await Should.ThrowAsync<InvalidOperationException>(() => efFeedbackStore.AddAsync(savedFeedbackItem));
  }

  public static async Task Role_profile_and_link_advance_once()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    Role role = Role.Create("Auditor", "Read only");
    await LoseReplyAsync(connection, postgresDbContext => new EfRoleStore(postgresDbContext).AddAsync(role));
    role.UpdateDetails("Reviewer", "Reviews");
    await LoseReplyAsync(connection, postgresDbContext => new EfRoleStore(postgresDbContext).UpdateAsync(role));

    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    await LoseReplyAsync(connection, postgresDbContext => new EfProfileStore(postgresDbContext).AddAsync(profile));
    profile.Rename("Grace");
    await LoseReplyAsync(connection, postgresDbContext => new EfProfileStore(postgresDbContext).UpdateAsync(profile));

    AgentHumanLink agentHumanLink = AgentHumanLink.Create(PrincipalId.New(), PrincipalId.New());
    await LoseReplyAsync(connection, postgresDbContext => new EfAgentHumanLinkStore(postgresDbContext).AddAsync(agentHumanLink));
    agentHumanLink.Approve();
    await LoseReplyAsync(connection, postgresDbContext => new EfAgentHumanLinkStore(postgresDbContext).UpdateAsync(agentHumanLink));

    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    (await readPostgresDbContext.RolesDbSet.SingleAsync(storedRole => storedRole.Id == role.Id)).Version.ShouldBe(1);
    (await readPostgresDbContext.ProfilesDbSet.SingleAsync()).Version.ShouldBe(1);
    (await readPostgresDbContext.AgentHumanLinksDbSet.SingleAsync()).Version.ShouldBe(1);
  }

  public static async Task Settings_reject_another_call_with_the_same_version_and_content()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    SiteSettings siteSettings = SiteSettings.Create();
    await LoseReplyAsync(connection, postgresDbContext => new EfSiteSettingsStore(postgresDbContext).AddAsync(siteSettings));
    siteSettings.SetAssistantEnabled(false);
    await LoseReplyAsync(connection, postgresDbContext => new EfSiteSettingsStore(postgresDbContext).UpdateAsync(siteSettings));
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    EfSiteSettingsStore efSiteSettingsStore = new(readPostgresDbContext);
    (await efSiteSettingsStore.GetAsync()).ShouldNotBeNull().Version.ShouldBe(1);
    await Should.ThrowAsync<ConcurrencyConflictException>(() => efSiteSettingsStore.UpdateAsync(siteSettings));
  }

  public static async Task First_passkey_registration_reaches_the_administrator_claim()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    Principal principal = Principal.Create(PrincipalKind.Human);
    Credential credential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [2]);
    await LoseReplyAsync(connection, postgresDbContext => new EfPrincipalStore(postgresDbContext).AddPrincipalAsync(principal));
    await LoseReplyAsync(connection, postgresDbContext => new EfPrincipalStore(postgresDbContext).AddCredentialAsync(credential));

    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    EfPrincipalRoleStore efPrincipalRoleStore = new(readPostgresDbContext);
    (await efPrincipalRoleStore.TryClaimFirstAdministratorAsync(principal.Id)).ShouldBeTrue();
    (await efPrincipalRoleStore.GetRoleIdsAsync(principal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
    EfPrincipalStore efPrincipalStore = new(readPostgresDbContext);
    Principal storedPrincipal = (await efPrincipalStore.GetPrincipalAsync(principal.Id)).ShouldNotBeNull();
    storedPrincipal.SetDisplayName("Ada");
    await LoseReplyAsync(connection, postgresDbContext => new EfPrincipalStore(postgresDbContext).UpdatePrincipalAsync(storedPrincipal));
    credential.Rename("Laptop");
    await LoseReplyAsync(connection, postgresDbContext => new EfPrincipalStore(postgresDbContext).UpdateCredentialAsync(credential));
    (await efPrincipalStore.GetPrincipalAsync(principal.Id)).ShouldNotBeNull().Version.ShouldBe(storedPrincipal.Version + 1);
    (await efPrincipalStore.GetCredentialAsync(credential.Id)).ShouldNotBeNull().Version.ShouldBe(1);
    await Should.ThrowAsync<InvalidOperationException>(() => efPrincipalStore.AddCredentialAsync(credential));
  }

  private sealed class UploadPrincipalAccessor(PrincipalId principalId) : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(principalId);
  }

  public static async Task Upload_keeps_the_file_and_only_the_first_link_succeeds()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    PrincipalId ownerPrincipalId = PrincipalId.New();
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    PostgresBlobStore postgresBlobStore = new(readPostgresDbContext, "feedback", System.TimeProvider.System);
    await LoseReplyAsync(connection, async postgresDbContext =>
    {
      UploadFeedbackAttachment.Handler handler = new(new UploadPrincipalAccessor(ownerPrincipalId),
        new EfFeedbackAttachmentStore(postgresDbContext), postgresBlobStore,
        NullLogger<UploadFeedbackAttachment.Handler>.Instance);
      await using MemoryStream contentMemoryStream = new("hello"u8.ToArray());
      (await handler.Handle(new TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment.Command
      {
        FileName = "notes.txt", ContentType = "text/plain", ContentStream = contentMemoryStream
      }, CancellationToken.None)).IsT0.ShouldBeTrue();
    });

    FeedbackAttachment feedbackAttachment = await readPostgresDbContext.FeedbackAttachmentsDbSet.SingleAsync();
    (await postgresBlobStore.ExistsAsync(FeedbackAttachmentContent.Name(feedbackAttachment.StorageKey))).ShouldBeTrue();
    FeedbackItem feedbackItem = FeedbackItem.File(ownerPrincipalId, FeedbackKind.Complaint, "Title", "Body", DateTimeOffset.UtcNow);
    await new EfFeedbackStore(readPostgresDbContext).AddAsync(feedbackItem);
    await LoseReplyAsync(connection, async postgresDbContext =>
      (await new EfFeedbackAttachmentStore(postgresDbContext).TryLinkAsync(feedbackAttachment.Id, ownerPrincipalId, feedbackItem.Id)).ShouldBeTrue());
    (await new EfFeedbackAttachmentStore(readPostgresDbContext).TryLinkAsync(feedbackAttachment.Id, ownerPrincipalId, feedbackItem.Id)).ShouldBeFalse();
  }

  public static async Task Expiry_returns_the_storage_key_after_a_lost_delete_reply()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    EfFeedbackAttachmentStore efFeedbackAttachmentStore = new(readPostgresDbContext);
    DateTimeOffset cutoff = DateTimeOffset.UtcNow;
    FeedbackAttachment feedbackAttachment = FeedbackAttachment.Create(PrincipalId.New(), "lost.txt", "text/plain", 5, cutoff.AddDays(-1));
    await efFeedbackAttachmentStore.AddAsync(feedbackAttachment);
    await LoseReplyAsync(connection, async postgresDbContext =>
    {
      IReadOnlyList<FeedbackAttachment> removed = await new EfFeedbackAttachmentStore(postgresDbContext)
        .RemoveExpiredUnlinkedAsync(feedbackAttachment.OwnerPrincipalId, cutoff);
      removed.Single().StorageKey.ShouldBe(feedbackAttachment.StorageKey);
    });
    (await efFeedbackAttachmentStore.FindAsync(feedbackAttachment.Id)).ShouldBeNull();
  }

  public static async Task Scope_replacement_and_avatar_deletion_commit_once()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    PrincipalId principalId = PrincipalId.New();
    EfPrincipalAgentScopeStore efPrincipalAgentScopeStore = new(readPostgresDbContext);
    await efPrincipalAgentScopeStore.SetScopesAsync(principalId, ["read"]);
    await LoseReplyAsync(connection, postgresDbContext =>
      new EfPrincipalAgentScopeStore(postgresDbContext).SetScopesAsync(principalId, ["write"]));
    (await efPrincipalAgentScopeStore.GetScopesAsync(principalId)).Single().ShouldBe("write");

    Profile profile = Profile.Create("Ada", "en-US", "US", "dark");
    await new EfProfileStore(readPostgresDbContext).AddAsync(profile);
    EfProfileAvatarStore efProfileAvatarStore = new(readPostgresDbContext);
    await efProfileAvatarStore.SaveAsync(new StoredProfileAvatar(profile.Id, "image/png", "abcdef0123456789", [1, 2, 3], DateTimeOffset.UtcNow));
    await LoseReplyAsync(connection, postgresDbContext => new EfProfileAvatarStore(postgresDbContext).DeleteAsync(profile.Id));
    (await efProfileAvatarStore.GetAsync(profile.Id)).ShouldBeNull();
  }

  public static async Task Site_secret_preserves_insert_replace_and_clear_results()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    PrincipalId principalId = PrincipalId.New();
    EphemeralDataProtectionProvider ephemeralDataProtectionProvider = new();
    EfProtectedSecretStore Store(PostgresDbContext postgresDbContext) =>
      new(postgresDbContext, ephemeralDataProtectionProvider, NullLogger<EfProtectedSecretStore>.Instance);

    await LoseReplyAsync(connection, async postgresDbContext =>
      (await Store(postgresDbContext).SetAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose,
        "first", "irst", principalId, DateTimeOffset.UtcNow, default)).ShouldBe(ProtectedSecretWrite.Inserted));
    await LoseReplyAsync(connection, async postgresDbContext =>
      (await Store(postgresDbContext).SetAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose,
        "second", "cond", principalId, DateTimeOffset.UtcNow, default)).ShouldBe(ProtectedSecretWrite.Replaced));
    await using PostgresDbContext readPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    (await Store(readPostgresDbContext).UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, default)).ShouldBe("second");
    await LoseReplyAsync(connection, async postgresDbContext =>
      (await Store(postgresDbContext).ClearAsync(SiteChatTargetNames.Name, default)).ShouldBeTrue());
    (await Store(readPostgresDbContext).FindAsync(SiteChatTargetNames.Name, default)).ShouldBeNull();
  }

  private sealed class CompetingCommitInterceptor(Func<Task> compete) : DbTransactionInterceptor
  {
    public bool RolledBack { get; private set; }

    public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
      DbTransaction transaction, TransactionEventData eventData, InterceptionResult result,
      CancellationToken cancellationToken = default)
    {
      if (RolledBack)
      {
        return await base.TransactionCommittingAsync(transaction, eventData, result, cancellationToken);
      }

      await transaction.RollbackAsync(cancellationToken);
      RolledBack = true;
      await compete();
      throw new NpgsqlException("Connection lost before commit", new IOException());
    }
  }

  public static async Task Aborted_update_cannot_claim_an_identical_competing_commit()
  {
    string connection = await RoleStore_.Ef.RoleDatabase.CreateAsync();
    await using PostgresDbContext otherPostgresDbContext = RoleStore_.Ef.RoleDatabase.Context(connection);
    EfSiteSettingsStore otherEfSiteSettingsStore = new(otherPostgresDbContext);
    SiteSettings siteSettings = SiteSettings.Create(assistantEnabled: false);
    await otherEfSiteSettingsStore.AddAsync(siteSettings);
    siteSettings.SetAssistantEnabled(true);
    CompetingCommitInterceptor competingCommitInterceptor = new(() => otherEfSiteSettingsStore.UpdateAsync(siteSettings));
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connection, PostgresRetryPolicy.Configure)
      .AddInterceptors(competingCommitInterceptor)
      .Options);
    await Should.ThrowAsync<ConcurrencyConflictException>(() => new EfSiteSettingsStore(postgresDbContext).UpdateAsync(siteSettings));
    competingCommitInterceptor.RolledBack.ShouldBeTrue();
    (await otherEfSiteSettingsStore.GetAsync()).ShouldNotBeNull().Version.ShouldBe(1);
  }
}
