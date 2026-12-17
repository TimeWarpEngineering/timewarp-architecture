#region Purpose
// The agent-key protocol text every host's timewarp-identity agent skill repeats: key and signature
// formats, the signed-data domains, DPoP token binding, key custody, and the two clients.
#endregion

#region Design
// Written once here so every host serves the same protocol words; the host renders its own facts
// (routes, scopes, product name, links) around these sections (task 628). Each member is one
// Markdown section without its heading level above ##, ending in a newline.
// The signed-data prefixes come from AgentKeyProof.GetPrefix and the DPoP failure header from
// DPoPProof.WwwAuthenticateInvalidProof, so the text cannot name bytes Verify does not check.
// The .NET sample names AgentIdentityClient, AgentKeyPair, DPoPDelegatingHandler, and AgentScopes
// through nameof, so a rename breaks the build here instead of shipping a stale sample.
// ClientsMarkdown takes the who-am-i route because that route is the host's contract, not the
// library's. The CLI facts (path, default server, file names) are the agent-identity CLI's own
// defaults. The CLI lives only in the template repository (template.json excludes it from
// generated apps), so the text names that repository. This file is excluded from generated apps
// too, so generation never rewrites it.
#endregion

namespace TimeWarp.Identity;

public static class AgentKeySkillProtocol
{
  public const string Algorithm = "ECDSA P-256";

  public static string KeyFormatMarkdown { get; } =
    "Algorithm: **" + Algorithm + "** (ES256). Public key wire format: base64url **SPKI DER**.\n"
    + "Signatures: **DER** (RFC 3279), not P1363. Key id = base64url SHA-256(SPKI).\n";

  public static string ProofDomainsMarkdown { get; } =
    "Do not invent the signed payload prefix. Prefer `" + nameof(AgentKeyProof) + "." + nameof(AgentKeyProof.BuildSignedData)
    + "` from **TimeWarp.Identity**:\n\n"
    + "- Registration: UTF-8 `" + AgentKeyProof.GetPrefix(AgentKeyCeremonyType.Registration) + "` ‖ challenge\n"
    + "- Token: UTF-8 `" + AgentKeyProof.GetPrefix(AgentKeyCeremonyType.TokenIssuance) + "` ‖ challenge\n\n"
    + "Signing cannot be pure curl. Use one of the two clients below; both run the ceremony exactly as the server checks it.\n";

  public static string TokenRulesMarkdown { get; } =
    "Unknown scopes are rejected with a machine-readable problem response. Tokens are short-lived opaque "
    + "store-backed grants (not JWTs in v1). There is no refresh token: when a token expires, run the token "
    + "ceremony again. Every token is bound to the proving key's JWK thumbprint (RFC 9449 DPoP). Authenticated "
    + "REST calls must send `Authorization: Bearer <token>` and a `DPoP` header: compact ES256 JWT, `typ` "
    + "`dpop+jwt`, public JWK in the header, claims `htm`, `htu`, `iat`, `jti`, and `ath` (SHA-256 of the access "
    + "token). A missing, stale, replayed, or mismatched proof is 401 with `WWW-Authenticate: "
    + DPoPProof.WwwAuthenticateInvalidProof + "`.\n";

  public static string KeyCustodyMarkdown { get; } =
    "The CLI prefers the OS keychain (Windows CNG, non-exportable when the platform allows; macOS Keychain; "
    + "Linux Secret Service). With no `--key-file` and no keychain, it writes "
    + "`~/.config/timewarp/agent-identity/default.pem` with owner-only permissions and warns. `--key-file` always "
    + "uses that PEM path (PKCS#8 or SEC1 P-256), or `-` to pipe a key from a secret manager so nothing is "
    + "written to disk. Neither the .NET client nor MCP stores your private key.\n";

  public static string ClientsMarkdown(string whoAmIRoute)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(whoAmIRoute);
    return CliHeading + CliIntro + CliTable(whoAmIRoute) + CliStore + DotNetHeading + DotNetSample;
  }

  private const string CliHeading = "## Any language: the agent CLI\n\n";

  private const string CliIntro =
    "From a checkout of https://github.com/TimeWarpEngineering/timewarp-architecture (the CLI is not copied into "
    + "generated apps). `--server` / `-s` defaults to `https://localhost:63611`.\n\n"
    + "```bash\n"
    + "agent() { dotnet run tools/agent-identity-cli/agent.cs -- \"$@\"; }\n\n"
    + "openssl ecparam -name prime256v1 -genkey -noout -out agent.pem   # or: agent keygen --key-file agent.pem\n"
    + "agent key-id --key-file agent.pem                                # key id; no server call\n"
    + "agent register --key-file agent.pem --nickname build-bot --json\n"
    + "# {\"principalId\":\"…\",\"keyId\":\"…\"}\n"
    + "TOKEN=$(agent token --key-file agent.pem --scopes identity:read --raw)\n"
    + "agent whoami --key-file agent.pem\n"
    + "# whoami sends Authorization: Bearer plus a DPoP proof. A raw curl of the token without DPoP is 401.\n\n"
    + "# key from a secret manager, nothing written to disk:\n"
    + "my-secret-tool get agent-key | agent token --key-file - --raw\n"
    + "```\n\n"
    + "Without the CLI, the key id is the openssl SPKI SHA-256:\n\n"
    + "```bash\n"
    + "openssl ec -in agent.pem -pubout -outform DER | openssl dgst -sha256 -binary | basenc --base64url | tr -d '='\n"
    + "```\n\n";

  private static string CliTable(string whoAmIRoute) =>
    "| Command | Options | Prints |\n"
    + "|---------|---------|--------|\n"
    + "| `keygen` | `--key-file, -k <path>`, `--force, -f` | Writes a new PKCS#8 PEM and prints its key id. `--force` overwrites. |\n"
    + "| `key-id` | `--key-file, -k <path or ->`, `--json` | The key id. `--json`: `{\"keyId\",\"publicKey\"}`. No server call. |\n"
    + "| `register` | `--server, -s`, `--key-file, -k <path or ->`, `--nickname, -n <name>`, `--json`, `--no-store` | `principalId`, `keyId`. `--json`: one `{\"principalId\",\"keyId\"}` object. |\n"
    + "| `token` | `--server, -s`, `--key-file, -k <path or ->`, `--scopes a,b` (default `" + AgentScopes.IdentityRead + "`), `--json`, `--raw`, `--no-store` | The bearer. `--raw`: the token only. `--json`: `{\"accessToken\",\"tokenType\",\"expiresInSeconds\",\"scopes\",\"principalId\"}`. |\n"
    + "| `whoami` | `--server, -s`, `--key-file, -k <path>` | `" + whoAmIRoute + "`, called with the token `token` saved. |\n"
    + "| `demo` | `--server, -s`, `--key-file, -k <path>`, `--force, -f` | Narrated keygen, register, token, and whoami in one run. |\n\n";

  private const string CliStore =
    "With `--json` or `--raw`, stdout is that one line only. Errors go to stderr with the HTTP status and the "
    + "server's problem details, and the exit code is 1. `token` does not need the key id from `register`: the key "
    + "derives it.\n\n"
    + "Without `--key-file`, commands try the OS keychain, then `~/.config/timewarp/agent-identity/default.pem`. "
    + "`register` and `token` also save what they print in a `<key>.store.json` file beside the default key path "
    + "(no private key in it); `whoami` reads the token from there and signs DPoP with the same key. `--no-store`, "
    + "or a key read from stdin, skips that file; storing the token is then your job.\n\n";

  private const string DotNetHeading = "## .NET: " + nameof(AgentIdentityClient) + "\n\n";

  private const string DotNetSample =
    "Reference **TimeWarp.Identity**. You own the `HttpClient`; set its `BaseAddress` to the identity host.\n\n"
    + "```csharp\n"
    + "using TimeWarp.Identity;\n\n"
    + "using " + nameof(AgentKeyPair) + " agentKeyPair = " + nameof(AgentKeyPair) + "." + nameof(AgentKeyPair.FromPem)
    + "(pemYouLoaded);   // or " + nameof(AgentKeyPair) + "." + nameof(AgentKeyPair.Generate) + "()\n"
    + "var agentIdentityClient = new " + nameof(AgentIdentityClient) + "(httpClient);        // BaseAddress = identity host\n\n"
    + nameof(AgentKeyRegistration) + " agentKeyRegistration = await agentIdentityClient."
    + nameof(AgentIdentityClient.RegisterAsync) + "(agentKeyPair, nickname: \"build-bot\");\n"
    + nameof(AgentAccessToken) + " agentAccessToken = await agentIdentityClient." + nameof(AgentIdentityClient.IssueTokenAsync)
    + "(agentKeyPair, [" + nameof(AgentScopes) + "." + nameof(AgentScopes.IdentityRead) + "]);\n"
    + "using var dPoPDelegatingHandler = new " + nameof(DPoPDelegatingHandler) + "(agentKeyPair, agentAccessToken."
    + nameof(AgentAccessToken.AccessToken) + ")\n"
    + "{\n"
    + "  InnerHandler = new HttpClientHandler()\n"
    + "};\n"
    + "using var boundHttpClient = new HttpClient(dPoPDelegatingHandler) { BaseAddress = httpClient.BaseAddress };\n"
    + "boundHttpClient.DefaultRequestHeaders.Authorization =\n"
    + "  new System.Net.Http.Headers.AuthenticationHeaderValue(\"Bearer\", agentAccessToken." + nameof(AgentAccessToken.AccessToken) + ");\n"
    + "// agentAccessToken.AccessToken is the bearer. Authenticated calls need DPoP on the same HttpClient.\n"
    + "// A failed request throws " + nameof(AgentIdentityRequestException) + " with StatusCode and ResponseBody (problem details).\n"
    + "```\n\n"
    + "`" + nameof(AgentKeyPair) + "." + nameof(AgentKeyPair.FromPem) + "` accepts PKCS#8 or SEC1 P-256 and rejects any other "
    + "curve or algorithm before a request is sent. `agentKeyPair." + nameof(AgentKeyPair.KeyId) + "` is the key id; `agentKeyPair."
    + nameof(AgentKeyPair.ExportPkcs8Pem) + "()` saves a generated key.\n";
}
