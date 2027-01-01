#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)libraries/timewarp-mail-resend/timewarp-mail-resend.csproj
#:project $(SourceDirectory)libraries/timewarp-mail-smtp/timewarp-mail-smtp.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include global-usings.cs
#:property PublishAot=false
#:property AssemblyName=mail-adapter-tests

#region Purpose
// Exercise transport policy, wire formats and authenticated events without a live provider.
#endregion

namespace MailAdapters_;

#if !JARIBU_MULTI
internal static class Program
{
  public static Task<int> Main() => TimeWarp.Jaribu.TestRunner.RunAllTests();
}
#endif

internal class MailAdapters_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MailAdapters_Given_>();

  private static EmailMessage Sample() => new("one@example.org", "subject", "plain", MailCategory.Transactional,
    "<b>rich</b>", [new EmailAttachment("file.txt", "text/plain", [1, 2])], "reply@example.org",
    inReplyTo: "<parent@example.org>", references: ["<first@example.org>", "<parent@example.org>"],
    headers: new Dictionary<string, string> { ["X-Case"] = "123" });

  public static async Task Resend_Should_Freeze_One_Key_And_Body_Per_Send()
  {
    foreach (HttpStatusCode httpStatusCode in new[] { HttpStatusCode.ServiceUnavailable, HttpStatusCode.RequestTimeout, HttpStatusCode.TooManyRequests })
    {
      using Capture capture = new(httpStatusCode);
      await using ServiceProvider serviceProvider = Build("Resend", capture);
      IEmailSender emailSender = serviceProvider.GetRequiredService<IEmailSender>();
      emailSender.ShouldBeOfType<LiveEmailSender>();
      System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
      EmailSendResult emailSendResult = await emailSender.SendAsync(Sample());
      if (httpStatusCode == HttpStatusCode.TooManyRequests)
      {
        stopwatch.Elapsed.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(900));
      }

      capture.Posts.Count.ShouldBe(2);
      capture.Posts[0].ShouldBe(capture.Posts[1]);
      using JsonDocument jsonDocument = JsonDocument.Parse(capture.Posts[0].Body);
      JsonElement headers = jsonDocument.RootElement.GetProperty("headers");
      headers.TryGetProperty("Message-ID", out _).ShouldBeFalse();
      emailSendResult.MessageId.ShouldBe("<wire@example.org>");
      headers.GetProperty("X-Case").GetString().ShouldBe("123");
      headers.GetProperty("In-Reply-To").GetString().ShouldBe("<parent@example.org>");
      headers.GetProperty("References").GetString().ShouldBe("<first@example.org> <parent@example.org>");
      jsonDocument.RootElement.GetProperty("attachments")[0].GetProperty("content").GetString().ShouldBe("AQI=");
      await emailSender.SendAsync(Sample());
      capture.Posts[2].Key.ShouldNotBe(capture.Posts[0].Key);
    }
  }

  public static async Task Resend_Should_Refuse_Explicit_Id_And_Never_Replay_After_Acceptance()
  {
    using Capture capture = new(HttpStatusCode.OK, lookupTimeout: true);
    await using ServiceProvider serviceProvider = Build("Resend", capture);
    IEmailSender emailSender = serviceProvider.GetRequiredService<IEmailSender>();
    EmailMessage emailMessage = new("one@example.org", "subject", "plain", MailCategory.Transactional,
      messageId: "<mine@example.org>");
    await Should.ThrowAsync<InvalidOperationException>(() => emailSender.SendAsync(emailMessage));
    capture.Posts.ShouldBeEmpty();
    EmailSendResult emailSendResult = await emailSender.SendAsync(Sample());
    emailSendResult.EmailSendStatus.ShouldBe(EmailSendStatus.Accepted);
    emailSendResult.MessageId.ShouldBeNull();
    capture.Posts.Count.ShouldBe(1);
  }

  public static async Task Resend_Should_Not_Replay_Conflict_Or_Send_Suppressed_Mail()
  {
    using Capture capture = new(HttpStatusCode.Conflict);
    await using ServiceProvider serviceProvider = Build("Resend", capture);
    IEmailSender emailSender = serviceProvider.GetRequiredService<IEmailSender>();
    await Should.ThrowAsync<HttpRequestException>(() => emailSender.SendAsync(Sample()));
    await serviceProvider.GetRequiredService<IEmailSuppressionStore>().SuppressAsync(Sample().To);
    (await emailSender.SendAsync(Sample())).EmailSendStatus.ShouldBe(EmailSendStatus.Suppressed);
    capture.Posts.Count.ShouldBe(1);
  }

  public static async Task Webhook_Should_Authenticate_Raw_Bytes_And_Freshness_Before_Writing()
  {
    byte[] key = RandomNumberGenerator.GetBytes(32);
    IEmailSuppressionStore emailSuppressionStore = new InMemoryEmailSuppressionStore();
    IEmailOptOutStore emailOptOutStore = new InMemoryEmailOptOutStore();
    ResendWebhook resendWebhook = new(Options.Create(new ResendOptions { WebhookSecret = "whsec_" + Convert.ToBase64String(key) }), emailSuppressionStore, emailOptOutStore);
    string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    string Sign(string body, string time) => "v1,bad v1," +
      Convert.ToBase64String(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"msg_1.{time}.{body}")));
    const string bounce = """{"type":"email.bounced", "data":{"to":["a@example.org"],"bounce":{"type":"Permanent"}}}""";
    byte[] bytes = Encoding.UTF8.GetBytes(bounce);
    (await resendWebhook.HandleAsync(bytes, "msg_1", timestamp, Sign(bounce + " ", timestamp))).ShouldBeFalse();
    (await resendWebhook.HandleAsync(bytes, "msg_1", "123", Sign(bounce, "123"))).ShouldBeFalse();
    (await emailSuppressionStore.IsSuppressedAsync("a@example.org")).ShouldBeFalse();
    string temporary = bounce.Replace("Permanent", "Temporary", StringComparison.Ordinal);
    (await resendWebhook.HandleAsync(Encoding.UTF8.GetBytes(temporary), "msg_1", timestamp, Sign(temporary, timestamp))).ShouldBeTrue();
    (await emailSuppressionStore.IsSuppressedAsync("a@example.org")).ShouldBeFalse();
    (await resendWebhook.HandleAsync(bytes, "msg_1", timestamp, Sign(bounce, timestamp))).ShouldBeTrue();
    (await emailSuppressionStore.IsSuppressedAsync("a@example.org")).ShouldBeTrue();
    const string complaint = """{"type":"email.complained","data":{"to":["b@example.org"]}}""";
    (await resendWebhook.HandleAsync(Encoding.UTF8.GetBytes(complaint), "msg_1", timestamp, Sign(complaint, timestamp))).ShouldBeTrue();
    (await emailSuppressionStore.IsSuppressedAsync("b@example.org")).ShouldBeTrue();
    const string contact = """{"type":"contact.updated","data":{"email":"c@example.org","unsubscribed":true}}""";
    (await resendWebhook.HandleAsync(Encoding.UTF8.GetBytes(contact), "msg_1", timestamp, Sign(contact, timestamp))).ShouldBeTrue();
    (await emailOptOutStore.IsOptedOutAsync("c@example.org")).ShouldBeTrue();
    (await emailSuppressionStore.IsSuppressedAsync("c@example.org")).ShouldBeFalse();
  }

  public static async Task Smtp_Should_Refuse_Unrestricted_And_Preserve_Mime_Headers()
  {
    await using ServiceProvider serviceProvider = Build("Smtp", null);
    Should.Throw<OptionsValidationException>(() => serviceProvider.GetRequiredService<IEmailSender>());
    using MimeMessage mimeMessage = SmtpTransport.CreateMessage(Sample(), MailboxAddress.Parse("me@example.org"),
      MailboxAddress.Parse(Sample().To), "<mine@example.org>");
    await using MemoryStream memoryStream = new();
    await mimeMessage.WriteToAsync(memoryStream);
    memoryStream.Position = 0;
    using MimeMessage parsedMimeMessage = await MimeMessage.LoadAsync(memoryStream);
    parsedMimeMessage.Headers["X-Case"].ShouldBe("123");
    parsedMimeMessage.Headers["In-Reply-To"].ShouldBe("<parent@example.org>");
    parsedMimeMessage.Headers["References"].ShouldBe("<first@example.org> <parent@example.org>");
    parsedMimeMessage.Headers["Message-ID"].ShouldBe("<mine@example.org>");
    parsedMimeMessage.Attachments.Count().ShouldBe(1);
    parsedMimeMessage.HtmlBody!.ShouldContain("rich");
    parsedMimeMessage.TextBody!.ShouldContain("plain");
  }

  public static async Task Smtp_Should_Reject_Hidden_Headers_Before_Connecting()
  {
    await using ServiceProvider serviceProvider = Build("Smtp", null, "Fenced");
    IEmailSender emailSender = serviceProvider.GetRequiredService<IEmailSender>();
    emailSender.ShouldBeOfType<LiveEmailSender>();
    EmailMessage emailMessage = new("one@example.org", "subject", "plain", MailCategory.Transactional,
      headers: new Dictionary<string, string> { ["Resent-Bcc"] = "other@example.org" });
    InvalidOperationException invalidOperationException =
      await Should.ThrowAsync<InvalidOperationException>(() => emailSender.SendAsync(emailMessage));
    invalidOperationException.Message.ShouldContain("cannot preserve");
  }

  private static ServiceProvider Build(string emailSender, Capture? capture, string delivery = "Unrestricted")
  {
    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
      ["Mail:Sender"] = emailSender, ["Mail:FromAddress"] = "me@example.org", ["Mail:Delivery"] = delivery,
      ["Mail:AllowedAddresses:0"] = "one@example.org", ["Smtp:Host"] = "unused.invalid",
      ["Resend:ApiKey"] = "test",
    }).Build();
    ServiceCollection serviceCollection = new();
    MailModule.ConfigureServices(serviceCollection, configuration);
    serviceCollection.AddSingleton<IUnsubscribeEndpoint, Endpoint>();
    SmtpModule.ConfigureServices(serviceCollection, configuration);
    ResendModule.ConfigureServices(serviceCollection, configuration);
    if (capture is not null)
    {
      serviceCollection.AddHttpClient("ResendTransport").ConfigurePrimaryHttpMessageHandler(() => capture);
    }

    return serviceCollection.BuildServiceProvider();
  }

  private sealed class Endpoint : IUnsubscribeEndpoint
  {
    public bool HasDurableKeyRing => false;
    public Uri CreateUri(Uri publicBaseUrlUri, string address) => throw new InvalidOperationException();
  }

  private sealed class Capture(HttpStatusCode firstHttpStatusCode, bool lookupTimeout = false) : HttpMessageHandler
  {
    internal List<(string Key, string Body)> Posts { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      if (request.Method == HttpMethod.Get)
      {
        request.RequestUri!.AbsoluteUri.ShouldBe("https://api.resend.com/emails/56761188-7520-42d8-8898-ff6fc54ce618");
        request.Headers.Authorization!.Parameter.ShouldBe("test");
        if (lookupTimeout) throw new TaskCanceledException();
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
          Content = new StringContent("""{"message_id":"<wire@example.org>"}"""),
        };
      }

      request.Method.ShouldBe(HttpMethod.Post);
      request.RequestUri!.AbsoluteUri.ShouldBe("https://api.resend.com/emails");
      Posts.Add((request.Headers.GetValues("Idempotency-Key").Single(), await request.Content!.ReadAsStringAsync(cancellationToken)));
      if (Posts.Count == 1 && firstHttpStatusCode == HttpStatusCode.RequestTimeout)
      {
        throw new TaskCanceledException();
      }

      return new HttpResponseMessage(Posts.Count == 1 ? firstHttpStatusCode : HttpStatusCode.OK)
      {
        Content = new StringContent("""{"id":"56761188-7520-42d8-8898-ff6fc54ce618"}"""),
      };
    }
  }
}
