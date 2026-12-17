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
#:include ../../platform/authorization/caller-permission-check-fakes-tests.cs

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
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, PrincipalId.New(), await attachmentWorld.FileItemAsync())).ShouldBeFalse();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId, await attachmentWorld.FileItemAsync())).ShouldBeTrue();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId, await attachmentWorld.FileItemAsync())).ShouldBeFalse();
    }

    public static async Task Submit_Should_RollBackWhenALinkLosesARace()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId firstFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId secondFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackItemId elsewhereFeedbackItemId = await attachmentWorld.FileItemAsync();
      RacingAttachmentStore racingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, secondFeedbackAttachmentId, attachmentWorld.OwnerPrincipalId, elsewhereFeedbackItemId);

      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [firstFeedbackAttachmentId, secondFeedbackAttachmentId], racingAttachmentStore);
      sharedProblemDetails.Status.ShouldBe(400);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId)).ShouldHaveSingleItem().Id.ShouldBe(elsewhereFeedbackItemId);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(firstFeedbackAttachmentId))!.FeedbackItemId.ShouldBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(secondFeedbackAttachmentId))!.FeedbackItemId.ShouldBe(elsewhereFeedbackItemId);
      UnavailableIds(sharedProblemDetails).ShouldBe([secondFeedbackAttachmentId]);
    }

    public static async Task Submit_Should_UndoALinkThatCommittedThenThrewAndKeepTheError()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId firstFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId secondFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      RacingAttachmentStore throwingRacingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, secondFeedbackAttachmentId, attachmentWorld.OwnerPrincipalId, FeedbackItemId.New())
      {
        CommitThenThrow = true,
      };

      InvalidOperationException errorInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => attachmentWorld.SubmitThrowsAsync(attachmentWorld.OwnerPrincipalId, [firstFeedbackAttachmentId, secondFeedbackAttachmentId], throwingRacingAttachmentStore));
      errorInvalidOperationException.Message.ShouldBe("link committed then threw");
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(firstFeedbackAttachmentId))!.FeedbackItemId.ShouldBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(secondFeedbackAttachmentId))!.FeedbackItemId.ShouldBeNull();
    }

    public static async Task Submit_Should_StillRemoveTheItemWhenUnlinkFails()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId firstFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "first.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId secondFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "second.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      RacingAttachmentStore failingRacingAttachmentStore = new(attachmentWorld.PostgresFeedbackAttachmentTestStore, secondFeedbackAttachmentId, attachmentWorld.OwnerPrincipalId, FeedbackItemId.New())
      {
        CommitThenThrow = true,
        ThrowOnUnlink = true,
      };

      InvalidOperationException errorInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => attachmentWorld.SubmitThrowsAsync(attachmentWorld.OwnerPrincipalId, [firstFeedbackAttachmentId, secondFeedbackAttachmentId], failingRacingAttachmentStore));
      errorInvalidOperationException.Message.ShouldBe("link committed then threw");
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId)).Count.ShouldBe(0);
    }

    public static async Task Submit_Should_ListEveryUnavailableAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId keptFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "kept.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId removedFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "removed.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      await attachmentWorld.PostgresFeedbackAttachmentTestStore.RemoveAsync(removedFeedbackAttachmentId);
      FeedbackAttachmentId missingFeedbackAttachmentId = FeedbackAttachmentId.New();

      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [keptFeedbackAttachmentId, removedFeedbackAttachmentId, missingFeedbackAttachmentId]);
      sharedProblemDetails.Status.ShouldBe(400);
      UnavailableIds(sharedProblemDetails).ShouldBe([removedFeedbackAttachmentId, missingFeedbackAttachmentId]);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(keptFeedbackAttachmentId))!.FeedbackItemId.ShouldBeNull();
    }

    public static async Task Remove_Should_RejectALinkedAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId, await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.RemoveProblemAsync(attachmentWorld.OwnerPrincipalId, feedbackAttachmentId);
      sharedProblemDetails.Status.ShouldBe(409);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(feedbackAttachmentId)).ShouldNotBeNull();
    }

    public static async Task Submit_Should_LinkOwnedAttachmentsAndGetShouldReturnThem()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId textFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachmentId imageFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "shot.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      SubmitFeedback.Response filedResponse = await attachmentWorld.SubmitAsync(attachmentWorld.OwnerPrincipalId, [textFeedbackAttachmentId, imageFeedbackAttachmentId]);
      filedResponse.AttachmentIds.ShouldBe([textFeedbackAttachmentId, imageFeedbackAttachmentId]);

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
      FeedbackAttachmentId keptFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "kept.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      FeedbackAttachmentId orphanFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "pasted.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      SubmitFeedback.Response filedResponse = await attachmentWorld.SubmitAsync(attachmentWorld.OwnerPrincipalId, [keptFeedbackAttachmentId, orphanFeedbackAttachmentId]);
      FeedbackAttachment orphanFeedbackAttachment = (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(orphanFeedbackAttachmentId)).ShouldNotBeNull();
      await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.DeleteAsync(orphanFeedbackAttachment.StorageKey);

      GetFeedback.Response openedResponse = await attachmentWorld.GetAsync(attachmentWorld.OwnerPrincipalId, filedResponse.FeedbackItemId);
      openedResponse.Attachments.Single(attachment => attachment.FeedbackAttachmentId == keptFeedbackAttachmentId).IsFilePresent.ShouldBeTrue();
      GetFeedback.Attachment missingAttachment = openedResponse.Attachments.Single(attachment => attachment.FeedbackAttachmentId == orphanFeedbackAttachmentId);
      missingAttachment.IsFilePresent.ShouldBeFalse();
      missingAttachment.FileName.ShouldBe("pasted.png");
    }

    public static async Task Submit_Should_RejectAnotherPrincipalsPendingAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      PrincipalId otherPrincipalId = PrincipalId.New();
      FeedbackAttachmentId foreignFeedbackAttachmentId = await attachmentWorld.UploadAsync(otherPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.SubmitProblemAsync(attachmentWorld.OwnerPrincipalId, [foreignFeedbackAttachmentId]);
      sharedProblemDetails.Status.ShouldBe(400);
      (await attachmentWorld.PostgresFeedbackTestStore.ListByOwnerAsync(attachmentWorld.OwnerPrincipalId)).Count.ShouldBe(0);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(foreignFeedbackAttachmentId))!.FeedbackItemId.ShouldBeNull();
    }

    private static List<FeedbackAttachmentId> UnavailableIds(SharedProblemDetails sharedProblemDetails) =>
      sharedProblemDetails.Extensions.TryGetValue(SubmitFeedback.UnavailableAttachmentIdsExtension, out object? value)
        && value is IEnumerable<FeedbackAttachmentId> ids
          ? ids.ToList()
          : [];
  }
}
