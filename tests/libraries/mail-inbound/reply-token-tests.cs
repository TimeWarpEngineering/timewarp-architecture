#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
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
    VerifiedPrincipalEmail = VerifiedPrincipalEmail.VerificationBoundary.Issue(
      BookkeeperPrincipalId, alignedFrom, DateTimeOffset.UtcNow, "ceremony"),
    AlignedFromAddrSpec = alignedFrom,
  };

  public static Task Reply_Should_BindBothLookupPathsToTheStoredRecipient()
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
    Resolve(directInboundMessage).TokenRecipientHash.ShouldBe(InboundReplyTrust.RecipientHash(Bookkeeper));
    Resolve(rewrittenInboundMessage).ShouldBe(Resolve(directInboundMessage));
    Resolve(rewrittenInboundMessage with { LocalPartRewritten = false }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    Resolve(rewrittenInboundMessage with { DeliveredLocalPart = "reply+" + new string('a', 26) }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
    Resolve(rewrittenInboundMessage with { DeliveredLocalPart = "reply+bad" }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Invalid);
    foreach (Decision unboundDecision in new[]
    {
      Decision(alignedFrom: "other@example.org"),
      Decision() with { VerifiedPrincipalEmail = VerifiedPrincipalEmail.VerificationBoundary.Issue(
        OtherPrincipalId, Bookkeeper, DateTimeOffset.UtcNow, "ceremony") },
    })
    {
      InboundReplyTrust.Decide(Resolve(directInboundMessage with { Decision = unboundDecision }))
        .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
      Resolve(rewrittenInboundMessage with { Decision = unboundDecision }).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    }

    memoryInboxStore.Commit(inboxRows =>
    {
      string key = "replyToken:" + localPart;
      inboxRows.Write(key, inboxRows.Read<ReplyToken>(key)! with { RecipientHash = Bookkeeper });
      return true;
    });
    InboundReplyTrust.Decide(Resolve(directInboundMessage)).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Resolve(rewrittenInboundMessage).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    return Task.CompletedTask;
  }

  public static async Task Action_Should_CheckPolicyAndSpendOnlyOnceAcrossDifferentMessages()
  {
    InboundInbox inboundInbox = new();
    EmailMessage emailMessage = inboundInbox.IssueReply(new EmailMessage(Bookkeeper, "Request", "Details", MailCategory.Transactional),
      "reply.example.org", InboundReplyTrust.Purpose.NamedAction, "request", BookkeeperPrincipalId, DateTimeOffset.UtcNow.AddDays(1));
    Task<InboundMessage> Retrieve(InboundDelivery inboundDelivery) => Task.FromResult(new InboundMessage(
      inboundDelivery.EventId + "@example.org", "ignored", Decision(), [], LocalPartRewritten: true, InReplyTo: emailMessage.MessageId));
    List<InboxWork> work = [];
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "denied", "object"), true);
    await inboundInbox.Replay(Retrieve, work.Add, (_, _) => false);
    work.Single().Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "first", "object"), true);
    inboundInbox.Accept(InboundDelivery.Webhook("mail", "second", "object"), true);
    await inboundInbox.Replay(Retrieve, work.Add, (principalId, replyBinding) =>
      principalId == BookkeeperPrincipalId && replyBinding.CorrelationId == "request");
    work.Count(inboxWork => inboxWork.Disposition == InboundReplyTrust.Disposition.NamedAction).ShouldBe(1);
    work.Count(inboxWork => inboxWork.Disposition == InboundReplyTrust.Disposition.Rejected).ShouldBe(2);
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
        emailMessage.ReplyTo!.Split('@')[0])), work.Add);
    }

    work.Select(inboxWork => inboxWork.UntrustedText).ShouldBe(new[] { "one", "two", "" });
    work[^1].Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
  }
}
