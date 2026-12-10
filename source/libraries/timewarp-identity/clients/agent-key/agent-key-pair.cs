#region Purpose
// An agent's ECDSA P-256 key pair on the client side of the agent-key ceremony: imports or
// generates the key, exposes the base64url SPKI public key and key id, and signs challenges.
#endregion

#region Design
// Custody stays with the caller. FromPem takes PEM text the agent loaded from wherever it keeps its
// keys; Generate returns a new key the caller persists through ExportPkcs8Pem. This type never reads
// or writes a file.
// Sign is the only signing path: AgentKeyProof.BuildSignedData builds the domain-separated bytes
// AgentKeyProof.Verify checks, and the signature is RFC 3279 DER, the one format the server accepts.
// FromPem runs the server's own key check (AgentPublicKey.TryParse), so a P-384 or RSA key fails
// here with a plain message instead of as a 400 at registration. A PEM that holds only a public key
// fails here too: it could never sign a challenge.
// KeyId is the base64url SHA-256 of the SPKI bytes from AgentPublicKey.TryParse, which is the keyId
// the server returns at registration, so a caller can request a token without storing that response.
// Public members are base64url strings (the wire form) plus ExportSubjectPublicKeyInfo, which
// returns a copy, so no caller can change the bytes the pair signs and identifies with.
#endregion

namespace TimeWarp.Identity;

public sealed class AgentKeyPair : IDisposable
{
  private readonly ECDsa PrivateKeyECDsa;
  private readonly byte[] SpkiBytes;

  private AgentKeyPair(ECDsa privateKeyECDsa, byte[] spkiBytes, byte[] keyIdBytes)
  {
    PrivateKeyECDsa = privateKeyECDsa;
    SpkiBytes = spkiBytes;
    PublicKey = Base64Url.EncodeToString(spkiBytes);
    KeyId = Base64Url.EncodeToString(keyIdBytes);
  }

  public string PublicKey { get; }

  public string KeyId { get; }

  public static AgentKeyPair Generate() => Create(ECDsa.Create(ECCurve.NamedCurves.nistP256));

  public static AgentKeyPair FromPem(string pem)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(pem);

    var ecdsa = ECDsa.Create();
    try
    {
      ecdsa.ImportFromPem(pem);
      _ = ecdsa.ExportParameters(includePrivateParameters: true);
    }
    catch (CryptographicException cryptographicException)
    {
      ecdsa.Dispose();
      throw new ArgumentException("The PEM does not hold an ECDSA private key.", nameof(pem), cryptographicException);
    }
    catch (ArgumentException argumentException)
    {
      ecdsa.Dispose();
      throw new ArgumentException("The PEM does not hold an ECDSA private key.", nameof(pem), argumentException);
    }

    return Create(ecdsa);
  }

  public byte[] ExportSubjectPublicKeyInfo() => [.. SpkiBytes];

  public string ExportPkcs8Pem() => PrivateKeyECDsa.ExportPkcs8PrivateKeyPem();

  public byte[] Sign(AgentKeyCeremonyType agentKeyCeremonyType, byte[] challenge)
  {
    ArgumentNullException.ThrowIfNull(challenge);

    byte[] signedData = AgentKeyProof.BuildSignedData(agentKeyCeremonyType, challenge);
    return PrivateKeyECDsa.SignData(signedData, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
  }

  public void Dispose() => PrivateKeyECDsa.Dispose();

  private static AgentKeyPair Create(ECDsa ecdsa)
  {
    byte[] spkiBytes = ecdsa.ExportSubjectPublicKeyInfo();
    if (!AgentPublicKey.TryParse(spkiBytes, out byte[] keyIdBytes))
    {
      ecdsa.Dispose();
      throw new ArgumentException("The agent key must be an ECDSA P-256 key.", nameof(ecdsa));
    }

    return new AgentKeyPair(ecdsa, spkiBytes, keyIdBytes);
  }
}
