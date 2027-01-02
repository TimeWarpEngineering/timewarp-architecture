#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
#:property PublishAot=false
#:property AssemblyName=inbox-recovery-tests

#region Purpose
// Prove replay isolation, mailbox reset and interrupted import recovery.
#endregion

namespace TimeWarp.Mail.Inbound;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class InboxRecovery_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InboxRecovery_Given_>();

  private static Decision Decision(InboundReplyTrust.DkimAlignment dkimAlignment = InboundReplyTrust.DkimAlignment.Pass) => new()
  {
    TransportAuthenticated = true,
    Provenance = InboundReplyTrust.Provenance.MailboxScan,
    DkimAlignment = dkimAlignment,
    DmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
    TokenState = InboundReplyTrust.TokenState.Absent,
    Purpose = InboundReplyTrust.Purpose.None,
  };

  public static async Task Replay_Should_IsolateRetrievalAndConsumerFailures()
  {
    InboundInbox inboundInbox = new();
    var missingInboundDelivery = InboundDelivery.Webhook("provider", "missing", "object");
    var failedInboundDelivery = InboundDelivery.Webhook("provider", "failed", "object");
    var goodInboundDelivery = InboundDelivery.Mailbox("live", 1, 7);
    inboundInbox.StartScan("live", 1);
    inboundInbox.Accept(missingInboundDelivery, true);
    inboundInbox.Accept(failedInboundDelivery, true);
    inboundInbox.Accept(goodInboundDelivery, true);
    List<InboxWork> work = [];
    AggregateException aggregateException = await Should.ThrowAsync<AggregateException>(() => inboundInbox.Replay(
      inboundDelivery => inboundDelivery == missingInboundDelivery ? throw new IOException() :
        Task.FromResult(new InboundMessage(null, "", Decision(), [])),
      inboxWork =>
      {
        if (inboxWork.InboundDelivery == failedInboundDelivery)
        {
          throw new InvalidOperationException();
        }

        work.Add(inboxWork);
      }, (_, _) => false));
    aggregateException.InnerExceptions.Count.ShouldBe(2);
    work.Single().InboundDelivery.ShouldBe(goodInboundDelivery);
    inboundInbox.State(missingInboundDelivery).ShouldBe(InboxState.RetrievePending);
    inboundInbox.State(failedInboundDelivery).ShouldBe(InboxState.Decided);
    inboundInbox.StartScan("live", 1).LastSeenUid.ShouldBe(7u);
    await inboundInbox.Replay(_ => Task.FromResult(new InboundMessage(null, "", Decision(), [])), work.Add, (_, _) => false);
    work.Count.ShouldBe(3);
  }

  public static async Task Reset_Should_RetireOldUidsAndFinishStoredEffects()
  {
    MemoryInboxStore memoryInboxStore = new();
    InboundInbox inboundInbox = new(memoryInboxStore);
    inboundInbox.StartScan("reset", 1);
    var missingInboundDelivery = InboundDelivery.Mailbox("reset", 1, 1);
    var storedInboundDelivery = InboundDelivery.Mailbox("reset", 1, 2);
    var pendingInboundDelivery = InboundDelivery.Mailbox("reset", 1, 3);
    inboundInbox.Accept(missingInboundDelivery, true);
    inboundInbox.Accept(storedInboundDelivery, true);
    inboundInbox.Accept(pendingInboundDelivery, true);
    inboundInbox.Record(storedInboundDelivery, new InboundMessage(null, "", Decision(), []));
    inboundInbox.Record(pendingInboundDelivery, new InboundMessage(null, "", Decision(dkimAlignment: InboundReplyTrust.DkimAlignment.Missing), []));
    inboundInbox.DecideStored(pendingInboundDelivery);
    inboundInbox.StartScan("reset", 2);
    List<InboxWork> work = [];
    await inboundInbox.Replay(_ => throw new InvalidOperationException(), work.Add, (_, _) => false);
    work.Count.ShouldBe(2);
    inboundInbox.Effect(pendingInboundDelivery)!.ExecutedDisposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    inboundInbox.StartScan("reset", 2).LastSeenUid.ShouldBe(0u);
    memoryInboxStore.Commit(inboxRows => inboxRows.Find().Any()).ShouldBeFalse();
  }

  private sealed class BrokenStream : MemoryStream
  {
    public override int Read(byte[] buffer, int offset, int count) => throw new IOException();
    public override int Read(Span<byte> buffer) => throw new IOException();
  }

  public static async Task Import_Should_LeaveReadFailuresUncommittedAndMergeRetryAttachments()
  {
    InboundInbox inboundInbox = new();
    DevelopmentEmlIntake developmentEmlIntake = new(inboundInbox);
    await using BrokenStream brokenStream = new();
    Should.Throw<IOException>(() => developmentEmlIntake.Import("local", 1, 1, brokenStream));
    var inboundDelivery = InboundDelivery.Mailbox("local", 1, 1);
    inboundInbox.State(inboundDelivery).ShouldBeNull();
    inboundInbox.StartScan("local", 1);
    inboundInbox.Accept(inboundDelivery, true);
    await inboundInbox.Replay(_ => Task.FromResult(new InboundMessage(null, "",
      Decision(dkimAlignment: InboundReplyTrust.DkimAlignment.Missing), ["first"])), _ => throw new InvalidOperationException(), (_, _) => false);
    inboundInbox.ResolveAttachment(inboundDelivery, "first", AttachmentOutcome.Durable);
    await inboundInbox.Replay(_ => Task.FromResult(new InboundMessage(null, "", Decision(), ["first", "second"])), _ => { }, (_, _) => false);
    inboundInbox.PendingAttachments(inboundDelivery).Single().ShouldBe("second");
    inboundInbox.StartScan("local", 1).LastSeenUid.ShouldBe(0u);
    inboundInbox.ResolveAttachment(inboundDelivery, "second", AttachmentOutcome.Dropped);
    inboundInbox.Advance("local")!.LastSeenUid.ShouldBe(1u);
  }
}
