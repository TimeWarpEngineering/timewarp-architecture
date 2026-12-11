#region Purpose
// The SSRF-safe outbound handler refuses redirects and blocked addresses, and Host origin skips that transport.
#endregion

#region Design
// ConnectAsync is invoked with literal IPs so DNS is not required. The blocked exception must be the
// fixed sentence and must not contain the address. CreateClientOptions is the factory seam tests can
// inspect without dialing a provider.
#endregion

namespace ChatTargetOutbound_;

internal class ChatTargetOutbound_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetOutbound_Given_>();

  public static Task Handler_Disables_Redirects()
  {
    SocketsHttpHandler socketsHttpHandler = ChatTargetOutbound.CreateHandler();
    socketsHttpHandler.AllowAutoRedirect.ShouldBeFalse();
    socketsHttpHandler.ConnectCallback.ShouldNotBeNull();
    return Task.CompletedTask;
  }

  [Input("127.0.0.1")]
  [Input("10.1.2.3")]
  [Input("172.16.0.9")]
  [Input("192.168.0.2")]
  [Input("169.254.169.254")]
  [Input("100.64.1.1")]
  [Input("0.0.0.0")]
  [Input("::1")]
  [Input("::ffff:127.0.0.1")]
  [Input("::ffff:169.254.169.254")]
  public static async Task Connect_Refuses_Blocked_Addresses_Without_Echoing_Them(string address)
  {
    ChatTargetOutboundBlockedException chatTargetOutboundBlockedException =
      await Should.ThrowAsync<ChatTargetOutboundBlockedException>(
        async () => _ = await ChatTargetOutbound.ConnectAsync(new DnsEndPoint(address, 443), CancellationToken.None));

    chatTargetOutboundBlockedException.Message.ShouldBe(ChatTargetOutboundAddress.BlockedMessage);
    chatTargetOutboundBlockedException.Message.ShouldNotContain(address);
    chatTargetOutboundBlockedException.ToString().ShouldNotContain(address);
  }

  public static async Task Host_Origin_Does_Not_Install_The_Ssrf_Transport()
  {
    await using ServiceProvider serviceProvider = OutboundServices();
    IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

    OpenAI.OpenAIClientOptions hostOpenAIClientOptions = OpenAiChatClientFactory.CreateClientOptions(
      "http://127.0.0.1:11434/v1",
      ChatTargetOrigin.Host,
      httpClientFactory);

    hostOpenAIClientOptions.Transport.ShouldBeNull();
  }

  [Input(ChatTargetOrigin.Site)]
  [Input(ChatTargetOrigin.User)]
  public static async Task Ui_Origin_Installs_The_Ssrf_Transport(ChatTargetOrigin chatTargetOrigin)
  {
    await using ServiceProvider serviceProvider = OutboundServices();
    IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

    OpenAI.OpenAIClientOptions openAIClientOptions = OpenAiChatClientFactory.CreateClientOptions(
      "https://api.x.ai/v1",
      chatTargetOrigin,
      httpClientFactory);

    openAIClientOptions.Transport.ShouldBeOfType<System.ClientModel.Primitives.HttpClientPipelineTransport>();
  }

  private static ServiceProvider OutboundServices()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetOutbound.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(static () => ChatTargetOutbound.CreateHandler());
    return serviceCollection.BuildServiceProvider();
  }
}
