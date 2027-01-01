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
    string address = $"{Guid.NewGuid():N}@example.com";
    Uri linkUri = unsubscribeEndpoint.CreateUri(new Uri("https://example.com"), address);
    HttpClient httpClient = webTestServerApplication.HttpClient;
    using HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync(linkUri.PathAndQuery);
    (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBeFalse();
    for (int attempt = 0; attempt < 2; attempt++)
    {
      using FormUrlEncodedContent formUrlEncodedContent = new(new Dictionary<string, string> { ["List-Unsubscribe"] = "One-Click" });
      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(linkUri.PathAndQuery, formUrlEncodedContent);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldBeEmpty();
      (await emailOptOutStore.IsOptedOutAsync(address)).ShouldBeTrue();
    }
  }
}
