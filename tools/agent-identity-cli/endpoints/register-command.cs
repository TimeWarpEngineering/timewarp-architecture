#region Purpose
// Register the agent's public key: AgentIdentityClient runs options → sign Register.v1 → complete.
#endregion
#region Design
// The ceremony (challenge, Register.v1 signature, wire JSON) is AgentIdentityClient in
// TimeWarp.Identity; this command adds key loading, output, and the sidecar store. --json prints
// {principalId, keyId} as one line for agents in other languages. The sidecar is skipped for a key
// read from stdin or with --no-store.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("register", Description = "Register the agent public key with the server")]
internal sealed class RegisterCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path to the PEM private key, or - to read it from stdin")]
  public string? KeyFile { get; set; }

  [Option("nickname", "n", Description = "Optional display name for the credential")]
  public string? Nickname { get; set; }

  [Option("json", null, Description = "Print {principalId, keyId} as one JSON object")]
  public bool Json { get; set; }

  [Option("no-store", null, Description = "Do not write the sidecar store next to the key file")]
  public bool NoStore { get; set; }

  internal sealed class Handler : IRequestHandler<RegisterCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly PathDefaults PathDefaults;
    private readonly AgentKeyCustody AgentKeyCustody;

    public Handler(ITerminal terminal, PathDefaults pathDefaults, AgentKeyCustody agentKeyCustody)
    {
      Terminal = terminal;
      PathDefaults = pathDefaults;
      AgentKeyCustody = agentKeyCustody;
    }

    public async ValueTask<Unit> Handle(RegisterCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;

      try
      {
        using AgentKeyPair agentKeyPair = AgentKeyCustody.Load(command.KeyFile, Terminal.ReadLine, out AgentKeyLocation agentKeyLocation);
        bool usesStore = CliOutput.UsesStore(agentKeyLocation.StoreKeyFilePath, command.NoStore) && agentKeyLocation.UsesStore;
        string keyFile = agentKeyLocation.StoreKeyFilePath;
        using HttpClient httpClient = AgentHttpClient.CreateHttpClient(server);
        var agentIdentityClient = new AgentIdentityClient(httpClient);

        if (!command.Json)
        {
          Terminal.WriteLine($"POST {server}/{AgentIdentityClient.RegisterOptionsRoute}, then /{AgentIdentityClient.RegisterRoute} (Register.v1 signature)");
        }

        AgentKeyRegistration agentKeyRegistration =
          await agentIdentityClient.RegisterAsync(agentKeyPair, command.Nickname, ct).ConfigureAwait(false);

        if (usesStore)
        {
          LocalKeyStore.UpdateRegistration(keyFile, agentKeyRegistration.PrincipalId, agentKeyRegistration.KeyId);
        }

        if (command.Json)
        {
          Terminal.WriteLine
          (
            CliJson.Serialize
            (
              new RegistrationJson
              {
                PrincipalId = agentKeyRegistration.PrincipalId,
                KeyId = agentKeyRegistration.KeyId
              },
              CliJsonContext.Default.RegistrationJson
            )
          );
          return Unit.Value;
        }

        Terminal.WriteLine("Registration succeeded.".Green());
        Terminal.WriteLine($"PrincipalId : {agentKeyRegistration.PrincipalId}");
        Terminal.WriteLine($"KeyId       : {agentKeyRegistration.KeyId}");
        if (usesStore)
        {
          Terminal.WriteLine($"Store       : {PathDefaults.ResolveStorePath(keyFile)}");
        }
      }
      catch (Exception exception)
      {
        CliOutput.WriteFailure(Terminal, exception);
      }

      return Unit.Value;
    }
  }
}
