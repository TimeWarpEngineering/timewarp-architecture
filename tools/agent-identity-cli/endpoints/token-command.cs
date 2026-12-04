#region Purpose
// Walk the agent token issuance ceremony: options → sign Token.v1 → complete.
#endregion
#region Design
// Domain-separated from registration (AgentKeyCeremonyType.TokenIssuance / Token.v1 prefix).
// Default scope identity:read matches the GetAgentIdentity policy. Bearer is stored in the sidecar.
// The token handler writes KeyId when the store was empty before the call.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("token", Description = "Prove possession of a registered key and obtain a bearer token")]
internal sealed class TokenCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path to the PKCS#8 PEM private key")]
  public string? KeyFile { get; set; }

  [Option("scopes", null, Description = "Comma-separated scopes (default: identity:read)")]
  public string? Scopes { get; set; }

  internal sealed class Handler : IRequestHandler<TokenCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly PathDefaults PathDefaults;
    private readonly AgentHttpClient AgentHttpClient;
    private readonly LocalKeyStore LocalKeyStore;

    public Handler(ITerminal terminal, PathDefaults pathDefaults, AgentHttpClient agentHttpClient, LocalKeyStore localKeyStore)
    {
      Terminal = terminal;
      PathDefaults = pathDefaults;
      AgentHttpClient = agentHttpClient;
      LocalKeyStore = localKeyStore;
    }

    public async ValueTask<Unit> Handle(TokenCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;
      string keyFile = string.IsNullOrWhiteSpace(command.KeyFile) ? PathDefaults.DefaultKeyFilePath : command.KeyFile;
      List<string> scopes = ParseScopes(command.Scopes);

      try
      {
        AgentStoreRecord? agentStoreRecord = LocalKeyStore.TryLoad(keyFile);
        using LoadedKey loadedKey = AgentSigning.LoadKey(keyFile);
        string keyId = string.IsNullOrWhiteSpace(agentStoreRecord?.KeyId)
          ? AgentSigning.ToBase64Url(loadedKey.KeyId)
          : agentStoreRecord.KeyId;
        if (string.IsNullOrWhiteSpace(agentStoreRecord?.KeyId))
        {
          Terminal.WriteLine($"No KeyId in store; using local KeyId {keyId}");
        }

        Terminal.WriteLine($"POST {server}{AgentHttpClient.TokenOptionsPath}");
        HttpResult<ChallengeResponse> optionsHttpResult = await AgentHttpClient.PostTokenOptionsAsync(server, ct).ConfigureAwait(false);
        if (!optionsHttpResult.Success || optionsHttpResult.Value is null)
        {
          WriteHttpError(optionsHttpResult.StatusCode, optionsHttpResult.RawBody);
          return Unit.Value;
        }

        byte[] challengeBytes = AgentSigning.FromBase64Url(optionsHttpResult.Value.Challenge);
        byte[] signature = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.TokenIssuance, challengeBytes);

        var tokenRequest = new TokenRequest
        {
          KeyId = keyId,
          Challenge = optionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(signature),
          Scopes = scopes
        };

        Terminal.WriteLine($"POST {server}{AgentHttpClient.TokenPath} (Token.v1 signature)");
        HttpResult<TokenResponse> completeHttpResult = await AgentHttpClient.PostTokenAsync(server, tokenRequest, ct).ConfigureAwait(false);
        if (!completeHttpResult.Success || completeHttpResult.Value is null)
        {
          WriteHttpError(completeHttpResult.StatusCode, completeHttpResult.RawBody);
          return Unit.Value;
        }

        TokenResponse tokenResponse = completeHttpResult.Value;
        LocalKeyStore.UpdateToken(keyFile, tokenResponse.AccessToken, tokenResponse.TokenType, tokenResponse.ExpiresInSeconds, tokenResponse.Scopes, tokenResponse.PrincipalId);
        AgentStoreRecord? updatedAgentStoreRecord = LocalKeyStore.TryLoad(keyFile);
        if (updatedAgentStoreRecord is not null && string.IsNullOrWhiteSpace(updatedAgentStoreRecord.KeyId))
        {
          updatedAgentStoreRecord.KeyId = keyId;
          if (string.IsNullOrWhiteSpace(updatedAgentStoreRecord.PrincipalId))
          {
            updatedAgentStoreRecord.PrincipalId = tokenResponse.PrincipalId;
          }

          LocalKeyStore.Save(keyFile, updatedAgentStoreRecord);
        }

        Terminal.WriteLine("Token issued.".Green());
        Terminal.WriteLine($"Token type : {tokenResponse.TokenType}");
        Terminal.WriteLine($"Expires in : {tokenResponse.ExpiresInSeconds}s");
        Terminal.WriteLine($"Scopes     : {string.Join(", ", tokenResponse.Scopes)}");
        Terminal.WriteLine($"Principal  : {tokenResponse.PrincipalId}");
        Terminal.WriteLine($"Access     : {tokenResponse.AccessToken}");
      }
      catch (Exception exception)
      {
        Terminal.WriteErrorLine(exception.Message.Red());
        Environment.ExitCode = 1;
      }

      return Unit.Value;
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

    private void WriteHttpError(int status, string body)
    {
      Terminal.WriteErrorLine($"HTTP {status}".Red());
      Terminal.WriteErrorLine(body);
      Environment.ExitCode = 1;
    }
  }
}
