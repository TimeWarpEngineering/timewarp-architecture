#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
#:include inbox-replay-case.cs
#:property PublishAot=false
#:property AssemblyName=reply-token-tests

#region Purpose
// Exercise opaque reply issuance, sender binding, expiry and single-use actions.
#endregion

namespace TimeWarp.Mail.Inbound;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class ReplyToken_Given_
{
  private const string Bookkeeper = "bookkeeper@client.example";
  private static readonly TimeWarp.Identity.PrincipalId BookkeeperPrincipalId = TimeWarp.Identity.PrincipalId.New();
  private static readonly TimeWarp.Identity.PrincipalId OtherPrincipalId = TimeWarp.Identity.PrincipalId.New();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ReplyToken_Given_>();

  private static Decision Decision(string alignedFrom = Bookkeeper, string? tokenRecipientHash = null) => new()
  {
    TransportAuthenticated = true,
    Provenance = InboundReplyTrust.Provenance.Webhook,
    DkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
    DmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
    TokenState = InboundReplyTrust.TokenState.Authentic,
    TokenRecipientHash = tokenRecipientHash,
    Purpose = InboundReplyTrust.Purpose.NamedAction,
    AlignedFromAddrSpec = alignedFrom,
  };

  private static async Task Verify(InboundInbox inboundInbox, TimeWarp.Identity.PrincipalId principalId, string address = Bookkeeper)
  {
    InboxReplayCase.CaptureEmailSender captureEmailSender = new();
    PrincipalEmailVerification principalEmailVerification = new(inboundInbox.InboxStore, captureEmailSender, System.TimeProvider.System);
    (await principalEmailVerification.RequestAsync(principalId, address)).ShouldBeTrue();
    principalEmailVerification.Confirm(principalId, captureEmailSender.Code).ShouldBeTrue();
  }

  public static async Task Reply_Should_BindBothLookupPathsToTheStoredRecipient()
  {
    MemoryInboxStore memoryInboxStore = new();
    InboundInbox inboundInbox = new(memoryInboxStore);
    EmailMessage emailMessage = inboundInbox.IssueReply(new EmailMessage(Bookkeeper, "Request", "Details", MailCategory.Transactional,
      messageId: "<parent@Example.org>"), "reply.example.org", InboundReplyTrust.Purpose.NamedAction, "request",
      BookkeeperPrincipalId, DateTimeOffset.UtcNow.AddDays(1));
    emailMessage.ReplyTo!.ShouldMatch(@"^reply\+[a-z2-7]{26}@reply\.example\.org$");
    string localPart = emailMessage.ReplyTo!.Split('@')[0];
    InboundMessage directInboundMessage = new(null, "", Decision(tokenRecipientHash: "ignored"), [], localPart);
    InboundMessage rewrittenInboundMessage = directInboundMessage with
    {
      DeliveredLocalPart = "inbox", LocalPartRewritten = true, References = ["parent@example.org"],
    };
    Decision Resolve(InboundMessage inboundMessage) =>
      memoryInboxStore.Commit(inboxRows => inboundInbox.Correlate(inboxRows, inboundMessage).Decision);
    await Verify(inboundInbox, OtherPrincipalId);
    await Verify(inboundInbox, BookkeeperPrincipalId, "other@example.org");
    foreach (Decision unboundDecision in new[] { Decision(alignedFrom: "other@example.org"), Decision() })
    {
      InboundReplyTrust.Decide(Resolve(directInboundMessage with { Decision = unboundDecision }))
        .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
      Resolve(rewrittenInboundMessage with { Decision = unboundDecision }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    }

    await Verify(inboundInbox, BookkeeperPrincipalId);
    foreach (Decision boundDecision in new[] { Resolve(directInboundMessage), Resolve(rewrittenInboundMessage) })
    {
      boundDecision.TokenRecipientHash.ShouldBe(InboundReplyTrust.RecipientHash(Bookkeeper));
      boundDecision.VerifiedPrincipalEmail!.PrincipalId.ShouldBe(BookkeeperPrincipalId);
      InboundReplyTrust.Decide(boundDecision).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    }

    Resolve(rewrittenInboundMessage with { LocalPartRewritten = false }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    Resolve(rewrittenInboundMessage with { DeliveredLocalPart = "reply+" + new string('a', 26) }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
    Resolve(rewrittenInboundMessage with { DeliveredLocalPart = "reply+bad" }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
    string key = "replyToken:" + localPart;
    ReplyToken originalReplyToken = memoryInboxStore.Commit(inboxRows => inboxRows.Read<ReplyToken>(key)!);
    foreach (ReplyToken invalidReplyToken in new[]
    {
      originalReplyToken with { ConsumedBy = "first" },
      originalReplyToken with { ExpiresAt = DateTimeOffset.UnixEpoch },
    })
    {
      memoryInboxStore.Commit(inboxRows =>
      {
        inboxRows.Write(key, invalidReplyToken);
        return true;
      });
      Resolve(rewrittenInboundMessage with { Decision = Decision("other@example.org") }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
      Resolve(rewrittenInboundMessage).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
      Resolve(directInboundMessage).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
    }

    memoryInboxStore.Commit(inboxRows =>
    {
      inboxRows.Write(key, originalReplyToken with { RecipientHash = Bookkeeper });
      return true;
    });
    InboundReplyTrust.Decide(Resolve(directInboundMessage)).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Resolve(rewrittenInboundMessage).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
  }

  public static async Task Action_Should_CheckPolicyAndSpendOnlyOnceAcrossDifferentMessages()
  {
    InboundInbox inboundInbox = new();
    await Verify(inboundInbox, BookkeeperPrincipalId);
    EmailMessage emailMessage = inboundInbox.IssueReply(new EmailMessage(Bookkeeper, "Request", "Details", MailCategory.Transactional),
      "reply.example.org", InboundReplyTrust.Purpose.NamedAction, "request", BookkeeperPrincipalId, DateTimeOffset.UtcNow.AddDays(1));
    emailMessage.MessageId.ShouldBeNull();
    const string parent = "<assigned@example.org>";
    EmailSendResult emailSendResult = new(EmailSendStatus.Accepted, parent);
    inboundInbox.RecordReplySend(emailMessage, emailSendResult);
    inboundInbox.RecordReplySend(emailMessage, emailSendResult);
    Task<InboundMessage> Retrieve(InboundDelivery inboundDelivery) => Task.FromResult(new InboundMessage(
      inboundDelivery.EventId + "@example.org", "ignored", Decision(), [], LocalPartRewritten: true, InReplyTo: parent));
    List<InboxWork> work = [];
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "denied", "object"), true);
    await Should.ThrowAsync<ArgumentNullException>(() => inboundInbox.Replay(Retrieve, work.Add, null!));
    await inboundInbox.Replay(Retrieve, work.Add, (_, _) => false);
    work.Single().Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "first", "object"), true);
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "second", "object"), true);
    await inboundInbox.Replay(Retrieve, work.Add, (principalId, replyBinding) =>
      principalId == BookkeeperPrincipalId && replyBinding.CorrelationId == "request");
    work.Count(inboxWork => inboxWork.Disposition == InboundReplyTrust.Disposition.NamedAction).ShouldBe(1);
    work.Count(inboxWork => inboxWork.Disposition == InboundReplyTrust.Disposition.Rejected).ShouldBe(2);
  }

  public static async Task Action_Should_KeepOneKeyAcrossInterruptedRepliesAndLateParentRecording()
  {
    InboundInbox inboundInbox = new();
    await Verify(inboundInbox, BookkeeperPrincipalId);
    EmailMessage emailMessage = inboundInbox.IssueReply(new EmailMessage(Bookkeeper, "Request", "Details", MailCategory.Transactional),
      "reply.example.org", InboundReplyTrust.Purpose.NamedAction, "request", BookkeeperPrincipalId, DateTimeOffset.UtcNow.AddDays(1));
    inboundInbox.RecordReplySend(emailMessage, new EmailSendResult(EmailSendStatus.Accepted, null));
    InboundDelivery firstInboundDelivery = InboundDelivery.Webhook("mail", "first", "one");
    inboundInbox.Accept(firstInboundDelivery, true);
    inboundInbox.Record(firstInboundDelivery, new InboundMessage("one@example.org", "", Decision(), [], emailMessage.ReplyTo!.Split('@')[0]));
    inboundInbox.DecideStored(firstInboundDelivery);
    List<InboxWork> work = [];
    Should.Throw<ArgumentNullException>(() => inboundInbox.Consume(firstInboundDelivery, work.Add, null!));
    Should.Throw<IOException>(() => inboundInbox.Consume(firstInboundDelivery, inboxWork =>
    {
      work.Add(inboxWork);
      throw new IOException();
    }, (_, _) => true));
    work.Single().ReplyBinding!.MessageId.ShouldBeNull();

    const string parent = "late@example.org";
    inboundInbox.RecordReplySend(emailMessage, new EmailSendResult(EmailSendStatus.Accepted, parent));
    InboundDelivery secondInboundDelivery = InboundDelivery.Webhook("mail", "second", "two");
    inboundInbox.Accept(secondInboundDelivery, true);
    inboundInbox.Record(secondInboundDelivery, new InboundMessage("two@example.org", "", Decision(), [], LocalPartRewritten: true, InReplyTo: parent));
    inboundInbox.DecideStored(secondInboundDelivery);
    inboundInbox.Consume(secondInboundDelivery, work.Add, (_, _) => true);
    work[1].Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    work[1].EffectKey.ShouldNotBe(work[0].EffectKey);
    work[1].IdempotencyKey.ShouldBe(work[0].IdempotencyKey);
  }

  private sealed class TestTimeProvider : TimeProvider
  {
    internal DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
    public override DateTimeOffset GetUtcNow() => Now;
  }

  public static async Task Thread_Should_AllowDistinctMessagesUntilExpiry()
  {
    TestTimeProvider testTimeProvider = new();
    InboundInbox inboundInbox = new(new MemoryInboxStore(), testTimeProvider);
    await Verify(inboundInbox, BookkeeperPrincipalId);
    EmailMessage emailMessage = inboundInbox.IssueReply(new EmailMessage(Bookkeeper, "Request", "Details", MailCategory.Transactional),
      "reply.example.org", InboundReplyTrust.Purpose.ThreadText, "thread", BookkeeperPrincipalId, testTimeProvider.Now.AddMinutes(1));
    List<InboxWork> work = [];
    foreach (string id in new[] { "one", "one", "two", "expired" })
    {
      if (id == "expired")
      {
        testTimeProvider.Now = testTimeProvider.Now.AddMinutes(1);
      }

      inboundInbox.Accept(InboundDelivery.Webhook("mail", Guid.NewGuid().ToString("N"), "object"), true);
      await inboundInbox.Replay(_ => Task.FromResult(new InboundMessage(id + "@example.org", id, Decision(), [],
        emailMessage.ReplyTo!.Split('@')[0])), work.Add, (_, _) => false);
    }

    work.Select(inboxWork => inboxWork.UntrustedText).ShouldBe(new[] { "one", "two", "" });
    work[^1].Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
  }
}
