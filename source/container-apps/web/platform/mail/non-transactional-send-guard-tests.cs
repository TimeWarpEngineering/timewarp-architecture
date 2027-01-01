#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Host-free checks of outbound addresses, headers, memory stores and the unsubscribe guard.
#endregion

#region Design
// Register separate classes for message validation, memory stores and the unsubscribe guard.
// Message tests exercise recipient and header validation. Store tests check independent opt-out
// and suppression state and the lack of durability.
// The two missing prerequisites are the durable data-protection ring and an HTTPS public origin.
// The refusal cases leave provider-managed unsubscribe unverified.
// Transactional mail and a verified provider path stay allowed. The classes are internal so the
// Jaribu underscores are not public identifiers.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Mail
{

  using Shouldly;
  using TimeWarp.Mail;
  using static TimeWarp.Jaribu.TestRunner;

  internal class EmailMessage_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<EmailMessage_Given_>();

    public static Task EmailMessage_Should_RejectLineBreaksInHeaders()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\r\nBcc: x@y.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example", "Subject\nBcc: x@y.example", "Body", MailCategory.Transactional));
      Should.NotThrow(() => new EmailMessage("a@b.example", "Subject", "Line one\r\nLine two", MailCategory.Transactional));
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectASecondRecipient()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example, c@d.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example;c@d.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example c@d.example", "Subject", "Body", MailCategory.Transactional));
      EmailMessage emailMessage = new("a+tag@b.example", "Subject", "Body", MailCategory.Transactional);
      emailMessage.To.ShouldBe("a+tag@b.example");
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectAMalformedAddress()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b@example.com", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("@b.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("<a@b.example>", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("Ada <a@b.example>", "Subject", "Body", MailCategory.Transactional));
      return Task.CompletedTask;
    }

    public static Task EmailMessage_Should_RejectNonAsciiWhitespace()
    {
      Should.Throw<ArgumentException>(() => new EmailMessage("a\u00A0@b.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b\u00A0.example", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\u2003com", "Subject", "Body", MailCategory.Transactional));
      Should.Throw<ArgumentException>(() => new EmailMessage("a@b.example\u202F", "Subject", "Body", MailCategory.Transactional));
      return Task.CompletedTask;
    }

    public static Task Message_Should_RejectReservedOrInjectedHeaders()
    {
      const string to = "a@example.com";
      const MailCategory mailCategory = MailCategory.Transactional;
      foreach (string name in new[] { "fRoM", "To", "Cc", "Bcc", "Subject", "Date", "MIME-Version",
        "Content-Type", "Content-Transfer-Encoding", "List-Unsubscribe", "list-unsubscribe-post",
        "X-Test:", "From ", "X-Test\r", "X-Test\n" })
      {
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "subject", "body", mailCategory,
          headers: new Dictionary<string, string> { [name] = "bad" }));
      }

      foreach (string bad in new[] { "value\rX: bad", "value\nX: bad" })
      {
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "s", "b", mailCategory, replyTo: bad));
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "s", "b", mailCategory, messageId: bad));
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "s", "b", mailCategory, inReplyTo: bad));
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "s", "b", mailCategory, references: [bad]));
        Should.Throw<ArgumentException>(() => new EmailMessage(to, "s", "b", mailCategory,
          headers: new Dictionary<string, string> { ["X-Test"] = bad }));
        Should.Throw<ArgumentException>(() => new EmailAttachment(bad, "text/plain", []));
        Should.Throw<ArgumentException>(() => new EmailAttachment("file", bad, []));
        Should.Throw<ArgumentException>(() => new EmailAttachment("file", "text/plain", [], bad));
        Should.Throw<ArgumentException>(() => new MailOptions { FromAddress = bad });
        Should.Throw<ArgumentException>(() => new MailOptions { FromDisplayName = bad });
      }

      return Task.CompletedTask;
    }
  }

  internal class EmailMemoryStores_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<EmailMemoryStores_Given_>();

    public static async Task MemoryStores_Should_BeIndependentAndNonDurable()
    {
      InMemoryEmailSuppressionStore inMemoryEmailSuppressionStore = new();
      InMemoryEmailOptOutStore inMemoryEmailOptOutStore = new();
      inMemoryEmailSuppressionStore.IsDurable.ShouldBeFalse();
      inMemoryEmailOptOutStore.IsDurable.ShouldBeFalse();
      await inMemoryEmailOptOutStore.OptOutAsync(" A@example.com ");
      (await inMemoryEmailOptOutStore.IsOptedOutAsync("a@example.com")).ShouldBeTrue();
      (await inMemoryEmailSuppressionStore.IsSuppressedAsync("a@example.com")).ShouldBeFalse();
      await inMemoryEmailSuppressionStore.SuppressAsync("A@example.com");
      (await inMemoryEmailSuppressionStore.IsSuppressedAsync("a@example.com")).ShouldBeTrue();
    }
  }

  internal class NonTransactionalSendGuard_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<NonTransactionalSendGuard_Given_>();

    private sealed class RecordingTransport : ILiveEmailTransport
    {
      public EmailMessage? LastEmailMessage { get; private set; }

      public bool ManagesUnsubscribe(EmailMessage emailMessage) => false;

      public Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
      {
        LastEmailMessage = emailMessage;
        return Task.FromResult(new EmailSendResult(EmailSendStatus.Accepted, null));
      }
    }

    private sealed class Endpoint(bool durable) : IUnsubscribeEndpoint
    {
      public bool HasDurableKeyRing => durable;
      public Uri CreateUri(Uri publicBaseUrlUri, string address) => new(publicBaseUrlUri, "/Mail/Unsubscribe?token=test");
    }

    public static async Task AllowlistedLiveMail_Should_RefuseBeforeTransportForEitherMissingPrerequisite()
    {
      foreach (bool durable in new[] { false, true })
      {
        MailOptions mailOptions = new()
        {
          AllowedDomains = { "EXAMPLE.com" },
          PublicBaseUrlUri = new Uri(durable ? "http://example.com" : "https://example.com"),
        };
        RecordingTransport recordingTransport = new();
        LiveEmailSender liveEmailSender = new(recordingTransport, mailOptions, new InMemoryEmailSuppressionStore(),
          new InMemoryEmailOptOutStore(), new Endpoint(durable), new FeedbackMailLimit());
        foreach (MailCategory mailCategory in new[] { MailCategory.Announcement, MailCategory.Lifecycle })
        {
          await Should.ThrowAsync<InvalidOperationException>(() =>
            liveEmailSender.SendAsync(new EmailMessage("a@example.com", "test", "text", mailCategory)));
          recordingTransport.LastEmailMessage.ShouldBeNull();
        }

        await liveEmailSender.SendAsync(new EmailMessage("a@example.com", "test", "text", MailCategory.Transactional));
        recordingTransport.LastEmailMessage.ShouldNotBeNull().Headers.ShouldBeEmpty();
      }
    }

    public static async Task Preferences_Should_StopPermanentFailuresAndRespectCategory()
    {
      IEmailSuppressionStore emailSuppressionStore = new InMemoryEmailSuppressionStore();
      InMemoryEmailOptOutStore inMemoryEmailOptOutStore = new();
      RecordingTransport recordingTransport = new();
      MailOptions mailOptions = new() { AllowedAddresses = { "A@example.com" }, PublicBaseUrlUri = new Uri("https://example.com") };
      LiveEmailSender liveEmailSender = new(recordingTransport, mailOptions, emailSuppressionStore,
        inMemoryEmailOptOutStore, new Endpoint(true), new FeedbackMailLimit());
      const string address = "a@example.com";
      await emailSuppressionStore.RecordBounceAsync(address, false);
      EmailMessage announcementEmailMessage = new(address, "test", "text", MailCategory.Announcement, "<p>text</p>");
      await liveEmailSender.SendAsync(announcementEmailMessage);
      EmailMessage sentEmailMessage = recordingTransport.LastEmailMessage.ShouldNotBeNull();
      sentEmailMessage.Headers["List-Unsubscribe"].ShouldBe("<https://example.com/Mail/Unsubscribe?token=test>");
      sentEmailMessage.Headers["List-Unsubscribe-Post"].ShouldBe("List-Unsubscribe=One-Click");
      sentEmailMessage.Body.ShouldContain("Unsubscribe");
      sentEmailMessage.HtmlBody.ShouldNotBeNull().ShouldContain("Unsubscribe");
      await inMemoryEmailOptOutStore.OptOutAsync(" A@EXAMPLE.COM ");
      (await liveEmailSender.SendAsync(announcementEmailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Suppressed);
      EmailMessage transactionalEmailMessage = new(address, "test", "text", MailCategory.Transactional);
      (await liveEmailSender.SendAsync(transactionalEmailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Accepted);
      await emailSuppressionStore.RecordBounceAsync(address, true);
      (await liveEmailSender.SendAsync(transactionalEmailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Suppressed);
      await emailSuppressionStore.RecordComplaintAsync(" b@example.com ");
      (await emailSuppressionStore.IsSuppressedAsync("B@example.com")).ShouldBeTrue();
    }

    public static async Task Fence_Should_InspectWithoutSpendingFeedbackQuota()
    {
      string directory = Directory.CreateTempSubdirectory().FullName;
      try
      {
        MailOptions mailOptions = new() { AllowedDomains = { "example.com" }, FenceDirectory = directory };
        RecordingTransport recordingTransport = new();
        LiveEmailSender liveEmailSender = new(recordingTransport, mailOptions, new InMemoryEmailSuppressionStore(),
          new InMemoryEmailOptOutStore(), new Endpoint(false), new FeedbackMailLimit());
        EmailMessage emailMessage = new("a@example.com.attacker.org", "test", "text", MailCategory.Transactional,
          "<p>HTML</p>", [new EmailAttachment("file.txt", "text/plain", new byte[] { 1, 2, 3 })]) { IsFeedback = true };
        (await liveEmailSender.SendAsync(emailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Fenced);
        recordingTransport.LastEmailMessage.ShouldBeNull();
        string content = await File.ReadAllTextAsync(Directory.GetFiles(directory, "*.eml").Single());
        content.ShouldContain("To: " + emailMessage.To);
        content.ShouldContain("<p>HTML</p>");
        content.ShouldContain("file.txt");
        content.ShouldContain("AQID");
        mailOptions.AllowedAddresses.Add(emailMessage.To);
        (await liveEmailSender.SendAsync(emailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Accepted);
        (await liveEmailSender.SendAsync(emailMessage)).EmailSendStatus.ShouldBe(EmailSendStatus.Suppressed);
      }
      finally
      {
        Directory.Delete(directory, true);
      }
    }

    public static Task Startup_Should_RequireInspectionOrDurability()
    {
      MailOptions mailOptions = new();
      Should.Throw<InvalidOperationException>(() => LiveEmailSender.Validate(mailOptions, true, false));
      LiveEmailSender.Validate(mailOptions, false, false);
      mailOptions.Delivery = "Unrestricted";
      Should.Throw<InvalidOperationException>(() => LiveEmailSender.Validate(mailOptions, true, false));
      LiveEmailSender.Validate(mailOptions, true, true);
      return Task.CompletedTask;
    }

    public static Task MissingDurableKeyRing_Should_RefuseAnnouncementAndLifecycle()
    {
      InvalidOperationException announcementInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      announcementInvalidOperationException.Message.ShouldContain("unsubscribe");
      InvalidOperationException lifecycleInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      lifecycleInvalidOperationException.Message.ShouldContain("unsubscribe");
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Transactional,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }

    public static Task MissingHttpsPublicOrigin_Should_RefuseAnnouncementAndLifecycle()
    {
      InvalidOperationException announcementInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      announcementInvalidOperationException.Message.ShouldContain("unsubscribe");
      InvalidOperationException lifecycleInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      lifecycleInvalidOperationException.Message.ShouldContain("unsubscribe");
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Transactional,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }

    public static Task VerifiedProviderOrWorkingEndpoint_Should_AllowAnnouncement()
    {
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: false,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: true));
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: true,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }
  }
}
