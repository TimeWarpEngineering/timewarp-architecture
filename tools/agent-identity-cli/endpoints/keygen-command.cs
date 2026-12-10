#region Purpose
// Generate an ECDSA P-256 agent keypair, write PKCS#8 PEM, print SPKI base64url + KeyId.
#endregion
#region Design
// A convenience for agents that have no key yet. The key is written to the path the caller names
// and is the caller's from then on; an agent that already keeps a P-256 key skips this command.
// AgentKeyPair (TimeWarp.Identity) generates the key and derives KeyId, so the printed id matches
// what the server computes at registration. Never prints private key material.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("keygen", Description = "Generate a P-256 agent keypair and write PKCS#8 PEM")]
internal sealed class KeygenCommand : ICommand<Unit>
{
  [Option("key-file", "k", Description = "Path for the PKCS#8 PEM private key")]
  public string? KeyFile { get; set; }

  [Option("force", "f", Description = "Overwrite an existing key file")]
  public bool Force { get; set; }

  internal sealed class Handler : IRequestHandler<KeygenCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly PathDefaults PathDefaults;

    public Handler(ITerminal terminal, PathDefaults pathDefaults)
    {
      Terminal = terminal;
      PathDefaults = pathDefaults;
    }

    public ValueTask<Unit> Handle(KeygenCommand command, CancellationToken ct)
    {
      string keyFile = string.IsNullOrWhiteSpace(command.KeyFile) ? PathDefaults.DefaultKeyFilePath : command.KeyFile;

      try
      {
        using var agentKeyPair = AgentKeyPair.Generate();
        AgentKeyFile.Write(keyFile, agentKeyPair.ExportPkcs8Pem(), command.Force);

        Terminal.WriteLine("Generated ECDSA P-256 agent key.".Green());
        Terminal.WriteLine($"Key file : {Path.GetFullPath(keyFile)}");
        Terminal.WriteLine($"SPKI     : {agentKeyPair.PublicKey}");
        Terminal.WriteLine($"KeyId    : {agentKeyPair.KeyId}");
        Terminal.WriteLine($"Store    : {PathDefaults.ResolveStorePath(keyFile)} (created on register/token)");
      }
      catch (Exception exception)
      {
        CliOutput.WriteFailure(Terminal, exception);
      }

      return ValueTask.FromResult(Unit.Value);
    }
  }
}
