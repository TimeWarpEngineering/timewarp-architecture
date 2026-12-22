#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008
#:include feedback-triage-world-tests.cs
#:include feedback-postgres-stores-tests.cs
#:include ../../platform/authorization/caller-permission-check-fakes-tests.cs

#region Purpose
// Jaribu runfile for tasks 314 and 327: the admin list (cross-owner, closed hidden by default,
// filters, paging, and the sort: each column both ways, before paging, id tiebreaker), the admin
// detail, status changes (never back to New, 409 on the current status, email only for
// Planned/Completed/Declined), admin replies (always emailed when an address is known),
// internal notes (never shown to the filer, never emailed), filer replies (own items only),
// and contract validators. Task 520: ActivityFrom finds an old item only after new thread
// activity, and LastActivityAt is on the list item, the detail, and the sort.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Feedback
{

  using System.Text.Json;
  using FluentValidation.Results;
  using Shouldly;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Architecture.Mail;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using AddNoteContract = TimeWarp.Architecture.Features.Feedback.AddFeedbackNote;
  using AdminGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedbackForAdmin;
  using AdminListContract = TimeWarp.Architecture.Features.Feedback.ListFeedback;
  using ChangeStatusContract = TimeWarp.Architecture.Features.Feedback.ChangeFeedbackStatus;
  using ContractActivityKind = TimeWarp.Architecture.Features.Feedback.FeedbackActivityKind;
  using ContractKind = TimeWarp.Architecture.Features.Feedback.FeedbackKind;
  using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
  using DomainKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind;
  using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;
  using FilerGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedback;
  using FilerListContract = TimeWarp.Architecture.Features.Feedback.ListMyFeedback;
  using FilerReplyContract = TimeWarp.Architecture.Features.Feedback.ReplyAsFiler;
  using ReplyContract = TimeWarp.Architecture.Features.Feedback.ReplyToFeedback;

  [TestTag("Handler")]
  internal class FeedbackAdmin_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackAdmin_Given_>();

    public static async Task List_Should_ShowEveryOwnerAndHideClosedByDefault()
    {
      TriageWorld triageWorld = new();
      FeedbackItem mineFeedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      FeedbackItem theirsFeedbackItem = await triageWorld.AddAsync(PrincipalId.New(), day: 2);
      FeedbackItem closedFeedbackItem = await triageWorld.AddAsync(PrincipalId.New(), day: 3);
      closedFeedbackItem.ChangeStatus(DomainStatus.Completed, triageWorld.AdminPrincipalId, DateTimeOffset.UtcNow);
      await triageWorld.PostgresFeedbackTestStore.UpdateAsync(closedFeedbackItem);

      AdminListContract.Response openResponse = await triageWorld.ListAsync(new AdminListContract.Query());
      openResponse.TotalCount.ShouldBe(2);
      openResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([theirsFeedbackItem.Id, mineFeedbackItem.Id]);
      openResponse.Items[0].OwnerPrincipalId.ShouldBe(theirsFeedbackItem.OwnerPrincipalId);
      openResponse.Items[0].FeedbackStatus.ShouldBe(ContractStatus.New);

      AdminListContract.Response allResponse = await triageWorld.ListAsync(new AdminListContract.Query { IncludeClosed = true });
      allResponse.TotalCount.ShouldBe(3);
      allResponse.Items[0].FeedbackStatus.ShouldBe(ContractStatus.Completed);

      AdminListContract.Response onlyCompletedResponse = await triageWorld.ListAsync(
        new AdminListContract.Query { FeedbackStatus = ContractStatus.Completed });
      onlyCompletedResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([closedFeedbackItem.Id]);
    }

    public static async Task List_Should_FilterByKindAndDateAndPage()
    {
      TriageWorld triageWorld = new();
      for (int day = 1; day <= 5; day++)
      {
        await triageWorld.AddAsync(PrincipalId.New(), day, day % 2 == 0 ? DomainKind.FeatureRequest : DomainKind.BugReport);
      }

      AdminListContract.Response featuresResponse = await triageWorld.ListAsync(
        new AdminListContract.Query { FeedbackKind = ContractKind.FeatureRequest });
      featuresResponse.TotalCount.ShouldBe(2);
      featuresResponse.Items.ShouldAllBe(item => item.FeedbackKind == ContractKind.FeatureRequest);

      AdminListContract.Response windowResponse = await triageWorld.ListAsync(new AdminListContract.Query
      {
        FiledFrom = TriageWorld.Day(2),
        FiledTo = TriageWorld.Day(4),
      });
      windowResponse.Items.Select(item => item.FiledAt).ShouldBe([TriageWorld.Day(3), TriageWorld.Day(2)]);

      AdminListContract.Response page2Response = await triageWorld.ListAsync(new AdminListContract.Query { Page = 2, PageSize = 2 });
      page2Response.TotalCount.ShouldBe(5);
      page2Response.Page.ShouldBe(2);
      page2Response.PageSize.ShouldBe(2);
      page2Response.Items.Select(item => item.FiledAt).ShouldBe([TriageWorld.Day(3), TriageWorld.Day(2)]);
    }

    public static async Task List_Should_SortEachColumnBothWaysBeforePaging()
    {
      TriageWorld triageWorld = new();
      FeedbackItem appleFeedbackItem = await triageWorld.AddTitledAsync("Apple", DomainKind.BugReport, day: 1);
      FeedbackItem appleTwinFeedbackItem = await triageWorld.AddTitledAsync("Apple", DomainKind.BugReport, day: 1, DomainStatus.Planned);
      FeedbackItem bananaFeedbackItem = await triageWorld.AddTitledAsync("banana", DomainKind.FeatureRequest, day: 3);
      FeedbackItem cherryFeedbackItem = await triageWorld.AddTitledAsync("cherry", DomainKind.Complaint, day: 2, DomainStatus.UnderReview);
      (FeedbackItemId lowFeedbackItemId, FeedbackItemId highFeedbackItemId) = appleFeedbackItem.Id.CompareTo(appleTwinFeedbackItem.Id) < 0
        ? (appleFeedbackItem.Id, appleTwinFeedbackItem.Id)
        : (appleTwinFeedbackItem.Id, appleFeedbackItem.Id);
      FeedbackItemId appleFeedbackItemId = appleFeedbackItem.Id, bananaFeedbackItemId = bananaFeedbackItem.Id, cherryFeedbackItemId = cherryFeedbackItem.Id, twinFeedbackItemId = appleTwinFeedbackItem.Id;

      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Title, descending: false)).ShouldBe([lowFeedbackItemId, highFeedbackItemId, bananaFeedbackItemId, cherryFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Title, descending: true)).ShouldBe([cherryFeedbackItemId, bananaFeedbackItemId, lowFeedbackItemId, highFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Kind, descending: false)).ShouldBe([lowFeedbackItemId, highFeedbackItemId, cherryFeedbackItemId, bananaFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Kind, descending: true)).ShouldBe([bananaFeedbackItemId, cherryFeedbackItemId, lowFeedbackItemId, highFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Status, descending: false)).ShouldBe([bananaFeedbackItemId, appleFeedbackItemId, twinFeedbackItemId, cherryFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.Status, descending: true)).ShouldBe([cherryFeedbackItemId, twinFeedbackItemId, bananaFeedbackItemId, appleFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.FiledAt, descending: false)).ShouldBe([lowFeedbackItemId, highFeedbackItemId, cherryFeedbackItemId, bananaFeedbackItemId]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.FiledAt, descending: true)).ShouldBe([bananaFeedbackItemId, cherryFeedbackItemId, lowFeedbackItemId, highFeedbackItemId]);
      (await triageWorld.ListAsync(new AdminListContract.Query { IncludeClosed = true }))
        .Items.Select(item => item.FeedbackItemId).ShouldBe([bananaFeedbackItemId, cherryFeedbackItemId, lowFeedbackItemId, highFeedbackItemId], "default is FiledAt descending");

      AdminListContract.Response page2Response = await triageWorld.ListAsync(new AdminListContract.Query
      {
        IncludeClosed = true,
        SortByFeedbackListSortColumn = FeedbackListSortColumn.Title,
        SortDescending = false,
        Page = 2,
        PageSize = 2,
      });
      page2Response.TotalCount.ShouldBe(4);
      page2Response.Items.Select(item => item.Title).ShouldBe(["banana", "cherry"], "the sort spans every page");
    }

    public static async Task List_Should_SearchTitlesAcrossEveryOwner()
    {
      TriageWorld triageWorld = new();
      FeedbackItem printerFeedbackItem = await triageWorld.AddTitledAsync("Printer jams", DomainKind.BugReport, day: 1);
      FeedbackItem printerTooFeedbackItem = await triageWorld.AddTitledAsync("Old PRINTER driver", DomainKind.Complaint, day: 2);
      await triageWorld.AddTitledAsync("Login is slow", DomainKind.Complaint, day: 3);

      AdminListContract.Response foundResponse = await triageWorld.ListAsync(new AdminListContract.Query { Search = " printer " });
      foundResponse.TotalCount.ShouldBe(2);
      foundResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([printerTooFeedbackItem.Id, printerFeedbackItem.Id]);
      (await triageWorld.ListAsync(new AdminListContract.Query { Search = "" })).TotalCount.ShouldBe(3);
      new AdminListContract.Query { Search = " jam " }.GetRouteWithQueryString().ShouldContain("Search=jam");
      new AdminListContract.Validator()
        .Validate(new AdminListContract.Query { Search = new string('x', AdminListContract.MaxSearchLength + 1) })
        .IsValid.ShouldBeFalse();
    }

    public static Task ListValidator_Should_RejectBadPagingAndBackwardsDates()
    {
      AdminListContract.Validator validator = new();
      validator.Validate(new AdminListContract.Query()).IsValid.ShouldBeTrue();
      validator.Validate(new AdminListContract.Query { Page = 0 }).IsValid.ShouldBeFalse();
      validator.Validate(new AdminListContract.Query { PageSize = AdminListContract.MaxPageSize + 1 }).IsValid.ShouldBeFalse();
      validator.Validate(new AdminListContract.Query { Page = AdminListContract.MaxPage + 1 }).IsValid.ShouldBeFalse();
      validator.Validate(new AdminListContract.Query { Page = AdminListContract.MaxPage, PageSize = AdminListContract.MaxPageSize }).IsValid.ShouldBeTrue();
      validator.Validate(new AdminListContract.Query { FiledFrom = TriageWorld.Day(3), FiledTo = TriageWorld.Day(2) })
        .IsValid.ShouldBeFalse();
      validator.Validate(new AdminListContract.Query { SortByFeedbackListSortColumn = (FeedbackListSortColumn)99 }).IsValid.ShouldBeFalse();
      validator.Validate(new AdminListContract.Query { SortByFeedbackListSortColumn = FeedbackListSortColumn.Title, SortDescending = false })
        .IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task ListQuery_Should_CarryFiltersInTheQueryString()
    {
      string route = new AdminListContract.Query
      {
        FeedbackStatus = ContractStatus.Planned,
        FeedbackKind = ContractKind.BugReport,
        IncludeClosed = true,
        Page = 3,
        PageSize = 10,
        SortByFeedbackListSortColumn = FeedbackListSortColumn.Title,
        SortDescending = false,
      }.GetRouteWithQueryString();
      route.ShouldStartWith("api/admin/feedback?");
      route.ShouldContain("FeedbackStatus=Planned");
      route.ShouldContain("FeedbackKind=BugReport");
      route.ShouldContain("IncludeClosed=true");
      route.ShouldContain("Page=3");
      route.ShouldContain("PageSize=10");
      route.ShouldContain("SortByFeedbackListSortColumn=Title");
      route.ShouldContain("SortDescending=false");
      return Task.CompletedTask;
    }

    public static async Task AdminGet_Should_ReturnAnyOwnersItemWithNotesAndEmailPresence()
    {
      TriageWorld triageWorld = new();
      await triageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      await triageWorld.NoteAsync(feedbackItem.Id, "Seen before");

      AdminGetContract.Response response = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = feedbackItem.Id },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected admin get success"));
      response.ItemFeedbackAdminView.OwnerPrincipalId.ShouldBe(triageWorld.FilerPrincipalId);
      response.ItemFeedbackAdminView.FilerHasEmail.ShouldBeTrue();
      response.ItemFeedbackAdminView.Body.ShouldBe("Nothing came back.");
      response.ItemFeedbackAdminView.Activity.Count.ShouldBe(1);
      response.ItemFeedbackAdminView.Activity[0].FeedbackActivityKind.ShouldBe(ContractActivityKind.InternalNote);
      response.ItemFeedbackAdminView.Activity[0].AuthorPrincipalId.ShouldBe(triageWorld.AdminPrincipalId);
    }

    public static async Task AdminGet_Should_ReportAnOrphanAttachmentAsMissing()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      FeedbackAttachment keptFeedbackAttachment = await triageWorld.LinkAttachmentAsync(feedbackItem, "kept.png", storeBytes: true);
      FeedbackAttachment orphanFeedbackAttachment = await triageWorld.LinkAttachmentAsync(feedbackItem, "pasted.png", storeBytes: false);

      AdminGetContract.Response response = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = feedbackItem.Id },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected admin get success"));
      response.ItemFeedbackAdminView.Attachments.Single(attachment => attachment.FeedbackAttachmentId == keptFeedbackAttachment.Id).IsFilePresent.ShouldBeTrue();
      GetFeedback.Attachment missingAttachment = response.ItemFeedbackAdminView.Attachments.Single(attachment => attachment.FeedbackAttachmentId == orphanFeedbackAttachment.Id);
      missingAttachment.IsFilePresent.ShouldBeFalse();
      missingAttachment.FileName.ShouldBe("pasted.png");
    }

    public static async Task AdminGet_Should_Return404ForAMissingId()
    {
      TriageWorld triageWorld = new();
      SharedProblemDetails sharedProblemDetails = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = FeedbackItemId.New() },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected 404"), sharedProblemDetails => sharedProblemDetails);
      sharedProblemDetails.Status.ShouldBe(404);
    }

    public static async Task ChangeStatus_Should_RecordAndEmailOnlyForNotifyingStatuses()
    {
      TriageWorld triageWorld = new();
      await triageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);

      ChangeStatusContract.Response underReviewResponse = await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.UnderReview);
      underReviewResponse.FilerEmailed.ShouldBeFalse();
      underReviewResponse.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.UnderReview);
      triageWorld.TriageMailCapture.Messages.ShouldBeEmpty();

      ChangeStatusContract.Response plannedResponse = await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Planned);
      plannedResponse.FilerEmailed.ShouldBeTrue();
      plannedResponse.ItemFeedbackAdminView.Activity.Count.ShouldBe(2);
      plannedResponse.ItemFeedbackAdminView.Activity[1].FromFeedbackStatus.ShouldBe(ContractStatus.UnderReview);
      plannedResponse.ItemFeedbackAdminView.Activity[1].ToFeedbackStatus.ShouldBe(ContractStatus.Planned);
      triageWorld.TriageMailCapture.Messages.Count.ShouldBe(1);
      EmailMessage emailMessage = triageWorld.TriageMailCapture.Messages[0];
      emailMessage.To.ShouldBe("ada@example.com");
      emailMessage.Subject.ShouldContain("Planned");
      emailMessage.Body.ShouldContain($"https://app.example/Feedback/{feedbackItem.Id.Value:D}");

      (await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.InProgress)).FilerEmailed.ShouldBeFalse();
      (await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Completed)).FilerEmailed.ShouldBeTrue();
      (await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Declined)).FilerEmailed.ShouldBeTrue();
      triageWorld.TriageMailCapture.Messages.Count.ShouldBe(3);

      FilerGetContract.Response filerViewResponse = await triageWorld.FilerGetAsync(feedbackItem.Id);
      filerViewResponse.FeedbackStatus.ShouldBe(ContractStatus.Declined);
      filerViewResponse.Activity.Count.ShouldBe(5);
      filerViewResponse.Activity.ShouldAllBe(feedbackActivityEntry => feedbackActivityEntry.AuthorPrincipalId == null);

      FilerListContract.Response filerListResponse = await triageWorld.FilerListAsync();
      filerListResponse.Items.Single().FeedbackStatus.ShouldBe(ContractStatus.Declined);
      Console.WriteLine($"TRIAGE-PROOF id={feedbackItem.Id.Value:D} status=Declined mails={triageWorld.TriageMailCapture.Messages.Count}");
    }

    public static async Task ChangeStatus_Should_Refuse_New_CurrentAndMissing()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      (await triageWorld.ChangeStatusProblemAsync(feedbackItem.Id, ContractStatus.New)).Status.ShouldBe(400);
      (await triageWorld.ChangeStatusProblemAsync(feedbackItem.Id, (ContractStatus)99)).Status.ShouldBe(400);
      await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Planned);
      (await triageWorld.ChangeStatusProblemAsync(feedbackItem.Id, ContractStatus.Planned)).Status.ShouldBe(409);
      (await triageWorld.ChangeStatusProblemAsync(FeedbackItemId.New(), ContractStatus.Planned)).Status.ShouldBe(404);
    }

    public static async Task ChangeStatus_Should_SucceedWhenMailFailsOrNoAddressIsKnown()
    {
      TriageWorld brokenTriageWorld = new(new TriageBrokenMail());
      await brokenTriageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await brokenTriageWorld.AddAsync(brokenTriageWorld.FilerPrincipalId, day: 1);
      ChangeStatusContract.Response response = await brokenTriageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Completed);
      response.FilerEmailed.ShouldBeFalse();
      response.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.Completed);

      TriageWorld silentTriageWorld = new();
      FeedbackItem otherFeedbackItem = await silentTriageWorld.AddAsync(silentTriageWorld.FilerPrincipalId, day: 1);
      (await silentTriageWorld.ChangeStatusAsync(otherFeedbackItem.Id, ContractStatus.Completed)).FilerEmailed.ShouldBeFalse();
      silentTriageWorld.TriageMailCapture.Messages.ShouldBeEmpty();
    }

    public static Task ChangeStatusValidator_Should_RejectNew()
    {
      ChangeStatusContract.Validator validator = new();
      Guid id = Guid.NewGuid();
      validator.Validate(new ChangeStatusContract.Command { FeedbackItemId = FeedbackItemId.From(id), FeedbackStatus = ContractStatus.New })
        .IsValid.ShouldBeFalse();
      validator.Validate(new ChangeStatusContract.Command { FeedbackItemId = FeedbackItemId.From(id), FeedbackStatus = ContractStatus.Planned })
        .IsValid.ShouldBeTrue();
      validator.Validate(new ChangeStatusContract.Command { FeedbackItemId = default, FeedbackStatus = ContractStatus.Planned })
        .IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static async Task AdminReply_Should_ReachTheFilerInAppAndByEmail()
    {
      TriageWorld triageWorld = new();
      await triageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      ReplyContract.Response response = (await triageWorld.Reply().Handle(
          new ReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "  Fixed in the next release.  " },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected reply success"));
      response.FilerEmailed.ShouldBeTrue();
      response.ItemFeedbackAdminView.Activity.Single().Body.ShouldBe("Fixed in the next release.");
      triageWorld.TriageMailCapture.Messages.Single().Body.ShouldContain("Fixed in the next release.");

      FilerGetContract.Response filerViewResponse = await triageWorld.FilerGetAsync(feedbackItem.Id);
      filerViewResponse.Activity.Single().FeedbackActivityKind.ShouldBe(ContractActivityKind.AdminReply);
      filerViewResponse.Activity.Single().AuthorPrincipalId.ShouldBeNull();
    }

    public static async Task InternalNote_Should_StayAdminOnlyAndSendNoMail()
    {
      TriageWorld triageWorld = new();
      await triageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      AddNoteContract.Response response = await triageWorld.NoteAsync(feedbackItem.Id, "Probably a duplicate");
      response.ItemFeedbackAdminView.Activity.Single().FeedbackActivityKind.ShouldBe(ContractActivityKind.InternalNote);
      triageWorld.TriageMailCapture.Messages.ShouldBeEmpty();

      FilerGetContract.Response filerViewResponse = await triageWorld.FilerGetAsync(feedbackItem.Id);
      filerViewResponse.Activity.ShouldBeEmpty();
      string json = JsonSerializer.Serialize(filerViewResponse, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldNotContain("Probably a duplicate");
    }

    public static async Task MessageHandlers_Should_RefuseBlankOrOverlongBodies()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      string tooLong = new('x', FeedbackItem.MaxMessageLength + 1);
      foreach (string body in new[] { "   ", tooLong })
      {
        (await triageWorld.Reply().Handle(new ReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = body }, CancellationToken.None))
          .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(400);
        (await triageWorld.Note().Handle(new AddNoteContract.Command { FeedbackItemId = feedbackItem.Id, Body = body }, CancellationToken.None))
          .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(400);
        (await triageWorld.FilerReply(triageWorld.FilerPrincipalId).Handle(
            new FilerReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = body },
            CancellationToken.None))
          .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(400);
      }

      new ReplyContract.Validator().Validate(new ReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "" })
        .IsValid.ShouldBeFalse();
      new AddNoteContract.Validator().Validate(new AddNoteContract.Command { FeedbackItemId = feedbackItem.Id, Body = tooLong })
        .IsValid.ShouldBeFalse();
      ValidationResult okValidationResult = new FilerReplyContract.Validator().Validate(
        new FilerReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "Thanks" });
      okValidationResult.IsValid.ShouldBeTrue();
      (await triageWorld.FilerGetAsync(feedbackItem.Id)).Activity.ShouldBeEmpty();
    }

    public static async Task FilerReply_Should_AnswerOwnItemsOnly()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      await triageWorld.NoteAsync(feedbackItem.Id, "Internal");
      FilerReplyContract.Response response = (await triageWorld.FilerReply(triageWorld.FilerPrincipalId).Handle(
          new FilerReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "Steps to reproduce: ..." },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected filer reply success"));
      response.FeedbackStatus.ShouldBe(ContractStatus.New);
      response.Activity.Single().FeedbackActivityKind.ShouldBe(ContractActivityKind.FilerReply);

      SharedProblemDetails foreignSharedProblemDetails = (await triageWorld.FilerReply(PrincipalId.New()).Handle(
          new FilerReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "Not mine" },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected 404"), sharedProblemDetails => sharedProblemDetails);
      foreignSharedProblemDetails.Status.ShouldBe(404);

      AdminGetContract.Response adminResponse = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = feedbackItem.Id },
          CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected admin get success"));
      adminResponse.ItemFeedbackAdminView.Activity.Select(feedbackActivityEntry => feedbackActivityEntry.FeedbackActivityKind)
        .ShouldBe([ContractActivityKind.InternalNote, ContractActivityKind.FilerReply]);
      adminResponse.ItemFeedbackAdminView.Activity[1].AuthorPrincipalId.ShouldBe(triageWorld.FilerPrincipalId);
    }

    public static async Task ActivityFrom_Should_ReturnAnOldItemOnlyAfterAFilerReply()
    {
      TriageWorld triageWorld = new();
      FeedbackItem oldFeedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      FeedbackItem recentFeedbackItem = await triageWorld.AddAsync(PrincipalId.New(), day: 5);
      DateTimeOffset since = TriageWorld.Day(3);
      AdminListContract.Query changedQuery = new() { ActivityFrom = since };

      AdminListContract.Response beforeResponse = await triageWorld.ListAsync(changedQuery);
      beforeResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([recentFeedbackItem.Id]);
      beforeResponse.Items[0].LastActivityAt.ShouldBe(TriageWorld.Day(5));

      oldFeedbackItem.AddFilerReply(triageWorld.FilerPrincipalId, "It happened again.", TriageWorld.Day(4));
      (await triageWorld.PostgresFeedbackTestStore.UpdateAsync(oldFeedbackItem)).ShouldBeTrue();

      AdminListContract.Response afterResponse = await triageWorld.ListAsync(changedQuery);
      afterResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([recentFeedbackItem.Id, oldFeedbackItem.Id]);
      afterResponse.Items.Single(item => item.FeedbackItemId == oldFeedbackItem.Id).LastActivityAt.ShouldBe(TriageWorld.Day(4));
      (await triageWorld.ListAsync(new AdminListContract.Query { ActivityFrom = TriageWorld.Day(4), FeedbackKind = ContractKind.FeatureRequest }))
        .TotalCount.ShouldBe(0, "ActivityFrom ANDs with the other filters");
      (await triageWorld.ListAsync(new AdminListContract.Query { ActivityFrom = TriageWorld.Day(4).AddTicks(10) }))
        .Items.Select(item => item.FeedbackItemId).ShouldBe([recentFeedbackItem.Id], "ActivityFrom is inclusive, not later");
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.LastActivityAt, descending: true)).ShouldBe([recentFeedbackItem.Id, oldFeedbackItem.Id]);
      (await triageWorld.SortedIdsAsync(FeedbackListSortColumn.LastActivityAt, descending: false)).ShouldBe([oldFeedbackItem.Id, recentFeedbackItem.Id]);

      AdminGetContract.Response detailResponse = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = oldFeedbackItem.Id }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected admin get success"));
      detailResponse.ItemFeedbackAdminView.LastActivityAt.ShouldBe(TriageWorld.Day(4));
      detailResponse.ItemFeedbackAdminView.FiledAt.ShouldBe(TriageWorld.Day(1));
    }

    public static async Task UnsignedWrites_Should_Return401()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      Guid id = feedbackItem.Id.Value;
      (await triageWorld.ChangeStatus(null).Handle(new ChangeStatusContract.Command { FeedbackItemId = FeedbackItemId.From(id), FeedbackStatus = ContractStatus.Planned }, CancellationToken.None))
        .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(401);
      (await triageWorld.Reply(null).Handle(new ReplyContract.Command { FeedbackItemId = FeedbackItemId.From(id), Body = "x" }, CancellationToken.None))
        .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(401);
      (await triageWorld.Note(null).Handle(new AddNoteContract.Command { FeedbackItemId = FeedbackItemId.From(id), Body = "x" }, CancellationToken.None))
        .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(401);
      (await triageWorld.FilerReply(null).Handle(new FilerReplyContract.Command { FeedbackItemId = FeedbackItemId.From(id), Body = "x" }, CancellationToken.None))
        .Match(_ => 0, sharedProblemDetails => sharedProblemDetails.Status ?? 0).ShouldBe(401);
      feedbackItem.Activity.ShouldBeEmpty();
    }

    public static Task MockFactories_Should_ProduceDeterministicSamples()
    {
      AdminListContract.GetMockResponseFactory()(new AdminListContract.Query()).Items.Length.ShouldBe(2);
      Guid id = Guid.Parse("66666666-6666-6666-6666-666666666666");
      AdminGetContract.GetMockResponseFactory()(new AdminGetContract.Query { FeedbackItemId = FeedbackItemId.From(id) }).ItemFeedbackAdminView.FeedbackItemId.Value.ShouldBe(id);
      ChangeStatusContract.GetMockResponseFactory()(new ChangeStatusContract.Command { FeedbackItemId = FeedbackItemId.From(id), FeedbackStatus = ContractStatus.Planned })
        .ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.Planned);
      FilerGetContract.GetMockResponseFactory()(new FilerGetContract.Query { FeedbackItemId = FeedbackItemId.From(id) })
        .Activity.ShouldNotContain(feedbackActivityEntry => feedbackActivityEntry.FeedbackActivityKind == ContractActivityKind.InternalNote);
      return Task.CompletedTask;
    }

    public static Task AdminView_Should_RoundTripAsPascalCaseEnumStrings()
    {
      FeedbackAdminView feedbackAdminView = FeedbackAdminView.Sample(FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")), ContractStatus.Planned);
      string json = JsonSerializer.Serialize(new AdminGetContract.Response(feedbackAdminView), ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"feedbackStatus\":\"Planned\"");
      json.ShouldContain("\"feedbackActivityKind\":\"InternalNote\"");
      AdminGetContract.Response parsedResponse = JsonSerializer
        .Deserialize<AdminGetContract.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();
      parsedResponse.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.Planned);
      parsedResponse.ItemFeedbackAdminView.Activity.Count.ShouldBe(3);
      parsedResponse.ItemFeedbackAdminView.Activity[0].ToFeedbackStatus.ShouldBe(ContractStatus.Planned);
      parsedResponse.ItemFeedbackAdminView.LastActivityAt.ShouldBe(feedbackAdminView.LastActivityAt);
      return Task.CompletedTask;
    }
  }

}
