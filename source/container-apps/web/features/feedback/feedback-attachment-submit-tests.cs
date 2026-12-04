#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008
#:include feedback-attachment-world-tests.cs
#:include feedback-postgres-stores-tests.cs

#region Purpose
// Jaribu runfile for filing that links only the caller's pending uploads, lists unavailable
// ids, rejects a linked attachment on remove, and rolls back when a link loses a race, commits
// then throws, or the rollback's unlink step fails.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Feedback
{
  using Shouldly;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Handler")]
  internal class FeedbackAttachmentSubmit_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackAttachmentSubmit_Given_>();

    public static async Task Link_Should_SucceedOnceAndOnlyForTheOwner()
    {
      AttachmentWorld attachmentWorld = new();
      Guid attachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId feedbackAttachmentId = FeedbackAttachmentId.From(attachmentId);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, Guid.NewGuid(), await attachmentWorld.FileItemAsync())).ShouldBeFalse();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId.Value, await attachmentWorld.FileItemAsync())).ShouldBeTrue();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId.Value, await attachmentWorld.FileItemAsync())).ShouldBeFalse();
    }

    public static async Task Submit_Should_RollBackWhenALinkLosesARace()
    {
      AttachmentWorld attachmentWorld = new();
      Guid first = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      Guid second = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackItemId elsewhereFeedbackItemId = await attachmentWorld.FileItemAsync();
      RacingAttachmentStore racingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, FeedbackAttachmentId.From(second), attachmentWorld.OwnerPrincipalId.Value, elsewhereFeedbackItemId);

      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [first, second], racingAttachmentStore);
      sharedProblemDetails.Status.ShouldBe(400);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId.Value)).ShouldHaveSingleItem().Id.ShouldBe(elsewhereFeedbackItemId);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(first)))!.FeedbackItemId.ShouldBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(second)))!.FeedbackItemId.ShouldBe(elsewhereFeedbackItemId);
      UnavailableIds(sharedProblemDetails).ShouldBe([second]);
    }

    public static async Task Submit_Should_UndoALinkThatCommittedThenThrewAndKeepTheError()
    {
      AttachmentWorld attachmentWorld = new();
      Guid first = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      Guid second = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      RacingAttachmentStore throwingRacingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, FeedbackAttachmentId.From(second), attachmentWorld.OwnerPrincipalId.Value, FeedbackItemId.New())
      {
        CommitThenThrow = true,
      };

      InvalidOperationException errorInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => attachmentWorld.SubmitThrowsAsync(attachmentWorld.OwnerPrincipalId, [first, second], throwingRacingAttachmentStore));
      errorInvalidOperationException.Message.ShouldBe("link committed then threw");
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId.Value)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(first)))!.FeedbackItemId.ShouldBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(second)))!.FeedbackItemId.ShouldBeNull();
    }

    public static async Task Submit_Should_StillRemoveTheItemWhenUnlinkFails()
    {
      AttachmentWorld attachmentWorld = new();
      Guid first = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      Guid second = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      RacingAttachmentStore failingRacingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, FeedbackAttachmentId.From(second), attachmentWorld.OwnerPrincipalId.Value, FeedbackItemId.New())
      {
        CommitThenThrow = true,
        ThrowOnUnlink = true,
      };

      InvalidOperationException errorInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => attachmentWorld.SubmitThrowsAsync(attachmentWorld.OwnerPrincipalId, [first, second], failingRacingAttachmentStore));
      errorInvalidOperationException.Message.ShouldBe("link committed then threw");
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId.Value)).Count.ShouldBe(0);
    }

    public static async Task Submit_Should_ListEveryUnavailableAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      Guid kept = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "kept.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      Guid removed = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "removed.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      await attachmentWorld.PostgresFeedbackAttachmentTestStore.RemoveAsync(FeedbackAttachmentId.From(removed));
      Guid missing = Guid.NewGuid();

      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [kept, removed, missing]);
      sharedProblemDetails.Status.ShouldBe(400);
      UnavailableIds(sharedProblemDetails).ShouldBe([removed, missing]);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId.Value)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(kept)))!.FeedbackItemId.ShouldBeNull();
    }

    public static async Task Remove_Should_RejectALinkedAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      Guid attachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(FeedbackAttachmentId.From(attachmentId), attachmentWorld.OwnerPrincipalId.Value, await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.RemoveProblemAsync(attachmentWorld.OwnerPrincipalId, attachmentId);
      sharedProblemDetails.Status.ShouldBe(409);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(attachmentId))).ShouldNotBeNull();
    }

    public static async Task Submit_Should_LinkOwnedAttachmentsAndGetShouldReturnThem()
    {
      AttachmentWorld attachmentWorld = new();
      Guid textId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      Guid imageId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "shot.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      SubmitFeedback.Response filedResponse = await attachmentWorld.SubmitAsync(attachmentWorld.OwnerPrincipalId, [textId, imageId]);
      filedResponse.AttachmentIds.ShouldBe([textId, imageId]);

      GetFeedback.Response openedResponse = await attachmentWorld.GetAsync(attachmentWorld.OwnerPrincipalId, filedResponse.FeedbackItemId);
      openedResponse.Attachments.Count.ShouldBe(2);
      GetFeedback.Attachment notesAttachment = openedResponse.Attachments.Single(attachment => attachment.FileName == "notes.txt");
      notesAttachment.IsImage.ShouldBeFalse();
      GetFeedback.Attachment imageAttachment = openedResponse.Attachments.Single(attachment => attachment.FileName == "shot.png");
      imageAttachment.IsImage.ShouldBeTrue();
      imageAttachment.DownloadPath.ShouldStartWith("/api/feedback/attachments/");
      openedResponse.Attachments.ShouldAllBe(attachment => attachment.IsFilePresent);
    }

    public static async Task Get_Should_ReportAFileWhoseBytesAreGoneAsMissing()
    {
      AttachmentWorld attachmentWorld = new();
      Guid keptId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "kept.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      Guid orphanId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "pasted.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      SubmitFeedback.Response filedResponse = await attachmentWorld.SubmitAsync(attachmentWorld.OwnerPrincipalId, [keptId, orphanId]);
      FeedbackAttachment orphanFeedbackAttachment = (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(orphanId))).ShouldNotBeNull();
      await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.DeleteAsync(orphanFeedbackAttachment.StorageKey);

      GetFeedback.Response openedResponse = await attachmentWorld.GetAsync(attachmentWorld.OwnerPrincipalId, filedResponse.FeedbackItemId);
      openedResponse.Attachments.Single(attachment => attachment.AttachmentId == keptId).IsFilePresent.ShouldBeTrue();
      GetFeedback.Attachment missingAttachment = openedResponse.Attachments.Single(attachment => attachment.AttachmentId == orphanId);
      missingAttachment.IsFilePresent.ShouldBeFalse();
      missingAttachment.FileName.ShouldBe("pasted.png");
    }

    public static async Task Submit_Should_RejectAnotherPrincipalsPendingAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      PrincipalId otherPrincipalId = PrincipalId.New();
      Guid foreign = await attachmentWorld.UploadAsync(otherPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [foreign]);
      sharedProblemDetails.Status.ShouldBe(400);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId.Value)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(FeedbackAttachmentId.From(foreign)))!.FeedbackItemId.ShouldBeNull();
    }

    private static List<Guid> UnavailableIds(SharedProblemDetails sharedProblemDetails) =>
      sharedProblemDetails.Extensions.TryGetValue(SubmitFeedback.UnavailableAttachmentIdsExtension, out object? value)
        && value is IEnumerable<Guid> ids
          ? ids.ToList()
          : [];
  }
}
