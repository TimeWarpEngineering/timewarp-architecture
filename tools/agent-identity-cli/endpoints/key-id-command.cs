#region Purpose
// Print the key id (base64url SHA-256 of the SPKI public key) for an agent key, without a server.
#endregion
#region Design
// The key id is derived locally by AgentKeyPair, the same value the server returns at registration
// and expects at token issuance, so an agent can learn it before or without registering. Default
// output is the bare key id on one line for shell capture; --json adds the base64url SPKI public key.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("key-id", Description = "Print the key id (base64url SHA-256 of the SPKI public key) for a key")]
internal sealed class KeyIdCommand : ICommand<Unit>
{
  [Option("key-file", "k", Description = "Path to the PEM private key, or - to read it from stdin")]
  public string? KeyFile { get; set; }

  [Option("json", null, Description = "Print {keyId, publicKey} as one JSON object")]
  public bool Json { get; set; }

  internal sealed class Handler : IRequestHandler<KeyIdCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly AgentKeyCustody AgentKeyCustody;

    public Handler(ITerminal terminal, AgentKeyCustody agentKeyCustody)
    {
      Terminal = terminal;
      AgentKeyCustody = agentKeyCustody;
    }

    public ValueTask<Unit> Handle(KeyIdCommand command, CancellationToken ct)
    {
      try
      {
        using AgentKeyPair agentKeyPair = AgentKeyCustody.Load(command.KeyFile, Terminal.ReadLine, out _);
        Terminal.WriteLine
        (
          command.Json
            ? CliJson.Serialize
            (
              new KeyIdJson { KeyId = agentKeyPair.KeyId, PublicKey = agentKeyPair.PublicKey },
              CliJsonContext.Default.KeyIdJson
            )
            : agentKeyPair.KeyId
        );
      }
      catch (Exception exception)
      {
        CliOutput.WriteFailure(Terminal, exception);
      }

      return ValueTask.FromResult(Unit.Value);
    }
  }
}
