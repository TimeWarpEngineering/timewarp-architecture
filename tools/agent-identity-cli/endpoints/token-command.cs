#region Purpose
// Get a short-lived bearer token: AgentIdentityClient runs options → sign Token.v1 → complete.
#endregion
#region Design
// The ceremony is AgentIdentityClient in TimeWarp.Identity. The key id sent is the one the key
// itself derives (AgentKeyPair.KeyId), which equals the id the server returned at registration, so
// the command needs no stored registration. Default scope identity:read matches the
// GetAgentIdentity policy.
// Output for agents: --raw prints only the access token, --json prints the whole token response as
// one line. The bearer is also written to the sidecar store (for whoami) unless the key came from
// stdin or --no-store was passed; storing the token is otherwise the agent's job.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("token", Description = "Prove possession of a registered key and obtain a bearer token")]
internal sealed class TokenCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path to the PEM private key, or - to read it from stdin")]
  public string? KeyFile { get; set; }

  [Option("scopes", null, Description = "Comma-separated scopes (default: identity:read)")]
  public string? Scopes { get; set; }

  [Option("json", null, Description = "Print the token response as one JSON object")]
  public bool Json { get; set; }

  [Option("raw", null, Description = "Print only the access token")]
  public bool Raw { get; set; }

  [Option("no-store", null, Description = "Do not write the token to the sidecar store")]
  public bool NoStore { get; set; }

  internal sealed class Handler : IRequestHandler<TokenCommand, Unit>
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

    public async ValueTask<Unit> Handle(TokenCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;
      List<string> scopes = ParseScopes(command.Scopes);
      bool textOutput = !command.Json && !command.Raw;

      try
      {
        using AgentKeyPair agentKeyPair = AgentKeyCustody.Load(command.KeyFile, Terminal.ReadLine, out AgentKeyLocation agentKeyLocation);
        string keyFile = agentKeyLocation.StoreKeyFilePath;
        using HttpClient httpClient = AgentHttpClient.CreateHttpClient(server);
        var agentIdentityClient = new AgentIdentityClient(httpClient);

        if (textOutput)
        {
          Terminal.WriteLine($"POST {server}/{AgentIdentityClient.TokenOptionsRoute}, then /{AgentIdentityClient.TokenRoute} (Token.v1 signature)");
        }

        AgentAccessToken agentAccessToken =
          await agentIdentityClient.IssueTokenAsync(agentKeyPair, scopes, cancellationToken: ct).ConfigureAwait(false);

        if (CliOutput.UsesStore(keyFile, command.NoStore) && agentKeyLocation.UsesStore)
        {
          SaveToStore(keyFile, agentKeyPair.KeyId, agentAccessToken);
        }

        if (command.Raw)
        {
          Terminal.WriteLine(agentAccessToken.AccessToken);
          return Unit.Value;
        }

        if (command.Json)
        {
          Terminal.WriteLine
          (
            CliJson.Serialize
            (
              new TokenJson
              {
                AccessToken = agentAccessToken.AccessToken,
                TokenType = agentAccessToken.TokenType,
                ExpiresInSeconds = agentAccessToken.ExpiresInSeconds,
                Scopes = agentAccessToken.Scopes,
                PrincipalId = agentAccessToken.PrincipalId
              },
              CliJsonContext.Default.TokenJson
            )
          );
          return Unit.Value;
        }

        Terminal.WriteLine("Token issued.".Green());
        Terminal.WriteLine($"Token type : {agentAccessToken.TokenType}");
        Terminal.WriteLine($"Expires in : {agentAccessToken.ExpiresInSeconds}s");
        Terminal.WriteLine($"Scopes     : {string.Join(", ", agentAccessToken.Scopes)}");
        Terminal.WriteLine($"Principal  : {agentAccessToken.PrincipalId}");
        Terminal.WriteLine($"Access     : {agentAccessToken.AccessToken}");
      }
      catch (Exception exception)
      {
        CliOutput.WriteFailure(Terminal, exception);
      }

      return Unit.Value;
    }

    private static void SaveToStore(string keyFile, string keyId, AgentAccessToken agentAccessToken)
    {
      LocalKeyStore.UpdateToken(
        keyFile,
        agentAccessToken.AccessToken,
        agentAccessToken.TokenType,
        agentAccessToken.ExpiresInSeconds,
        agentAccessToken.Scopes,
        agentAccessToken.PrincipalId);

      AgentStoreRecord? agentStoreRecord = LocalKeyStore.TryLoad(keyFile);
      if (agentStoreRecord is not null && string.IsNullOrWhiteSpace(agentStoreRecord.KeyId))
      {
        agentStoreRecord.KeyId = keyId;
        LocalKeyStore.Save(keyFile, agentStoreRecord);
      }
    }

    private static List<string> ParseScopes(string? scopesOption)
    {
      if (string.IsNullOrWhiteSpace(scopesOption))
      {
        return [AgentScopes.IdentityRead];
      }

      return scopesOption
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(s => s.Length > 0)
        .ToList();
    }
  }
}
