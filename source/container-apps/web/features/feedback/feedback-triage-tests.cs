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
// Jaribu runfile for task 314: the FeedbackItem status and thread mutations and their
// invariants, plus the authorization surface: each contract's [EndpointAuthorize] policy and the
// Administrator-only seed. Task 520: LastActivityAt starts at FiledAt and each of the five
// thread mutations moves it to the new entry's At. HTTP 401/403 and no-PII proofs live in
// web-server-integration-tests (admin-feedback-authorization-*-tests).
#endregion

#region Design
// Task 409: ReplyAsFiler lists the agent-token scheme (SessionOrAgentToken) so a linked agent can
// reply for the filer under a delegated grant; ReplyToFeedback (admin.feedback.manage) stays
// session-only.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Feedback
{

  using System.Reflection;
  using Shouldly;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Identity;
  using TimeWarp.Mail;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using AddNoteContract = TimeWarp.Architecture.Features.Feedback.AddFeedbackNote;
  using AdminGetContract = TimeWarp.Architecture.Features.Feedback.GetFeedbackForAdmin;
  using AdminListContract = TimeWarp.Architecture.Features.Feedback.ListFeedback;
  using ChangeStatusContract = TimeWarp.Architecture.Features.Feedback.ChangeFeedbackStatus;
  using ContractActivityKind = TimeWarp.Architecture.Features.Feedback.FeedbackActivityKind;
  using ContractSeverity = TimeWarp.Architecture.Features.Feedback.FeedbackSeverity;
  using ContractStatus = TimeWarp.Architecture.Features.Feedback.FeedbackStatus;
  using DomainActivityKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackActivityKind;
  using DomainSeverity = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackSeverity;
  using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;
  using FilerReplyContract = TimeWarp.Architecture.Features.Feedback.ReplyAsFiler;
  using ReplyContract = TimeWarp.Architecture.Features.Feedback.ReplyToFeedback;
  using SetSeverityContract = TimeWarp.Architecture.Features.Feedback.SetFeedbackSeverity;

  [TestTag("Domain")]
  internal class FeedbackItemTriage_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackItemTriage_Given_>();

    private static readonly DateTimeOffset At = new(2026, 10, 12, 0, 0, 0, TimeSpan.Zero);

    public static async Task RefusedMail_Should_PreserveStatusAndReplyWithoutReportingDelivery()
    {
      foreach (EmailSendStatus emailSendStatus in new[] { EmailSendStatus.Fenced, EmailSendStatus.Suppressed })
      {
        TriageMailCapture triageMailCapture = new(emailSendStatus);
        TriageWorld triageWorld = new(triageMailCapture);
        await triageWorld.SetFilerEmailAsync("ada@example.com");
        FeedbackItem feedbackItem = await triageWorld.AddAsync(triageWorld.FilerPrincipalId, day: 1);
        ReplyContract.Response replyResponse = (await triageWorld.Reply().Handle(
            new ReplyContract.Command { FeedbackItemId = feedbackItem.Id, Body = "Saved reply" }, CancellationToken.None))
          .Match(response => response, _ => throw new InvalidOperationException("Expected reply success"));
        replyResponse.FilerEmailed.ShouldBeFalse();
        (await triageWorld.FilerGetAsync(feedbackItem.Id)).Activity.Single().Body.ShouldBe("Saved reply");
        ChangeStatusContract.Response changeResponse = await triageWorld.ChangeStatusAsync(feedbackItem.Id, ContractStatus.Completed);
        changeResponse.FilerEmailed.ShouldBeFalse();
        changeResponse.ItemFeedbackAdminView.FeedbackStatus.ShouldBe(ContractStatus.Completed);
        triageMailCapture.Messages.Count.ShouldBe(2);
        triageMailCapture.Messages.ShouldAllBe(emailMessage => emailMessage.MailCategory == MailCategory.Transactional);
      }
    }

    public static Task File_Should_StartNewWithAnEmptyThread()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.New);
      feedbackItem.FeedbackSeverity.ShouldBe(DomainSeverity.Unset);
      feedbackItem.Activity.ShouldBeEmpty();
      return Task.CompletedTask;
    }

    public static Task ChangeStatus_Should_RecordFromToWhoAndWhen()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      PrincipalId adminPrincipalId = PrincipalId.New();
      FeedbackActivity entryFeedbackActivity = feedbackItem.ChangeStatus(DomainStatus.UnderReview, adminPrincipalId, At);
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.UnderReview);
      entryFeedbackActivity.FeedbackActivityKind.ShouldBe(DomainActivityKind.StatusChange);
      entryFeedbackActivity.FromFeedbackStatus.ShouldBe(DomainStatus.New);
      entryFeedbackActivity.ToFeedbackStatus.ShouldBe(DomainStatus.UnderReview);
      entryFeedbackActivity.AuthorPrincipalId.ShouldBe(adminPrincipalId);
      entryFeedbackActivity.At.ShouldBe(At);
      entryFeedbackActivity.Sequence.ShouldBe(1);
      entryFeedbackActivity.Body.ShouldBeNull();
      entryFeedbackActivity.FromFeedbackSeverity.ShouldBeNull();
      entryFeedbackActivity.ToFeedbackSeverity.ShouldBeNull();
      feedbackItem.FeedbackSeverity.ShouldBe(DomainSeverity.Unset);
      return Task.CompletedTask;
    }

    public static Task SetSeverity_Should_RecordFromToWhoAndWhenWithoutMovingStatus()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      PrincipalId reviewerPrincipalId = PrincipalId.New();
      FeedbackActivity entryFeedbackActivity = feedbackItem.SetSeverity(DomainSeverity.High, reviewerPrincipalId, At);
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.New);
      feedbackItem.FeedbackSeverity.ShouldBe(DomainSeverity.High);
      entryFeedbackActivity.FeedbackActivityKind.ShouldBe(DomainActivityKind.SeverityChange);
      entryFeedbackActivity.FromFeedbackSeverity.ShouldBe(DomainSeverity.Unset);
      entryFeedbackActivity.ToFeedbackSeverity.ShouldBe(DomainSeverity.High);
      entryFeedbackActivity.FromFeedbackStatus.ShouldBeNull();
      entryFeedbackActivity.ToFeedbackStatus.ShouldBeNull();
      entryFeedbackActivity.Body.ShouldBeNull();
      entryFeedbackActivity.AuthorPrincipalId.ShouldBe(reviewerPrincipalId);
      entryFeedbackActivity.At.ShouldBe(At);
      entryFeedbackActivity.Sequence.ShouldBe(1);
      entryFeedbackActivity.IsVisibleToFiler.ShouldBeFalse();

      feedbackItem.ChangeStatus(DomainStatus.Planned, reviewerPrincipalId, At.AddMinutes(1));
      feedbackItem.FeedbackSeverity.ShouldBe(DomainSeverity.High);
      feedbackItem.SetSeverity(DomainSeverity.Critical, reviewerPrincipalId, At.AddMinutes(2));
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.Planned);
      feedbackItem.FeedbackSeverity.ShouldBe(DomainSeverity.Critical);
      feedbackItem.Activity.Count.ShouldBe(3);
      feedbackItem.Activity.Count(feedbackActivity => feedbackActivity.FeedbackActivityKind == DomainActivityKind.SeverityChange).ShouldBe(2);
      return Task.CompletedTask;
    }

    public static Task SetSeverity_Should_RefuseUnsetAndTheCurrentValue()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      PrincipalId reviewerPrincipalId = PrincipalId.New();
      Should.Throw<InvalidOperationException>(() => feedbackItem.SetSeverity(DomainSeverity.Unset, reviewerPrincipalId, At));
      feedbackItem.SetSeverity(DomainSeverity.Low, reviewerPrincipalId, At);
      Should.Throw<InvalidOperationException>(() => feedbackItem.SetSeverity(DomainSeverity.Low, reviewerPrincipalId, At));
      Should.Throw<InvalidOperationException>(() => feedbackItem.SetSeverity(DomainSeverity.Unset, reviewerPrincipalId, At));
      Should.Throw<ArgumentException>(() => feedbackItem.SetSeverity((DomainSeverity)99, reviewerPrincipalId, At));
      Should.Throw<ArgumentException>(() => feedbackItem.SetSeverity(DomainSeverity.Medium, default, At));
      feedbackItem.CanSetSeverityTo(DomainSeverity.Low).ShouldBeFalse();
      feedbackItem.CanSetSeverityTo(DomainSeverity.Unset).ShouldBeFalse();
      feedbackItem.CanSetSeverityTo(DomainSeverity.High).ShouldBeTrue();
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.New);
      feedbackItem.Activity.Count.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task ChangeStatus_Should_RefuseNewAndTheCurrentStatus()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      PrincipalId adminPrincipalId = PrincipalId.New();
      Should.Throw<InvalidOperationException>(() => feedbackItem.ChangeStatus(DomainStatus.New, adminPrincipalId, At));
      feedbackItem.ChangeStatus(DomainStatus.Planned, adminPrincipalId, At);
      Should.Throw<InvalidOperationException>(() => feedbackItem.ChangeStatus(DomainStatus.Planned, adminPrincipalId, At));
      Should.Throw<InvalidOperationException>(() => feedbackItem.ChangeStatus(DomainStatus.New, adminPrincipalId, At));
      Should.Throw<ArgumentException>(() => feedbackItem.ChangeStatus((DomainStatus)99, adminPrincipalId, At));
      Should.Throw<ArgumentException>(() => feedbackItem.ChangeStatus(DomainStatus.Declined, default, At));
      feedbackItem.CanChangeStatusTo(DomainStatus.Planned).ShouldBeFalse();
      feedbackItem.CanChangeStatusTo(DomainStatus.New).ShouldBeFalse();
      feedbackItem.CanChangeStatusTo(DomainStatus.Completed).ShouldBeTrue();
      feedbackItem.Activity.Count.ShouldBe(1);
      return Task.CompletedTask;
    }

    public static Task ClosedItem_Should_ReopenToUnderReview()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      PrincipalId adminPrincipalId = PrincipalId.New();
      feedbackItem.ChangeStatus(DomainStatus.Declined, adminPrincipalId, At);
      feedbackItem.ChangeStatus(DomainStatus.UnderReview, adminPrincipalId, At.AddMinutes(1));
      feedbackItem.FeedbackStatus.ShouldBe(DomainStatus.UnderReview);
      feedbackItem.Activity.Select(feedbackActivity => feedbackActivity.Sequence).ShouldBe([1, 2]);
      return Task.CompletedTask;
    }

    public static Task Replies_Should_TrimAndOnlyTheOwnerMayFileAFilerReply()
    {
      PrincipalId ownerPrincipalId = PrincipalId.New();
      FeedbackItem feedbackItem = TriageWorld.Filed(ownerPrincipalId, At);
      FeedbackActivity adminFeedbackActivity = feedbackItem.AddAdminReply(PrincipalId.New(), "  Thanks  ", At);
      FeedbackActivity filerFeedbackActivity = feedbackItem.AddFilerReply(ownerPrincipalId, "More detail", At.AddMinutes(1));
      adminFeedbackActivity.Body.ShouldBe("Thanks");
      adminFeedbackActivity.FeedbackActivityKind.ShouldBe(DomainActivityKind.AdminReply);
      filerFeedbackActivity.FeedbackActivityKind.ShouldBe(DomainActivityKind.FilerReply);
      Should.Throw<InvalidOperationException>(() => feedbackItem.AddFilerReply(PrincipalId.New(), "Not mine", At));
      Should.Throw<ArgumentException>(() => feedbackItem.AddAdminReply(PrincipalId.New(), "   ", At));
      Should.Throw<ArgumentOutOfRangeException>(() =>
        feedbackItem.AddAdminReply(PrincipalId.New(), new string('x', FeedbackItem.MaxMessageLength + 1), At));
      feedbackItem.Activity.Count.ShouldBe(2);
      return Task.CompletedTask;
    }

    public static Task InternalNote_Should_BeHiddenFromTheFiler()
    {
      FeedbackItem feedbackItem = TriageWorld.Filed(PrincipalId.New(), At);
      FeedbackActivity noteFeedbackActivity = feedbackItem.AddInternalNote(PrincipalId.New(), "Duplicate of an older bug", At);
      noteFeedbackActivity.FeedbackActivityKind.ShouldBe(DomainActivityKind.InternalNote);
      noteFeedbackActivity.IsVisibleToFiler.ShouldBeFalse();
      feedbackItem.AddAdminReply(PrincipalId.New(), "Looking", At).IsVisibleToFiler.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task EachThreadMutation_Should_MoveLastActivityAt()
    {
      PrincipalId ownerPrincipalId = PrincipalId.New();
      PrincipalId adminPrincipalId = PrincipalId.New();
      FeedbackItem feedbackItem = TriageWorld.Filed(ownerPrincipalId, At);
      feedbackItem.LastActivityAt.ShouldBe(At);

      (string Name, Func<DateTimeOffset, FeedbackActivity> Mutate)[] mutations =
      [
        ("filer reply", at => feedbackItem.AddFilerReply(ownerPrincipalId, "More detail", at)),
        ("adminPrincipalId reply", at => feedbackItem.AddAdminReply(adminPrincipalId, "Looking", at)),
        ("internal note", at => feedbackItem.AddInternalNote(adminPrincipalId, "Reproduced", at)),
        ("status change", at => feedbackItem.ChangeStatus(DomainStatus.UnderReview, adminPrincipalId, at)),
        ("severity change", at => feedbackItem.SetSeverity(DomainSeverity.High, adminPrincipalId, at)),
      ];
      for (int index = 0; index < mutations.Length; index++)
      {
        DateTimeOffset at = At.AddMinutes(index + 1);
        mutations[index].Mutate(at).At.ShouldBe(at);
        feedbackItem.LastActivityAt.ShouldBe(at, mutations[index].Name);
      }

      feedbackItem.Activity.Count.ShouldBe(mutations.Length);
      return Task.CompletedTask;
    }

    public static Task EnumNames_Should_MatchBetweenContractAndDomain()
    {
      Enum.GetNames<ContractStatus>().ShouldBe(Enum.GetNames<DomainStatus>());
      Enum.GetNames<ContractSeverity>().ShouldBe(Enum.GetNames<DomainSeverity>());
      Enum.GetNames<ContractActivityKind>().ShouldBe(Enum.GetNames<DomainActivityKind>());
      return Task.CompletedTask;
    }

    public static Task StatusRules_Should_NeverOfferNewAndEmailOnlyTheEndOfTheRoad()
    {
      FeedbackStatusRules.Assignable.ShouldNotContain(ContractStatus.New);
      FeedbackStatusRules.Assignable.Count.ShouldBe(Enum.GetValues<ContractStatus>().Length - 1);
      Enum.GetValues<ContractStatus>().Where(FeedbackStatusRules.NotifiesFiler)
        .ShouldBe([ContractStatus.Planned, ContractStatus.Completed, ContractStatus.Declined]);
      Enum.GetValues<ContractStatus>().Where(FeedbackStatusRules.IsClosed)
        .ShouldBe([ContractStatus.Completed, ContractStatus.Declined]);
      return Task.CompletedTask;
    }

    public static Task MessageLengths_Should_AgreeBetweenContractsAndDomain()
    {
      ReplyContract.MaxBodyLength.ShouldBe(FeedbackItem.MaxMessageLength);
      AddNoteContract.MaxBodyLength.ShouldBe(FeedbackItem.MaxMessageLength);
      FilerReplyContract.MaxBodyLength.ShouldBe(FeedbackItem.MaxMessageLength);
      return Task.CompletedTask;
    }
  }

  [TestTag("Authorization")]
  internal class FeedbackAdminAuthorization_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackAdminAuthorization_Given_>();

    public static Task Contracts_Should_RequireTheReadOrManagePermission()
    {
      PolicyOf(typeof(AdminListContract)).ShouldBe(PermissionIds.FeedbackRead);
      PolicyOf(typeof(AdminGetContract)).ShouldBe(PermissionIds.FeedbackRead);
      PolicyOf(typeof(AddNoteContract)).ShouldBe(PermissionIds.FeedbackNote);
      PolicyOf(typeof(SetSeverityContract)).ShouldBe(PermissionIds.FeedbackSeverity);
      PolicyOf(typeof(ChangeStatusContract)).ShouldBe(PermissionIds.FeedbackStatus);
      PolicyOf(typeof(ReplyContract)).ShouldBe(PermissionIds.AdminFeedbackManage);
      PolicyOf(typeof(FilerReplyContract)).ShouldBe(PermissionIds.FeedbackFileSelf);

      foreach (Type agentContractType in new[]
      {
        typeof(AdminListContract),
        typeof(AdminGetContract),
        typeof(AddNoteContract),
        typeof(SetSeverityContract),
        typeof(ChangeStatusContract),
        typeof(DownloadFeedbackAttachment),
      })
      {
        SchemesOf(agentContractType).Split(',').ShouldContain(AuthenticationSchemeNames.AgentToken);
      }

      SchemesOf(typeof(ReplyContract)).ShouldBe(AuthenticationSchemeNames.SessionOrAgentToken);
      SchemesOf(typeof(FilerReplyContract)).ShouldBe(AuthenticationSchemeNames.SessionOrAgentToken);
      return Task.CompletedTask;
    }

    public static Task Seed_Should_GrantFeedbackAdminToAdministratorOnly()
    {
      foreach (string permission in new[] { PermissionIds.AdminFeedbackRead, PermissionIds.AdminFeedbackManage })
      {
        PermissionIds.All.ShouldContain(permission);
        RolePermissionSeed.AdminPermissions.ShouldContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].ShouldContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.MemberRoleId].ShouldNotContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.DeveloperRoleId].ShouldNotContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.OperatorRoleId].ShouldNotContain(permission);
      }

      foreach (string permission in new[]
      {
        PermissionIds.FeedbackRead,
        PermissionIds.FeedbackNote,
        PermissionIds.FeedbackSeverity,
        PermissionIds.FeedbackStatus,
      })
      {
        PermissionIds.All.ShouldContain(permission);
        RolePermissionSeed.AdminPermissions.ShouldNotContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].ShouldContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.MemberRoleId].ShouldNotContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.DeveloperRoleId].ShouldNotContain(permission);
        RolePermissionSeed.DefaultGrants[RoleIds.OperatorRoleId].ShouldNotContain(permission);
      }

      return Task.CompletedTask;
    }

    public static Task Scopes_Should_ExpandToOneFeedbackPermissionAndNothingAdmin()
    {
      (string Scope, string Permission)[] pairs =
      [
        (AgentScopes.FeedbackRead, PermissionIds.FeedbackRead),
        (AgentScopes.FeedbackNote, PermissionIds.FeedbackNote),
        (AgentScopes.FeedbackSeverity, PermissionIds.FeedbackSeverity),
        (AgentScopes.FeedbackStatus, PermissionIds.FeedbackStatus),
      ];
      string[] writesAndReply =
      [
        PermissionIds.FeedbackNote,
        PermissionIds.FeedbackSeverity,
        PermissionIds.FeedbackStatus,
        PermissionIds.AdminFeedbackManage,
      ];

      foreach ((string scope, string permission) in pairs)
      {
        IReadOnlyList<string> expanded = AgentScopePermissionSeed.Expand([scope]);
        expanded.ShouldBe([permission]);
        foreach (string adminPermission in RolePermissionSeed.AdminPermissions)
        {
          expanded.ShouldNotContain(adminPermission);
        }

        foreach (string other in writesAndReply.Where(candidate => candidate != permission))
        {
          expanded.ShouldNotContain(other);
        }
      }

      return Task.CompletedTask;
    }

    private static string? PolicyOf(Type contractType)
    {
      Attribute attribute = contractType.GetCustomAttributes()
        .Single(attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
      return (string?)attribute.GetType().GetProperty("Policy")!.GetValue(attribute);
    }

    private static string SchemesOf(Type contractType)
    {
      Attribute attribute = contractType.GetCustomAttributes()
        .Single(attribute => attribute.GetType().Name == "EndpointAuthorizeAttribute");
      return ((string?)attribute.GetType().GetProperty("AuthenticationSchemes")!.GetValue(attribute))!;
    }
  }

}
