#region Purpose
// Shared fakes for the feedback attachment runfiles: a Postgres-backed world, racing store, undeletable blob store, and stub lookups.
#endregion

#region Design
// CommitThenThrow: Commit the contested link, then throw, instead of losing it to another item.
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
  using FixedAgentDelegationSource = TimeWarp.Architecture.Authorization.FixedAgentDelegationSource;
  using FixedCallerAccessor = TimeWarp.Architecture.Authorization.FixedCallerAccessor;
  using IAgentPermissionScopeSource = TimeWarp.Architecture.Authorization.IAgentPermissionScopeSource;
  using IAppBaseUrlAccessor = TimeWarp.Mail.IAppBaseUrlAccessor;
  using IAppVersionAccessor = TimeWarp.Architecture.Versioning.IAppVersionAccessor;
  using ICurrentPrincipalAccessor = TimeWarp.Architecture.Abstractions.ICurrentPrincipalAccessor;
  using IEmailSender = TimeWarp.Mail.IEmailSender;
  using IFeedbackAttachmentBlobStore = TimeWarp.Architecture.Features.Feedback.Application.IFeedbackAttachmentBlobStore;
  using IFeedbackAttachmentStore = TimeWarp.Architecture.Features.Feedback.Application.IFeedbackAttachmentStore;
  using IPermissionEvaluator = TimeWarp.Architecture.Authorization.IPermissionEvaluator;
  using IProfileEmailLookup = TimeWarp.Architecture.Abstractions.IProfileEmailLookup;
  using PrincipalId = TimeWarp.Identity.PrincipalId;
  using SharedProblemDetails = TimeWarp.Foundation.Types.SharedProblemDetails;
  using ContractKind = TimeWarp.Architecture.Features.Feedback.FeedbackKind;
  using DownloadHandler = TimeWarp.Architecture.Features.Feedback.Application.DownloadFeedbackAttachment.Handler;
  using GetHandler = TimeWarp.Architecture.Features.Feedback.Application.GetFeedback.Handler;
  using RemoveHandler = TimeWarp.Architecture.Features.Feedback.Application.RemoveFeedbackAttachment.Handler;
  using SubmitHandler = TimeWarp.Architecture.Features.Feedback.Application.SubmitFeedback.Handler;
  using UploadHandler = TimeWarp.Architecture.Features.Feedback.Application.UploadFeedbackAttachment.Handler;

  internal sealed class AttachmentWorld
  {
    internal static readonly byte[] Png = Convert.FromBase64String(
      "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private readonly FeedbackTestStores FeedbackTestStores = new();

    public PostgresFeedbackTestStore PostgresFeedbackTestStore => FeedbackTestStores.PostgresFeedbackTestStore;
    public PostgresFeedbackAttachmentTestStore PostgresFeedbackAttachmentTestStore => FeedbackTestStores.PostgresFeedbackAttachmentTestStore;
    public PostgresFeedbackAttachmentBlobTestStore PostgresFeedbackAttachmentBlobTestStore => FeedbackTestStores.PostgresFeedbackAttachmentBlobTestStore;
    public AttachmentGrantingPermissionEvaluator AttachmentGrantingPermissionEvaluator { get; } = new();
    public AttachmentHeldAgentCallers AttachmentHeldAgentCallers { get; } = new();
    public PrincipalId OwnerPrincipalId { get; } = PrincipalId.New();
    public IFeedbackAttachmentBlobStore? UploadFeedbackAttachmentBlobStore { get; set; }

    public async Task<FeedbackItemId> FileItemAsync()
    {
      FeedbackItem feedbackItem = FeedbackItem.File(OwnerPrincipalId, Domain.FeedbackKind.Complaint, "Elsewhere", "Body", DateTimeOffset.UtcNow);
      await PostgresFeedbackTestStore.AddAsync(feedbackItem);
      return feedbackItem.Id;
    }

    public async Task<FeedbackAttachmentId> UploadAsync(PrincipalId principalId, string fileName, string contentType, byte[] content)
    {
      UploadFeedbackAttachment.Response response = (await UploadAs(principalId).Handle(
          new UploadFeedbackAttachment.Command
          {
            FileName = fileName,
            ContentType = contentType,
            ContentStream = new MemoryStream(content),
          },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected upload success"));
      return response.FeedbackAttachmentId;
    }

    public async Task<SharedProblemDetails> UploadProblemAsync(
      PrincipalId principalId,
      string fileName,
      string contentType,
      byte[] content) =>
      (await UploadAs(principalId).Handle(
          new UploadFeedbackAttachment.Command
          {
            FileName = fileName,
            ContentType = contentType,
            ContentStream = new MemoryStream(content),
          },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected upload problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<DownloadFeedbackAttachment.Response> DownloadAsync(PrincipalId principalId, FeedbackAttachmentId feedbackAttachmentId) =>
      (await DownloadAs(principalId).Handle(
          new DownloadFeedbackAttachment.Query { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected download success"));

    public async Task<SharedProblemDetails> DownloadProblemAsync(PrincipalId principalId, FeedbackAttachmentId feedbackAttachmentId) =>
      (await DownloadAs(principalId).Handle(
          new DownloadFeedbackAttachment.Query { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected download problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<DownloadFeedbackAttachment.Response> DownloadWithAsync(
      PrincipalId principalId,
      FeedbackAttachmentId feedbackAttachmentId,
      IPermissionEvaluator permissionEvaluator,
      IAgentPermissionScopeSource agentPermissionScopeSource) =>
      (await DownloadAs(principalId, permissionEvaluator, agentPermissionScopeSource).Handle(
          new DownloadFeedbackAttachment.Query { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected download success"));

    public async Task<SharedProblemDetails> DownloadProblemWithAsync(
      PrincipalId principalId,
      FeedbackAttachmentId feedbackAttachmentId,
      IPermissionEvaluator permissionEvaluator,
      IAgentPermissionScopeSource agentPermissionScopeSource) =>
      (await DownloadAs(principalId, permissionEvaluator, agentPermissionScopeSource).Handle(
          new DownloadFeedbackAttachment.Query { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected download problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<OneOf.OneOf<DownloadFeedbackAttachment.Response, SharedProblemDetails>> DownloadAsDelegatedAsync(
      PrincipalId subjectPrincipalId,
      FeedbackAttachmentId feedbackAttachmentId,
      params string[] grantedPermissionIds)
    {
      var actorPrincipalId = PrincipalId.New();
      var fixedAgentDelegationSource = FixedAgentDelegationSource.Granting(actorPrincipalId, subjectPrincipalId, grantedPermissionIds);
      var fixedCallerAccessor = FixedCallerAccessor.Delegated(subjectPrincipalId, actorPrincipalId, fixedAgentDelegationSource.DelegationId);
      DownloadHandler downloadHandler = new(
        fixedCallerAccessor,
        PostgresFeedbackAttachmentTestStore,
        PostgresFeedbackAttachmentBlobTestStore,
        CallerPermissionCheckFactory.Create(fixedCallerAccessor, AttachmentGrantingPermissionEvaluator, AttachmentHeldAgentCallers, fixedAgentDelegationSource));
      return await downloadHandler.Handle(
        new DownloadFeedbackAttachment.Query { FeedbackAttachmentId = feedbackAttachmentId },
        CancellationToken.None);
    }

    public async Task<SharedProblemDetails> RemoveProblemAsync(PrincipalId principalId, FeedbackAttachmentId feedbackAttachmentId) =>
      (await RemoveAs(principalId).Handle(
          new RemoveFeedbackAttachment.Command { FeedbackAttachmentId = feedbackAttachmentId },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected remove problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<SubmitFeedback.Response> SubmitAsync(PrincipalId principalId, IReadOnlyList<FeedbackAttachmentId> feedbackAttachmentIds) =>
      (await SubmitAs(principalId).Handle(Command(feedbackAttachmentIds), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected submit success"));

    public async Task SubmitThrowsAsync(PrincipalId principalId, IReadOnlyList<FeedbackAttachmentId> feedbackAttachmentIds, IFeedbackAttachmentStore feedbackAttachmentStore) =>
      _ = await SubmitAs(principalId, feedbackAttachmentStore).Handle(Command(feedbackAttachmentIds), CancellationToken.None);

    public async Task<SharedProblemDetails> SubmitProblemAsync(
      PrincipalId principalId,
      IReadOnlyList<FeedbackAttachmentId> feedbackAttachmentIds,
      IFeedbackAttachmentStore? feedbackAttachmentStore = null) =>
      (await SubmitAs(principalId, feedbackAttachmentStore).Handle(Command(feedbackAttachmentIds), CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected submit problem"), sharedProblemDetails => sharedProblemDetails);

    public async Task<GetFeedback.Response> GetAsync(PrincipalId principalId, FeedbackItemId feedbackItemId) =>
      (await GetAs(principalId).Handle(new GetFeedback.Query { FeedbackItemId = feedbackItemId }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected get success"));

    private UploadHandler UploadAs(PrincipalId principalId) =>
      new(new AttachmentStubCurrentPrincipalAccessor(principalId), PostgresFeedbackAttachmentTestStore, UploadFeedbackAttachmentBlobStore ?? PostgresFeedbackAttachmentBlobTestStore, Microsoft.Extensions.Logging.Abstractions.NullLogger<UploadHandler>.Instance);

    private DownloadHandler DownloadAs(PrincipalId principalId) =>
      DownloadAs(principalId, AttachmentGrantingPermissionEvaluator, AttachmentHeldAgentCallers);

    private DownloadHandler DownloadAs(
      PrincipalId principalId,
      IPermissionEvaluator permissionEvaluator,
      IAgentPermissionScopeSource agentPermissionScopeSource)
    {
      AttachmentStubCurrentPrincipalAccessor attachmentStubCurrentPrincipalAccessor = new(principalId);
      return new(
        attachmentStubCurrentPrincipalAccessor,
        PostgresFeedbackAttachmentTestStore,
        PostgresFeedbackAttachmentBlobTestStore,
        CallerPermissionCheckFactory.Create(attachmentStubCurrentPrincipalAccessor, permissionEvaluator, agentPermissionScopeSource));
    }

    private RemoveHandler RemoveAs(PrincipalId principalId) =>
      new(new AttachmentStubCurrentPrincipalAccessor(principalId), PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore);

    private SubmitHandler SubmitAs(PrincipalId principalId, IFeedbackAttachmentStore? feedbackAttachmentStore = null) =>
      new(
        new AttachmentStubCurrentPrincipalAccessor(principalId),
        PostgresFeedbackTestStore,
        new AttachmentNoEmail(),
        new AttachmentNoMail(),
        new AttachmentNoBaseUrl(),
        Microsoft.Extensions.Logging.Abstractions.NullLogger<SubmitHandler>.Instance,
        feedbackAttachmentStore ?? PostgresFeedbackAttachmentTestStore,
        new AttachmentNoVersion());

    private GetHandler GetAs(PrincipalId principalId) =>
      new(new AttachmentStubCurrentPrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, PostgresFeedbackAttachmentBlobTestStore);

    private static SubmitFeedback.Command Command(IReadOnlyList<FeedbackAttachmentId> feedbackAttachmentIds) => new()
    {
      FeedbackKind = ContractKind.Complaint,
      Title = "With files",
      Body = "Details",
      AttachmentIds = feedbackAttachmentIds.ToList(),
    };
  }

  internal sealed class RacingAttachmentStore : IFeedbackAttachmentStore
  {
    private readonly IFeedbackAttachmentStore InnerFeedbackAttachmentStore;
    private readonly FeedbackAttachmentId ContestedFeedbackAttachmentId;
    private readonly PrincipalId OwnerPrincipalId;
    private readonly FeedbackItemId ElsewhereFeedbackItemId;

    public bool CommitThenThrow { get; init; }

    public bool ThrowOnUnlink { get; init; }

    public RacingAttachmentStore(
      IFeedbackAttachmentStore innerFeedbackAttachmentStore,
      FeedbackAttachmentId contestedFeedbackAttachmentId,
      PrincipalId ownerPrincipalId,
      FeedbackItemId elsewhereFeedbackItemId)
    {
      InnerFeedbackAttachmentStore = innerFeedbackAttachmentStore;
      ContestedFeedbackAttachmentId = contestedFeedbackAttachmentId;
      OwnerPrincipalId = ownerPrincipalId;
      ElsewhereFeedbackItemId = elsewhereFeedbackItemId;
    }

    public Task AddAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.AddAsync(feedbackAttachment, cancellationToken);

    public Task<FeedbackAttachment?> FindAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.FindAsync(feedbackAttachmentId, cancellationToken);

    public Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
      FeedbackItemId feedbackItemId,
      CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.ListByItemAsync(feedbackItemId, cancellationToken);

    public Task<int> CountUnlinkedByOwnerAsync(PrincipalId ownerPrincipalId, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.CountUnlinkedByOwnerAsync(ownerPrincipalId, cancellationToken);

    public async Task<bool> TryLinkAsync(
      FeedbackAttachmentId feedbackAttachmentId,
      PrincipalId ownerPrincipalId,
      FeedbackItemId feedbackItemId,
      CancellationToken cancellationToken = default)
    {
      if (feedbackAttachmentId == ContestedFeedbackAttachmentId && CommitThenThrow)
      {
        (await InnerFeedbackAttachmentStore.TryLinkAsync(feedbackAttachmentId, ownerPrincipalId, feedbackItemId, cancellationToken)).ShouldBeTrue();
        throw new InvalidOperationException("link committed then threw");
      }

      if (feedbackAttachmentId == ContestedFeedbackAttachmentId)
      {
        (await InnerFeedbackAttachmentStore.TryLinkAsync(ContestedFeedbackAttachmentId, OwnerPrincipalId, ElsewhereFeedbackItemId, cancellationToken)).ShouldBeTrue();
      }

      return await InnerFeedbackAttachmentStore.TryLinkAsync(feedbackAttachmentId, ownerPrincipalId, feedbackItemId, cancellationToken);
    }

    public Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default) =>
      ThrowOnUnlink
        ? throw new InvalidOperationException("unlink failed")
        : InnerFeedbackAttachmentStore.UnlinkAllAsync(feedbackItemId, cancellationToken);

    public Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
      PrincipalId ownerPrincipalId,
      DateTimeOffset uploadedBefore,
      CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.RemoveExpiredUnlinkedAsync(ownerPrincipalId, uploadedBefore, cancellationToken);

    public Task RemoveAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentStore.RemoveAsync(feedbackAttachmentId, cancellationToken);
  }

  internal sealed class UndeletableBlobStore : IFeedbackAttachmentBlobStore
  {
    private readonly IFeedbackAttachmentBlobStore InnerFeedbackAttachmentBlobStore;

    public UndeletableBlobStore(IFeedbackAttachmentBlobStore innerFeedbackAttachmentBlobStore) => InnerFeedbackAttachmentBlobStore = innerFeedbackAttachmentBlobStore;

    public Task PutAsync(string key, byte[] content, string contentType, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentBlobStore.PutAsync(key, content, contentType, cancellationToken);

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentBlobStore.OpenReadAsync(key, cancellationToken);

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
      InnerFeedbackAttachmentBlobStore.ExistsAsync(key, cancellationToken);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
      throw new IOException("blob delete failed");
  }

  internal sealed class AttachmentSizedStream : Stream
  {
    private long Remaining;

    public AttachmentSizedStream(long length) => Remaining = length;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override int Read(byte[] buffer, int offset, int count)
    {
      if (Remaining == 0)
      {
        return 0;
      }

      int take = (int)Math.Min(count, Remaining);
      Remaining -= take;
      return take;
    }
  }

  internal sealed class AttachmentHeldAgentCallers : IAgentPermissionScopeSource
  {
    private readonly HashSet<Guid> Agents = [];

    public void Mark(PrincipalId principalId) => Agents.Add(principalId.Value);

    public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) =>
      Agents.Contains(principalId.Value) ? [] : null;
  }

  internal sealed class AttachmentHeldScopes : IAgentPermissionScopeSource
  {
    private readonly Dictionary<Guid, IReadOnlyList<string>> Scopes = [];

    public void Hold(PrincipalId principalId, params string[] scopes) =>
      Scopes[principalId.Value] = scopes;

    public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId) =>
      Scopes.TryGetValue(principalId.Value, out IReadOnlyList<string>? scopes) ? scopes : null;
  }

  internal sealed class AttachmentGrantingPermissionEvaluator : IPermissionEvaluator
  {
    private readonly HashSet<(Guid Principal, string Scheme, string Permission)> Grants = [];

    public void Grant(PrincipalId principalId, string scheme, string permission) =>
      Grants.Add((principalId.Value, scheme, permission));

    public Task<bool> HasPermissionAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      string permissionId,
      CancellationToken cancellationToken = default) =>
      Task.FromResult(
        authenticationScheme is not null
        && Grants.Contains((principalId.Value, authenticationScheme, permissionId)));

    public Task<IReadOnlyList<string>> GetPermissionsAsync(
      PrincipalId principalId,
      string? authenticationScheme,
      CancellationToken cancellationToken = default) =>
      Task.FromResult<IReadOnlyList<string>>(
      [
        .. Grants
          .Where(grant => grant.Principal == principalId.Value && grant.Scheme == authenticationScheme)
          .Select(static grant => grant.Permission)
      ]);
  }

  internal sealed class AttachmentStubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
  {
    private readonly PrincipalId PrincipalId;

    public AttachmentStubCurrentPrincipalAccessor(PrincipalId principalId) => PrincipalId = principalId;

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(PrincipalId);
  }

  internal sealed class AttachmentNoEmail : IProfileEmailLookup
  {
    public Task<string?> FindEmailAsync(PrincipalId principalId, CancellationToken cancellationToken = default) =>
      Task.FromResult<string?>(null);
  }

  internal sealed class AttachmentNoMail : IEmailSender
  {
    public Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default) =>
      Task.FromResult(new EmailSendResult(EmailSendStatus.Accepted, "<test@localhost>"));
  }

  internal sealed class AttachmentNoBaseUrl : IAppBaseUrlAccessor
  {
    public Uri? GetBaseUrl() => null;
  }

  internal sealed class AttachmentNoVersion : IAppVersionAccessor
  {
    public string? GetVersion() => null;
  }
}
