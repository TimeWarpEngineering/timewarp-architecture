#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-inbound-resend/timewarp-mail-inbound-resend.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
#:include inbox-replay-case.cs
#:property PublishAot=false
#:property AssemblyName=resend-inbound-tests

#region Purpose
// Exercise the signed boundary, retrieval retry and independent verdicts without a live provider.
#endregion

namespace TimeWarp.Mail.Inbound.Resend;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class ResendInbound_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ResendInbound_Given_>();

  private const string From = "person@example.org";
  private static readonly byte[] Key = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
  private static readonly Microsoft.Extensions.Options.IOptions<ResendInboundOptions> Options =
    Microsoft.Extensions.Options.Options.Create(new ResendInboundOptions
    {
      WebhookSecret = "whsec_" + Convert.ToBase64String(Key),
      ApiKey = "test",
    });

  public static Task Handle_Should_RejectChangedBytesAndRefuseVolatileAck()
  {
    InboundInbox inboundInbox = new();
    ResendInboundWebhook resendInboundWebhook = new(inboundInbox, Options);
    const string body = """{ "type":"email.received", "data":{"email_id":"item"} }""";
    string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
    byte[] signed = System.Text.Encoding.UTF8.GetBytes($"evt.{timestamp}.{body}");
    string signature = "v1," + Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(Key, signed));
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(body);
    resendInboundWebhook.Handle(bytes, "other", timestamp, signature).ShouldBe(System.Net.HttpStatusCode.Unauthorized);
    resendInboundWebhook.Handle(bytes, "evt", "0", signature).ShouldBe(System.Net.HttpStatusCode.Unauthorized);
    resendInboundWebhook.Handle(bytes.AsMemory(1), "evt", timestamp, signature).ShouldBe(System.Net.HttpStatusCode.Unauthorized);
    resendInboundWebhook.Handle(bytes, "evt", timestamp, signature).ShouldBe(System.Net.HttpStatusCode.ServiceUnavailable);
    inboundInbox.State(InboundDelivery.Webhook("resend", "evt", "item")).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static async Task Retrieve_Should_UseOnlyServerVerdictsAndAcceptedRecipient()
  {
    using Fixture fixture = new();
    using HttpClient httpClient = new(fixture) { BaseAddress = new Uri("https://api.resend.com/") };
    MemoryInboxStore memoryInboxStore = new();
    InboundInbox inboundInbox = new(memoryInboxStore);
    await fixture.ConfirmAsync(inboundInbox);
    fixture.Issue(inboundInbox);
    ResendReceiver resendReceiver = new(httpClient, Options, inboundInbox, fixture);
    Decision Resolve(InboundMessage inboundMessage) =>
      memoryInboxStore.Commit(inboxRows => inboundInbox.Correlate(inboxRows, inboundMessage).Decision);
    foreach (string verdict in new[] { "null", "\"unknown\"", "\"processing_failed\"" })
    {
      fixture.Authentication = $$$"""{"dkim":{{{verdict}}},"dmarc":{{{verdict}}}}""";
      InboundMessage unavailableInboundMessage = await resendReceiver.RetrieveAsync("item");
      unavailableInboundMessage.Decision.DkimAlignment.ShouldBe(InboundReplyTrust.DkimAlignment.Unavailable);
      unavailableInboundMessage.Decision.DmarcVerdict.ShouldBe(InboundReplyTrust.DmarcVerdict.Unavailable);
    }

    fixture.Authentication = "null";
    InboundMessage pendingInboundMessage = await resendReceiver.RetrieveAsync("item");
    InboundReplyTrust.Decide(pendingInboundMessage.Decision).ShouldBe(InboundReplyTrust.Disposition.VerdictPending);
    foreach (string verdict in new[] { "gray", "fail", "missing" })
    {
      fixture.Authentication = $$$"""{"spf":"pass","dkim":"pass","dmarc":"{{{verdict}}}"}""";
      InboundMessage inboundMessage = await resendReceiver.RetrieveAsync("item");
      inboundMessage.Spf.ShouldBe("pass");
      InboundReplyTrust.Finalizes(InboundReplyTrust.Decide(Resolve(inboundMessage))).ShouldBeFalse();
    }

    fixture.Authentication = """{"spf":"pass","dkim":"gray","dmarc":"pass"}""";
    InboundReplyTrust.Decide(Resolve(await resendReceiver.RetrieveAsync("item"))).ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
    fixture.Recipient = "catchall@example.org";
    fixture.Authentication = """{"spf":"fail","dkim":"pass","dmarc":"pass"}""";
    InboundMessage absentInboundMessage = await resendReceiver.RetrieveAsync("item");
    Resolve(absentInboundMessage).TokenState.ShouldBe(InboundReplyTrust.TokenState.Absent);
    InboundReplyTrust.Decide(absentInboundMessage.Decision).ShouldBe(InboundReplyTrust.Disposition.Rejected);
  }

  public static async Task Replay_Should_RetryFailedGetWithoutRedelivery()
  {
    MemoryInboxStore memoryInboxStore = new();
    InboundInbox inboundInbox = new(memoryInboxStore);
    var inboundDelivery = InboundDelivery.Webhook("resend", "evt", "item");
    var otherInboundDelivery = InboundDelivery.Webhook("other", "evt", "other");
    inboundInbox.Accept(inboundDelivery, true);
    inboundInbox.Accept(otherInboundDelivery, true);
    using Fixture fixture = new() { Fail = true };
    await fixture.ConfirmAsync(inboundInbox);
    fixture.Issue(inboundInbox);
    using HttpClient httpClient = new(fixture) { BaseAddress = new Uri("https://api.resend.com/") };
    ResendReceiver resendReceiver = new(httpClient, Options, inboundInbox, fixture);
    await Should.ThrowAsync<AggregateException>(() => resendReceiver.ReplayAsync());
    inboundInbox.State(inboundDelivery).ShouldBe(InboxState.RetrievePending);
    fixture.Fail = false;
    ResendReceiver restartedResendReceiver = new(httpClient, Options, new InboundInbox(memoryInboxStore), fixture);
    await restartedResendReceiver.ReplayAsync();
    await restartedResendReceiver.ReplayAsync();
    fixture.Work.Single().UntrustedText.ShouldBe("plain");
    fixture.Requests.ShouldBe(2);
    inboundInbox.State(otherInboundDelivery).ShouldBe(InboxState.RetrievePending);
  }

  public static async Task Replay_Should_AuthorizeNamedActionWithStoredBinding()
  {
    InboundInbox inboundInbox = new();
    using Fixture fixture = new();
    await fixture.ConfirmAsync(inboundInbox);
    fixture.Issue(inboundInbox, InboundReplyTrust.Purpose.NamedAction);
    using HttpClient httpClient = new(fixture) { BaseAddress = new Uri("https://api.resend.com/") };
    ResendReceiver resendReceiver = new(httpClient, Options, inboundInbox, fixture);
    inboundInbox.Accept(InboundDelivery.Webhook("resend", "evt", "item"), true);
    await resendReceiver.ReplayAsync();
    InboxWork inboxWork = fixture.Work.Single();
    inboxWork.Disposition.ShouldBe(InboundReplyTrust.Disposition.NamedAction);
    inboxWork.ReplyBinding!.CorrelationId.ShouldBe("request");
    inboxWork.UntrustedText.ShouldBeEmpty();
  }

  public static async Task Replay_Should_RequireConfirmationForUnverifiedSender()
  {
    InboundInbox inboundInbox = new();
    using Fixture fixture = new();
    fixture.Issue(inboundInbox, InboundReplyTrust.Purpose.NamedAction);
    using HttpClient httpClient = new(fixture) { BaseAddress = new Uri("https://api.resend.com/") };
    ResendReceiver resendReceiver = new(httpClient, Options, inboundInbox, fixture);
    inboundInbox.Accept(InboundDelivery.Webhook("resend", "evt", "item"), true);
    await resendReceiver.ReplayAsync();
    fixture.Work.Single().Disposition.ShouldBe(InboundReplyTrust.Disposition.BrowserConfirmation);
  }

  private sealed class Fixture : HttpMessageHandler, IResendInboxHandler
  {
    internal bool Fail { get; set; }
    internal int Requests { get; private set; }
    internal List<InboxWork> Work { get; } = [];
    internal string Recipient { get; set; } = "reply+abcdefghijklmnopqrstuvwxyz@example.org";
    internal string Authentication { get; set; } = """{"dkim":"pass","dmarc":"pass"}""";

    public void Consume(InboxWork inboxWork) => Work.Add(inboxWork);

    private readonly TimeWarp.Identity.PrincipalId PrincipalId = TimeWarp.Identity.PrincipalId.New();

    internal void Issue(InboundInbox inboundInbox, InboundReplyTrust.Purpose purpose = InboundReplyTrust.Purpose.ThreadText) =>
      Recipient = inboundInbox.IssueReply(new EmailMessage(From, "Request", "Details", MailCategory.Transactional),
        "example.org", purpose, "request", PrincipalId, DateTimeOffset.UtcNow.AddDays(1)).ReplyTo!;

    public bool Authorize(TimeWarp.Identity.PrincipalId principalId, ReplyBinding replyBinding) =>
      principalId == PrincipalId && replyBinding.CorrelationId == "request";

    internal async Task ConfirmAsync(InboundInbox inboundInbox)
    {
      InboxReplayCase.CaptureEmailSender captureEmailSender = new();
      PrincipalEmailVerification principalEmailVerification = new(inboundInbox.InboxStore, captureEmailSender, System.TimeProvider.System);
      (await principalEmailVerification.RequestAsync(PrincipalId, From)).ShouldBeTrue();
      principalEmailVerification.Confirm(PrincipalId, captureEmailSender.Code).ShouldBeTrue();
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Requests++;
      request.Method.ShouldBe(HttpMethod.Get);
      request.RequestUri!.AbsolutePath.ShouldBe("/emails/receiving/item");
      request.Headers.Authorization!.ToString().ShouldBe("Bearer test");
      string json = $$$"""
        {"id":"item","message_id":"<id@example.org>","from":"Person <person@example.org>",
         "to":["{{{Recipient}}}"],"text":"plain","html":"ignore",
         "headers":{"To":"reply+BBBBBBBBBBBBBBBBBBBBBBBBBB@example.org","Authentication-Results":"dkim=pass; dmarc=pass"},
         "received_for":["reply+CCCCCCCCCCCCCCCCCCCCCCCCCC@example.org"],"authentication":{{{Authentication}}}}
        """;
      return Task.FromResult(new HttpResponseMessage(Fail ? System.Net.HttpStatusCode.BadGateway : System.Net.HttpStatusCode.OK)
      {
        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
      });
    }
  }
}
