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
// Jaribu runfile for task 336: the owner display name on list rows and the admin view (set only
// with admin.profiles.read, defaults for unopened accounts, one directory batch per page).
// Task 521 (FeedbackFilingContext_Given_): a filing stores the server's version (never the
// client's) and the submitted page path; a filing without a path still succeeds; the validator
// refuses a path with a query, a fragment, an absolute or protocol-relative URL, whitespace, or
// over the limit; the contract rule matches the domain copy; and the admin list, detail and
// mutation views return both.
#endregion

#region Design
// AdminView_Should_NameTheFilerOnlyWithProfilesRead: A mutation returns the same view, so the
// detail page keeps the name after a write.
// AgentToken_WithAdministratorRole_Should_NotReadOwnerNames: The same principal, evaluated as a
// human session, holds admin.profiles.read through the Administrator role. The agent-token path
// above must not have used that grant.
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
  using Microsoft.Extensions.Logging.Abstractions;
  using Shouldly;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Architecture.Versioning;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using AdminGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedbackForAdmin;
  using AdminListContract = TimeWarp.Architecture.Features.Feedback.ListFeedback;
  using ChangeStatusContract = TimeWarp.Architecture.Features.Feedback.ChangeFeedbackStatus;
  using ContractActivityKind = TimeWarp.Architecture.Features.Feedback.FeedbackActivityKind;
  using ContractKind = TimeWarp.Architecture.Features.Feedback.FeedbackKind;
  using ContractSeverity = TimeWarp.Architecture.Features.Feedback.FeedbackSeverity;
  using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
  using DomainKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind;
  using FilerGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedback;
  using SetSeverityContract = TimeWarp.Architecture.Features.Feedback.SetFeedbackSeverity;
  using SubmitContract = TimeWarp.Architecture.Features.Feedback.SubmitFeedback;
  using SubmitHandler = TimeWarp.Architecture.Features.Feedback.Application.SubmitFeedback.Handler;

  [TestTag("Handler")]
  internal class FeedbackOwnerName_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackOwnerName_Given_>();

    public static async Task List_WithProfilesRead_Should_NameOwnersInOneBatchPerPage()
    {
      TriageWorld triageWorld = new();
      PrincipalId adaPrincipalId = PrincipalId.New();
      PrincipalId gracePrincipalId = PrincipalId.New();
      Principal noProfilePrincipal = Principal.Create(PrincipalKind.Human);
      noProfilePrincipal.SetDisplayName("Mira Lane");
      await triageWorld.InMemoryPrincipalStore.AddPrincipalAsync(noProfilePrincipal);
      PrincipalId noProfilePrincipalId = noProfilePrincipal.Id;
      await triageWorld.AddProfileAsync(adaPrincipalId, "Ada Lovelace");
      await triageWorld.AddProfileAsync(gracePrincipalId, "Grace Hopper");
      await triageWorld.AddAsync(adaPrincipalId, day: 1);
      await triageWorld.AddAsync(adaPrincipalId, day: 2);
      await triageWorld.AddAsync(gracePrincipalId, day: 3);
      await triageWorld.AddAsync(noProfilePrincipalId, day: 4);

      AdminListContract.Response response = await triageWorld.ListAsync(new AdminListContract.Query());

      response.Items.Select(item => item.OwnerDisplayName)
        .ShouldBe(["Mira Lane", "Grace Hopper", "Ada Lovelace", "Ada Lovelace"]);
      triageWorld.TriageCountingDirectory.Batches.Count.ShouldBe(1, "one batch per page, never one call per row");
      triageWorld.TriageCountingDirectory.Batches[0].Order().ShouldBe(new[] { adaPrincipalId, gracePrincipalId, noProfilePrincipalId }.Order(), "distinct owners only");
    }

    public static async Task List_WithoutProfilesRead_Should_ShowIdsOnlyAndNeverAskTheDirectory()
    {
      TriageWorld triageWorld = new(grantProfilesRead: false);
      PrincipalId adaPrincipalId = PrincipalId.New();
      await triageWorld.AddProfileAsync(adaPrincipalId, "Ada Lovelace");
      await triageWorld.AddAsync(adaPrincipalId, day: 1);

      AdminListContract.Response response = await triageWorld.ListAsync(new AdminListContract.Query());

      response.Items.Single().OwnerPrincipalId.ShouldBe(adaPrincipalId);
      response.Items.Single().OwnerDisplayName.ShouldBeNull();
      triageWorld.TriageCountingDirectory.Batches.ShouldBeEmpty();
    }

    public static async Task EmptyPage_Should_NotAskTheDirectory()
    {
      TriageWorld triageWorld = new();
      (await triageWorld.ListAsync(new AdminListContract.Query())).Items.ShouldBeEmpty();
      triageWorld.TriageCountingDirectory.Batches.ShouldBeEmpty();
    }

    public static async Task MergedAuthor_Should_BeResolvedOnlyForAdminsAndNamedOnlyWithProfileAccess()
    {
      foreach (bool grant in new[] { true, false })
      {
        TriageWorld triageWorld = new(grantProfilesRead: grant);
        PrincipalId firstPrincipalId = PrincipalId.New();
        PrincipalId middlePrincipalId = PrincipalId.New();
        PrincipalId finalPrincipalId = PrincipalId.New();
        foreach (PrincipalId principalId in new[] { firstPrincipalId, middlePrincipalId, finalPrincipalId })
        {
          await triageWorld.InMemoryPrincipalStore.AddPrincipalAsync(Principal.Create(PrincipalKind.Human, principalId));
        }

        FeedbackItem feedbackItem = TriageWorld.Filed(triageWorld.FilerPrincipalId, TriageWorld.Day(1));
        feedbackItem.AddAdminReply(firstPrincipalId, "Investigating", TriageWorld.Day(2));
        feedbackItem.AddFilerReply(triageWorld.FilerPrincipalId, "Thanks", TriageWorld.Day(3));
        await triageWorld.PostgresFeedbackTestStore.AddAsync(feedbackItem);
        await triageWorld.InMemoryPrincipalStore.MergePrincipalAsync(firstPrincipalId, middlePrincipalId);
        await triageWorld.InMemoryPrincipalStore.MergePrincipalAsync(middlePrincipalId, finalPrincipalId);
        Principal finalPrincipal = (await triageWorld.InMemoryPrincipalStore.GetPrincipalAsync(finalPrincipalId)).ShouldNotBeNull();
        string generatedName = triageWorld.TriageCountingDirectory.DefaultFor(finalPrincipal).DisplayName;

        IReadOnlyList<FeedbackActivityEntry> activity = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = feedbackItem.Id }, CancellationToken.None)).AsT0.ItemFeedbackAdminView.Activity;
        activity[0].AuthorPrincipalId.ShouldBe(firstPrincipalId);
        activity[0].AuthorSurvivingAccount.ShouldBe(new SurvivingAccount(finalPrincipalId, grant ? generatedName : null));
        activity[1].AuthorSurvivingAccount.ShouldBeNull();
        triageWorld.TriageCountingDirectory.Batches.Count.ShouldBe(grant ? 1 : 0);
        FilerGetContract.Response filerResponse = await triageWorld.FilerGetAsync(feedbackItem.Id);
        filerResponse.Activity.Count.ShouldBe(2);
        filerResponse.Activity.ShouldAllBe(feedbackActivityEntry => feedbackActivityEntry.AuthorPrincipalId == null && feedbackActivityEntry.AuthorSurvivingAccount == null);
      }
    }

    public static async Task AdminView_Should_NameTheFilerOnlyWithProfilesRead()
    {
      TriageWorld triageWorld = new();
      await triageWorld.AddProfileAsync(triageWorld.FilerPrincipalId, "Ada Lovelace");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      Principal unopenedPrincipal = Principal.Create(PrincipalKind.Human);
      await triageWorld.InMemoryPrincipalStore.AddPrincipalAsync(unopenedPrincipal);
      FeedbackItem unopenedFeedbackItem = await triageWorld.AddAsync(unopenedPrincipal.Id, day: 2);

      AdminGetContract.Response namedResponse = (await triageWorld.AdminGet()
          .Handle(new AdminGetContract.Query { FeedbackItemId = feedbackItem.Id }, CancellationToken.None)).AsT0;
      namedResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBe("Ada Lovelace");
      triageWorld.TriageCountingDirectory.Batches.Count.ShouldBe(1);

      AdminGetContract.Response missingResponse = (await triageWorld.AdminGet()
          .Handle(new AdminGetContract.Query { FeedbackItemId = unopenedFeedbackItem.Id }, CancellationToken.None)).AsT0;
      missingResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBe(triageWorld.TriageCountingDirectory.DefaultFor(unopenedPrincipal).DisplayName);

      (await triageWorld.NoteAsync(feedbackItem.Id, "Checked")).ItemFeedbackAdminView.OwnerDisplayName.ShouldBe("Ada Lovelace");

      TriageWorld gatedTriageWorld = new(grantProfilesRead: false);
      await gatedTriageWorld.AddProfileAsync(gatedTriageWorld.FilerPrincipalId, "Ada Lovelace");
      FeedbackItem hiddenFeedbackItem = await gatedTriageWorld.AddAsync(gatedTriageWorld.FilerPrincipalId, day: 1);
      AdminGetContract.Response noPiiResponse = (await gatedTriageWorld.AdminGet()
          .Handle(new AdminGetContract.Query { FeedbackItemId = hiddenFeedbackItem.Id }, CancellationToken.None)).AsT0;
      noPiiResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBeNull();
      noPiiResponse.ItemFeedbackAdminView.OwnerPrincipalId.ShouldBe(gatedTriageWorld.FilerPrincipalId);
      gatedTriageWorld.TriageCountingDirectory.Batches.ShouldBeEmpty();
    }

    public static async Task AgentToken_WithAdministratorRole_Should_NotReadOwnerNames()
    {
      TriageWorld triageWorld = new();
      await triageWorld.AddProfileAsync(triageWorld.FilerPrincipalId, "Ada Lovelace");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      AdminGetContract.Query query = new() { FeedbackItemId = feedbackItem.Id };
      triageWorld.HoldAgentScopes(triageWorld.AdminPrincipalId, AgentScopes.FeedbackRead);

      AdminGetContract.Response agentResponse = (await triageWorld.AdminGet().Handle(query, CancellationToken.None)).AsT0;
      agentResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBeNull();
      triageWorld.TriageCountingDirectory.Batches.ShouldBeEmpty();

      triageWorld.ReleaseAgentScopes(triageWorld.AdminPrincipalId);
      AdminGetContract.Response humanResponse = (await triageWorld.AdminGet().Handle(query, CancellationToken.None)).AsT0;
      humanResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBe("Ada Lovelace");
      triageWorld.TriageCountingDirectory.Batches.Count.ShouldBe(1);
    }

    public static async Task List_Should_TreatOmittedSeverityAsEveryItemAndUnsetAsUnreviewed()
    {
      TriageWorld triageWorld = new();
      FeedbackItem unreviewedFeedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      FeedbackItem reviewedFeedbackItem = await triageWorld.AddAsync(PrincipalId.New(), day: 2);
      (await triageWorld.SetSeverityAsync(reviewedFeedbackItem.Id, ContractSeverity.Low)).ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.New);

      AdminListContract.Response allResponse = await triageWorld.ListAsync(new AdminListContract.Query { IncludeClosed = true });
      allResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([reviewedFeedbackItem.Id, unreviewedFeedbackItem.Id]);
      allResponse.Items.Single(item => item.FeedbackItemId == reviewedFeedbackItem.Id).FeedbackSeverity.ShouldBe(ContractSeverity.Low);
      allResponse.Items.Single(item => item.FeedbackItemId == unreviewedFeedbackItem.Id).FeedbackSeverity.ShouldBe(ContractSeverity.Unset);

      AdminListContract.Response queueResponse = await triageWorld.ListAsync(
        new AdminListContract.Query { IncludeClosed = true, FeedbackSeverity = ContractSeverity.Unset });
      queueResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([unreviewedFeedbackItem.Id]);

      new AdminListContract.Query { FeedbackSeverity = ContractSeverity.Unset }.GetRouteWithQueryString()
        .ShouldContain("Severity=Unset");
      new AdminListContract.Query().GetRouteWithQueryString()
        .Contains("Severity", StringComparison.Ordinal).ShouldBeFalse();
    }

    public static async Task SetSeverity_Should_LeaveStatusAndSendNoMail_AndCompletedStillEmails()
    {
      TriageWorld triageWorld = new();
      await triageWorld.SetFilerEmailAsync("ada@example.com");
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);

      SetSeverityContract.Response setResponse = await triageWorld.SetSeverityAsync(feedbackItem.Id, ContractSeverity.Medium);
      setResponse.ItemFeedbackAdminView.FeedbackSeverity.ShouldBe(ContractSeverity.Medium);
      setResponse.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.New);
      setResponse.ItemFeedbackAdminView.Activity.ShouldContain(feedbackActivityEntry =>
        feedbackActivityEntry.FeedbackActivityKind == ContractActivityKind.SeverityChange
        && feedbackActivityEntry.FromFeedbackSeverity == ContractSeverity.Unset
        && feedbackActivityEntry.ToFeedbackSeverity == ContractSeverity.Medium
        && feedbackActivityEntry.Body == null
        && feedbackActivityEntry.FromFeedbackStatus == null);
      triageWorld.TriageMailCapture.Messages.ShouldBeEmpty();

      (await triageWorld.SetSeverityProblemAsync(feedbackItem.Id, ContractSeverity.Medium)).Status.ShouldBe(409);
      (await triageWorld.SetSeverityProblemAsync(feedbackItem.Id, ContractSeverity.Unset)).Status.ShouldBe(400);
      triageWorld.TriageMailCapture.Messages.ShouldBeEmpty();

      ChangeStatusContract.Response completedResponse = await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Completed);
      completedResponse.FilerEmailed.ShouldBeTrue();
      completedResponse.ItemFeedbackAdminView.FeedbackSeverity.ShouldBe(ContractSeverity.Medium);
      completedResponse.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.Completed);
      triageWorld.TriageMailCapture.Messages.Count.ShouldBe(1);
      triageWorld.TriageMailCapture.Messages[0].To.ShouldContain("ada@example.com");
    }

    public static async Task FilerJson_Should_OmitSeverityOnGetAndListMine()
    {
      TriageWorld triageWorld = new();
      FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
      await triageWorld.SetSeverityAsync(feedbackItem.Id, ContractSeverity.High);
      await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.UnderReview);

      FilerGetContract.Response getResponse = await triageWorld.FilerGetAsync(feedbackItem.Id);
      getResponse.Activity.ShouldNotContain(feedbackActivityEntry => feedbackActivityEntry.FeedbackActivityKind == ContractActivityKind.SeverityChange);
      getResponse.Activity.ShouldContain(feedbackActivityEntry => feedbackActivityEntry.FeedbackActivityKind == ContractActivityKind.StatusChange);
      string getJson = JsonSerializer.Serialize(getResponse, ContractSerializationDefaults.JsonSerializerOptions);
      getJson.Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

      string listJson = JsonSerializer.Serialize(await triageWorld.FilerListAsync(), ContractSerializationDefaults.JsonSerializerOptions);
      listJson.Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
    }

    public static Task Contracts_Should_CarryOwnerDisplayNameThroughJson()
    {
      AdminListContract.Item rowItem = new(
        FeedbackItemId.New(), PrincipalId.New(), ContractKind.BugReport, ContractStatus.New, "Title", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, "Ada");
      string json = JsonSerializer.Serialize(new AdminListContract.Response(1, [rowItem], 1, 25), ContractSerializationDefaults.JsonSerializerOptions);
      JsonSerializer.Deserialize<AdminListContract.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull().Items[0].OwnerDisplayName.ShouldBe("Ada");

      FeedbackAdminView feedbackAdminView = FeedbackAdminView.Sample(FeedbackItemId.New());
      string viewJson = JsonSerializer.Serialize(feedbackAdminView, ContractSerializationDefaults.JsonSerializerOptions);
      JsonSerializer.Deserialize<FeedbackAdminView>(viewJson, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull().OwnerDisplayName.ShouldBe("Ada Lovelace");
      return Task.CompletedTask;
    }
  }

  [TestTag("Handler")]
  internal class FeedbackFilingContext_Given_
  {
    private const string ServerVersion = "9.8.7-test+0123abc";

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackFilingContext_Given_>();

    public static async Task Submit_Should_StoreTheServerVersionAndThePagePath()
    {
      TriageWorld triageWorld = new();
      SubmitContract.Command command = Complaint("Counter stuck");
      command.PagePath = "/Counter";
      SubmitContract.Response response = await SubmitAsync(triageWorld, command, ServerVersion);

      FeedbackItem storedFeedbackItem = (await triageWorld.PostgresFeedbackTestStore.FindAsync(FeedbackItemId.From(response.FeedbackItemId.Value))).ShouldNotBeNull();
      storedFeedbackItem.AppVersion.ShouldBe(ServerVersion);
      storedFeedbackItem.PagePath.ShouldBe("/Counter");
    }

    public static async Task SubmitWithoutPagePath_Should_FileWithNoPath()
    {
      TriageWorld triageWorld = new();
      SubmitContract.Response withNullResponse = await SubmitAsync(triageWorld, Complaint("No page"), ServerVersion);
      SubmitContract.Command emptyCommand = Complaint("Empty page");
      emptyCommand.PagePath = "";
      SubmitContract.Response withEmptyResponse = await SubmitAsync(triageWorld, emptyCommand, ServerVersion);

      foreach (FeedbackItemId feedbackItemId in new[] { withNullResponse.FeedbackItemId, withEmptyResponse.FeedbackItemId })
      {
        FeedbackItem storedFeedbackItem = (await triageWorld.PostgresFeedbackTestStore.FindAsync(feedbackItemId)).ShouldNotBeNull();
        storedFeedbackItem.PagePath.ShouldBeNull();
        storedFeedbackItem.AppVersion.ShouldBe(ServerVersion);
      }
    }

    public static async Task SubmitWithAnOverlongServerVersion_Should_StillFile()
    {
      TriageWorld triageWorld = new();
      string longVersion = "1.0.0+" + new string('a', FeedbackItem.MaxAppVersionLength);
      SubmitContract.Response response = await SubmitAsync(triageWorld, Complaint("Long version"), longVersion);

      FeedbackItem storedFeedbackItem = (await triageWorld.PostgresFeedbackTestStore.FindAsync(FeedbackItemId.From(response.FeedbackItemId.Value))).ShouldNotBeNull();
      storedFeedbackItem.AppVersion.ShouldBe(longVersion[..FeedbackItem.MaxAppVersionLength]);
    }

    public static async Task AppVersionAndPagePath_Should_ReachTheAdminListAndDetail()
    {
      TriageWorld triageWorld = new();
      SubmitContract.Command command = Complaint("Counter is stuck");
      command.PagePath = "/Counter";
      FeedbackItemId recordedFeedbackItemId = (await SubmitAsync(triageWorld, command, ServerVersion)).FeedbackItemId;
      FeedbackItem olderFeedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);

      AdminListContract.Response listResponse = await triageWorld.ListAsync(new AdminListContract.Query());
      AdminListContract.Item listedItem = listResponse.Items.Single(item => item.FeedbackItemId == recordedFeedbackItemId);
      listedItem.AppVersion.ShouldBe(ServerVersion);
      listedItem.PagePath.ShouldBe("/Counter");
      AdminListContract.Item legacyItem = listResponse.Items.Single(item => item.FeedbackItemId == olderFeedbackItem.Id);
      legacyItem.AppVersion.ShouldBeNull();
      legacyItem.PagePath.ShouldBeNull();

      AdminGetContract.Response detailResponse = (await triageWorld.AdminGet().Handle(
          new AdminGetContract.Query { FeedbackItemId = recordedFeedbackItemId }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected admin get success"));
      detailResponse.ItemFeedbackAdminView.AppVersion.ShouldBe(ServerVersion);
      detailResponse.ItemFeedbackAdminView.PagePath.ShouldBe("/Counter");

      ChangeStatusContract.Response changedResponse = await triageWorld.ChangeStatusAsync(recordedFeedbackItemId, ContractStatus.UnderReview);
      changedResponse.ItemFeedbackAdminView.AppVersion.ShouldBe(ServerVersion);
      changedResponse.ItemFeedbackAdminView.PagePath.ShouldBe("/Counter");
      FeedbackItem storedFeedbackItem = (await triageWorld.PostgresFeedbackTestStore.FindAsync(recordedFeedbackItemId)).ShouldNotBeNull();
      storedFeedbackItem.AppVersion.ShouldBe(ServerVersion);
      storedFeedbackItem.PagePath.ShouldBe("/Counter");
    }

    public static Task AdminView_Should_RoundTripVersionAndPath()
    {
      FeedbackAdminView feedbackAdminView = FeedbackAdminView.Sample(FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")));
      string json = JsonSerializer.Serialize(new AdminGetContract.Response(feedbackAdminView), ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"pagePath\":\"/Counter\"");
      AdminGetContract.Response parsedResponse = JsonSerializer
        .Deserialize<AdminGetContract.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();
      parsedResponse.ItemFeedbackAdminView.AppVersion.ShouldBe(feedbackAdminView.AppVersion);
      parsedResponse.ItemFeedbackAdminView.PagePath.ShouldBe(feedbackAdminView.PagePath);
      return Task.CompletedTask;
    }

    public static Task Validator_Should_AcceptAnAppPathOrNone()
    {
      foreach (string? path in new[] { null, "", "/", "/Counter", "/Feedback/11111111-1111-1111-1111-111111111111", "/a%20b" })
      {
        SubmitContract.Command command = Complaint("Path");
        command.PagePath = path;
        new SubmitContract.Validator().Validate(command).IsValid.ShouldBeTrue($"'{path}' is an app path or absent");
      }

      return Task.CompletedTask;
    }

    public static Task Validator_Should_RefuseAPathThatIsNotAnAppPath()
    {
      string[] refused =
      [
        "/Counter?token=secret",
        "/Counter#section",
        "https://evil.example/Counter",
        "//evil.example/Counter",
        "Counter",
        "/Count er",
        " ",
        "/a\\b",
        "/" + new string('a', SubmitContract.MaxPagePathLength),
      ];
      foreach (string path in refused)
      {
        SubmitContract.Command command = Complaint("Path");
        command.PagePath = path;
        ValidationResult validationResult = new SubmitContract.Validator().Validate(command);
        validationResult.IsValid.ShouldBeFalse($"'{path}' must be refused");
        validationResult.Errors.ShouldContain(validationFailure =>
          string.Equals(validationFailure.PropertyName, nameof(SubmitContract.Command.PagePath), StringComparison.OrdinalIgnoreCase));
      }

      return Task.CompletedTask;
    }

    public static Task PagePathRule_Should_MatchTheDomainCopy()
    {
      SubmitContract.MaxPagePathLength.ShouldBe(FeedbackItem.MaxPagePathLength);
      string[] samples = ["/", "/Counter", "/a/b/c", "/Counter?x=1", "/Counter#y", "//host/x", "https://host/x", "x", "/a b", "/a\tb", "/a\\b"];
      foreach (string sample in samples)
      {
        SubmitContract.IsPagePath(sample).ShouldBe(FeedbackItem.IsAppRelativePath(sample), sample);
      }

      Should.Throw<ArgumentException>(() => FeedbackItem.File(
        PrincipalId.New(), DomainKind.Other, "Title", "Body", DateTimeOffset.UtcNow, pagePath: "/Counter?token=secret"));
      Should.Throw<ArgumentOutOfRangeException>(() => FeedbackItem.File(
        PrincipalId.New(), DomainKind.Other, "Title", "Body", DateTimeOffset.UtcNow,
        pagePath: "/" + new string('a', FeedbackItem.MaxPagePathLength)));
      FeedbackItem blankFeedbackItem = FeedbackItem.File(
        PrincipalId.New(), DomainKind.Other, "Title", "Body", DateTimeOffset.UtcNow, appVersion: "  ", pagePath: " ");
      blankFeedbackItem.AppVersion.ShouldBeNull();
      blankFeedbackItem.PagePath.ShouldBeNull();
      return Task.CompletedTask;
    }

    private static SubmitContract.Command Complaint(string title) => new()
    {
      FeedbackKind = ContractKind.Complaint,
      Title = title,
      Body = $"Body for {title}",
    };

    private static async Task<SubmitContract.Response> SubmitAsync(
      TriageWorld triageWorld,
      SubmitContract.Command command,
      string? serverVersion)
    {
      SubmitHandler handler = new(
        new TriagePrincipalAccessor(triageWorld.FilerPrincipalId),
        triageWorld.PostgresFeedbackTestStore,
        triageWorld.ProfileEmailLookup,
        triageWorld.TriageMailCapture,
        new TriageBaseUrl(null),
        NullLogger<SubmitHandler>.Instance,
        triageWorld.PostgresFeedbackAttachmentTestStore,
        new FixedVersion(serverVersion));
      return (await handler.Handle(command, CancellationToken.None))
        .Match(response => response, sharedProblemDetails => throw new InvalidOperationException($"Expected submit success: {sharedProblemDetails.Detail}"));
    }

    private sealed class FixedVersion : IAppVersionAccessor
    {
      private readonly string? Version;

      public FixedVersion(string? version) => Version = version;

      public string? GetVersion() => Version;
    }
  }

}
