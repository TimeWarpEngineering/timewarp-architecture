#region Purpose
// Narrated full walkthrough: keygen → register → token → whoami (executable documentation).
#endregion
#region Design
// Explains WHAT is signed and WHY (domain separation, one-time challenges, proof-of-possession)
// while actually performing each HTTP step. Suitable for a human reading along against `dev run`.
// The register and token steps run through AgentIdentityClient, the same client .NET agents use.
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
    private readonly AgentKeyCustody AgentKeyCustody;

    public Handler(ITerminal terminal, PathDefaults pathDefaults, AgentHttpClient agentHttpClient, LocalKeyStore localKeyStore, AgentKeyCustody agentKeyCustody)
    {
      Terminal = terminal;
      PathDefaults = pathDefaults;
      AgentHttpClient = agentHttpClient;
      LocalKeyStore = localKeyStore;
      AgentKeyCustody = agentKeyCustody;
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

        using AgentKeyPair agentKeyPair = AgentKeyCustody.Create(command.KeyFile, command.Force, out AgentKeyLocation agentKeyLocation);
        CliOutput.WarnIfFileFallback(Terminal, agentKeyLocation);
        keyFile = agentKeyLocation.StoreKeyFilePath;
        Terminal.WriteLine($"  key store {agentKeyLocation.Display}");
        Terminal.WriteLine($"  SPKI      {agentKeyPair.PublicKey}");
        Terminal.WriteLine($"  KeyId     {agentKeyPair.KeyId}");

        using HttpClient httpClient = AgentHttpClient.CreateHttpClient(server);
        var agentIdentityClient = new AgentIdentityClient(httpClient);

        Step("2/4  register — prove possession of the NEW key (Register.v1)");
        Terminal.WriteLine(
          "The server mints a one-time challenge. We sign UTF8(\"TimeWarp.Identity.AgentKey.Register.v1:\") ‖ challenge.");
        Terminal.WriteLine(
          "Domain separation: a registration signature can never verify as a token signature (different prefix).");

        Terminal.WriteLine($"  POST /{AgentIdentityClient.RegisterOptionsRoute}");
        Terminal.WriteLine($"  POST /{AgentIdentityClient.RegisterRoute}");
        AgentKeyRegistration agentKeyRegistration = await agentIdentityClient
          .RegisterAsync(agentKeyPair, "agent-identity-cli-demo", ct)
          .ConfigureAwait(false);

        LocalKeyStore.UpdateRegistration(keyFile, agentKeyRegistration.PrincipalId, agentKeyRegistration.KeyId);
        Terminal.WriteLine($"  PrincipalId {agentKeyRegistration.PrincipalId}".Green());
        Terminal.WriteLine($"  KeyId       {agentKeyRegistration.KeyId}".Green());

        Step("3/4  token — prove possession again for a bearer (Token.v1)");
        Terminal.WriteLine(
          "Token issuance uses a DIFFERENT ceremony type and prefix: \"TimeWarp.Identity.AgentKey.Token.v1:\".");
        Terminal.WriteLine(
          "The challenge store is one-time per ceremony type — replaying either ceremony fails.");
        Terminal.WriteLine(
          $"Default scope {AgentScopes.IdentityRead} gates GET /api/identity/agent/me.");

        Terminal.WriteLine($"  POST /{AgentIdentityClient.TokenOptionsRoute}");
        Terminal.WriteLine($"  POST /{AgentIdentityClient.TokenRoute}");
        AgentAccessToken agentAccessToken = await agentIdentityClient
          .IssueTokenAsync(agentKeyPair, [AgentScopes.IdentityRead], agentKeyRegistration.KeyId, ct)
          .ConfigureAwait(false);

        LocalKeyStore.UpdateToken(keyFile, agentAccessToken.AccessToken, agentAccessToken.TokenType, agentAccessToken.ExpiresInSeconds, agentAccessToken.Scopes, agentAccessToken.PrincipalId);

        Terminal.WriteLine($"  tokenType  {agentAccessToken.TokenType}".Green());
        Terminal.WriteLine($"  expiresIn  {agentAccessToken.ExpiresInSeconds}s".Green());
        Terminal.WriteLine($"  scopes     {string.Join(", ", agentAccessToken.Scopes)}".Green());
        Terminal.WriteLine($"  access     {agentAccessToken.AccessToken}");

        Step("4/4  whoami — call a protected resource with the bearer");
        Terminal.WriteLine(
          "Authorization: Bearer <accessToken> plus a DPoP proof signed by the same key (RFC 9449).");

        Terminal.WriteLine($"  GET {AgentHttpClient.MePath}");
        HttpResult<WhoAmIResponse> meHttpResult = await AgentHttpClient.GetMeAsync(server, agentAccessToken.AccessToken, agentKeyPair, ct).ConfigureAwait(false);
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
        Terminal.WriteLine("Next: reference AgentIdentityClient (TimeWarp.Identity) from .NET, or call register / token / key-id.");
      }
      catch (Exception exception)
      {
        CliOutput.WriteFailure(Terminal, exception);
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
      Terminal.WriteLine("Library  : AgentIdentityClient + AgentKeyPair (TimeWarp.Identity) — DER ECDSA P-256");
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
