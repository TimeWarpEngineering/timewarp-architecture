#region Purpose
// Maps the feedback domain onto its wire contracts for the filer's and the admin's views.
#endregion

#region Design
// Enums map by name, never by numeric cast, so a reordered contract enum cannot silently
// change meaning; a stored name with no contract member is a programming error and throws.
// FilerThread is the one place that decides what the filer sees: it keeps the IsVisibleToFiler
// allow-list (status changes, admin replies, filer replies) and drops internal notes and
// severity changes, and it nulls author ids. AdminThread keeps every entry and author.
// AdminViewAsync loads attachments, severity, and the filer's email presence (not the address)
// for FeedbackAdminView, and the filer's display name through FeedbackOwnerNames (null without
// admin.profiles.read). Enums, including severity, map by name. AppVersion and PagePath (task 521)
// copy straight across; FilerThread's contracts do not carry them.
// Project is the one attachment projection (task 479): AttachmentsAsync and the upload handler
// wrap it into their own contract types with named arguments. AttachmentsAsync also asks the
// byte store whether each file is still stored (task 522), one Exists call per attachment; an
// item holds at most FeedbackAttachmentRules.MaxPerItem files. Every constructor call here
// names its arguments so same-typed members cannot be swapped silently.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using ContractActivityKind = TimeWarp.Architecture.Features.Feedback.FeedbackActivityKind;
using ContractKind = TimeWarp.Architecture.Features.Feedback.FeedbackKind;
using ContractSeverity = TimeWarp.Architecture.Features.Feedback.FeedbackSeverity;
using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
using DomainSeverity = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackSeverity;
using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;
using DownloadFeedbackAttachmentContract = TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment;
using GetFeedbackContract = TimeWarp.Architecture.Features.Feedback.GetFeedback;

internal static class FeedbackContractMap
{
  public readonly record struct AttachmentProjection
  (
    FeedbackAttachmentId FeedbackAttachmentId,
    string FileName,
    string ContentType,
    long Size,
    string DownloadPath
  );

  public static ContractKind ToContract(Domain.FeedbackKind feedbackKind) => ByName<Domain.FeedbackKind, ContractKind>(feedbackKind);

  public static ContractStatus ToContract(DomainStatus feedbackStatus) => ByName<DomainStatus, ContractStatus>(feedbackStatus);

  public static ContractSeverity ToContract(DomainSeverity feedbackSeverity) =>
    ByName<DomainSeverity, ContractSeverity>(feedbackSeverity);

  public static ContractActivityKind ToContract(Domain.FeedbackActivityKind feedbackActivityKind) =>
    ByName<Domain.FeedbackActivityKind, ContractActivityKind>(feedbackActivityKind);

  public static DomainStatus? ToDomain(ContractStatus feedbackStatus) =>
    Enum.TryParse(feedbackStatus.ToString(), out DomainStatus mappedFeedbackStatus) && Enum.IsDefined(mappedFeedbackStatus) ? mappedFeedbackStatus : null;

  public static DomainSeverity? ToDomain(ContractSeverity feedbackSeverity) =>
    Enum.TryParse(feedbackSeverity.ToString(), out DomainSeverity mappedFeedbackSeverity) && Enum.IsDefined(mappedFeedbackSeverity) ? mappedFeedbackSeverity : null;

  public static Domain.FeedbackKind? ToDomain(ContractKind feedbackKind) =>
    Enum.TryParse(feedbackKind.ToString(), out Domain.FeedbackKind mappedFeedbackKind) && Enum.IsDefined(mappedFeedbackKind) ? mappedFeedbackKind : null;

  public static List<FeedbackActivityEntry> FilerThread(FeedbackItem feedbackItem) =>
    [.. feedbackItem.Activity.Where(feedbackActivity => feedbackActivity.IsVisibleToFiler).Select(feedbackActivity => ToEntry(feedbackActivity, includeAuthor: false))];

  public static List<FeedbackActivityEntry> AdminThread(FeedbackItem feedbackItem, AdminAccountLookup adminAccountLookup) =>
    [.. feedbackItem.Activity.Select(feedbackActivity => ToEntry(feedbackActivity, includeAuthor: true, adminAccountLookup))];

  public static async Task<List<GetFeedbackContract.Attachment>> AttachmentsAsync(
    IFeedbackAttachmentStore feedbackAttachmentStore,
    IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken)
  {
    IReadOnlyList<FeedbackAttachment> stored = await feedbackAttachmentStore
      .ListByItemAsync(feedbackItemId, cancellationToken)
      .ConfigureAwait(false);
    List<GetFeedbackContract.Attachment> attachments = new(stored.Count);
    foreach (FeedbackAttachment feedbackAttachment in stored)
    {
      AttachmentProjection attachmentProjection = Project(feedbackAttachment);
      bool isFilePresent = await feedbackAttachmentBlobStore
        .ExistsAsync(feedbackAttachment.StorageKey, cancellationToken)
        .ConfigureAwait(false);
      attachments.Add(new GetFeedbackContract.Attachment(
        feedbackAttachmentId: attachmentProjection.FeedbackAttachmentId,
        fileName: attachmentProjection.FileName,
        contentType: attachmentProjection.ContentType,
        size: attachmentProjection.Size,
        downloadPath: attachmentProjection.DownloadPath,
        isFilePresent: isFilePresent));
    }

    return attachments;
  }

  public static AttachmentProjection Project(FeedbackAttachment feedbackAttachment) =>
    new
    (
      FeedbackAttachmentId: feedbackAttachment.Id,
      FileName: feedbackAttachment.FileName,
      ContentType: feedbackAttachment.ContentType,
      Size: feedbackAttachment.Size,
      DownloadPath: DownloadFeedbackAttachmentContract.DownloadPath(feedbackAttachment.Id)
    );

  public static async Task<FeedbackAdminView> AdminViewAsync(
    FeedbackItem feedbackItem,
    IFeedbackAttachmentStore feedbackAttachmentStore,
    IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
    IProfileEmailLookup profileEmailLookup,
    FeedbackOwnerNames feedbackOwnerNames,
    CancellationToken cancellationToken)
  {
    List<GetFeedbackContract.Attachment> attachments = await AttachmentsAsync(feedbackAttachmentStore, feedbackAttachmentBlobStore, feedbackItem.Id, cancellationToken)
      .ConfigureAwait(false);
    string? email = await profileEmailLookup
      .FindEmailAsync(feedbackItem.OwnerPrincipalId, cancellationToken)
      .ConfigureAwait(false);
    AdminAccountLookup adminAccountLookup = await feedbackOwnerNames
      .ForThreadAsync(feedbackItem, cancellationToken)
      .ConfigureAwait(false);
    return new FeedbackAdminView(
      feedbackItemId: feedbackItem.Id,
      ownerPrincipalId: feedbackItem.OwnerPrincipalId,
      feedbackKind: ToContract(feedbackItem.FeedbackKind),
      feedbackStatus: ToContract(feedbackItem.FeedbackStatus),
      title: feedbackItem.Title,
      body: feedbackItem.Body,
      filedAt: feedbackItem.FiledAt,
      lastActivityAt: feedbackItem.LastActivityAt,
      filerHasEmail: !string.IsNullOrWhiteSpace(email),
      attachments: attachments,
      activity: AdminThread(feedbackItem, adminAccountLookup),
      ownerDisplayName: adminAccountLookup.Profiles.GetValueOrDefault(feedbackItem.OwnerPrincipalId)?.DisplayName,
      feedbackSeverity: ToContract(feedbackItem.FeedbackSeverity),
      appVersion: feedbackItem.AppVersion,
      pagePath: feedbackItem.PagePath,
      filedByAgentPrincipalId: feedbackItem.FiledByAgentPrincipalId);
  }

  private static FeedbackActivityEntry ToEntry(FeedbackActivity entryFeedbackActivity, bool includeAuthor, AdminAccountLookup? adminAccountLookup = null) =>
    new(
      sequence: entryFeedbackActivity.Sequence,
      feedbackActivityKind: ToContract(entryFeedbackActivity.FeedbackActivityKind),
      authorSurvivingAccount: includeAuthor ? adminAccountLookup?.FindSurvivor(entryFeedbackActivity.AuthorPrincipalId) : null,
      authorPrincipalId: includeAuthor ? entryFeedbackActivity.AuthorPrincipalId : null,
      body: entryFeedbackActivity.Body,
      fromFeedbackStatus: entryFeedbackActivity.FromFeedbackStatus is { } fromFeedbackStatus ? ToContract(fromFeedbackStatus) : null,
      toFeedbackStatus: entryFeedbackActivity.ToFeedbackStatus is { } toFeedbackStatus ? ToContract(toFeedbackStatus) : null,
      at: entryFeedbackActivity.At,
      fromFeedbackSeverity: entryFeedbackActivity.FromFeedbackSeverity is { } fromFeedbackSeverity ? ToContract(fromFeedbackSeverity) : null,
      toFeedbackSeverity: entryFeedbackActivity.ToFeedbackSeverity is { } toFeedbackSeverity ? ToContract(toFeedbackSeverity) : null,
      viaLinkedAgent: entryFeedbackActivity.ViaLinkedAgent,
      actingAgentPrincipalId: includeAuthor ? entryFeedbackActivity.ActingAgentPrincipalId : null);

  private static TTarget ByName<TSource, TTarget>(TSource value)
    where TSource : struct, Enum
    where TTarget : struct, Enum
  {
    if (!Enum.TryParse(value.ToString(), out TTarget mapped) || !Enum.IsDefined(mapped))
    {
      throw new InvalidOperationException($"Stored {typeof(TSource).Name} '{value}' has no contract member.");
    }

    return mapped;
  }
}
