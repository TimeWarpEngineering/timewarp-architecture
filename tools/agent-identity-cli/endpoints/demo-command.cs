#region Purpose
// Narrated full walkthrough: keygen → register → token → whoami (executable documentation).
#endregion
#region Design
// Explains WHAT is signed and WHY (domain separation, one-time challenges, proof-of-possession)
// while actually performing each HTTP step. Suitable for a human reading along against `dev run`.
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("demo", Description = "Narrated full agent lifecycle walkthrough")]
internal sealed class DemoCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path for the PKCS#8 PEM private key")]
  public string? KeyFile { get; set; }

  [Option("force", "f", Description = "Overwrite an existing key file")]
  public bool Force { get; set; }

  internal sealed class Handler : IRequestHandler<DemoCommand, Unit>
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

    public async ValueTask<Unit> Handle(DemoCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;
      string keyFile = string.IsNullOrWhiteSpace(command.KeyFile) ? PathDefaults.DefaultKeyFilePath : command.KeyFile;

      try
      {
        NarrateHeader(server, keyFile);

        Step("1/4  keygen — create a local ECDSA P-256 keypair");
        Terminal.WriteLine(
          "Agents authenticate without a browser. The only secret is a private key that never leaves this machine.");
        Terminal.WriteLine(
          "We export the public half as SPKI DER (openssl/WebCrypto/Python native format) and derive KeyId = SHA-256(SPKI).");

        GeneratedKey generatedKey = AgentSigning.GenerateKey();
        AgentSigning.WriteKeyFile(keyFile, generatedKey.Pem, command.Force);
        Terminal.WriteLine($"  wrote     {Path.GetFullPath(keyFile)}");
        Terminal.WriteLine($"  SPKI      {AgentSigning.ToBase64Url(generatedKey.SpkiPublicKey)}");
        Terminal.WriteLine($"  KeyId     {AgentSigning.ToBase64Url(generatedKey.KeyId)}");

        using LoadedKey loadedKey = AgentSigning.LoadKey(keyFile);

        Step("2/4  register — prove possession of the NEW key (Register.v1)");
        Terminal.WriteLine(
          "The server mints a one-time challenge. We sign UTF8(\"TimeWarp.Identity.AgentKey.Register.v1:\") ‖ challenge.");
        Terminal.WriteLine(
          "Domain separation: a registration signature can never verify as a token signature (different prefix).");

        Terminal.WriteLine($"  POST {AgentHttpClient.RegisterOptionsPath}");
        HttpResult<ChallengeResponse> regOptionsHttpResult = await AgentHttpClient.PostRegisterOptionsAsync(server, ct).ConfigureAwait(false);
        if (!regOptionsHttpResult.Success || regOptionsHttpResult.Value is null)
        {
          return FailHttp(regOptionsHttpResult.StatusCode, regOptionsHttpResult.RawBody);
        }

        Terminal.WriteLine($"  challenge {regOptionsHttpResult.Value.Challenge}");
        byte[] regChallenge = AgentSigning.FromBase64Url(regOptionsHttpResult.Value.Challenge);
        byte[] regSig = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.Registration, regChallenge);

        var regRegisterRequest = new RegisterRequest
        {
          PublicKey = AgentSigning.ToBase64Url(loadedKey.SpkiPublicKey),
          Challenge = regOptionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(regSig),
          Nickname = "agent-identity-cli-demo"
        };

        Terminal.WriteLine($"  POST {AgentHttpClient.RegisterPath}");
        HttpResult<RegisterResponse> regHttpResult = await AgentHttpClient.PostRegisterAsync(server, regRegisterRequest, ct).ConfigureAwait(false);
        if (!regHttpResult.Success || regHttpResult.Value is null)
        {
          return FailHttp(regHttpResult.StatusCode, regHttpResult.RawBody);
        }

        LocalKeyStore.UpdateRegistration(keyFile, regHttpResult.Value.PrincipalId, regHttpResult.Value.KeyId);
        Terminal.WriteLine($"  PrincipalId {regHttpResult.Value.PrincipalId}".Green());
        Terminal.WriteLine($"  KeyId       {regHttpResult.Value.KeyId}".Green());

        Step("3/4  token — prove possession again for a bearer (Token.v1)");
        Terminal.WriteLine(
          "Token issuance uses a DIFFERENT ceremony type and prefix: \"TimeWarp.Identity.AgentKey.Token.v1:\".");
        Terminal.WriteLine(
          "The challenge store is one-time per ceremony type — replaying either ceremony fails.");
        Terminal.WriteLine(
          $"Default scope {AgentScopes.IdentityRead} gates GET /api/identity/agent/me.");

        Terminal.WriteLine($"  POST {AgentHttpClient.TokenOptionsPath}");
        HttpResult<ChallengeResponse> tokOptionsHttpResult = await AgentHttpClient.PostTokenOptionsAsync(server, ct).ConfigureAwait(false);
        if (!tokOptionsHttpResult.Success || tokOptionsHttpResult.Value is null)
        {
          return FailHttp(tokOptionsHttpResult.StatusCode, tokOptionsHttpResult.RawBody);
        }

        Terminal.WriteLine($"  challenge {tokOptionsHttpResult.Value.Challenge}");
        byte[] tokChallenge = AgentSigning.FromBase64Url(tokOptionsHttpResult.Value.Challenge);
        byte[] tokSig = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.TokenIssuance, tokChallenge);

        var tokTokenRequest = new TokenRequest
        {
          KeyId = regHttpResult.Value.KeyId,
          Challenge = tokOptionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(tokSig),
          Scopes = [AgentScopes.IdentityRead]
        };

        Terminal.WriteLine($"  POST {AgentHttpClient.TokenPath}");
        HttpResult<TokenResponse> tokHttpResult = await AgentHttpClient.PostTokenAsync(server, tokTokenRequest, ct).ConfigureAwait(false);
        if (!tokHttpResult.Success || tokHttpResult.Value is null)
        {
          return FailHttp(tokHttpResult.StatusCode, tokHttpResult.RawBody);
        }

        LocalKeyStore.UpdateToken(keyFile, tokHttpResult.Value.AccessToken, tokHttpResult.Value.TokenType, tokHttpResult.Value.ExpiresInSeconds, tokHttpResult.Value.Scopes, tokHttpResult.Value.PrincipalId);

        Terminal.WriteLine($"  tokenType  {tokHttpResult.Value.TokenType}".Green());
        Terminal.WriteLine($"  expiresIn  {tokHttpResult.Value.ExpiresInSeconds}s".Green());
        Terminal.WriteLine($"  scopes     {string.Join(", ", tokHttpResult.Value.Scopes)}".Green());
        Terminal.WriteLine($"  access     {tokHttpResult.Value.AccessToken}");

        Step("4/4  whoami — call a protected resource with the bearer");
        Terminal.WriteLine(
          "Authorization: Bearer <accessToken>. The server validates the opaque token and requires identity:read.");

        Terminal.WriteLine($"  GET {AgentHttpClient.MePath}");
        HttpResult<WhoAmIResponse> meHttpResult = await AgentHttpClient.GetMeAsync(server, tokHttpResult.Value.AccessToken, ct).ConfigureAwait(false);
        if (!meHttpResult.Success || meHttpResult.Value is null)
        {
          return FailHttp(meHttpResult.StatusCode, meHttpResult.RawBody);
        }

        Terminal.WriteLine($"  PrincipalId {meHttpResult.Value.PrincipalId}".Green());
        Terminal.WriteLine($"  Kind        {meHttpResult.Value.PrincipalKind}".Green());
        Terminal.WriteLine($"  TrustTier   {meHttpResult.Value.TrustTier}".Green());
        Terminal.WriteLine($"  Scopes      {string.Join(", ", meHttpResult.Value.Scopes)}".Green());

        Terminal.WriteLine();
        Terminal.WriteLine("Demo complete. You just walked the full agent lifecycle.".Green());
        Terminal.WriteLine($"Store sidecar: {PathDefaults.ResolveStorePath(keyFile)}");
        Terminal.WriteLine("Next: copy tools/agent-identity-cli as a reference client, or re-run individual commands.");
      }
      catch (Exception exception)
      {
        Terminal.WriteErrorLine(exception.Message.Red());
        Environment.ExitCode = 1;
      }

      return Unit.Value;
    }

    private void NarrateHeader(string server, string keyFile)
    {
      Terminal.WriteLine("══════════════════════════════════════════════════════════════");
      Terminal.WriteLine(" Agent identity ceremony demo (task 104-029)");
      Terminal.WriteLine("══════════════════════════════════════════════════════════════");
      Terminal.WriteLine($"Server   : {server}");
      Terminal.WriteLine($"Key file : {Path.GetFullPath(keyFile)}");
      Terminal.WriteLine("Library  : AgentKeyProof.BuildSignedData (TimeWarp.Identity) — DER ECDSA P-256");
      Terminal.WriteLine();
    }

    private void Step(string title)
    {
      Terminal.WriteLine();
      Terminal.WriteLine($"── {title} ──");
    }

    private Unit FailHttp(int status, string body)
    {
      Terminal.WriteErrorLine($"HTTP {status}".Red());
      Terminal.WriteErrorLine(body);
      Environment.ExitCode = 1;
      return Unit.Value;
    }
  }
}
