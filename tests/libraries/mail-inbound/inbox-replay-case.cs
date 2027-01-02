#region Purpose
// Exercise the same restart, cursor and upgrade sequence against both inbox stores.
#endregion

namespace TimeWarp.Mail.Inbound;

internal static class InboxReplayCase
{
  internal static async Task Run(Func<InboundInbox> restart)
  {
    const string address = "verified@example.org";
    var principalId = TimeWarp.Identity.PrincipalId.New();
    Decision tokenlessDecision = new()
    {
      Provenance = InboundReplyTrust.Provenance.Webhook,
      TransportAuthenticated = true,
      DkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
      DmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
      TokenState = InboundReplyTrust.TokenState.Absent,
      Purpose = InboundReplyTrust.Purpose.NamedAction,
      AlignedFromAddrSpec = address,
    };
    Decision actionDecision = tokenlessDecision with
    {
      TokenState = InboundReplyTrust.TokenState.Authentic,
      TokenPrincipalId = principalId,
      TokenRecipientHash = InboundReplyTrust.RecipientHash(address),
    };
    InboundInbox inboundInbox = restart();
    CaptureEmailSender captureEmailSender = new();
    PrincipalEmailVerification principalEmailVerification = new(inboundInbox.InboxStore, captureEmailSender, System.TimeProvider.System);
    (await principalEmailVerification.RequestAsync(principalId, address)).ShouldBeTrue();
    captureEmailSender.EmailMessage.To.ShouldBe(address);
    string code = captureEmailSender.Code;
    principalEmailVerification = new(restart().InboxStore, captureEmailSender, System.TimeProvider.System);
    principalEmailVerification.Confirm(TimeWarp.Identity.PrincipalId.New(), code).ShouldBeFalse();
    principalEmailVerification.Confirm(principalId, new string('Z', 32)).ShouldBeFalse();
    inboundInbox.InboxStore.Commit(inboxRows => PrincipalEmailVerification.Resolve(inboxRows, actionDecision)).ShouldBeNull();
    principalEmailVerification.Confirm(principalId, code).ShouldBeTrue();
    principalEmailVerification.Confirm(principalId, code).ShouldBeFalse();
    string source = Guid.NewGuid().ToString("N");
    string id = source + "@Example.org";
    InboundDelivery hookInboundDelivery = InboundDelivery.Webhook(source, "event", "object");
    Should.Throw<ArgumentException>(() => InboundDelivery.Webhook(source, " ", "object"));
    inboundInbox.Accept(hookInboundDelivery, false).ShouldBeFalse();
    inboundInbox.State(hookInboundDelivery).ShouldBeNull();
    inboundInbox.Accept(hookInboundDelivery, true).ShouldBeTrue();
    inboundInbox.Accept(hookInboundDelivery, true).ShouldBeTrue();
    inboundInbox = restart();
    inboundInbox.State(hookInboundDelivery).ShouldBe(InboxState.RetrievePending);
    List<InboxWork> work = [];
    await inboundInbox.Replay(inboundDelivery =>
    {
      inboundDelivery.RetrievalId.ShouldBe("object");
      return Task.FromResult(new InboundMessage("<" + id + ">", "noise", tokenlessDecision, []));
    }, work.Add);
    work.Single().Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    InboundDelivery scanInboundDelivery = InboundDelivery.Mailbox(source, 1, 4);
    inboundInbox.StartScan(source, 1);
    inboundInbox.Accept(scanInboundDelivery, true);
    inboundInbox.Record(scanInboundDelivery, new InboundMessage(id.ToLowerInvariant(), "proposal", tokenlessDecision, ["file"]));
    inboundInbox.Effect(scanInboundDelivery).ShouldBe(inboundInbox.Effect(hookInboundDelivery));
    inboundInbox.State(scanInboundDelivery).ShouldBe(InboxState.Stored);
    inboundInbox.Advance(source)!.LastSeenUid.ShouldBe(0u);
    inboundInbox.DecideStored(scanInboundDelivery);
    inboundInbox.Consume(scanInboundDelivery, work.Add);
    work[^1].UntrustedText.ShouldBe("proposal");
    inboundInbox.Advance(source)!.LastSeenUid.ShouldBe(0u);
    inboundInbox.ResolveAttachment(scanInboundDelivery, "file", AttachmentOutcome.Dropped);
    inboundInbox = restart();
    await inboundInbox.Replay(_ => throw new InvalidOperationException(), work.Add);
    inboundInbox.StartScan(source, 1).LastSeenUid.ShouldBe(4u);
    inboundInbox.StartScan(source, 2).LastSeenUid.ShouldBe(0u);
    InboundDelivery actionInboundDelivery = InboundDelivery.Webhook(source, "action", "secondInboundDelivery");
    inboundInbox.Accept(actionInboundDelivery, true);
    await inboundInbox.Replay(_ => Task.FromResult(new InboundMessage(id, "ignored", actionDecision, [])), work.Add);
    await inboundInbox.Replay(_ => throw new InvalidOperationException(), work.Add);
    work.Count.ShouldBe(3);
    work[^1].Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    work[^1].UntrustedText.ShouldBeEmpty();
    inboundInbox.Effect(scanInboundDelivery)!.ExecutedDisposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
  }

  internal sealed class CaptureEmailSender : IEmailSender
  {
    internal EmailMessage EmailMessage { get; private set; } = null!;
    internal string Code => EmailMessage.Body.Split('\n')[^1];

    public Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
    {
      EmailMessage = emailMessage;
      return Task.FromResult(new EmailSendResult(EmailSendStatus.Accepted, null));
    }
  }
}
