#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property AssemblyName=inbound-reply-trust-tests

#region Purpose
// Host-free proof that inbound mail is attributed only by the trust inputs, never by a subject tag.
#endregion

#region Design
// Each method is one hole the ballot named: no transport, an undecided verdict, a bad token,
// catch-all mail, a mailbox scan that must not run a named action, a forward, an unverified
// address, a principal mismatch, a different verified address on the original token, the
// stored recipient hash against the raw address, DMARC apart from DKIM, arrival order, and
// consumption between arrivals. The decision type has no subject field. Issue is internal,
// so this assembly is a friend and production code outside the web application assembly is not.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Mail
{

  using System.Reflection;
  using Shouldly;
  using TimeWarp.Identity;
  using static TimeWarp.Jaribu.TestRunner;

  internal class InboundReplyTrust_Given_
  {
    private const string Bookkeeper = "bookkeeper@client.example";
    private static readonly PrincipalId BookkeeperPrincipalId = PrincipalId.New();
    private static readonly PrincipalId OtherPrincipalId = PrincipalId.New();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InboundReplyTrust_Given_>();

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
      typeof(VerifiedPrincipalEmail).GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length.ShouldBe(0);
      typeof(VerifiedPrincipalEmail).GetMethod("Issue", BindingFlags.Public | BindingFlags.Static).ShouldBeNull();
      typeof(VerifiedPrincipalEmail.VerificationBoundary)
        .GetMethod("Issue", BindingFlags.Public | BindingFlags.Static)
        .ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task Reconcile_Should_IgnoreArrivalOrder()
    {
      InboundReplyTrust.Decision tokenlessWebhookDecision = Decision(
        tokenState: InboundReplyTrust.TokenState.Absent);
      InboundReplyTrust.Decision verifiedMailboxDecision = Decision(
        provenance: InboundReplyTrust.Provenance.MailboxScan,
        tokenState: InboundReplyTrust.TokenState.Absent);
      InboundReplyTrust.Disposition withoutTokenWebhookFirstDisposition = InboundReplyTrust.Reconcile([tokenlessWebhookDecision, verifiedMailboxDecision]);
      InboundReplyTrust.Disposition withoutTokenMailboxFirstDisposition = InboundReplyTrust.Reconcile([verifiedMailboxDecision, tokenlessWebhookDecision]);
      withoutTokenWebhookFirstDisposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
      withoutTokenMailboxFirstDisposition.ShouldBe(withoutTokenWebhookFirstDisposition);

      InboundReplyTrust.Decision webhookActionDecision = Decision();
      InboundReplyTrust.Decision mailboxCopyDecision = Decision(provenance: InboundReplyTrust.Provenance.MailboxScan);
      InboundReplyTrust.Disposition withTokenWebhookFirstDisposition = InboundReplyTrust.Reconcile([webhookActionDecision, mailboxCopyDecision]);
      InboundReplyTrust.Disposition withTokenMailboxFirstDisposition = InboundReplyTrust.Reconcile([mailboxCopyDecision, webhookActionDecision]);
      withTokenWebhookFirstDisposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
      withTokenMailboxFirstDisposition.ShouldBe(withTokenWebhookFirstDisposition);
      InboundReplyTrust.Reconcile([]).ShouldBe(InboundReplyTrust.Disposition.Rejected);
      return Task.CompletedTask;
    }

    public static Task Reconcile_Should_AdmitStrongerEvidenceAfterConsumption()
    {
      InboundReplyTrust.Decision mailboxCopyDecision = Decision(provenance: InboundReplyTrust.Provenance.MailboxScan);
      InboundReplyTrust.Decision webhookActionDecision = Decision();
      InboundReplyTrust.Disposition mailboxConfirmationDisposition = InboundReplyTrust.Decide(mailboxCopyDecision);
      mailboxConfirmationDisposition.ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
      InboundReplyTrust.Finalizes(mailboxConfirmationDisposition).ShouldBeFalse();
      InboundReplyTrust.ReconciledEffect actionAfterConfirmationReconciledEffect = InboundReplyTrust.Reconcile(
        mailboxConfirmationDisposition,
        [mailboxCopyDecision, webhookActionDecision]);
      actionAfterConfirmationReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
      actionAfterConfirmationReconciledEffect.Run.ShouldBeTrue();

      InboundReplyTrust.Disposition consumedActionDisposition = InboundReplyTrust.Decide(webhookActionDecision);
      consumedActionDisposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
      InboundReplyTrust.Finalizes(consumedActionDisposition).ShouldBeTrue();
      InboundReplyTrust.ReconciledEffect copyAfterActionReconciledEffect = InboundReplyTrust.Reconcile(
        consumedActionDisposition,
        [webhookActionDecision, mailboxCopyDecision]);
      copyAfterActionReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
      copyAfterActionReconciledEffect.Run.ShouldBeFalse();

      InboundReplyTrust.Decision tokenlessWebhookDecision = Decision(tokenState: InboundReplyTrust.TokenState.Absent);
      InboundReplyTrust.Decision verifiedMailboxDecision = Decision(
        provenance: InboundReplyTrust.Provenance.MailboxScan,
        tokenState: InboundReplyTrust.TokenState.Absent);
      InboundReplyTrust.Disposition consumedRejectionDisposition = InboundReplyTrust.Decide(tokenlessWebhookDecision);
      consumedRejectionDisposition.ShouldBe(InboundReplyTrust.Disposition.Rejected);
      InboundReplyTrust.Finalizes(consumedRejectionDisposition).ShouldBeFalse();
      InboundReplyTrust.ReconciledEffect proposalAfterRejectionReconciledEffect = InboundReplyTrust.Reconcile(
        consumedRejectionDisposition,
        [tokenlessWebhookDecision, verifiedMailboxDecision]);
      proposalAfterRejectionReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
      proposalAfterRejectionReconciledEffect.Run.ShouldBeTrue();

      InboundReplyTrust.Disposition consumedProposalDisposition = InboundReplyTrust.Decide(verifiedMailboxDecision);
      consumedProposalDisposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
      InboundReplyTrust.Finalizes(consumedProposalDisposition).ShouldBeTrue();
      InboundReplyTrust.ReconciledEffect rejectionAfterProposalReconciledEffect = InboundReplyTrust.Reconcile(
        consumedProposalDisposition,
        [verifiedMailboxDecision, tokenlessWebhookDecision]);
      rejectionAfterProposalReconciledEffect.Disposition.ShouldBe(InboundReplyTrust.Disposition.UntrustedText);
      rejectionAfterProposalReconciledEffect.Run.ShouldBeFalse();

      InboundReplyTrust.ReconciledEffect actionAfterProposalReconciledEffect = InboundReplyTrust.Reconcile(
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
      PrincipalId? tokenPrincipalId = null,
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

    private static InboundReplyTrust.Decision Decision(
      InboundReplyTrust.Provenance provenance = InboundReplyTrust.Provenance.Webhook,
      bool transportAuthenticated = true,
      InboundReplyTrust.DkimAlignment dkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
      InboundReplyTrust.DmarcVerdict dmarcVerdict = InboundReplyTrust.DmarcVerdict.Pass,
      InboundReplyTrust.TokenState tokenState = InboundReplyTrust.TokenState.Authentic,
      bool verified = true,
      InboundReplyTrust.Purpose purpose = InboundReplyTrust.Purpose.NamedAction,
      string alignedFrom = Bookkeeper,
      PrincipalId? tokenPrincipalId = null,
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
      PrincipalId? boundPrincipalId = tokenPrincipalId ?? (useDefaultPrincipal ? BookkeeperPrincipalId : null);
      return new InboundReplyTrust.Decision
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
}
