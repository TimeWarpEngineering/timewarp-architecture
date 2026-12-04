#region Purpose
// Walk the agent key registration ceremony: options → sign Register.v1 → complete.
#endregion
#region Design
// Signs UTF8("TimeWarp.Identity.AgentKey.Register.v1:") ‖ challenge via AgentKeyProof.BuildSignedData
// + ECDsa DER. Persists principalId/keyId to the sidecar store next to the key file.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("register", Description = "Register the local agent public key with the server")]
internal sealed class RegisterCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path to the PKCS#8 PEM private key")]
  public string? KeyFile { get; set; }

  [Option("label", "l", Description = "Optional cosmetic label for the credential")]
  public string? Label { get; set; }

  internal sealed class Handler : IRequestHandler<RegisterCommand, Unit>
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

    public async ValueTask<Unit> Handle(RegisterCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;
      string keyFile = string.IsNullOrWhiteSpace(command.KeyFile) ? PathDefaults.DefaultKeyFilePath : command.KeyFile;

      try
      {
        using LoadedKey loadedKey = AgentSigning.LoadKey(keyFile);

        Terminal.WriteLine($"POST {server}{AgentHttpClient.RegisterOptionsPath}");
        HttpResult<ChallengeResponse> optionsHttpResult = await AgentHttpClient.PostRegisterOptionsAsync(server, ct).ConfigureAwait(false);
        if (!optionsHttpResult.Success || optionsHttpResult.Value is null)
        {
          WriteHttpError(optionsHttpResult.StatusCode, optionsHttpResult.RawBody);
          return Unit.Value;
        }

        byte[] challengeBytes = AgentSigning.FromBase64Url(optionsHttpResult.Value.Challenge);
        byte[] signature = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.Registration, challengeBytes);

        var registerRequest = new RegisterRequest
        {
          PublicKey = AgentSigning.ToBase64Url(loadedKey.SpkiPublicKey),
          Challenge = optionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(signature),
          Nickname = string.IsNullOrWhiteSpace(command.Label) ? null : command.Label
        };

        Terminal.WriteLine($"POST {server}{AgentHttpClient.RegisterPath} (Register.v1 signature)");
        HttpResult<RegisterResponse> completeHttpResult = await AgentHttpClient.PostRegisterAsync(server, registerRequest, ct).ConfigureAwait(false);
        if (!completeHttpResult.Success || completeHttpResult.Value is null)
        {
          WriteHttpError(completeHttpResult.StatusCode, completeHttpResult.RawBody);
          return Unit.Value;
        }

        LocalKeyStore.UpdateRegistration(keyFile, completeHttpResult.Value.PrincipalId, completeHttpResult.Value.KeyId);

        Terminal.WriteLine("Registration succeeded.".Green());
        Terminal.WriteLine($"PrincipalId : {completeHttpResult.Value.PrincipalId}");
        Terminal.WriteLine($"KeyId       : {completeHttpResult.Value.KeyId}");
        Terminal.WriteLine($"Store       : {PathDefaults.ResolveStorePath(keyFile)}");
      }
      catch (Exception exception)
      {
        Terminal.WriteErrorLine(exception.Message.Red());
        Environment.ExitCode = 1;
      }

      return Unit.Value;
    }

    private void WriteHttpError(int status, string body)
    {
      Terminal.WriteErrorLine($"HTTP {status}".Red());
      Terminal.WriteErrorLine(body);
      Environment.ExitCode = 1;
    }
  }
}
