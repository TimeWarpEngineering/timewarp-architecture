#region Purpose
// Startup guard for WebBotAuthOptions so a bad key fails boot instead of the first signed call.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in WebServerSettings.
// Internal so AddValidatorsFromAssemblyContaining (request validators) does not register it again.
// Failure text names the configuration key and never the PEM, the JWK, or the d parameter.
// A whitespace-only PEM, path, or JWK counts as set and is invalid, not as "no key".
// The same parse path the key source uses decides whether the material is an Ed25519 private key.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

internal sealed class WebBotAuthOptionsValidator : AbstractValidator<WebBotAuthOptions>
{
  public WebBotAuthOptionsValidator()
  {
    RuleFor(static options => options)
      .Must(static options => SourceCount(options) <= 1)
      .WithMessage("Set only one of WebBotAuthOptions:PrivateKeyPem, PrivateKeyPemPath, and PrivateKeyJwk.");

    RuleFor(static options => options.PrivateKeyPem)
      .Must(static pem => pem is null || WebBotAuthKey.TryFromPem(pem, keyId: null, out _))
      .WithMessage("WebBotAuthOptions:PrivateKeyPem must be an unencrypted PKCS#8 Ed25519 private key.");

    RuleFor(static options => options.PrivateKeyPemPath)
      .Must(static path => path is null || WebBotAuthKey.TryFromPemFile(path, keyId: null, out _))
      .WithMessage("WebBotAuthOptions:PrivateKeyPemPath must name a readable unencrypted PKCS#8 Ed25519 PEM file.");

    RuleFor(static options => options.PrivateKeyJwk)
      .Must(static jwk => jwk is null || WebBotAuthKey.TryFromJwk(jwk, keyId: null, out _))
      .WithMessage("WebBotAuthOptions:PrivateKeyJwk must be an Ed25519 private JWK (kty OKP, crv Ed25519, 32-byte d).");

    RuleFor(static options => options.KeyId)
      .Must(static keyId => string.IsNullOrEmpty(keyId) || IsPrintableAscii(keyId))
      .WithMessage("WebBotAuthOptions:KeyId must be a single-line printable ASCII token.");

    RuleFor(static options => options.AgentOriginUri)
      .Must(static uri => uri is null || IsOrigin(uri))
      .WithMessage("WebBotAuthOptions:AgentOrigin must be an absolute http or https origin with no user info, path, query, or fragment.");
  }

  private static int SourceCount(WebBotAuthOptions webBotAuthOptions)
  {
    int count = 0;
    if (webBotAuthOptions.PrivateKeyPem is not null) count++;
    if (webBotAuthOptions.PrivateKeyPemPath is not null) count++;
    if (webBotAuthOptions.PrivateKeyJwk is not null) count++;
    return count;
  }

  private static bool IsPrintableAscii(string keyId)
  {
    if (keyId.Length is 0 or > 256 || string.IsNullOrWhiteSpace(keyId)) return false;
    foreach (char c in keyId)
    {
      if (c is < ' ' or > '~') return false;
    }

    return true;
  }

  private static bool IsOrigin(Uri uri) =>
    uri.IsAbsoluteUri
    && IsHttp(uri.Scheme)
    && string.IsNullOrEmpty(uri.UserInfo)
    && (uri.AbsolutePath is "" or "/")
    && string.IsNullOrEmpty(uri.Query)
    && string.IsNullOrEmpty(uri.Fragment);

  private static bool IsHttp(string scheme) =>
    string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    || string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
}
