#region Purpose
// Verify an anonymous mailbox POST consumes a protected address without redirecting or requiring a session.
#endregion

namespace MailOneClick_;

internal class OneClick_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<OneClick_Given_>();

  public static async Task ProtectedLink_Should_IgnoreGetAndAcceptRepeatPost()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
    WebTestServerApplication webTestServerApplication = hostGraph.WebTestServerApplication!;
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IUnsubscribeEndpoint unsubscribeEndpoint = asyncServiceScope.ServiceProvider.GetRequiredService<IUnsubscribeEndpoint>();
    IEmailOptOutStore emailOptOutStore = asyncServiceScope.ServiceProvider.GetRequiredService<IEmailOptOutStore>();
    RecordingTransport recordingTransport = new();
    MailOptions mailOptions = new() { AllowedDomains = { "example.com" }, PublicBaseUrlUri = new Uri("https://example.com") };
    LiveEmailSender liveEmailSender = new(recordingTransport, mailOptions, new InMemoryEmailSuppressionStore(),
      emailOptOutStore, new TestEndpoint(unsubscribeEndpoint), new FeedbackMailLimit());
    string address = $"{Guid.NewGuid():N}@example.com";
    await liveEmailSender.SendAsync(new EmailMessage(address, "News", "Hello", MailCategory.Announcement));
    EmailMessage sentEmailMessage = recordingTransport.LastEmailMessage.ShouldNotBeNull();
    Uri linkUri = new(sentEmailMessage.Headers["List-Unsubscribe"].Trim('<', '>'));
    HttpClient httpClient = webTestServerApplication.HttpClient;
    using HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync(linkUri.PathAndQuery);
    (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBeFalse();
    using StringContent stringContent = new(sentEmailMessage.Headers["List-Unsubscribe-Post"],
      System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");
    using HttpResponseMessage headerHttpResponseMessage = await httpClient.PostAsync(linkUri.PathAndQuery, stringContent);
    headerHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await headerHttpResponseMessage.Content.ReadAsStringAsync()).ShouldBeEmpty();
    (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBeTrue();
    for (int attempt = 0; attempt < 2; attempt++)
    {
      using MultipartFormDataContent multipartFormDataContent = new();
      multipartFormDataContent.Add(new StringContent("One-Click"), "List-Unsubscribe");
      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(linkUri.PathAndQuery, multipartFormDataContent);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldBeEmpty();
      (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBeTrue();
    }
  }

  public static async Task Human_Confirmation_Should_Show_The_Result()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync();
    WebTestServerApplication webTestServerApplication = hostGraph.WebTestServerApplication!;
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IUnsubscribeEndpoint unsubscribeEndpoint = asyncServiceScope.ServiceProvider.GetRequiredService<IUnsubscribeEndpoint>();
    IEmailOptOutStore emailOptOutStore = asyncServiceScope.ServiceProvider.GetRequiredService<IEmailOptOutStore>();
    string address = $"{Guid.NewGuid():N}@example.com";
    Uri linkUri = unsubscribeEndpoint.CreateUri(new Uri("https://example.com"), address);
    foreach (bool valid in new[] { false, true })
    {
      using FormUrlEncodedContent formUrlEncodedContent = new(new Dictionary<string, string> { ["confirm"] = "unsubscribe" });
      using HttpResponseMessage httpResponseMessage = await webTestServerApplication.HttpClient.PostAsync(
        valid ? linkUri.PathAndQuery : linkUri.AbsolutePath + "?token=damaged", formUrlEncodedContent);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.RequestMessage!.RequestUri!.PathAndQuery.ShouldBe(linkUri.AbsolutePath + (valid ? "?result=success" : "?result=invalid"));
      (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(valid ? "You are unsubscribed" : "This link is not valid");
      (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBe(valid);
    }
  }

  private sealed class TestEndpoint(IUnsubscribeEndpoint unsubscribeEndpoint) : IUnsubscribeEndpoint
  {
    public bool HasDurableKeyRing => true;
    public Uri CreateUri(Uri publicBaseUrlUri, string address) => unsubscribeEndpoint.CreateUri(publicBaseUrlUri, address);
  }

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
}
