#region Purpose
// Emits .proto files from the code-first gRPC contracts so non-.NET clients can generate their own stubs.
#endregion

#region Design
// The code-first contract interfaces are the source of truth; the protos/ output is derived artifact only —
// never hand-edit it or treat it as input.
// Registration is opt-in: add AddHostedService<ProtobufGenerationHostedService>() in grpc-server
// program.cs when wanted, because schema export is a dev-time task, not a runtime concern.
// Each contract needs an explicit GetSchema<T> call until reflection-based discovery replaces the manual list.
// The class is internal. Only that registration site names it.
#endregion

#region Open Questions
// Q1 (2026-12-03, implementer): StartAsync: automate the generation of these using Reflection
#endregion

namespace TimeWarp.Architecture.HostedServices;

internal sealed class ProtobufGenerationHostedService : IHostedService
{
  private readonly ILogger Logger;

  public ProtobufGenerationHostedService(ILogger<ProtobufGenerationHostedService> logger)
  {
    Logger = logger;
  }

  public async Task StartAsync(CancellationToken cancellationToken)
  {
    Logger.LogInformation($"{nameof(ProtobufGenerationHostedService)} has started.");

    var schemaGenerator = new ProtoBuf.Grpc.Reflection.SchemaGenerator
    {
      ProtoSyntax = ProtoBuf.Meta.ProtoSyntax.Proto3
    };

    string schema = schemaGenerator.GetSchema<ISuperheroService>();
    Directory.CreateDirectory("protos");
    File.WriteAllText("protos/superherocservice.proto", schema);

    await Task.CompletedTask;
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    Logger.LogInformation($"{nameof(ProtobufGenerationHostedService)} has stopped.");
    return Task.CompletedTask;
  }
}
