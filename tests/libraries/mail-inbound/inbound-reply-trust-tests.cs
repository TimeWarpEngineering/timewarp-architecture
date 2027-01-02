#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
#:include inbox-replay-case.cs
#:property PublishAot=false
#:property AssemblyName=inbound-reply-trust-tests

#region Purpose
// Test trust, delivery reconciliation, recovery and local MIME intake across the issuance boundary.
#endregion

namespace TimeWarp.Mail.Inbound;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class InboundReplyTrust_Given_
{
  private const string Bookkeeper = "bookkeeper@client.example";
  private static readonly TimeWarp.Identity.PrincipalId BookkeeperPrincipalId = TimeWarp.Identity.PrincipalId.New();
  private static readonly TimeWarp.Identity.PrincipalId OtherPrincipalId = TimeWarp.Identity.PrincipalId.New();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InboundReplyTrust_Given_>();

  public static Task Commit_Should_RecoverAndUpgradeOnce()
  {
    MemoryInboxStore memoryInboxStore = new();
    return InboxReplayCase.Run(() => new InboundInbox(memoryInboxStore));
  }

  private sealed class TestTimeProvider : TimeProvider
  {
    internal DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
    public override DateTimeOffset GetUtcNow() => Now;
  }

  public static async Task Ceremony_Should_RejectReplacedAndExpiredCodes()
  {
    MemoryInboxStore memoryInboxStore = new();
    InboxReplayCase.CaptureEmailSender captureEmailSender = new();
    TestTimeProvider testTimeProvider = new();
    PrincipalEmailVerification principalEmailVerification = new(memoryInboxStore, captureEmailSender, testTimeProvider);
    (await principalEmailVerification.RequestAsync(BookkeeperPrincipalId, Bookkeeper)).ShouldBeTrue();
    string previous = captureEmailSender.Code;
    (await principalEmailVerification.RequestAsync(BookkeeperPrincipalId, "other@example.org")).ShouldBeTrue();
    principalEmailVerification.Confirm(BookkeeperPrincipalId, previous).ShouldBeFalse();
    testTimeProvider.Now = testTimeProvider.Now.AddMinutes(15);
    principalEmailVerification.Confirm(BookkeeperPrincipalId, captureEmailSender.Code).ShouldBeFalse();
  }

  public static async Task Ceremony_Should_RequireProofAndDisambiguateSharedMailboxes()
  {
    MemoryInboxStore memoryInboxStore = new();
    InboxReplayCase.CaptureEmailSender captureEmailSender = new();
    PrincipalEmailVerification principalEmailVerification = new(memoryInboxStore, captureEmailSender, System.TimeProvider.System);
    Decision decision = Decision() with
    {
      AlignedFromAddrSpec = "bookkeeper@CLIENT.example",
      TokenState = InboundReplyTrust.TokenState.Absent,
    };
    InboundInbox inboundInbox = new(memoryInboxStore);
    inboundInbox.StartScan("test", 1);
    var inboundDelivery = InboundDelivery.Mailbox("test", 1, 1);
    inboundInbox.Accept(inboundDelivery, true);
    inboundInbox.Record(inboundDelivery, new InboundMessage(null, "", decision, []));
    inboundInbox.DecideStored(inboundDelivery);
    inboundInbox.Effect(inboundDelivery)!.Disposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    (await principalEmailVerification.RequestAsync(BookkeeperPrincipalId, Bookkeeper)).ShouldBeTrue();
    principalEmailVerification.Confirm(BookkeeperPrincipalId, captureEmailSender.Code).ShouldBeTrue();
    memoryInboxStore.Commit(inboxRows => PrincipalEmailVerification.Resolve(inboxRows, decision))!.PrincipalId.ShouldBe(BookkeeperPrincipalId);
    new MemoryInboxStore().Commit(inboxRows => PrincipalEmailVerification.Resolve(inboxRows, decision)).ShouldBeNull();
    (await principalEmailVerification.RequestAsync(OtherPrincipalId, Bookkeeper)).ShouldBeTrue();
    principalEmailVerification.Confirm(OtherPrincipalId, captureEmailSender.Code).ShouldBeTrue();
    memoryInboxStore.Commit(inboxRows => PrincipalEmailVerification.Resolve(inboxRows, decision)).ShouldBeNull();
    Decision boundDecision = decision with { TokenState = InboundReplyTrust.TokenState.Authentic, TokenPrincipalId = OtherPrincipalId };
    memoryInboxStore.Commit(inboxRows => PrincipalEmailVerification.Resolve(inboxRows, boundDecision))!.PrincipalId.ShouldBe(OtherPrincipalId);
  }

  public static async Task Development_Should_IgnoreSenderVerdictsAndBoundRetries()
  {
    const string eml = """
      Message-ID: <fixture@example.org>
      Authentication-Results: mx; dkim=pass; dmarc=pass
      Content-Type: multipart/alternative; boundary=part

      --part
      Content-Type: text/plain

      proposal
      --part
      Content-Type: text/html

      <img src="data:image/png;base64,AAAA"><img src="https://example.org/">
      --part--
      """;
    await using MemoryStream memoryStream = new(System.Text.Encoding.UTF8.GetBytes(eml));
    InboundMessage inboundMessage = DevelopmentEmlIntake.Read(memoryStream);
    inboundMessage.PlainText!.Trim().ShouldBe("proposal");
    inboundMessage.Decision.DkimAlignment.ShouldBe(InboundReplyTrust.DkimAlignment.Missing);
    inboundMessage.Decision.DmarcVerdict.ShouldBe(InboundReplyTrust.DmarcVerdict.Missing);
    InboundInbox inboundInbox = new();
    DevelopmentEmlIntake developmentEmlIntake = new(inboundInbox);
    memoryStream.Position = 0;
    developmentEmlIntake.Import("local", 1, 1, memoryStream);
    InboundDelivery firstInboundDelivery = InboundDelivery.Mailbox("local", 1, 1);
    inboundInbox.Effect(firstInboundDelivery)!.Disposition.ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    InboundDelivery secondInboundDelivery = InboundDelivery.Mailbox("local", 1, 2);
    inboundInbox.Accept(secondInboundDelivery, true);
    inboundInbox.Record(secondInboundDelivery, new InboundMessage(null, "", Decision(), []));
    inboundInbox.DecideStored(secondInboundDelivery);
    inboundInbox.Advance("local")!.LastSeenUid.ShouldBe(0u);
    List<InboxWork> work = [];
    for (int index = 0; index < 3; index++)
    {
      await inboundInbox.Replay(_ => Task.FromResult(inboundMessage), work.Add, (_, _) => false);
    }

    inboundInbox.Effect(firstInboundDelivery)!.ExecutedDisposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    inboundInbox.Advance("local")!.LastSeenUid.ShouldBe(2u);
    work.Count.ShouldBe(2);
  }

  public static Task MissingIds_Should_StaySeparateAndDurableBytesShouldNotBeRequestedAgain()
  {
    InboundInbox inboundInbox = new();
    inboundInbox.StartScan("mailbox", 7);
    HashSet<string> keys = [];
    string oversized = new string('a', 999) + "@example.org";
    foreach (string? id in new string?[] { null, null, "bad id", "bad id", oversized, oversized })
    {
      var inboundDelivery = InboundDelivery.Mailbox("mailbox", 7, (uint)keys.Count + 1);
      inboundInbox.Accept(inboundDelivery, true);
      inboundInbox.Record(inboundDelivery, new InboundMessage(id, "", Decision(), ["receipt"]));
      keys.Add(inboundInbox.Effect(inboundDelivery)!.Key).ShouldBeTrue();
      inboundInbox.DecideStored(inboundDelivery);
      inboundInbox.PendingAttachments(inboundDelivery).Single().ShouldBe("receipt");
      inboundInbox.ResolveAttachment(inboundDelivery, "receipt", AttachmentOutcome.Durable);
      inboundInbox.PendingAttachments(inboundDelivery).ShouldBeEmpty();
      inboundInbox.Advance("mailbox")!.LastSeenUid.ShouldBe(inboundDelivery.Uid);
    }

    return Task.CompletedTask;
  }

  public static Task Intake_Should_RequireDevelopment()
  {
    Microsoft.Extensions.DependencyInjection.ServiceCollection serviceCollection = new();
    TestHostEnvironment testHostEnvironment = new();
    InboundMailModule.AddDevelopmentIntake(serviceCollection, testHostEnvironment);
    serviceCollection.Count.ShouldBe(0);
    testHostEnvironment.EnvironmentName = "Development";
    InboundMailModule.AddDevelopmentIntake(serviceCollection, testHostEnvironment);
    serviceCollection.Single().ServiceType.ShouldBe(typeof(DevelopmentEmlIntake));
    return Task.CompletedTask;
  }

  private sealed class TestHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
  {
    public string EnvironmentName { get; set; } = "Production";
    public string ApplicationName { get; set; } = "Test";
    public string ContentRootPath { get; set; } = "";
    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
  }

  public static Task UnauthenticatedTransport_Should_Reject()
  {
    Disposition(transportAuthenticated: false).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    return Task.CompletedTask;
  }

  public static Task UndecidedDkim_Should_StayPending()
  {
    Disposition(dkimAlignment: InboundReplyTrust.DkimAlignment.Missing).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    Disposition(dkimAlignment: InboundReplyTrust.DkimAlignment.Unavailable).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    return Task.CompletedTask;
  }

  public static Task InvalidToken_Should_Reject()
  {
    Disposition(tokenState: InboundReplyTrust.TokenState.Invalid).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    return Task.CompletedTask;
  }

  public static Task WebhookWithoutToken_Should_Reject()
  {
    Disposition(tokenState: InboundReplyTrust.TokenState.Absent).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    return Task.CompletedTask;
  }

  public static Task MailboxFailClosed_Should_RejectUnlessVerified()
  {
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      dkimAlignment: InboundReplyTrust.DkimAlignment.Fail).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      verified: false).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent).ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    return Task.CompletedTask;
  }

  public static Task NamedAction_Should_RunOnlyOnWebhook()
  {
    Disposition().ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    Disposition(provenance: InboundReplyTrust.Provenance.MailboxScan)
      .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    return Task.CompletedTask;
  }

  public static Task ForwardOrUnverifiedSender_Should_AskInTheApp()
  {
    Disposition(useDefaultPrincipal: false).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(verified: false).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(alignedFrom: "other@client.example").ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    return Task.CompletedTask;
  }

  public static Task MismatchedPrincipal_Should_NotRunTheAction()
  {
    Disposition(tokenPrincipalId: OtherPrincipalId).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    return Task.CompletedTask;
  }

  public static Task DifferentVerifiedAddress_Should_NotBindTheOriginalToken()
  {
    const string newlyVerified = "new@client.example";
    string originalHash = InboundReplyTrust.RecipientHash(Bookkeeper);
    Disposition(
      verifiedAddrSpec: newlyVerified,
      alignedFrom: newlyVerified,
      tokenRecipientHash: originalHash).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(
      purpose: InboundReplyTrust.Purpose.ThreadText,
      verifiedAddrSpec: newlyVerified,
      alignedFrom: newlyVerified,
      tokenRecipientHash: originalHash).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(tokenRecipientHash: originalHash).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    return Task.CompletedTask;
  }

  public static Task StoredRecipientHash_Should_UseThePersistedDigest()
  {
    string storedHash = InboundReplyTrust.RecipientHash(Bookkeeper);
    storedHash.Length.ShouldBe(64);
    storedHash.ShouldBe(storedHash.ToLowerInvariant());
    Disposition(tokenRecipientHash: storedHash).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    Disposition(tokenRecipientHash: storedHash.ToUpperInvariant()).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    Disposition(tokenRecipientHash: Bookkeeper).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(
      purpose: InboundReplyTrust.Purpose.ThreadText,
      tokenRecipientHash: Bookkeeper).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(tokenRecipientHash: InboundReplyTrust.RecipientHash("other@client.example"))
      .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(tokenRecipientHash: storedHash[..63]).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(
      alignedFrom: "bookkeeper@CLIENT.example",
      verifiedAddrSpec: Bookkeeper,
      tokenRecipientHash: storedHash).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    Disposition(
      alignedFrom: "Bookkeeper@client.example",
      verifiedAddrSpec: "Bookkeeper@client.example",
      tokenRecipientHash: storedHash).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      alignedFrom: "bookkeeper@CLIENT.example",
      verifiedAddrSpec: Bookkeeper).ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    InboundReplyTrust.RecipientHash("bookkeeper@CLIENT.example").ShouldBe(storedHash);
    InboundReplyTrust.RecipientHash("Bookkeeper@client.example").ShouldNotBe(storedHash);
    InboundReplyTrust.RecipientHash("not-an-address").ShouldBe(string.Empty);
    return Task.CompletedTask;
  }

  public static Task GrayDkim_Should_NotCountAsPass()
  {
    Disposition(dkimAlignment: InboundReplyTrust.DkimAlignment.Gray, tokenState: InboundReplyTrust.TokenState.Absent)
      .ShouldBe(InboundReplyTrust.Disposition.Rejected);
    Disposition(dkimAlignment: InboundReplyTrust.DkimAlignment.Gray)
      .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    return Task.CompletedTask;
  }

  public static Task Dmarc_Should_BeRequiredApartFromDkim()
  {
    Disposition(dmarcVerdict: InboundReplyTrust.DmarcVerdict.Missing).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    Disposition(dmarcVerdict: InboundReplyTrust.DmarcVerdict.Unavailable).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    Disposition(dmarcVerdict: InboundReplyTrust.DmarcVerdict.Gray).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(dmarcVerdict: InboundReplyTrust.DmarcVerdict.Fail).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(dmarcVerdict: InboundReplyTrust.DmarcVerdict.Pass).ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    Disposition(
      dmarcVerdict: InboundReplyTrust.DmarcVerdict.Pass,
      dkimAlignment: InboundReplyTrust.DkimAlignment.Fail).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      dmarcVerdict: InboundReplyTrust.DmarcVerdict.Gray).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      dmarcVerdict: InboundReplyTrust.DmarcVerdict.Fail).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    Disposition(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent,
      dmarcVerdict: InboundReplyTrust.DmarcVerdict.Missing).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    return Task.CompletedTask;
  }

  public static Task RightsAndAgentLink_Should_NotRunFromEmail()
  {
    Disposition(purpose: InboundReplyTrust.Purpose.RightsChange)
      .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(purpose: InboundReplyTrust.Purpose.AgentLinkDecision)
      .ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    Disposition(purpose: InboundReplyTrust.Purpose.RightsChange, tokenState: InboundReplyTrust.TokenState.Absent)
      .ShouldBe(InboundReplyTrust.Disposition.Rejected);
    return Task.CompletedTask;
  }

  public static Task ThreadText_Should_StayUntrusted()
  {
    Disposition(purpose: InboundReplyTrust.Purpose.ThreadText)
      .ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    return Task.CompletedTask;
  }

  public static Task Issue_Should_StayOnTheVerificationBoundary()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(
      () => VerifiedPrincipalEmail.VerificationBoundary.Issue(
        default,
        Bookkeeper,
        DateTimeOffset.UnixEpoch.AddSeconds(1),
        "ceremony"));
    argumentException.Message.ShouldContain("principal");
    typeof(VerifiedPrincipalEmail).GetConstructors(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Length.ShouldBe(0);
    typeof(VerifiedPrincipalEmail).GetMethod("Issue", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).ShouldBeNull();
    typeof(VerifiedPrincipalEmail.VerificationBoundary)
      .GetMethod("Issue", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
      .ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Reconcile_Should_IgnoreArrivalOrder()
  {
    Decision tokenlessWebhookDecision = Decision(
      tokenState: InboundReplyTrust.TokenState.Absent);
    Decision verifiedMailboxDecision = Decision(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent);
    InboundReplyTrust.Disposition withoutTokenWebhookFirstDisposition = InboundReplyTrust.Reconcile([tokenlessWebhookDecision, verifiedMailboxDecision]);
    InboundReplyTrust.Disposition withoutTokenMailboxFirstDisposition = InboundReplyTrust.Reconcile([verifiedMailboxDecision, tokenlessWebhookDecision]);
    withoutTokenWebhookFirstDisposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    withoutTokenMailboxFirstDisposition.ShouldBe(withoutTokenWebhookFirstDisposition);

    Decision webhookActionDecision = Decision();
    Decision mailboxCopyDecision = Decision(provenance: InboundReplyTrust.Provenance.MailboxScan);
    InboundReplyTrust.Disposition withTokenWebhookFirstDisposition = InboundReplyTrust.Reconcile([webhookActionDecision, mailboxCopyDecision]);
    InboundReplyTrust.Disposition withTokenMailboxFirstDisposition = InboundReplyTrust.Reconcile([mailboxCopyDecision, webhookActionDecision]);
    withTokenWebhookFirstDisposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    withTokenMailboxFirstDisposition.ShouldBe(withTokenWebhookFirstDisposition);
    InboundReplyTrust.Reconcile([]).ShouldBe(InboundReplyTrust.Disposition.Rejected);
    return Task.CompletedTask;
  }

  public static Task Reconcile_Should_AdmitStrongerEvidenceAfterConsumption()
  {
    Decision mailboxCopyDecision = Decision(provenance: InboundReplyTrust.Provenance.MailboxScan);
    Decision webhookActionDecision = Decision();
    InboundReplyTrust.Disposition mailboxConfirmationDisposition = InboundReplyTrust.Decide(mailboxCopyDecision);
    mailboxConfirmationDisposition.ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    InboundReplyTrust.Finalizes(mailboxConfirmationDisposition).ShouldBeFalse();
    ReconciledEffect actionAfterConfirmationReconciledEffect = InboundReplyTrust.Reconcile(
      mailboxConfirmationDisposition,
      [mailboxCopyDecision, webhookActionDecision]);
    actionAfterConfirmationReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    actionAfterConfirmationReconciledEffect.Run.ShouldBeTrue();

    InboundReplyTrust.Disposition consumedActionDisposition = InboundReplyTrust.Decide(webhookActionDecision);
    consumedActionDisposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    InboundReplyTrust.Finalizes(consumedActionDisposition).ShouldBeTrue();
    ReconciledEffect copyAfterActionReconciledEffect = InboundReplyTrust.Reconcile(
      consumedActionDisposition,
      [webhookActionDecision, mailboxCopyDecision]);
    copyAfterActionReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    copyAfterActionReconciledEffect.Run.ShouldBeFalse();

    Decision tokenlessWebhookDecision = Decision(tokenState: InboundReplyTrust.TokenState.Absent);
    Decision verifiedMailboxDecision = Decision(
      provenance: InboundReplyTrust.Provenance.MailboxScan,
      tokenState: InboundReplyTrust.TokenState.Absent);
    InboundReplyTrust.Disposition consumedRejectionDisposition = InboundReplyTrust.Decide(tokenlessWebhookDecision);
    consumedRejectionDisposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
    InboundReplyTrust.Finalizes(consumedRejectionDisposition).ShouldBeFalse();
    ReconciledEffect proposalAfterRejectionReconciledEffect = InboundReplyTrust.Reconcile(
      consumedRejectionDisposition,
      [tokenlessWebhookDecision, verifiedMailboxDecision]);
    proposalAfterRejectionReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    proposalAfterRejectionReconciledEffect.Run.ShouldBeTrue();

    InboundReplyTrust.Disposition consumedProposalDisposition = InboundReplyTrust.Decide(verifiedMailboxDecision);
    consumedProposalDisposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    InboundReplyTrust.Finalizes(consumedProposalDisposition).ShouldBeTrue();
    ReconciledEffect rejectionAfterProposalReconciledEffect = InboundReplyTrust.Reconcile(
      consumedProposalDisposition,
      [verifiedMailboxDecision, tokenlessWebhookDecision]);
    rejectionAfterProposalReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
    rejectionAfterProposalReconciledEffect.Run.ShouldBeFalse();

    ReconciledEffect actionAfterProposalReconciledEffect = InboundReplyTrust.Reconcile(
      consumedProposalDisposition,
      [verifiedMailboxDecision, webhookActionDecision]);
    actionAfterProposalReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    actionAfterProposalReconciledEffect.Run.ShouldBeTrue();
    InboundReplyTrust.Finalizes(InboundReplyTrust.Disposition.VerdictPending).ShouldBeFalse();
    return Task.CompletedTask;
  }

  private static InboundReplyTrust.Disposition Disposition(
    InboundReplyTrust.Provenance provenance = InboundReplyTrust.Provenance.Webhook,
    bool transportAuthenticated = true,
    InboundReplyTrust.DkimAlignment dkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
    InboundReplyTrust.DmarcVerdict dmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
    InboundReplyTrust.TokenState tokenState = InboundReplyTrust.TokenState.Authentic,
    bool verified = true,
    InboundReplyTrust.Purpose purpose = InboundReplyTrust.Purpose.NamedAction,
    string alignedFrom = Bookkeeper,
    TimeWarp.Identity.PrincipalId? tokenPrincipalId = null,
    bool useDefaultPrincipal = true,
    string? verifiedAddrSpec = null,
    string? tokenRecipientHash = null)
  {
    return InboundReplyTrust.Decide(Decision(
      provenance,
      transportAuthenticated,
      dkimAlignment,
      dmarcVerdict,
      tokenState,
      verified,
      purpose,
      alignedFrom,
      tokenPrincipalId,
      useDefaultPrincipal,
      verifiedAddrSpec,
      tokenRecipientHash));
  }

  private static Decision Decision(
    InboundReplyTrust.Provenance provenance = InboundReplyTrust.Provenance.Webhook,
    bool transportAuthenticated = true,
    InboundReplyTrust.DkimAlignment dkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
    InboundReplyTrust.DmarcVerdict dmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
    InboundReplyTrust.TokenState tokenState = InboundReplyTrust.TokenState.Authentic,
    bool verified = true,
    InboundReplyTrust.Purpose purpose = InboundReplyTrust.Purpose.NamedAction,
    string alignedFrom = Bookkeeper,
    TimeWarp.Identity.PrincipalId? tokenPrincipalId = null,
    bool useDefaultPrincipal = true,
    string? verifiedAddrSpec = null,
    string? tokenRecipientHash = null)
  {
    VerifiedPrincipalEmail? verifiedPrincipalEmail = verified
      ? VerifiedPrincipalEmail.VerificationBoundary.Issue(
        BookkeeperPrincipalId,
        verifiedAddrSpec ?? Bookkeeper,
        DateTimeOffset.UnixEpoch.AddSeconds(1),
        "ceremony")
      : null;
    TimeWarp.Identity.PrincipalId? boundPrincipalId = tokenPrincipalId ?? (useDefaultPrincipal ? BookkeeperPrincipalId : null);
    return new Decision
    {
      Provenance = provenance,
      TransportAuthenticated = transportAuthenticated,
      DkimAlignment = dkimAlignment,
      DmarcVerdict = dmarcVerdict,
      TokenState = tokenState,
      Purpose = purpose,
      TokenPrincipalId = tokenState == InboundReplyTrust.TokenState.Authentic ? boundPrincipalId : null,
      VerifiedPrincipalEmail = verifiedPrincipalEmail,
      AlignedFromAddrSpec = alignedFrom,
      TokenRecipientHash = tokenState == InboundReplyTrust.TokenState.Authentic
        ? tokenRecipientHash ?? InboundReplyTrust.RecipientHash(alignedFrom)
        : null,
    };
  }
}
