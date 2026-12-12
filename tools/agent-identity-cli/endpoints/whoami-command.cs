#region Purpose
// Call GET /api/identity/agent/me with the stored bearer token.
#endregion
#region Design
// Proves end-to-end that the issued bearer is accepted by the identity:read policy.
// On non-2xx prints status + raw problem details body.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("whoami", Description = "Call GET /api/identity/agent/me with the stored bearer")]
internal sealed class WhoamiCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path to the PKCS#8 PEM (used to locate the store sidecar)")]
  public string? KeyFile { get; set; }

  internal sealed class Handler : IRequestHandler<WhoamiCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly PathDefaults PathDefaults;
    private readonly AgentHttpClient AgentHttpClient;
    private readonly LocalKeyStore LocalKeyStore;
    private readonly AgentKeyCustody AgentKeyCustody;

    public Handler(ITerminal terminal, PathDefaults pathDefaults, AgentHttpClient agentHttpClient, LocalKeyStore localKeyStore, AgentKeyCustody agentKeyCustody)
    {
      Terminal = terminal;
      PathDefaults = pathDefaults;
      AgentHttpClient = agentHttpClient;
      LocalKeyStore = localKeyStore;
      AgentKeyCustody = agentKeyCustody;
    }

    public async ValueTask<Unit> Handle(WhoamiCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;

      try
      {
        using AgentKeyPair agentKeyPair = AgentKeyCustody.Load(command.KeyFile, Terminal.ReadLine, out AgentKeyLocation agentKeyLocation);
        string keyFile = agentKeyLocation.StoreKeyFilePath;
        AgentStoreRecord? agentStoreRecord = LocalKeyStore.TryLoad(keyFile);
        if (agentStoreRecord is null || string.IsNullOrWhiteSpace(agentStoreRecord.AccessToken))
        {
          Terminal.WriteErrorLine($"No access token in store {PathDefaults.ResolveStorePath(keyFile)}. Run `token` first.".Red());
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        Terminal.WriteLine($"GET {server}{AgentHttpClient.MePath} (Bearer + DPoP)");
        HttpResult<WhoAmIResponse> httpResult = await AgentHttpClient.GetMeAsync(server, agentStoreRecord.AccessToken, agentKeyPair, ct).ConfigureAwait(false);
        if (!httpResult.Success || httpResult.Value is null)
        {
          Terminal.WriteErrorLine($"HTTP {httpResult.StatusCode}".Red());
          Terminal.WriteErrorLine(httpResult.RawBody);
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        WhoAmIResponse meWhoAmIResponse = httpResult.Value;
        Terminal.WriteLine("Authenticated agent identity:".Green());
        Terminal.WriteLine($"PrincipalId : {meWhoAmIResponse.PrincipalId}");
        Terminal.WriteLine($"Kind        : {meWhoAmIResponse.PrincipalKind}");
        Terminal.WriteLine($"TrustTier   : {meWhoAmIResponse.TrustTier}");
        Terminal.WriteLine($"Scopes      : {string.Join(", ", meWhoAmIResponse.Scopes)}");
      }
      catch (Exception exception)
      {
        Terminal.WriteErrorLine(exception.Message.Red());
        Environment.ExitCode = 1;
      }

      return Unit.Value;
    }
  }
}
