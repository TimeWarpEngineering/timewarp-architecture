#region Purpose
// Hosts the gRPC service with gRPC-Web enabled so browser (Blazor WASM) clients can call it directly.
#endregion

#region Design
// Code-first gRPC (AddCodeFirstGrpc, protobuf-net.Grpc) so contracts live in a shared assembly.
// Proto-first is the other path: AddGrpc, AddGrpcReflection, MapGrpcService, and
// MapGrpcReflectionService, plus AddHostedService<ProtobufGenerationHostedService>() when schema
// export is wanted.
// UseGrpcWeb(DefaultEnabled) plus CorsPolicy.Any with the Grpc-* headers exposed are required for browser
// callers — tighten the CORS policy per deployment.
// Code-first reflection service is mapped so grpcurl and similar tooling can discover the contract.
// macOS needs extra Kestrel and gRPC client configuration:
// https://go.microsoft.com/fwlink/?linkid=2099682
// The entry point is internal. No other assembly names this Program.
#endregion

namespace TimeWarp.Architecture.Grpc.Server;

internal sealed partial class Program
{
  private static void Main(string[] args)
  {
    WebApplicationBuilder? webApplicationBuilder = WebApplication.CreateBuilder(args);

    webApplicationBuilder.AddServiceDefaults();

    ConfigureServices(webApplicationBuilder.Services);

    WebApplication webApplication = webApplicationBuilder.Build();

    webApplication.MapDefaultEndpoints();
    ConfigurePipeline(webApplication);

    webApplication.Run();

    static void ConfigureServices(IServiceCollection serviceCollection)
    {
#if (tenancy)
      serviceCollection.AddTenancy();
#endif
      serviceCollection.AddCodeFirstGrpc();
      serviceCollection.AddCodeFirstGrpcReflection();

      CorsPolicy.AnyCorsPolicy.Apply
      (
        serviceCollection,
        "Grpc-Status",
        "Grpc-Message",
        "Grpc-Encoding",
        "Grpc-Accept-Encoding"
      );

    }

    static void ConfigurePipeline(WebApplication webApplication)
    {
      webApplication.UseRouting();
      webApplication.UseGrpcWeb(new GrpcWebOptions() { DefaultEnabled = true });
      webApplication.UseCors(CorsPolicy.AnyCorsPolicy.Name);
#if (tenancy)
      webApplication.UseTenantEndpoints();
#endif

      webApplication.MapGrpcService<SuperheroService>().RequireCors(CorsPolicy.AnyCorsPolicy.Name);
      webApplication.MapCodeFirstGrpcReflectionService();
      webApplication.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");
    }
  }
}
