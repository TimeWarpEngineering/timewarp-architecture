#region Purpose
// Ed25519 key parse, RFC 7638 thumbprint, public JWK, and sign/verify for Web Bot Auth.
#endregion

#region Design
// .NET has no public standalone Ed25519 sign or verify. BouncyCastle.Cryptography supplies RFC 8032.
// The private key stays in this assembly (web-server). web-spa does not reference it.
// PEM is the PKCS#8 text from `openssl genpkey -algorithm ED25519` (BEGIN PRIVATE KEY).
// Encrypted PEM and public-only PEM are rejected. The JWK d parameter is the 32-byte seed (RFC 8037).
// When x is present it must be the public key of that seed. The directory document is a separate
// type with no d property, so serializing the source JWK cannot leak the seed.
// The thumbprint is SHA-256 over the UTF-8 RFC 7638 JSON {"crv","kty","x"} in that order, then
// base64url without padding. SHA-256 is required by the thumbprint; it is not a password hash.
// Seed buffers are cleared after the key object copies them. Errors name the configuration key
// and never the PEM, the JWK, or the seed.
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

internal sealed class WebBotAuthKey
{
  internal const int MaxMaterialChars = 16 * 1024;
  internal const int SeedLength = 32;

  private readonly Ed25519PrivateKeyParameters Ed25519PrivateKeyParameters;

  private WebBotAuthKey(Ed25519PrivateKeyParameters ed25519PrivateKeyParameters, bool isEphemeral, string? keyId)
  {
    Ed25519PrivateKeyParameters = ed25519PrivateKeyParameters;
    byte[] publicBytes = ed25519PrivateKeyParameters.GeneratePublicKey().GetEncoded();
    PublicKey = publicBytes;
    PublicKeyBase64Url = Base64Url.EncodeToString(publicBytes);
    Thumbprint = ThumbprintOf(PublicKeyBase64Url);
    KeyId = string.IsNullOrEmpty(keyId) ? Thumbprint : keyId;
    IsEphemeral = isEphemeral;
  }

  internal string KeyId { get; }

  internal string Thumbprint { get; }

  internal string PublicKeyBase64Url { get; }

  internal byte[] PublicKey { get; }

  internal bool IsEphemeral { get; }

  internal WebBotAuthPublicJwk ToPublicJwk() =>
    new("OKP", "Ed25519", PublicKeyBase64Url, KeyId, "sig", "EdDSA");

  internal byte[] Sign(byte[] message)
  {
    Ed25519Signer ed25519Signer = new();
    ed25519Signer.Init(forSigning: true, Ed25519PrivateKeyParameters);
    ed25519Signer.BlockUpdate(message, 0, message.Length);
    return ed25519Signer.GenerateSignature();
  }

  internal static bool Verify(byte[] publicKey, byte[] message, byte[] signature)
  {
    Ed25519PublicKeyParameters ed25519PublicKeyParameters = new(publicKey);
    Ed25519Signer ed25519Signer = new();
    ed25519Signer.Init(forSigning: false, ed25519PublicKeyParameters);
    ed25519Signer.BlockUpdate(message, 0, message.Length);
    return ed25519Signer.VerifySignature(signature);
  }

  internal static WebBotAuthKey Ephemeral(string? keyId)
  {
    byte[] seed = RandomNumberGenerator.GetBytes(SeedLength);
    try
    {
      return new WebBotAuthKey(new Ed25519PrivateKeyParameters(seed), isEphemeral: true, keyId);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(seed);
    }
  }

  internal static bool TryFromPem(string pem, string? keyId, out WebBotAuthKey? webBotAuthKey) =>
    Try(static (pem, keyId) => FromPem(pem, keyId), pem, keyId, out webBotAuthKey);

  internal static bool TryFromPemFile(string path, string? keyId, out WebBotAuthKey? webBotAuthKey) =>
    Try(static (path, keyId) => FromPemFile(path, keyId), path, keyId, out webBotAuthKey);

  internal static bool TryFromJwk(string jwk, string? keyId, out WebBotAuthKey? webBotAuthKey) =>
    Try(static (jwk, keyId) => FromJwk(jwk, keyId), jwk, keyId, out webBotAuthKey);

  internal static WebBotAuthKey FromPem(string pem, string? keyId)
  {
    Ed25519PrivateKeyParameters ed25519PrivateKeyParameters = ReadPem(pem);
    return new WebBotAuthKey(ed25519PrivateKeyParameters, isEphemeral: false, keyId);
  }

  internal static WebBotAuthKey FromPemFile(string path, string? keyId)
  {
    if (!IsPlainPath(path))
    {
      throw new FormatException("WebBotAuthOptions:PrivateKeyPemPath is not a file path.");
    }

    string pem;
    try
    {
      pem = File.ReadAllText(path);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
    {
      throw new FormatException("WebBotAuthOptions:PrivateKeyPemPath must name a readable PEM file.");
    }

    return FromPem(pem, keyId);
  }

  internal static WebBotAuthKey FromJwk(string jwk, string? keyId)
  {
    if (string.IsNullOrWhiteSpace(jwk) || jwk.Length > MaxMaterialChars)
    {
      throw BadJwk();
    }

    byte[]? seed = null;
    try
    {
      using var jsonDocument = JsonDocument.Parse(jwk);
      JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != JsonValueKind.Object
        || !root.TryGetProperty("kty", out JsonElement ktyElement)
        || ktyElement.GetString() != "OKP"
        || !root.TryGetProperty("crv", out JsonElement crvElement)
        || crvElement.GetString() != "Ed25519"
        || !root.TryGetProperty("d", out JsonElement dElement)
        || dElement.GetString() is not string d)
      {
        throw BadJwk();
      }

      seed = Base64Url.DecodeFromChars(d);
      if (seed.Length != SeedLength)
      {
        throw BadJwk();
      }

      Ed25519PrivateKeyParameters ed25519PrivateKeyParameters = new(seed);
      if (root.TryGetProperty("x", out JsonElement xElement)
        && !string.Equals(xElement.GetString(), Base64Url.EncodeToString(ed25519PrivateKeyParameters.GeneratePublicKey().GetEncoded()), StringComparison.Ordinal))
      {
        throw new FormatException("WebBotAuthOptions:PrivateKeyJwk x does not match d.");
      }

      return new WebBotAuthKey(ed25519PrivateKeyParameters, isEphemeral: false, keyId);
    }
    catch (Exception exception) when (exception is FormatException or JsonException or InvalidOperationException or ArgumentException)
    {
      if (exception is FormatException formatException
        && formatException.Message.StartsWith("WebBotAuthOptions:", StringComparison.Ordinal))
      {
        throw;
      }

      throw BadJwk();
    }
    finally
    {
      if (seed is not null)
      {
        CryptographicOperations.ZeroMemory(seed);
      }
    }
  }

  internal static string ThumbprintOf(string publicKeyBase64Url)
  {
    byte[] canonical = Encoding.ASCII.GetBytes("{\"crv\":\"Ed25519\",\"kty\":\"OKP\",\"x\":\"" + publicKeyBase64Url + "\"}");
    return Base64Url.EncodeToString(SHA256.HashData(canonical));
  }

  private static bool Try(Func<string, string?, WebBotAuthKey> parse, string material, string? keyId, out WebBotAuthKey? webBotAuthKey)
  {
    try
    {
      webBotAuthKey = parse(material, keyId);
      return true;
    }
    catch (FormatException)
    {
      webBotAuthKey = null;
      return false;
    }
  }

  private static Ed25519PrivateKeyParameters ReadPem(string pem)
  {
    if (string.IsNullOrWhiteSpace(pem) || pem.Length > MaxMaterialChars || pem.Contains("ENCRYPTED", StringComparison.OrdinalIgnoreCase))
    {
      throw new FormatException("WebBotAuthOptions:PrivateKeyPem must be an unencrypted PKCS#8 Ed25519 private key.");
    }

    try
    {
      using StringReader stringReader = new(pem);
      using PemReader pemReader = new(stringReader);
      object? parsed = pemReader.ReadObject();
      Ed25519PrivateKeyParameters? parsedEd25519PrivateKeyParameters = parsed switch
      {
        Ed25519PrivateKeyParameters directEd25519PrivateKeyParameters => directEd25519PrivateKeyParameters,
        Org.BouncyCastle.Crypto.AsymmetricCipherKeyPair { Private: Ed25519PrivateKeyParameters pairEd25519PrivateKeyParameters } => pairEd25519PrivateKeyParameters,
        _ => null,
      };
      if (parsedEd25519PrivateKeyParameters is null)
      {
        throw new FormatException("WebBotAuthOptions:PrivateKeyPem must be an unencrypted PKCS#8 Ed25519 private key.");
      }

      return parsedEd25519PrivateKeyParameters;
    }
    catch (Exception exception) when (exception is not FormatException)
    {
      throw new FormatException("WebBotAuthOptions:PrivateKeyPem must be an unencrypted PKCS#8 Ed25519 private key.");
    }
  }

  private static bool IsPlainPath(string path) =>
    path.Length is > 0 and <= 1024
    && !path.Contains('\n', StringComparison.Ordinal)
    && !path.Contains('\r', StringComparison.Ordinal)
    && !path.Contains("BEGIN", StringComparison.Ordinal);

  private static FormatException BadJwk() =>
    new("WebBotAuthOptions:PrivateKeyJwk must be an Ed25519 private JWK (kty OKP, crv Ed25519, 32-byte d).");
}

internal sealed record WebBotAuthPublicJwk(string kty, string crv, string x, string kid, string use, string alg);
