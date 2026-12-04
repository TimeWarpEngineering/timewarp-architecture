#region Purpose
// Narrated agent money path: keygen → register → token(demo:invoke) → unpaid 402 → optional pay → whoami Funded.
#endregion
#region Design
// Executable documentation for the no-human agent commerce loop. Live settle needs a real x402
// PAYMENT-SIGNATURE (wallet/facilitator). CI owns the mock-facilitator continuous path in
// invoke-metered-capability-tests.cs Money_Path_E2E_*. Quota is server-side ledger balance after
// settle/credit — not a JWT claim on the opaque bearer (same token works before and after pay).
#endregion

namespace AgentIdentityCli.Commands;

[NuruRoute("money-path", Description = "Narrated agent money path: register → 402 → pay → metered call")]
internal sealed class MoneyPathCommand : ICommand<Unit>
{
  [Option("server", "s", Description = "Identity / metered server base URL")]
  public string? Server { get; set; }

  [Option("key-file", "k", Description = "Path for the PKCS#8 PEM private key")]
  public string? KeyFile { get; set; }

  [Option("force", "f", Description = "Overwrite an existing key file")]
  public bool Force { get; set; }

  [Option("payment-signature", null, Description = "Base64 x402 PAYMENT-SIGNATURE for the paid retry (live settle)")]
  public string? PaymentSignature { get; set; }

  internal sealed class Handler : IRequestHandler<MoneyPathCommand, Unit>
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

    public async ValueTask<Unit> Handle(MoneyPathCommand command, CancellationToken ct)
    {
      string server = string.IsNullOrWhiteSpace(command.Server) ? PathDefaults.DefaultServer : command.Server;
      string keyFile = string.IsNullOrWhiteSpace(command.KeyFile) ? PathDefaults.DefaultKeyFilePath : command.KeyFile;

      try
      {
        NarrateHeader(server, keyFile);

        Step("1/6  keygen — local ECDSA P-256 keypair (secret never leaves this machine)");
        GeneratedKey generatedKey = AgentSigning.GenerateKey();
        AgentSigning.WriteKeyFile(keyFile, generatedKey.Pem, command.Force);
        Terminal.WriteLine($"  wrote  {Path.GetFullPath(keyFile)}");
        Terminal.WriteLine($"  KeyId  {AgentSigning.ToBase64Url(generatedKey.KeyId)}");
        using LoadedKey loadedKey = AgentSigning.LoadKey(keyFile);

        Step("2/6  register — Agent principal, no human sponsor (Register.v1 proof)");
        HttpResult<ChallengeResponse> regOptionsHttpResult = await AgentHttpClient.PostRegisterOptionsAsync(server, ct).ConfigureAwait(false);
        if (!regOptionsHttpResult.Success || regOptionsHttpResult.Value is null)
        {
          return FailHttp(regOptionsHttpResult.StatusCode, regOptionsHttpResult.RawBody);
        }

        byte[] regChallenge = AgentSigning.FromBase64Url(regOptionsHttpResult.Value.Challenge);
        byte[] regSig = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.Registration, regChallenge);
        var regRegisterRequest = new RegisterRequest
        {
          PublicKey = AgentSigning.ToBase64Url(loadedKey.SpkiPublicKey),
          Challenge = regOptionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(regSig),
          Nickname = "agent-identity-cli-money-path"
        };
        HttpResult<RegisterResponse> regHttpResult = await AgentHttpClient.PostRegisterAsync(server, regRegisterRequest, ct).ConfigureAwait(false);
        if (!regHttpResult.Success || regHttpResult.Value is null)
        {
          return FailHttp(regHttpResult.StatusCode, regHttpResult.RawBody);
        }

        LocalKeyStore.UpdateRegistration(keyFile, regHttpResult.Value.PrincipalId, regHttpResult.Value.KeyId);
        Terminal.WriteLine($"  PrincipalId {regHttpResult.Value.PrincipalId}".Green());
        Terminal.WriteLine($"  KeyId       {regHttpResult.Value.KeyId}".Green());
        Terminal.WriteLine("  TrustTier   Keyed (after first credential)");

        Step("3/6  token — scopes demo:invoke + identity:read (Token.v1)");
        Terminal.WriteLine(
          "demo:invoke authorizes the attempt; payment is separate (402/credit). identity:read enables whoami.");
        HttpResult<ChallengeResponse> tokOptionsHttpResult = await AgentHttpClient.PostTokenOptionsAsync(server, ct).ConfigureAwait(false);
        if (!tokOptionsHttpResult.Success || tokOptionsHttpResult.Value is null)
        {
          return FailHttp(tokOptionsHttpResult.StatusCode, tokOptionsHttpResult.RawBody);
        }

        byte[] tokChallenge = AgentSigning.FromBase64Url(tokOptionsHttpResult.Value.Challenge);
        byte[] tokSig = AgentSigning.Sign(loadedKey.Ecdsa, AgentKeyCeremonyType.TokenIssuance, tokChallenge);
        var tokTokenRequest = new TokenRequest
        {
          KeyId = regHttpResult.Value.KeyId,
          Challenge = tokOptionsHttpResult.Value.Challenge,
          Signature = AgentSigning.ToBase64Url(tokSig),
          Scopes = [AgentScopes.DemoInvoke, AgentScopes.IdentityRead]
        };
        HttpResult<TokenResponse> tokHttpResult = await AgentHttpClient.PostTokenAsync(server, tokTokenRequest, ct).ConfigureAwait(false);
        if (!tokHttpResult.Success || tokHttpResult.Value is null)
        {
          return FailHttp(tokHttpResult.StatusCode, tokHttpResult.RawBody);
        }

        LocalKeyStore.UpdateToken(
          keyFile,
          tokHttpResult.Value.AccessToken,
          tokHttpResult.Value.TokenType,
          tokHttpResult.Value.ExpiresInSeconds,
          tokHttpResult.Value.Scopes,
          tokHttpResult.Value.PrincipalId);
        Terminal.WriteLine($"  scopes  {string.Join(", ", tokHttpResult.Value.Scopes)}".Green());
        Terminal.WriteLine($"  access  {tokHttpResult.Value.AccessToken}");

        Step("4/6  unpaid GET metered-capability — expect 402 + PAYMENT-REQUIRED");
        Terminal.WriteLine($"  GET {AgentHttpClient.MeteredCapabilityPath}");
        MeteredHttpResult unpaidMeteredHttpResult = await AgentHttpClient
          .GetMeteredAsync(server, tokHttpResult.Value.AccessToken, paymentSignature: null, ct)
          .ConfigureAwait(false);
        if (unpaidMeteredHttpResult.StatusCode != 402)
        {
          Terminal.WriteErrorLine(
            $"Expected HTTP 402 Payment Required; got {unpaidMeteredHttpResult.StatusCode}. Body:".Red());
          Terminal.WriteErrorLine(unpaidMeteredHttpResult.RawBody);
          if (unpaidMeteredHttpResult.StatusCode == 503)
          {
            Terminal.WriteErrorLine(
              "503 means payment is disabled/misconfigured (never 402 on free routes). Enable MeteredCapabilityOptions in Development.");
          }

          Environment.ExitCode = 1;
          return Unit.Value;
        }

        Terminal.WriteLine("  HTTP 402 Payment Required".Green());
        if (!string.IsNullOrWhiteSpace(unpaidMeteredHttpResult.PaymentRequiredHeader))
        {
          Terminal.WriteLine($"  {AgentHttpClient.PaymentRequiredHeader}: <base64 challenge present>");
          string? decoded = TryDecodeBase64Utf8(unpaidMeteredHttpResult.PaymentRequiredHeader);
          if (decoded is not null)
          {
            Terminal.WriteLine("  decoded challenge (truncated):");
            Terminal.WriteLine($"    {Truncate(decoded, 240)}");
          }
        }

        Terminal.WriteLine(unpaidMeteredHttpResult.RawBody);

        Step("5/6  paid retry — PAYMENT-SIGNATURE (live settle) or stop for mock CI path");
        if (string.IsNullOrWhiteSpace(command.PaymentSignature))
        {
          Terminal.WriteLine(
            "No --payment-signature supplied. Live settle needs a real x402 payload for the challenge above.");
          Terminal.WriteLine(
            "CI continuous proof (mock facilitator, no network): web-jaribu Money_Path_E2E_Register_Then_402_Then_Pay_Then_Prepaid_Quota.");
          Terminal.WriteLine("Re-run with a signature to complete the paid call:");
          Terminal.WriteLine(
            "  dotnet run tools/agent-identity-cli/agent.cs -- money-path --payment-signature <base64>");
          Terminal.WriteLine("Or curl the same bearer + header (see task 104-014 Results).");
        }
        else
        {
          MeteredHttpResult paidMeteredHttpResult = await AgentHttpClient
            .GetMeteredAsync(server, tokHttpResult.Value.AccessToken, command.PaymentSignature, ct)
            .ConfigureAwait(false);
          if (!paidMeteredHttpResult.Success || paidMeteredHttpResult.MeteredCapabilityWireResponse is null)
          {
            Terminal.WriteErrorLine($"Paid retry HTTP {paidMeteredHttpResult.StatusCode}".Red());
            Terminal.WriteErrorLine(paidMeteredHttpResult.RawBody);
            Environment.ExitCode = 1;
            return Unit.Value;
          }

          Terminal.WriteLine("  HTTP 200 — capability delivered".Green());
          Terminal.WriteLine($"  fundingSource {paidMeteredHttpResult.MeteredCapabilityWireResponse.FundingSource}");
          Terminal.WriteLine($"  balanceAfter  {paidMeteredHttpResult.MeteredCapabilityWireResponse.BalanceAfter}");
          if (!string.IsNullOrWhiteSpace(paidMeteredHttpResult.PaymentResponseHeader))
          {
            Terminal.WriteLine($"  {AgentHttpClient.PaymentResponseHeader}: present");
          }

          Terminal.WriteLine(paidMeteredHttpResult.RawBody);
        }

        Step("6/6  whoami — same opaque bearer; TrustTier becomes Funded after a successful settle");
        HttpResult<WhoAmIResponse> meHttpResult = await AgentHttpClient
          .GetMeAsync(server, tokHttpResult.Value.AccessToken, ct)
          .ConfigureAwait(false);
        if (!meHttpResult.Success || meHttpResult.Value is null)
        {
          return FailHttp(meHttpResult.StatusCode, meHttpResult.RawBody);
        }

        Terminal.WriteLine($"  PrincipalId {meHttpResult.Value.PrincipalId}".Green());
        Terminal.WriteLine($"  Kind        {meHttpResult.Value.PrincipalKind}".Green());
        Terminal.WriteLine($"  TrustTier   {meHttpResult.Value.TrustTier}".Green());
        Terminal.WriteLine($"  Scopes      {string.Join(", ", meHttpResult.Value.Scopes)}".Green());
        if (string.IsNullOrWhiteSpace(command.PaymentSignature))
        {
          Terminal.WriteLine("  (still Keyed until a settle promotes Funded — unpaid path only)");
        }

        Terminal.WriteLine();
        Terminal.WriteLine("Money-path narration complete.".Green());
        Terminal.WriteLine(
          "Quota for later prepaid calls is ledger balance after credit/settle, not a token claim.");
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
      Terminal.WriteLine(" Agent money path (task 104-014) — no Entra, no human sponsor");
      Terminal.WriteLine("══════════════════════════════════════════════════════════════");
      Terminal.WriteLine($"Server   : {server}");
      Terminal.WriteLine($"Key file : {Path.GetFullPath(keyFile)}");
      Terminal.WriteLine($"Metered  : GET {AgentHttpClient.MeteredCapabilityPath}");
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

    private static string? TryDecodeBase64Utf8(string headerValue)
    {
      try
      {
        byte[] bytes = Convert.FromBase64String(headerValue);
        return Encoding.UTF8.GetString(bytes);
      }
      catch (FormatException)
      {
        return null;
      }
    }

    private static string Truncate(string value, int max)
    {
      if (value.Length <= max)
      {
        return value;
      }

      return value[..max] + "…";
    }
  }
}
