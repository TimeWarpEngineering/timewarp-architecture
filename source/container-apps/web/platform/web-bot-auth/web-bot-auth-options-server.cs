#region Purpose
// Operator configuration for the Web Bot Auth Ed25519 signing key and the public origin verifiers fetch.
#endregion

#region Design
// Section name "WebBotAuthOptions" matches the type name: AddFluentValidatedOptions binds by type name.
// Set exactly one of PrivateKeyPem, PrivateKeyPemPath, and PrivateKeyJwk. All three empty is valid:
// Development and Testing then mint one in-memory key for the process, and Production serves the
// directory as 503 and refuses to sign. AllowEphemeralKey is the same mint outside those environments.
// An ephemeral key changes every process start. It is not a stable production identity.
// There is no KeyId setting. The JWK kid and the signature keyid are always the RFC 7638
// thumbprint, which the Web Bot Auth profile requires (review round 1 M3).
// AgentOrigin is the https origin of this deployment (no path, query, or fragment). Outside
// Development and Testing the signing handler needs it, or SiteMetadata:BaseUrl, because the
// inbound Host is forgeable and a forged Signature-Agent would go to a third party under this
// app's key. Local http origins are accepted so a template run can sign; a production verifier
// that requires https will reject an http origin.
// Do not put a private key in appsettings. User secrets or environment variables only.
// The operator steps are in skills/tw-deploy/references/web-bot-auth.md, linked from tw-deploy.
// This is a class, not a record, so a log of the options object does not print the key.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

public sealed class WebBotAuthOptions
{
  public const string SectionName = "WebBotAuthOptions";

  public string? PrivateKeyPem { get; set; }

  public string? PrivateKeyPemPath { get; set; }

  public string? PrivateKeyJwk { get; set; }

  [ConfigurationKeyName("AgentOrigin")]
  public Uri? AgentOriginUri { get; set; }

  public bool AllowEphemeralKey { get; set; }
}
