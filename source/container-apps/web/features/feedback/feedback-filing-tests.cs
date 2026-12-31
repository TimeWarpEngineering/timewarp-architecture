#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0005;IDE0007;IDE0008
#:include feedback-postgres-stores-tests.cs

#region Purpose
// Jaribu runfile for requirement 7: id and permalink, owner read, other-user 404, mail only when
// opted in with an email on the profile, submit success when there is no email, a receipt even
// when the mail send throws, CR/LF rejection in mail headers, rejection of a second recipient,
// and rejection of a malformed address or non-ASCII whitespace in To.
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
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Feedback.Application;
  using TimeWarp.Architecture.Features.Feedback.Domain;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Architecture.Mail;
  using TimeWarp.Architecture.Versioning;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using ContractKind = TimeWarp.Architecture.Features.Feedback.FeedbackKind;
  using DomainKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind;
  using GetContract = TimeWarp.Architecture.Features.Feedback.GetFeedback;
  using GetHandler = TimeWarp.Architecture.Features.Feedback.Application.GetFeedback.Handler;
  using ListContract = TimeWarp.Architecture.Features.Feedback.ListMyFeedback;
  using ListHandler = TimeWarp.Architecture.Features.Feedback.Application.ListMyFeedback.Handler;
  using SubmitContract = TimeWarp.Architecture.Features.Feedback.SubmitFeedback;
  using SubmitHandler = TimeWarp.Architecture.Features.Feedback.Application.SubmitFeedback.Handler;

  [TestTag("Handler")]
  internal class FeedbackFiling_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<FeedbackFiling_Given_>();

    public static async Task Submit_Should_ReturnIdAndPermalink()
    {
      World world = new();
      SubmitContract.Response response = await world.SubmitAsync(
        world.OwnerPrincipalId,
        new SubmitContract.Command
        {
          FeedbackKind = ContractKind.Complaint,
          Title = "  The export failed  ",
          Body = "  Nothing came back.  ",
          EmailCopy = false,
        });

      response.FeedbackItemId.IsEmpty.ShouldBeFalse();
      response.Permalink.ShouldBe(FeedbackPermalink.For(response.FeedbackItemId));
      response.Permalink.ShouldBe($"/Feedback/{response.FeedbackItemId:D}");
      response.FeedbackKind.ShouldBe(ContractKind.Complaint);
      response.Title.ShouldBe("The export failed");
      response.Body.ShouldBe("Nothing came back.");
      response.EmailCopySent.ShouldBeFalse();
      world.MailRecordingEmailSender.Messages.ShouldBeEmpty();
      Console.WriteLine($"FILING-PROOF id={response.FeedbackItemId:D} permalink={response.Permalink}");
    }

    public static async Task TwoSubmits_Should_ReceiveDistinctIds()
    {
      World world = new();
      SubmitContract.Response firstResponse = await world.SubmitAsync(world.OwnerPrincipalId, Complaint("First"));
      SubmitContract.Response secondResponse = await world.SubmitAsync(world.OwnerPrincipalId, Complaint("Second"));
      secondResponse.FeedbackItemId.ShouldNotBe(firstResponse.FeedbackItemId);
      secondResponse.Permalink.ShouldNotBe(firstResponse.Permalink);
    }

    public static async Task OwnerGet_Should_ReturnTheFiledItem()
    {
      World world = new();
      SubmitContract.Response filedResponse = await world.SubmitAsync(world.OwnerPrincipalId, Complaint("Receipt"));
      GetContract.Response openedResponse = await world.GetAsync(world.OwnerPrincipalId, filedResponse.FeedbackItemId);
      openedResponse.FeedbackItemId.ShouldBe(filedResponse.FeedbackItemId);
      openedResponse.Permalink.ShouldBe(filedResponse.Permalink);
      openedResponse.FeedbackKind.ShouldBe(ContractKind.Complaint);
      openedResponse.Title.ShouldBe("Receipt");
      openedResponse.Body.ShouldBe("Body for Receipt");
    }

    public static async Task OtherPrincipal_Should_Receive404()
    {
      World world = new();
      SubmitContract.Response filedResponse = await world.SubmitAsync(world.OwnerPrincipalId, Complaint("Private"));
      SharedProblemDetails sharedProblemDetails = await world.GetProblemAsync(PrincipalId.New(), FeedbackItemId.From(filedResponse.FeedbackItemId.Value));
      sharedProblemDetails.Status.ShouldBe(404);
    }

    public static async Task MissingId_Should_Receive404()
    {
      World world = new();
      SharedProblemDetails sharedProblemDetails = await world.GetProblemAsync(world.OwnerPrincipalId, FeedbackItemId.New());
      sharedProblemDetails.Status.ShouldBe(404);
    }

    public static async Task List_Should_ReturnOnlyTheOwnersItemsNewestFirst()
    {
      World world = new();
      PrincipalId otherPrincipalId = PrincipalId.New();
      FeedbackItem olderFeedbackItem = FeedbackItem.File(
        world.OwnerPrincipalId,
        DomainKind.Complaint,
        "Older",
        "older body",
        new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
      FeedbackItem newerFeedbackItem = FeedbackItem.File(
        world.OwnerPrincipalId,
        DomainKind.BugReport,
        "Newer",
        "newer body",
        new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero));
      FeedbackItem foreignFeedbackItem = FeedbackItem.File(
        otherPrincipalId,
        DomainKind.Other,
        "Foreign",
        "foreign body",
        new DateTimeOffset(2026, 10, 3, 0, 0, 0, TimeSpan.Zero));
      await world.PostgresFeedbackTestStore.AddAsync(olderFeedbackItem);
      await world.PostgresFeedbackTestStore.AddAsync(newerFeedbackItem);
      await world.PostgresFeedbackTestStore.AddAsync(foreignFeedbackItem);

      ListContract.Response listResponse = await world.ListAsync(world.OwnerPrincipalId);
      listResponse.Items.Count.ShouldBe(2);
      listResponse.Items[0].FeedbackItemId.ShouldBe(newerFeedbackItem.Id);
      listResponse.Items[0].Permalink.ShouldBe(FeedbackPermalink.For(newerFeedbackItem.Id));
      listResponse.Items[0].FeedbackKind.ShouldBe(ContractKind.BugReport);
      listResponse.Items[1].FeedbackItemId.ShouldBe(olderFeedbackItem.Id);
      listResponse.Items.ShouldNotContain(item => item.FeedbackItemId == foreignFeedbackItem.Id);
      listResponse.EmailCopyAvailable.ShouldBeFalse();
    }

    public static async Task ListSearch_Should_MatchOnlyTheOwnersTitles()
    {
      World world = new();
      PrincipalId otherPrincipalId = PrincipalId.New();
      DateTimeOffset filedAt = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
      FeedbackItem printerFeedbackItem = FeedbackItem.File(world.OwnerPrincipalId, DomainKind.BugReport, "Printer jams", "body", filedAt);
      FeedbackItem loginFeedbackItem = FeedbackItem.File(world.OwnerPrincipalId, DomainKind.Complaint, "Login is slow", "body", filedAt);
      FeedbackItem foreignFeedbackItem = FeedbackItem.File(otherPrincipalId, DomainKind.BugReport, "Printer on fire", "body", filedAt);
      await world.PostgresFeedbackTestStore.AddAsync(printerFeedbackItem);
      await world.PostgresFeedbackTestStore.AddAsync(loginFeedbackItem);
      await world.PostgresFeedbackTestStore.AddAsync(foreignFeedbackItem);

      ListContract.Response listResponse = (await world.ListAs(world.OwnerPrincipalId)
          .Handle(new ListContract.Query { Search = "  PRINTER " }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected list success"));
      listResponse.Items.Select(item => item.FeedbackItemId).ShouldBe([printerFeedbackItem.Id]);

      ListContract.Response blankResponse = (await world.ListAs(world.OwnerPrincipalId)
          .Handle(new ListContract.Query { Search = " " }, CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected list success"));
      blankResponse.Items.Count.ShouldBe(2);
      new ListContract.Query { Search = "printer" }.GetRouteWithQueryString().ShouldBe("api/feedback?Search=printer");
      new ListContract.Query().GetRouteWithQueryString().ShouldBe("api/feedback");
    }

    public static async Task EmailCopy_Should_SendOnceWhenOptedInAndEmailIsOnFile()
    {
      World world = new();
      await world.SetEmailAsync("ada@example.com");
      SubmitContract.Response response = await world.SubmitAsync(
        world.OwnerPrincipalId,
        new SubmitContract.Command
        {
          FeedbackKind = ContractKind.FeatureRequest,
          Title = "Export receipt",
          Body = "Include the id.",
          EmailCopy = true,
        });

      response.EmailCopySent.ShouldBeTrue();
      world.MailRecordingEmailSender.Messages.Count.ShouldBe(1);
      EmailMessage emailMessage = world.MailRecordingEmailSender.Messages[0];
      emailMessage.To.ShouldBe("ada@example.com");
      emailMessage.Subject.ShouldBe($"Feedback {response.FeedbackItemId:D}");
      emailMessage.Body.ShouldContain(response.FeedbackItemId.ToString());
      emailMessage.Body.ShouldContain("FeatureRequest");
      emailMessage.Body.ShouldContain("Export receipt");
      emailMessage.Body.ShouldContain("Include the id.");
      emailMessage.Body.ShouldContain($"https://app.example{response.Permalink}");

      ListContract.Response listResponse = await world.ListAsync(world.OwnerPrincipalId);
      listResponse.EmailCopyAvailable.ShouldBeTrue();
      Console.WriteLine(
        $"FILING-PROOF id={response.FeedbackItemId:D} permalink={response.Permalink} emailCopySent=true");
    }

    public static async Task FailingMailSend_Should_StillReturnTheReceipt()
    {
      World world = new(new ThrowingEmailSender());
      await world.SetEmailAsync("ada@example.com");
      SubmitContract.Command command = Complaint("Mail is down");
      command.EmailCopy = true;
      SubmitContract.Response response = await world.SubmitAsync(world.OwnerPrincipalId, command);

      response.FeedbackItemId.IsEmpty.ShouldBeFalse();
      response.Permalink.ShouldBe(FeedbackPermalink.For(response.FeedbackItemId));
      response.EmailCopySent.ShouldBeFalse();
      GetContract.Response storedResponse = await world.GetAsync(world.OwnerPrincipalId, response.FeedbackItemId);
      storedResponse.Title.ShouldBe("Mail is down");
      Console.WriteLine(
        $"FILING-PROOF id={response.FeedbackItemId:D} permalink={response.Permalink} emailCopySent=false (sender threw)");
    }

    public static Task EmailMessage_Should_RejectLineBreaksInHeaders()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\r\nBcc: x@y.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example", "Subject\nBcc: x@y.example", "Body"));
      Should.NotThrow(() => new EmailMessage("a@b.example", "Subject", "Line one\r\nLine two"));
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectASecondRecipient()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example, c@d.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example;c@d.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example c@d.example", "Subject", "Body"));
      EmailMessage emailMessage = new("a+tag@b.example", "Subject", "Body");
      emailMessage.To.ShouldBe("a+tag@b.example");
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectAMalformedAddress()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b@example.com", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("@b.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("<a@b.example>", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("Ada <a@b.example>", "Subject", "Body"));
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectNonAsciiWhitespace()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a\u00A0@b.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b\u00A0.example", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\u2003com", "Subject", "Body"));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\u202F", "Subject", "Body"));
      return Task.CompletedTask;
    }

    public static async Task UncheckedEmailCopy_Should_SendNothing()
    {
      World world = new();
      await world.SetEmailAsync("ada@example.com");
      SubmitContract.Response response = await world.SubmitAsync(world.OwnerPrincipalId, Complaint("No copy"));
      response.EmailCopySent.ShouldBeFalse();
      response.FeedbackItemId.IsEmpty.ShouldBeFalse();
      world.MailRecordingEmailSender.Messages.ShouldBeEmpty();
    }

    public static async Task OptedInWithoutEmail_Should_SucceedAndSendNothing()
    {
      World world = new();
      await world.AddProfileAsync(email: null);
      SubmitContract.Command command = Complaint("Still filed");
      command.EmailCopy = true;
      SubmitContract.Response response = await world.SubmitAsync(world.OwnerPrincipalId, command);
      response.EmailCopySent.ShouldBeFalse();
      response.Permalink.ShouldBe(FeedbackPermalink.For(response.FeedbackItemId));
      world.MailRecordingEmailSender.Messages.ShouldBeEmpty();
    }

    public static async Task NoProfile_Should_SucceedAndSendNothing()
    {
      World world = new();
      SubmitContract.Command command = Complaint("No profile");
      command.EmailCopy = true;
      SubmitContract.Response response = await world.SubmitAsync(world.OwnerPrincipalId, command);
      response.EmailCopySent.ShouldBeFalse();
      world.MailRecordingEmailSender.Messages.ShouldBeEmpty();
      (await world.ListAsync(world.OwnerPrincipalId)).EmailCopyAvailable.ShouldBeFalse();
    }

    public static async Task UnsignedSubmit_Should_Return401()
    {
      World world = new();
      SharedProblemDetails sharedProblemDetails = (await world.SubmitAs(null).Handle(Complaint("Nope"), CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected unauthenticated problem"), sharedProblemDetails => sharedProblemDetails);
      sharedProblemDetails.Status.ShouldBe(401);
      world.MailRecordingEmailSender.Messages.ShouldBeEmpty();
    }

    public static async Task UnsignedGetAndList_Should_Return401()
    {
      World world = new();
      SharedProblemDetails getSharedProblemDetails = (await world.GetAs(null).Handle(
          new GetContract.Query { FeedbackItemId = FeedbackItemId.New() },
          CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected unauthenticated problem"), sharedProblemDetails => sharedProblemDetails);
      SharedProblemDetails listSharedProblemDetails = (await world.ListAs(null).Handle(new ListContract.Query(), CancellationToken.None))
        .Match(_ => throw new InvalidOperationException("Expected unauthenticated problem"), sharedProblemDetails => sharedProblemDetails);
      getSharedProblemDetails.Status.ShouldBe(401);
      listSharedProblemDetails.Status.ShouldBe(401);
    }

    public static Task KindNames_Should_MatchBetweenContractAndDomain()
    {
      Enum.GetNames<ContractKind>().ShouldBe(Enum.GetNames<DomainKind>());
      return Task.CompletedTask;
    }

    public static Task CommandAndResponse_Should_RoundTripAsPascalCaseEnumStrings()
    {
      SubmitContract.Command command = new()
      {
        FeedbackKind = ContractKind.Complaint,
        Title = "Export",
        Body = "Failed",
        EmailCopy = true,
      };
      string commandJson = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      commandJson.ShouldContain("\"feedbackKind\":\"Complaint\"");
      commandJson.ShouldNotContain("\"feedbackKind\":2");
      SubmitContract.Command commandRoundTripCommand = JsonSerializer.Deserialize<SubmitContract.Command>(
        commandJson,
        ContractSerializationDefaults.JsonSerializerOptions).ShouldNotBeNull();
      commandRoundTripCommand.FeedbackKind.ShouldBe(ContractKind.Complaint);
      commandRoundTripCommand.Title.ShouldBe("Export");
      commandRoundTripCommand.EmailCopy.ShouldBeTrue();

      SubmitContract.Response response = new(
        FeedbackItemId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")),
        "/Feedback/11111111-1111-1111-1111-111111111111",
        ContractKind.Complaint,
        "Export",
        "Failed",
        emailCopySent: false);
      string responseJson = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      responseJson.ShouldContain("11111111-1111-1111-1111-111111111111");
      responseJson.ShouldContain("\"permalink\":\"/Feedback/11111111-1111-1111-1111-111111111111\"");
      SubmitContract.Response responseRoundTripResponse = JsonSerializer.Deserialize<SubmitContract.Response>(
        responseJson,
        ContractSerializationDefaults.JsonSerializerOptions).ShouldNotBeNull();
      responseRoundTripResponse.FeedbackItemId.ShouldBe(response.FeedbackItemId);
      responseRoundTripResponse.Permalink.ShouldBe(response.Permalink);
      responseRoundTripResponse.EmailCopySent.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Validator_Should_RejectAnEmptyTitle()
    {
      ValidationResult validationResult = new SubmitContract.Validator().Validate(new SubmitContract.Command
      {
        FeedbackKind = ContractKind.Other,
        Title = "  ",
        Body = "Details",
      });
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    private static SubmitContract.Command Complaint(string title) => new()
    {
      FeedbackKind = ContractKind.Complaint,
      Title = title,
      Body = $"Body for {title}",
    };

    private sealed class World
    {
      private readonly FeedbackTestStores FeedbackTestStores = new();

      public PostgresFeedbackTestStore PostgresFeedbackTestStore => FeedbackTestStores.PostgresFeedbackTestStore;
      public PostgresFeedbackAttachmentTestStore PostgresFeedbackAttachmentTestStore => FeedbackTestStores.PostgresFeedbackAttachmentTestStore;
      public InMemoryProfileStore InMemoryProfileStore { get; } = new();
      public ProfileEmailLookup ProfileEmailLookup { get; }
      public RecordingEmailSender MailRecordingEmailSender { get; } = new();
      public PrincipalId OwnerPrincipalId { get; } = PrincipalId.New();
      private readonly IEmailSender EmailSender;

      public World(IEmailSender? emailSender = null)
      {
        ProfileEmailLookup = new ProfileEmailLookup(InMemoryProfileStore);
        EmailSender = emailSender ?? MailRecordingEmailSender;
      }

      public SubmitHandler SubmitAs(PrincipalId? principalId) =>
        new(
          new StubCurrentPrincipalAccessor(principalId),
          PostgresFeedbackTestStore,
          ProfileEmailLookup,
          EmailSender,
          new FixedBaseUrl(new Uri("https://app.example")),
          NullLogger<SubmitHandler>.Instance,
          PostgresFeedbackAttachmentTestStore,
          new NoVersion());

      public GetHandler GetAs(PrincipalId? principalId) =>
        new(new StubCurrentPrincipalAccessor(principalId), PostgresFeedbackTestStore, PostgresFeedbackAttachmentTestStore, FeedbackTestStores.PostgresFeedbackAttachmentBlobTestStore);

      public ListHandler ListAs(PrincipalId? principalId) =>
        new(new StubCurrentPrincipalAccessor(principalId), PostgresFeedbackTestStore, ProfileEmailLookup);

      public async Task<SubmitContract.Response> SubmitAsync(PrincipalId principalId, SubmitContract.Command command) =>
        (await SubmitAs(principalId).Handle(command, CancellationToken.None))
          .Match(response => response, _ => throw new InvalidOperationException("Expected submit success"));

      public async Task<GetContract.Response> GetAsync(PrincipalId principalId, FeedbackItemId feedbackItemId) =>
        (await GetAs(principalId).Handle(new GetContract.Query { FeedbackItemId = feedbackItemId }, CancellationToken.None))
          .Match(response => response, _ => throw new InvalidOperationException("Expected get success"));

      public async Task<SharedProblemDetails> GetProblemAsync(PrincipalId principalId, FeedbackItemId feedbackItemId) =>
        (await GetAs(principalId).Handle(new GetContract.Query { FeedbackItemId = feedbackItemId }, CancellationToken.None))
          .Match(_ => throw new InvalidOperationException("Expected get problem"), sharedProblemDetails => sharedProblemDetails);

      public async Task<ListContract.Response> ListAsync(PrincipalId principalId) =>
        (await ListAs(principalId).Handle(new ListContract.Query(), CancellationToken.None))
          .Match(response => response, _ => throw new InvalidOperationException("Expected list success"));

      public async Task SetEmailAsync(string email)
      {
        await AddProfileAsync(email);
      }

      public async Task AddProfileAsync(string? email)
      {
        Profile profile = Profile.Create(ProfileId.From(OwnerPrincipalId.Value), "Ada Lovelace", "en-US", "US", "dark");
        profile.SetEmail(email);
        await InMemoryProfileStore.AddAsync(profile);
      }
    }

    private sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public StubCurrentPrincipalAccessor(PrincipalId? principalId) => PrincipalId = principalId;

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
      public List<EmailMessage> Messages { get; } = [];

      public Task SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
      {
        cancellationToken.ThrowIfCancellationRequested();
        Messages.Add(emailMessage);
        return Task.CompletedTask;
      }
    }

    private sealed class ThrowingEmailSender : IEmailSender
    {
      public Task SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Mail transport is down");
    }

    private sealed class NoVersion : IAppVersionAccessor
    {
      public string? GetVersion() => null;
    }

    private sealed class FixedBaseUrl : IAppBaseUrlAccessor
    {
      private readonly Uri? BaseUrlUri;

      public FixedBaseUrl(Uri? baseUrlUri) => BaseUrlUri = baseUrlUri;

      public Uri? GetBaseUrl() => BaseUrlUri;
    }
  }

}
