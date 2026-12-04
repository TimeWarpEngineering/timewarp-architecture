#region Purpose
// Server implementation of the code-first IHelloService gRPC contract — the sample showing how Grpc.Server fulfills contracts defined in Grpc.Contracts.
#endregion

#region Design
// Internal. No other assembly names the class. Clients bind IHelloService, not this implementation.
#endregion

namespace TimeWarp.Architecture.Features.Hellos;

internal sealed class HelloService : IHelloService
{
  public Task<HelloResponse> SayHelloAsync(Hellos.HelloRequest helloRequest, ServerCallContext serverCallContext) =>
    Task.FromResult(new HelloResponse { Message = $"Hello {helloRequest.Name}" });
}

