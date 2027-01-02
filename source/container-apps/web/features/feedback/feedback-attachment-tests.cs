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
// Jaribu runfile for attachment size and type limits, the pending cap and its expiry, the
// owner-or-admin download rule, safe download headers and X-File-Name decoding, removing a
// pending attachment, and an expiry that survives a blob delete that throws. A row whose bytes
// are gone downloads as a 404, not a 500.
#endregion

#region Design
// Download_Should_IgnoreHumanRolesWhenTheCallerIsAnAgentToken: The Administrator role includes
// admin.feedback.read. That grant is real for a human session and must not open the file for the
// agent token.
// Download_Should_HoldALinkedAgentToItsHumansGrant (task 409 review M1): a delegated caller is
// the human for ownership but is limited to the human's permissions ∩ the grant, for the human's
// own file and for anyone else's.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Feedback
{
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Blobs;
  using TimeWarp.Architecture.Features.Feedback.Application;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Handler")]
  internal class FeedbackAttachment_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackAttachment_Given_>();

    public static Task Link_Should_RejectAnEmptyItemId()
    {
      var feedbackAttachment = FeedbackAttachment.Create(PrincipalId.New(), "note.txt", "text/plain", 1, DateTimeOffset.UtcNow);
      Should.Throw<ArgumentException>(() => feedbackAttachment.Link(default));
      feedbackAttachment.FeedbackItemId.ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task Limits_Should_MatchBetweenContractAndDomain()
    {
      FeedbackAttachment.MaxBytes.ShouldBe(FeedbackAttachmentRules.MaxBytes);
      FeedbackAttachment.FileNameMaxLength.ShouldBe(FeedbackAttachmentRules.MaxFileNameLength);
      FeedbackAttachment.MaxPerItem.ShouldBe(FeedbackAttachmentRules.MaxPerItem);
      FeedbackAttachment.AllowedContentTypes.ShouldBe(FeedbackAttachmentRules.AllowedContentTypes);
      return Task.CompletedTask;
    }

    public static async Task Read_Should_RejectOversizeEmptyAndMismatchedBytes()
    {
      AttachmentWorld attachmentWorld = new();
      async Task<int?> StatusAsync(string type, byte[] bytes) =>
        (await attachmentWorld.UploadProblemAsync(attachmentWorld.OwnerPrincipalId, "upload.txt", type, bytes)).Status;

      (await StatusAsync(FeedbackAttachmentRules.Png, new byte[FeedbackAttachmentRules.MaxBytes + 1])).ShouldBe(413);
      (await StatusAsync(FeedbackAttachmentRules.Text, [])).ShouldBe(400);
      (await StatusAsync("image/svg+xml", "<svg/>"u8.ToArray())).ShouldBe(415);
      (await StatusAsync(FeedbackAttachmentRules.Png, "not a png"u8.ToArray())).ShouldBe(415);
      (await StatusAsync(FeedbackAttachmentRules.Text, "<script>alert(1)</script>"u8.ToArray())).ShouldBe(415);
    }

    private sealed class RejectingBlobStore(BlobPutRejection blobPutRejection) : IBlobStore
    {
      public string Slice => "feedback";

      public Task<BlobPutResult> PutAsync(BlobName blobName, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken = default) =>
        Task.FromResult<BlobPutResult>(new BlobPutResult.Rejected(blobPutRejection));

      public Task<Stream?> OpenReadAsync(BlobName blobName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
      public Task<bool> ExistsAsync(BlobName blobName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
      public Task DeleteAsync(BlobName blobName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    public static async Task Upload_Should_ExplainEachRejection()
    {
      Dictionary<BlobPutRejection, int> statuses = new()
      {
        [BlobPutRejection.Empty] = 400,
        [BlobPutRejection.TooLarge] = 413,
        [BlobPutRejection.SignatureMismatch] = 415,
        [BlobPutRejection.AlreadyExists] = 409,
        [BlobPutRejection.ScanRejected] = 422,
        [BlobPutRejection.ScanFailed] = 503,
      };
      AttachmentWorld attachmentWorld = new();
      foreach (BlobPutRejection blobPutRejection in Enum.GetValues<BlobPutRejection>())
      {
        attachmentWorld.UploadFeedbackAttachmentBlobStore = new RejectingBlobStore(blobPutRejection);
        SharedProblemDetails sharedProblemDetails = await attachmentWorld.UploadProblemAsync(
          attachmentWorld.OwnerPrincipalId, "note.txt", FeedbackAttachmentRules.Text, [42]);
        sharedProblemDetails.Status.ShouldBe(statuses[blobPutRejection]);
        sharedProblemDetails.Title.ShouldNotBe("Attachment not available");
      }
    }

    public static async Task Upload_Should_RejectANameThatCannotBeStored()
    {
      AttachmentWorld attachmentWorld = new();
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.UploadProblemAsync(
        attachmentWorld.OwnerPrincipalId,
        "quote\".png",
        FeedbackAttachmentRules.Png,
        AttachmentWorld.Png);
      sharedProblemDetails.Status.ShouldBe(400);
    }

    public static async Task Download_Should_AllowTheOwnerAndAnAdminOnlyAfterLink()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "shot.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      PrincipalId otherPrincipalId = PrincipalId.New();
      PrincipalId adminPrincipalId = PrincipalId.New();
      PrincipalId adminAreaOnlyPrincipalId = PrincipalId.New();
      PrincipalId agentReaderPrincipalId = PrincipalId.New();
      PrincipalId agentNoteOnlyPrincipalId = PrincipalId.New();
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(adminPrincipalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminFeedbackRead);
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(adminAreaOnlyPrincipalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.AdminAccess);
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(agentReaderPrincipalId, AuthenticationSchemeNames.AgentToken, PermissionIds.FeedbackRead);
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(agentNoteOnlyPrincipalId, AuthenticationSchemeNames.AgentToken, PermissionIds.FeedbackNote);
      attachmentWorld.AttachmentHeldAgentCallers.Mark(agentReaderPrincipalId);
      attachmentWorld.AttachmentHeldAgentCallers.Mark(agentNoteOnlyPrincipalId);

      (await attachmentWorld.DownloadAsync(attachmentWorld.OwnerPrincipalId, feedbackAttachmentId)).ContentType.ShouldBe(FeedbackAttachmentRules.Png);
      (await attachmentWorld.DownloadProblemAsync(otherPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);
      (await attachmentWorld.DownloadProblemAsync(adminPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);
      (await attachmentWorld.DownloadProblemAsync(agentReaderPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);

      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(feedbackAttachmentId, attachmentWorld.OwnerPrincipalId, await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();

      (await attachmentWorld.DownloadAsync(attachmentWorld.OwnerPrincipalId, feedbackAttachmentId)).FileName.ShouldBe("shot.png");
      (await attachmentWorld.DownloadProblemAsync(otherPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);
      (await attachmentWorld.DownloadProblemAsync(adminAreaOnlyPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);
      (await attachmentWorld.DownloadAsync(agentReaderPrincipalId, feedbackAttachmentId)).FileName.ShouldBe("shot.png");
      (await attachmentWorld.DownloadProblemAsync(agentNoteOnlyPrincipalId, feedbackAttachmentId)).Status.ShouldBe(404);
      DownloadFeedbackAttachment.Response allowedResponse = await attachmentWorld.DownloadAsync(adminPrincipalId, feedbackAttachmentId);
      await using Stream contentStream = allowedResponse.ContentStream;
      byte[] bytes = new byte[AttachmentWorld.Png.Length];
      (await contentStream.ReadAsync(bytes)).ShouldBe(AttachmentWorld.Png.Length);
      bytes.ShouldBe(AttachmentWorld.Png);
    }

    public static async Task Download_Should_IgnoreHumanRolesWhenTheCallerIsAnAgentToken()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "shot.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(
          feedbackAttachmentId,
          attachmentWorld.OwnerPrincipalId,
          await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();

      PrincipalId agentPrincipalId = PrincipalId.New();
      PrincipalId humanAdminPrincipalId = PrincipalId.New();
      PrincipalId readerPrincipalId = PrincipalId.New();
      InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(agentPrincipalId, [RoleIds.AdministratorRoleId]);
      await inMemoryPrincipalRoleStore.SetRoleIdsAsync(humanAdminPrincipalId, [RoleIds.AdministratorRoleId]);
      AttachmentHeldScopes attachmentHeldScopes = new();
      attachmentHeldScopes.Hold(agentPrincipalId, AgentScopes.FeedbackNote);
      attachmentHeldScopes.Hold(readerPrincipalId, AgentScopes.FeedbackRead);
      PermissionEvaluator permissionEvaluator = new(
        new EffectiveRolesResolver(
          inMemoryPrincipalRoleStore,
          Options.Create(new BootstrapAdministratorOptions { BootstrapAdministratorPrincipalIds = [] }),
          new InMemoryPrincipalStore()),
        new InMemoryRolePermissionStore(new InMemoryRoleStore()),
        attachmentHeldScopes);

      (await attachmentWorld.DownloadWithAsync(humanAdminPrincipalId, feedbackAttachmentId, permissionEvaluator, attachmentHeldScopes)).FileName.ShouldBe("shot.png");
      (await attachmentWorld.DownloadProblemWithAsync(agentPrincipalId, feedbackAttachmentId, permissionEvaluator, attachmentHeldScopes)).Status.ShouldBe(404);
      (await attachmentWorld.DownloadWithAsync(readerPrincipalId, feedbackAttachmentId, permissionEvaluator, attachmentHeldScopes)).FileName.ShouldBe("shot.png");
    }

    public static async Task Download_Should_HoldALinkedAgentToItsHumansGrant()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "shot.png", FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(
          feedbackAttachmentId,
          attachmentWorld.OwnerPrincipalId,
          await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();
      PrincipalId adminPrincipalId = PrincipalId.New();
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(attachmentWorld.OwnerPrincipalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.FeedbackFileSelf);
      attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(attachmentWorld.OwnerPrincipalId, AuthenticationSchemeNames.IdentitySession, PermissionIds.ProfileWrite);
      foreach (string permissionId in new[] { PermissionIds.AdminFeedbackRead, PermissionIds.FeedbackRead, PermissionIds.FeedbackFileSelf, PermissionIds.ProfileWrite })
      {
        attachmentWorld.AttachmentGrantingPermissionEvaluator.Grant(adminPrincipalId, AuthenticationSchemeNames.IdentitySession, permissionId);
      }

      (await attachmentWorld.DownloadAsDelegatedAsync(attachmentWorld.OwnerPrincipalId, feedbackAttachmentId, PermissionIds.ProfileWrite))
        .AsT1.Status.ShouldBe(404, "a profile.write grant must not open the human's own file");
      (await attachmentWorld.DownloadAsDelegatedAsync(attachmentWorld.OwnerPrincipalId, feedbackAttachmentId, PermissionIds.FeedbackFileSelf))
        .AsT0.FileName.ShouldBe("shot.png");
      (await attachmentWorld.DownloadAsDelegatedAsync(adminPrincipalId, feedbackAttachmentId, PermissionIds.ProfileWrite))
        .AsT1.Status.ShouldBe(404, "a profile.write grant must not open another principal's file");
      (await attachmentWorld.DownloadAsDelegatedAsync(adminPrincipalId, feedbackAttachmentId, PermissionIds.FeedbackFileSelf))
        .AsT1.Status.ShouldBe(404, "feedback.file.self opens only the human's own files");
      (await attachmentWorld.DownloadAsDelegatedAsync(adminPrincipalId, feedbackAttachmentId, PermissionIds.AdminFeedbackRead))
        .AsT0.FileName.ShouldBe("shot.png");
      (await attachmentWorld.DownloadAsDelegatedAsync(adminPrincipalId, feedbackAttachmentId, PermissionIds.FeedbackRead))
        .AsT0.FileName.ShouldBe("shot.png");
    }

    public static Task Disposition_Should_NotBreakOutOfTheHeader()
    {
      string header = FeedbackAttachmentHttp.ContentDisposition(
        "a\"; filename=\"b\r\nSet-Cookie: x.png",
        FeedbackAttachmentRules.Pdf);
      header.ShouldNotContain("\r");
      header.ShouldNotContain("\n");
      header.ShouldStartWith("attachment; filename=\"");
      header.Count(character => character == '"').ShouldBe(2);
      return Task.CompletedTask;
    }

    public static Task Disposition_Should_UseAnAsciiFallbackForANonAsciiName()
    {
      string resume = FeedbackAttachmentHttp.ContentDisposition("résumé.pdf", FeedbackAttachmentRules.Pdf);
      resume.ShouldBe("attachment; filename=\"r_sum_.pdf\"; filename*=UTF-8''r%C3%A9sum%C3%A9.pdf");

      string screenshot = FeedbackAttachmentHttp.ContentDisposition(
        "Screenshot 2026-10-10 at 3.04.58\u202FPM.png",
        FeedbackAttachmentRules.Png);
      screenshot.ShouldStartWith("inline; filename=\"Screenshot 2026-10-10 at 3.04.58_PM.png\"; ");
      screenshot.ShouldContain("filename*=UTF-8''Screenshot%202026-10-10%20at%203.04.58%E2%80%AFPM.png");
      screenshot.All(character => character is >= ' ' and <= '~').ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static async Task HeaderName_Should_DecodeThenStoreOnlyTheLastSegment()
    {
      string traversal = FeedbackAttachmentHttp.DecodeFileNameHeader("..%2F..%2Fetc%2Fpasswd.txt");
      traversal.ShouldBe("../../etc/passwd.txt");
      FeedbackAttachmentHttp.DecodeFileNameHeader("").ShouldBe("");

      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId feedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, traversal, FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachment storedFeedbackAttachment = (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(feedbackAttachmentId))!;
      storedFeedbackAttachment.FileName.ShouldBe("passwd.txt");
      storedFeedbackAttachment.StorageKey.ShouldNotContain("..");
    }

    public static async Task HeaderName_Should_RejectADecodedLineBreak()
    {
      string injected = FeedbackAttachmentHttp.DecodeFileNameHeader("a%0d%0aSet-Cookie%3A%20x.png");
      injected.ShouldBe("a\r\nSet-Cookie: x.png");

      AttachmentWorld attachmentWorld = new();
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.UploadProblemAsync(attachmentWorld.OwnerPrincipalId, injected, FeedbackAttachmentRules.Png, AttachmentWorld.Png);
      sharedProblemDetails.Status.ShouldBe(400);
    }

    public static async Task Upload_Should_RefuseMoreThanThePendingCap()
    {
      AttachmentWorld attachmentWorld = new();
      for (int index = 0; index < FeedbackAttachmentRules.MaxPerItem; index++)
      {
        await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, $"notes-{index}.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      }

      SharedProblemDetails sharedProblemDetails = await attachmentWorld.UploadProblemAsync(
        attachmentWorld.OwnerPrincipalId,
        "one-more.txt",
        FeedbackAttachmentRules.Text,
        "hello"u8.ToArray());
      sharedProblemDetails.Status.ShouldBe(409);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.CountUnlinkedByOwnerAsync(attachmentWorld.OwnerPrincipalId)).ShouldBe(FeedbackAttachmentRules.MaxPerItem);

      PrincipalId otherPrincipalId = PrincipalId.New();
      await attachmentWorld.UploadAsync(otherPrincipalId, "theirs.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
    }

    public static async Task Upload_Should_DeleteExpiredPendingFilesBeforeCountingTheCap()
    {
      AttachmentWorld attachmentWorld = new();
      DateTimeOffset expiredAt = DateTimeOffset.UtcNow - FeedbackAttachmentRules.PendingLifetime - TimeSpan.FromMinutes(1);
      List<FeedbackAttachment> stale = [];
      for (int index = 0; index < FeedbackAttachmentRules.MaxPerItem; index++)
      {
        var feedbackAttachment = FeedbackAttachment.Create(
          attachmentWorld.OwnerPrincipalId,
          $"lost-{index}.txt",
          FeedbackAttachmentRules.Text,
          5,
          expiredAt);
        await attachmentWorld.PostgresFeedbackAttachmentTestStore.AddAsync(feedbackAttachment);
        await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.PutAsync(feedbackAttachment.StorageKey, "hello"u8.ToArray(), FeedbackAttachmentRules.Text);
        stale.Add(feedbackAttachment);
      }

      FeedbackAttachmentId filedFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "kept.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.TryLinkAsync(filedFeedbackAttachmentId, attachmentWorld.OwnerPrincipalId, await attachmentWorld.FileItemAsync()))
        .ShouldBeTrue();

      FeedbackAttachmentId freshFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "fresh.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());

      foreach (FeedbackAttachment attachmentFeedbackAttachment in stale)
      {
        (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(attachmentFeedbackAttachment.Id)).ShouldBeNull();
        (await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.OpenReadAsync(attachmentFeedbackAttachment.StorageKey)).ShouldBeNull();
      }

      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(filedFeedbackAttachmentId)).ShouldNotBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(freshFeedbackAttachmentId)).ShouldNotBeNull();
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.CountUnlinkedByOwnerAsync(attachmentWorld.OwnerPrincipalId)).ShouldBe(1);
    }

    public static async Task Upload_Should_SucceedWhenAnExpiredBlobCannotBeDeleted()
    {
      AttachmentWorld attachmentWorld = new();
      DateTimeOffset expiredAt = DateTimeOffset.UtcNow - FeedbackAttachmentRules.PendingLifetime - TimeSpan.FromMinutes(1);
      List<FeedbackAttachment> stale = [];
      for (int index = 0; index < 2; index++)
      {
        var feedbackAttachment = FeedbackAttachment.Create(attachmentWorld.OwnerPrincipalId, $"lost-{index}.txt", FeedbackAttachmentRules.Text, 5, expiredAt);
        await attachmentWorld.PostgresFeedbackAttachmentTestStore.AddAsync(feedbackAttachment);
        await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.PutAsync(feedbackAttachment.StorageKey, "hello"u8.ToArray(), FeedbackAttachmentRules.Text);
        stale.Add(feedbackAttachment);
      }

      attachmentWorld.UploadFeedbackAttachmentBlobStore = new UndeletableBlobStore(attachmentWorld.PostgresFeedbackAttachmentBlobTestStore);
      FeedbackAttachmentId freshFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "fresh.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());

      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(freshFeedbackAttachmentId)).ShouldNotBeNull();
      foreach (FeedbackAttachment attachmentFeedbackAttachment in stale)
      {
        (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(attachmentFeedbackAttachment.Id)).ShouldBeNull();
      }
    }

    public static async Task Remove_Should_Return404ForAnotherPrincipalsPendingAttachment()
    {
      AttachmentWorld attachmentWorld = new();
      PrincipalId otherPrincipalId = PrincipalId.New();
      FeedbackAttachmentId foreignFeedbackAttachmentId = await attachmentWorld.UploadAsync(otherPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.RemoveProblemAsync(attachmentWorld.OwnerPrincipalId, foreignFeedbackAttachmentId);
      sharedProblemDetails.Status.ShouldBe(404);
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(foreignFeedbackAttachmentId)).ShouldNotBeNull();
    }

    public static async Task Download_Should_Return404WhenTheBytesAreGone()
    {
      AttachmentWorld attachmentWorld = new();
      FeedbackAttachmentId idFeedbackAttachmentId = await attachmentWorld.UploadAsync(attachmentWorld.OwnerPrincipalId, "notes.txt", FeedbackAttachmentRules.Text, "hello"u8.ToArray());
      FeedbackAttachment rowFeedbackAttachment = (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(idFeedbackAttachmentId)).ShouldNotBeNull();
      await attachmentWorld.PostgresFeedbackAttachmentBlobTestStore.DeleteAsync(rowFeedbackAttachment.StorageKey);
      SharedProblemDetails sharedProblemDetails = await attachmentWorld.DownloadProblemAsync(attachmentWorld.OwnerPrincipalId, idFeedbackAttachmentId);
      sharedProblemDetails.Status.ShouldBe(404);
      sharedProblemDetails.Title.ShouldBe("Attachment no longer available");
      (await attachmentWorld.PostgresFeedbackAttachmentTestStore.FindAsync(idFeedbackAttachmentId)).ShouldNotBeNull();
    }
  }
}
