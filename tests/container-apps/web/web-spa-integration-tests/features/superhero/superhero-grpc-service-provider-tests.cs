#region Purpose
// Host-free coverage of SuperheroGrpcServiceProvider's channel construction: path rebasing onto the
// named client's BaseAddress, the HTTP/2-exact request version, and the fail-loud unregistered client.
#endregion

#region Design
// A capturing primary handler stands in for the network and records the request the factory
// pipeline receives, then fails the call (the gRPC client surfaces that as RpcException). The two
// BaseAddress shapes are the two hosts' registrations: WASM uses the ingress origin plus
// IngressPaths.GrpcPathPrefix; Web.Server uses https+http://grpc-server for service discovery. The
// server shape asserts the captured URI still has the https+http scheme — that is what proves the
// rebasing handler sits OUTSIDE the factory pipeline, where discovery would resolve it — and that
// GrpcWebHandler left HTTP/2 exact (it relaxes the policy only for an https request URI).
#endregion

namespace SuperheroGrpcServiceProvider_;

internal class Channel_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Channel_>();

  public static async Task Wasm_Shape_Keeps_The_Ingress_Grpc_Prefix()
  {
    CapturingHandler capturingHandler = new();
    await using ServiceProvider serviceProvider = BuildServices(new Uri($"https://host{IngressPaths.GrpcPathPrefix}/"), capturingHandler);
    using SuperheroGrpcServiceProvider superheroGrpcServiceProvider = CreateProvider(serviceProvider);

    await CallAsync(superheroGrpcServiceProvider);

    capturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    Uri requestUri = capturingHandler.LastHttpRequestMessage!.RequestUri!;
    requestUri.Scheme.ShouldBe(Uri.UriSchemeHttps);
    requestUri.Authority.ShouldBe("host");
    requestUri.AbsolutePath.ShouldStartWith($"{IngressPaths.GrpcPathPrefix}/");
    requestUri.AbsolutePath.ShouldEndWith("/GetSuperhero");
  }

  public static async Task Server_Shape_Is_Rebased_Before_Discovery_With_Http2_Exact()
  {
    CapturingHandler capturingHandler = new();
    await using ServiceProvider serviceProvider = BuildServices(new Uri($"https+http://{ServiceNames.GrpcServiceName}/"), capturingHandler);
    using SuperheroGrpcServiceProvider superheroGrpcServiceProvider = CreateProvider(serviceProvider);

    await CallAsync(superheroGrpcServiceProvider);

    capturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    HttpRequestMessage httpRequestMessage = capturingHandler.LastHttpRequestMessage!;
    httpRequestMessage.RequestUri!.Scheme.ShouldBe("https+http");
    httpRequestMessage.RequestUri.Host.ShouldBe(ServiceNames.GrpcServiceName);
    httpRequestMessage.RequestUri.AbsolutePath.ShouldEndWith("/GetSuperhero");
    httpRequestMessage.Version.ShouldBe(HttpVersion.Version20);
    httpRequestMessage.VersionPolicy.ShouldBe(HttpVersionPolicy.RequestVersionExact);
  }

  public static async Task Unregistered_Client_Fails_Loudly()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient();
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    using SuperheroGrpcServiceProvider superheroGrpcServiceProvider = CreateProvider(serviceProvider);

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(superheroGrpcServiceProvider.GetGrpcService);
    invalidOperationException.Message.ShouldContain(ServiceNames.GrpcServiceName);
  }

  private static ServiceProvider BuildServices(Uri baseAddressUri, CapturingHandler capturingHandler)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ServiceNames.GrpcServiceName, httpClient => httpClient.BaseAddress = baseAddressUri)
      .ConfigurePrimaryHttpMessageHandler(() => capturingHandler);
    return serviceCollection.BuildServiceProvider();
  }

  private static SuperheroGrpcServiceProvider CreateProvider(ServiceProvider serviceProvider) =>
    new(serviceProvider.GetRequiredService<IHttpClientFactory>(), serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>());

  private static async Task CallAsync(SuperheroGrpcServiceProvider superheroGrpcServiceProvider)
  {
    ISuperheroService superheroService = superheroGrpcServiceProvider.GetGrpcService();
    await Should.ThrowAsync<RpcException>(() => superheroService.GetSuperheroAsync(new SuperheroRequest { NumberOfHeros = 1 }));
  }

  private sealed class CapturingHandler : HttpMessageHandler
  {
    public HttpRequestMessage? LastHttpRequestMessage { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      LastHttpRequestMessage = request;
      throw new HttpRequestException("Captured; no network in this test.");
    }
  }
}
