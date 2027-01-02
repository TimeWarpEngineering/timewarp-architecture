#region Purpose
// Exercise real inbox correlation, local replay and storage isolation without a provider.
#endregion

namespace MailExplorer_;

internal class MailExplorer_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MailExplorer_Given_>();

  public static async Task Production_And_Anonymous_Requests_Should_Have_No_Capture()
  {
    ServiceCollection serviceCollection = new();
    MailCapture.Register(serviceCollection, Environments.Production);
    serviceCollection.ShouldBeEmpty();
    MailCapture.Register(serviceCollection, Environments.Development);
    serviceCollection.ShouldNotBeEmpty();
    DefaultHttpContext defaultHttpContext = new();
    (await MailCapture.OwnerAsync(defaultHttpContext)).ShouldBeNull();
    defaultHttpContext.Request.Headers["X-Organization-Id"] = "another";
    (await MailCapture.OwnerAsync(defaultHttpContext)).ShouldBeNull();
  }

  public static async Task Capture_Should_Keep_Headers_And_Only_Attachment_Metadata()
  {
    MailSession mailSession = new();
    EmailMessage emailMessage = new("guest@example.org", "Demo", "Plain text", MailCategory.Transactional,
      "<img src='https://invalid.example'>", [new EmailAttachment("../file", "text/plain", [1, 2])],
      "reply@example.org", "<one@example.org>", "<previous@example.org>", ["<previous@example.org>"]);
    await mailSession.CaptureAsync(emailMessage, "no-reply@localhost", new(EmailSendStatus.Accepted, emailMessage.MessageId));
    MailExplorer.Message message = (await mailSession.ExecuteAsync(new("read"))).Messages.Single();
    message.Attachments.Single().ShouldContain("2 bytes");
    message.Html.ShouldNotBeNull().ShouldNotContain("<img");
    MailSession.Preview("<b>Hi</b><script>alert(1)</script>").ShouldBe("<b>Hi</b>&lt;script&gt;alert(1)&lt;/script&gt;");
    message.ReplyTo.ShouldBe(emailMessage.ReplyTo);
    message.SimulationAddress.ShouldStartWith("reply+");
    message.InReplyTo.ShouldBe(emailMessage.InReplyTo);
    message.Outcome.ShouldBe("Accepted");
    MailSession otherMailSession = new();
    (await otherMailSession.ExecuteAsync(new("read"))).Messages.ShouldBeEmpty();
  }

  public static async Task Reply_Should_Require_Confirmation_And_Replay_Once()
  {
    MailSession mailSession = new();
    MailExplorer.Message parentMessage = (await mailSession.ExecuteAsync(new("compose", Address: "demo@example.org",
      Subject: "Demo", Text: "Hello"))).Messages.Single();
    MailExplorer.Request request = new("reply", parentMessage.Key, parentMessage.To, Text: "Reply");
    MailExplorer.Message replyMessage = (await mailSession.ExecuteAsync(request)).Messages[^1];
    replyMessage.InReplyTo.ShouldBe(parentMessage.MessageId);
    replyMessage.To.ShouldBe(parentMessage.SimulationAddress);
    replyMessage.Outcome.ShouldStartWith("BrowserConfirmation");
    MailExplorer.View view = await mailSession.ExecuteAsync(new("replay", replyMessage.Key));
    view.Messages.Length.ShouldBe(2);
    view.Notice.ShouldStartWith("Duplicate");
    (await mailSession.ExecuteAsync(request with { InvalidToken = true })).Messages[^1].Outcome.ShouldStartWith("Rejected");
    MailSession otherMailSession = new();
    (await otherMailSession.ExecuteAsync(request)).Messages.ShouldBeEmpty();
  }
}
