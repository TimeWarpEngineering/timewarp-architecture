#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Host-free proof that inbound mail is attributed only by the trust inputs, never by a subject tag.
#endregion

#region Design
// Each method is one hole the ballot named: no transport, an undecided verdict, a bad token,
// catch-all mail, a mailbox scan that must not run a named action, a forward, an unverified
// address, and rights or agent-link purpose. The decision type has no subject field.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Mail
{

  using Shouldly;
  using static TimeWarp.Jaribu.TestRunner;

  internal class InboundReplyTrust_Given_
  {
    private const string Bookkeeper = "bookkeeper@client.example";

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
      Disposition(bound: false).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
      Disposition(verified: false).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
      Disposition(alignedFrom: "other@client.example").ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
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

    public static Task Ceremony_Should_RejectAMismatchedAddress()
    {
      VerifiedPrincipalEmail.Ceremony ceremony = new(Bookkeeper, DateTimeOffset.UnixEpoch.AddSeconds(1), "ceremony");
      ArgumentException argumentException = Should.Throw<ArgumentException>(
        () => VerifiedPrincipalEmail.Issue("other@client.example", ceremony));
      argumentException.Message.ShouldContain("different address");
      return Task.CompletedTask;
    }

    private static InboundReplyTrust.Disposition Disposition(
      InboundReplyTrust.Provenance provenance = InboundReplyTrust.Provenance.Webhook,
      bool transportAuthenticated = true,
      InboundReplyTrust.DkimAlignment dkimAlignment = InboundReplyTrust.DkimAlignment.Pass,
      InboundReplyTrust.TokenState tokenState = InboundReplyTrust.TokenState.Authentic,
      bool bound = true,
      bool verified = true,
      InboundReplyTrust.Purpose purpose = InboundReplyTrust.Purpose.NamedAction,
      string alignedFrom = Bookkeeper)
    {
      VerifiedPrincipalEmail? verifiedPrincipalEmail = verified
        ? VerifiedPrincipalEmail.Issue(
          Bookkeeper,
          new VerifiedPrincipalEmail.Ceremony(Bookkeeper, DateTimeOffset.UnixEpoch.AddSeconds(1), "ceremony"))
        : null;
      return InboundReplyTrust.Decide(new InboundReplyTrust.Decision
      {
        Provenance = provenance,
        TransportAuthenticated = transportAuthenticated,
        DkimAlignment = dkimAlignment,
        TokenState = tokenState,
        RecipientBound = bound,
        Purpose = purpose,
        VerifiedPrincipalEmail = verifiedPrincipalEmail,
        AlignedFromAddrSpec = alignedFrom,
      });
    }
  }
}
