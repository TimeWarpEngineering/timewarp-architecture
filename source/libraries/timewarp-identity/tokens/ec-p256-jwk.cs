#region Purpose
// RFC 7517 EC P-256 public JWK and RFC 7638 thumbprint used as a DPoP confirmation key.
#endregion

#region Design
// Thumbprint input is the RFC 7638 canonical JSON member order (crv, kty, x, y) with no
// whitespace. That string is the confirmation value stored on an agent token grant (jkt)
// and compared to the jwk in each DPoP header. Coordinates are the uncompressed
// base64url X and Y from ECParameters; SPKI import goes through AgentPublicKey.TryImport
// so a non-P-256 key is rejected the same way registration rejects it.
#endregion

namespace TimeWarp.Identity;

public sealed class EcP256Jwk
{
  public const string CurveName = "P-256";
  public const string KeyType = "EC";

  private EcP256Jwk(string x, string y, string thumbprint)
  {
    X = x;
    Y = y;
    Thumbprint = thumbprint;
  }

  public string X { get; }

  public string Y { get; }

  public string Thumbprint { get; }

  public static bool TryFromSpki(byte[] spkiDer, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EcP256Jwk? ecP256Jwk)
  {
    ecP256Jwk = null;
    ECDsa? ecdsa = null;
    try
    {
      if (!AgentPublicKey.TryImport(spkiDer, out ecdsa, out bool isP256) || !isP256)
      {
        return false;
      }

      ecP256Jwk = FromParameters(ecdsa.ExportParameters(includePrivateParameters: false));
      return true;
    }
    finally
    {
      ecdsa?.Dispose();
    }
  }

  public static EcP256Jwk FromParameters(ECParameters ecParameters)
  {
    if (ecParameters.Q.X is null || ecParameters.Q.Y is null)
    {
      throw new ArgumentException("EC P-256 parameters must include public coordinates.", nameof(ecParameters));
    }

    string x = Base64Url.EncodeToString(ecParameters.Q.X);
    string y = Base64Url.EncodeToString(ecParameters.Q.Y);
    string canonical = "{\"crv\":\"" + CurveName + "\",\"kty\":\"" + KeyType + "\",\"x\":\"" + x + "\",\"y\":\"" + y + "\"}";
    string thumbprint = Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    return new EcP256Jwk(x, y, thumbprint);
  }

  public JsonObject ToJsonObject() =>
    new()
    {
      ["kty"] = KeyType,
      ["crv"] = CurveName,
      ["x"] = X,
      ["y"] = Y,
    };
}
