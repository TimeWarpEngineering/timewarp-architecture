#region Purpose
// Shared fakes for the feedback triage runfiles: a Postgres-backed world, principal accessor, counting directory, mail capture.
#endregion

#region Design
// TriageCountingDirectory: The real ProfileDirectory, counting batch calls so a test can prove one per page.
#endregion

namespace TimeWarp.Architecture.Features.Feedback
{
  using static Shouldly.ShouldBeBooleanExtensions;
  using CallerPermissionCheckFactory = TimeWarp.Architecture.Authorization.CallerPermissionCheckFactory;
  using EmailMessage = TimeWarp.Mail.EmailMessage;
  using EmailSendResult = TimeWarp.Mail.EmailSendResult;
  using EmailSendStatus = TimeWarp.Mail.EmailSendStatus;
  using FeedbackAttachment = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackAttachment;
  using FeedbackItem = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackItem;
  using FeedbackOwnerNames = TimeWarp.Architecture.Features.Feedback.Application.FeedbackOwnerNames;
  using IAgentPermissionScopeSource = TimeWarp.Architecture.Authorization.IAgentPermissionScopeSource;
  using IAppBaseUrlAccessor = TimeWarp.Mail.IAppBaseUrlAccessor;
  using ICurrentPrincipalAccessor = TimeWarp.Architecture.Abstractions.ICurrentPrincipalAccessor;
  using IEmailSender = TimeWarp.Mail.IEmailSender;
  using InMemoryPrincipalStore = TimeWarp.Identity.InMemoryPrincipalStore;
  using InMemoryProfileStore = TimeWarp.Architecture.Features.Profiles.Application.InMemoryProfileStore;
  using InMemoryRolePermissionStore = TimeWarp.Architecture.Features.Admin.Roles.Application.InMemoryRolePermissionStore;
  using InMemoryRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.InMemoryRoleStore;
  using IProfileDirectory = TimeWarp.Architecture.Abstractions.IProfileDirectory;
  using Options = Microsoft.Extensions.Options.Options;
  using PermissionEvaluator = TimeWarp.Architecture.Authorization.PermissionEvaluator;
  using PrincipalId = TimeWarp.Identity.PrincipalId;
  using Profile = TimeWarp.Architecture.Features.Profiles.Domain.Profile;
  using ProfileDirectory = TimeWarp.Architecture.Features.Profiles.Application.ProfileDirectory;
  using ProfileDirectoryEntry = TimeWarp.Architecture.Abstractions.ProfileDirectoryEntry;
  using ProfileEmailLookup = TimeWarp.Architecture.Features.Profiles.Application.ProfileEmailLookup;
  using ProfileId = TimeWarp.Architecture.Features.Profiles.Domain.ProfileId;
  using Role = TimeWarp.Architecture.Features.Admin.Roles.Domain.Role;
  using RolePermissionSeed = TimeWarp.Architecture.Authorization.RolePermissionSeed;
  using SharedProblemDetails = TimeWarp.Foundation.Types.SharedProblemDetails;
  using AddNoteContract = TimeWarp.Architecture.Features.Feedback.AddFeedbackNote;
  using AddNoteHandler = TimeWarp.Architecture.Features.Feedback.Application.AddFeedbackNote.Handler;
  using AdminGetHandler = TimeWarp.Architecture.Features.Feedback.Application.GetFeedbackForAdmin.Handler;
  using AdminListContract = TimeWarp.Architecture.Features.Feedback.ListFeedback;
  using AdminListHandler = TimeWarp.Architecture.Features.Feedback.Application.ListFeedback.Handler;
  using ChangeStatusContract = TimeWarp.Architecture.Features.Feedback.ChangeFeedbackStatus;
  using ChangeStatusHandler = TimeWarp.Architecture.Features.Feedback.Application.ChangeFeedbackStatus.Handler;
  using ContractSeverity = TimeWarp.Architecture.Features.Feedback.FeedbackSeverity;
  using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
  using DomainKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind;
  using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;
  using FilerGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedback;
  using FilerGetHandler = TimeWarp.Architecture.Features.Feedback.Application.GetFeedback.Handler;
  using FilerListContract = TimeWarp.Architecture.Features.Feedback.ListMyFeedback;
  using FilerListHandler = TimeWarp.Architecture.Features.Feedback.Application.ListMyFeedback.Handler;
  using FilerReplyHandler = TimeWarp.Architecture.Features.Feedback.Application.ReplyAsFiler.Handler;
  using ReplyHandler = TimeWarp.Architecture.Features.Feedback.Application.ReplyToFeedback.Handler;
  using SetSeverityContract = TimeWarp.Architecture.Features.Feedback.SetFeedbackSeverity;
  using SetSeverityHandler = TimeWarp.Architecture.Features.Feedback.Application.SetFeedbackSeverity.Handler;

  internal sealed class TriageWorld
  {
    private readonly FeedbackTestStores FeedbackTestStores = new();

    public PostgresFeedbackTestStore PostgresFeedbackTestStore => FeedbackTestStores.PostgresFeedbackTestStore;
    public PostgresFeedbackAttachmentTestStore PostgresFeedbackAttachmentTestStore => FeedbackTestStores.PostgresFeedbackAttachmentTestStore;
    public PostgresFeedbackAttachmentBlobTestStore PostgresFeedbackAttachmentBlobTestStore => FeedbackTestStores.PostgresFeedbackAttachmentBlobTestStore;
    public InMemoryProfileStore InMemoryProfileStore { get; } = new();
    public ProfileEmailLookup ProfileEmailLookup { get; }
    public TriageCountingDirectory TriageCountingDirectory { get; }
    public TriageMailCapture TriageMailCapture { get; } = new();
    public InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
    public PrincipalId FilerPrincipalId { get; } = PrincipalId.New();
    public PrincipalId AdminPrincipalId { get; } = PrincipalId.New();
    private readonly IEmailSender EmailSender;
    private readonly TriageBaseUrl TriageBaseUrl = new(new Uri("https://app.example"));
    private readonly InMemoryPrincipalRoleStore InMemoryPrincipalRoleStore = new();
    private readonly TriageHeldAgentScopes TriageHeldAgentScopes = new();
    private readonly PermissionEvaluator PermissionEvaluator;

    public TriageWorld(IEmailSender? emailSender = null, bool grantProfilesRead = true)
    {
      ProfileEmailLookup = new ProfileEmailLookup(InMemoryProfileStore);
      TriageCountingDirectory = new TriageCountingDirectory(new ProfileDirectory(InMemoryProfileStore));
      EmailSender = emailSender ?? TriageMailCapture;
      InMemoryPrincipalRoleStore.SetRoleIdsAsync(AdminPrincipalId, [RoleIds.AdministratorRoleId]).GetAwaiter().GetResult();
      InMemoryRoleStore roleAggregatesInMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(roleAggregatesInMemoryRoleStore);
      if (!grantProfilesRead)
      {
        Role administratorRole = roleAggregatesInMemoryRoleStore.FindAsync(RoleIds.AdministratorRoleId).GetAwaiter().GetResult()!;
        administratorRole.SetPermissions(
          RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].Where(static id => id != PermissionIds.AdminProfilesRead));
        roleAggregatesInMemoryRoleStore.UpdateAsync(administratorRole).GetAwaiter().GetResult();
      }

      EffectiveRolesResolver effectiveRolesResolver = new(
        InMemoryPrincipalRoleStore,
        Options.Create(new BootstrapAdministratorOptions { BootstrapAdministratorPrincipalIds = [] }),
        InMemoryPrincipalStore);
      PermissionEvaluator = new PermissionEvaluator(effectiveRolesResolver, inMemoryRolePermissionStore, TriageHeldAgentScopes);
    }

    public void HoldAgentScopes(PrincipalId principalId, params string[] scopes) =>
      TriageHeldAgentScopes.Hold(principalId, scopes);

    public void ReleaseAgentScopes(PrincipalId principalId) => TriageHeldAgentScopes.Release(principalId);

    public async Task<FeedbackAttachment> LinkAttachmentAsync(FeedbackItem feedbackItem, string fileName, bool storeBytes)
    {
      var feedbackAttachment = FeedbackAttachment.Create(feedbackItem.OwnerPrincipalId, fileName, "image/png", 4, DateTimeOffset.UtcNow);
      if (storeBytes)
      {
        await PostgresFeedbackAttachmentBlobTestStore.PutAsync(feedbackAttachment.StorageKey, [1, 2, 3, 4], "image/png");
      }

      await PostgresFeedbackAttachmentTestStore.AddAsync(feedbackAttachment);
      (await PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachment.Id, feedbackItem.OwnerPrincipalId, feedbackItem.Id)).ShouldBeTrue();
      return feedbackAttachment;
    }

    public static DateTimeOffset Day(int day) => new(2026, 10, day, 0, 0, 0, TimeSpan.Zero);

    public async Task<FeedbackItem> AddAsync(PrincipalId ownerPrincipalId, int day, DomainKind feedbackKind = DomainKind.BugReport)
    {
      FeedbackItem feedbackItem = Filed(ownerPrincipalId, Day(day), feedbackKind);
      await PostgresFeedbackTestStore.AddAsync(feedbackItem);
      return feedbackItem;
    }

    public static FeedbackItem Filed(PrincipalId ownerPrincipalId, DateTimeOffset filedAt, DomainKind feedbackKind = DomainKind.BugReport) =>
      FeedbackItem.File(ownerPrincipalId, feedbackKind, "Export failed", "Nothing came back.", filedAt);

    public async Task<FeedbackItem> AddTitledAsync(
      string title,
      DomainKind feedbackKind,
      int day,
      DomainStatus feedbackStatus = DomainStatus.New)
    {
      FeedbackItem feedbackItem = FeedbackItem.File(PrincipalId.New(), feedbackKind, title, "Body", Day(day));
      if (feedbackStatus != DomainStatus.New)
      {
        feedbackItem.ChangeStatus(feedbackStatus, AdminPrincipalId, Day(day));
      }

      await PostgresFeedbackTestStore.AddAsync(feedbackItem);
      return feedbackItem;
    }

    public async Task<FeedbackItemId[]> SortedIdsAsync(FeedbackListSortColumn sortByFeedbackListSortColumn, bool descending) =>
      [
        .. (await ListAsync(new AdminListContract.Query { IncludeClosed = true, SortByFeedbackListSortColumn = sortByFeedbackListSortColumn, SortDescending = descending }))
          .Items.Select(item => item.FeedbackItemId)
      ];

    public async Task AddProfileAsync(PrincipalId principalId, string displayName)
    {
      Profile profile = Profile.Create(ProfileId.From(principalId.Value), displayName, "en-US", "US", "dark");
      await InMemoryProfileStore.AddAsync(profile);
    }

    public FeedbackOwnerNames OwnerNames(PrincipalId? principalId)
    {
      TriagePrincipalAccessor triagePrincipalAccessor = new(principalId);
      return new(
        CallerPermissionCheckFactory.Create(triagePrincipalAccessor, PermissionEvaluator, TriageHeldAgentScopes),
        TriageCountingDirectory, InMemoryPrincipalStore);
    }

    public async Task SetFilerEmailAsync(string email)
    {
      Profile profile = Profile.Create(ProfileId.From(FilerPrincipalId.Value), "Ada Lovelace", "en-US", "US", "dark");
      profile.SetEmail(email);
      await InMemoryProfileStore.AddAsync(profile);
    }

    public AdminListHandler AdminList() => new(PostgresFeedbackTestStore, OwnerNames(AdminPrincipalId));

    public AdminGetHandler AdminGet() => new(PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore, ProfileEmailLookup, OwnerNames(AdminPrincipalId));

    public ChangeStatusHandler ChangeStatus(PrincipalId? principalId) =>
      new(new TriagePrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore, ProfileEmailLookup, OwnerNames(principalId), EmailSender, TriageBaseUrl,
        Microsoft.Extensions.Logging.Abstractions.NullLogger<ChangeStatusHandler>.Instance);

    public ReplyHandler Reply(PrincipalId? principalId) =>
      new(new TriagePrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore, ProfileEmailLookup, OwnerNames(principalId), EmailSender, TriageBaseUrl,
        Microsoft.Extensions.Logging.Abstractions.NullLogger<ReplyHandler>.Instance);

    public ReplyHandler Reply() => Reply(AdminPrincipalId);

    public AddNoteHandler Note(PrincipalId? principalId) =>
      new(new TriagePrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore, ProfileEmailLookup, OwnerNames(principalId));

    public AddNoteHandler Note() => Note(AdminPrincipalId);

    public SetSeverityHandler SetSeverity(PrincipalId? principalId) =>
      new(new TriagePrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore, ProfileEmailLookup, OwnerNames(principalId));

    public SetSeverityHandler SetSeverity() => SetSeverity(AdminPrincipalId);

    public FilerReplyHandler FilerReply(PrincipalId? principalId) =>
      new(new TriagePrincipalAccessor(principalId), PostgresFeedbackTestStore);

    public async Task<AdminListContract.Response> ListAsync(AdminListContract.Query query) =>
      (await AdminList().Handle(query, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected list success"));

    public async Task<ChangeStatusContract.Response> ChangeStatusAsync(FeedbackItemId feedbackItemId, ContractStatus feedbackStatus) =>
      (await ChangeStatus(AdminPrincipalId).Handle(new ChangeStatusContract.Command { FeedbackItemId = feedbackItemId, FeedbackStatus = feedbackStatus }, CancellationToken.None))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException($"Expected status success: {sharedProblemDetails.Detail}"));

    public async Task<SharedProblemDetails> ChangeStatusProblemAsync(FeedbackItemId feedbackItemId, ContractStatus feedbackStatus) =>
      (await ChangeStatus(AdminPrincipalId).Handle(new ChangeStatusContract.Command { FeedbackItemId = feedbackItemId, FeedbackStatus = feedbackStatus }, CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected status problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<AddNoteContract.Response> NoteAsync(FeedbackItemId feedbackItemId, string body) =>
      (await Note().Handle(new AddNoteContract.Command { FeedbackItemId = feedbackItemId, Body = body }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected note success"));

    public async Task<SetSeverityContract.Response> SetSeverityAsync(FeedbackItemId feedbackItemId, ContractSeverity feedbackSeverity) =>
      (await SetSeverity().Handle(new SetSeverityContract.Command { FeedbackItemId = feedbackItemId, FeedbackSeverity = feedbackSeverity }, CancellationToken.None))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException($"Expected severity success: {sharedProblemDetails.Detail}"));

    public async Task<SharedProblemDetails> SetSeverityProblemAsync(FeedbackItemId feedbackItemId, ContractSeverity feedbackSeverity) =>
      (await SetSeverity().Handle(new SetSeverityContract.Command { FeedbackItemId = feedbackItemId, FeedbackSeverity = feedbackSeverity }, CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected severity problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<FilerGetContract.Response> FilerGetAsync(FeedbackItemId feedbackItemId) =>
      (await new FilerGetHandler(new TriagePrincipalAccessor(FilerPrincipalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore)
          .Handle(new FilerGetContract.Query { FeedbackItemId = feedbackItemId }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected filer get success"));

    public async Task<FilerListContract.Response> FilerListAsync() =>
      (await new FilerListHandler(new TriagePrincipalAccessor(FilerPrincipalId), PostgresFeedbackTestStore, ProfileEmailLookup)
          .Handle(new FilerListContract.Query(), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected filer list success"));
  }

  internal sealed class TriagePrincipalAccessor : ICurrentPrincipalAccessor
  {
    private readonly PrincipalId? PrincipalId;

    public TriagePrincipalAccessor(PrincipalId? principalId) => PrincipalId = principalId;

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult(PrincipalId);
  }

  internal sealed class TriageCountingDirectory : IProfileDirectory
  {
    private readonly IProfileDirectory InnerProfileDirectory;

    public TriageCountingDirectory(IProfileDirectory innerProfileDirectory) => InnerProfileDirectory = innerProfileDirectory;

    public List<PrincipalId[]> Batches { get; } = [];

    public Task<IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry>> FindManyAsync(
      IReadOnlyCollection<PrincipalId> principalIds,
      CancellationToken cancellationToken = default)
    {
      Batches.Add([.. principalIds]);
      return InnerProfileDirectory.FindManyAsync(principalIds, cancellationToken);
    }

    public ProfileDirectoryEntry DefaultFor(TimeWarp.Identity.Principal principal) => InnerProfileDirectory.DefaultFor(principal);
  }

  internal sealed class TriageHeldAgentScopes : IAgentPermissionScopeSource
  {
    private readonly Dictionary<Guid, IReadOnlyList<string>> Scopes = [];

    public void Hold(PrincipalId principalId, params string[] scopes) =>
      Scopes[principalId.Value] = scopes;

    public void Release(PrincipalId principalId) => Scopes.Remove(principalId.Value);

    public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) =>
      Scopes.TryGetValue(principalId.Value, out IReadOnlyList<string>? scopes) ? scopes : null;
  }

  internal sealed class TriageMailCapture(EmailSendStatus emailSendStatus = EmailSendStatus.Accepted) : IEmailSender
  {
    public List<EmailMessage> Messages { get; } = [];

    public Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      Messages.Add(emailMessage);
      return Task.FromResult(new EmailSendResult(emailSendStatus, emailSendStatus == EmailSendStatus.Accepted ? "<test@localhost>" : null));
    }
  }

  internal sealed class TriageBrokenMail : IEmailSender
  {
    public Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default) =>
      throw new InvalidOperationException("Mail transport is down");
  }

  internal sealed class TriageBaseUrl : IAppBaseUrlAccessor
  {
    private readonly Uri? BaseUrlUri;

    public TriageBaseUrl(Uri? baseUrlUri) => BaseUrlUri = baseUrlUri;

    public Uri? GetBaseUrl() => BaseUrlUri;
  }
}
