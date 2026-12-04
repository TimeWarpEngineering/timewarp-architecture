#region Purpose
// Parses a COSE_Key CBOR map (RFC 8152 §7/§13) into the EC2 or RSA fields this verifier supports,
// and builds the corresponding BCL asymmetric algorithm for signature verification.
#endregion

#region Design
// COSE_Key members are integer-keyed, and label -1/-2/-3 mean DIFFERENT things depending on kty
// (EC2: crv/x/y; RSA: n/e/unused) — so member order cannot be assumed and label -1's CBOR TYPE
// (integer for EC2's crv, byte string for RSA's n) is used to disambiguate as each entry is read,
// then the fields are reinterpreted once kty is known. This tolerates any encoder's member order
// (canonical CBOR sorts by key, but this parser does not require it).
// Template posture bounds scope to ES256 (-7, EC2/P-256) and RS256 (-257, RSA) — TryCreateVerifier
// returns false for any other alg, and for a structurally-inconsistent key (e.g. kty=RSA but alg=
// ES256), rather than guessing. ECDsa.Create/RSA.ImportParameters validate the key material itself
// (bad curve point, wrong-length modulus, etc.) and their CryptographicException becomes a false
// return rather than propagating — every failure in this file is a Try* bool, never a throw, so
// WebAuthnRegistration/WebAuthnAuthentication.Verify stay exception-free on the adversarial path.
// RS256 additionally rejects moduli below MinimumRsaModulusBits 2048. RSA.ImportParameters
// imports a structurally valid but weak modulus (for example a 512-bit modulus) with no
// minimum-strength check. Registration only mints a NEW Principal for the presenter, so a
// weak key is self-inflicted (defense-in-depth, not an exploitable gap), but a trust kernel
// shouldn't default to accepting sub-2048-bit RSA keys. The check happens in TryCreateVerifier (not
// TryParse) so a weak key still maps to WebAuthnFailureReason.UnsupportedAlgorithm — the same
// reason an unsupported alg/curve produces — rather than a new reason, since "this key is
// structurally parseable but this verifier will not use it" is the same failure class either way.
// Zero-length Modulus/Exponent are rejected BEFORE any indexing or RSA import. TryParse's RSA
// branch only null-checks the byte strings it reads, so an attacker-supplied key with an empty `n` or
// `e` reaches TryCreateVerifier as a non-null, zero-length byte[]. Two independent crashes were
// possible here before this guard, confirmed on this platform's OpenSSL-backed RSA: an empty
// Modulus made the bit-length helper below index modulus[0] out of range, and — discovered while
// auditing this same neighborhood — RSA.ImportParameters(...) with an empty Exponent (valid
// Modulus) throws IndexOutOfRangeException too, NOT CryptographicException, so it was not caught by
// this method's catch clause either. Both are excluded by the single length check immediately below
// before either the bit-length helper or ImportParameters ever sees the arrays.
// The EC2 path does NOT need the equivalent guard: an empty X/Y ECPoint reaches ECDsa.Create, which
// throws the expected CryptographicException (verified empirically on this platform, both members
// empty and only X empty) — already caught by this method's existing catch clause.
// TryCreateVerifier: Reject empty byte strings before either the bit-length helper or
// ImportParameters dereferences them
// GetModulusBitLength: Exact bit length, ignoring leading zero bytes/bits — COSE/DER-derived moduli
// are not guaranteed to be minimal-length encodings, so `Modulus.Length * 8` alone could
// over-report by up to a byte.
// GetModulusBitLength: Defense-in-depth. TryCreateVerifier's caller-side guard
// above already excludes an empty modulus before calling this method, but this method stays safe to
// call on its own — a zero-length modulus has 0 bits, which is trivially below any minimum, without
// dereferencing modulus[0] on an empty array.
#endregion

namespace TimeWarp.Identity;

internal sealed class CoseKey
{
  private const int LabelKeyType = 1;
  private const int LabelAlgorithm = 3;
  private const int LabelCrvOrN = -1;
  private const int LabelXOrE = -2;
  private const int LabelY = -3;

  private const int KeyTypeEc2 = 2;
  private const int KeyTypeRsa = 3;
  private const int CurveP256 = 1;

  private const int AlgorithmEs256 = -7;
  private const int AlgorithmRs256 = -257;

  private const int MinimumRsaModulusBits = 2048;

  public required int KeyType { get; init; }
  public required int Algorithm { get; init; }
  public byte[]? X { get; init; }
  public byte[]? Y { get; init; }
  public byte[]? Modulus { get; init; }
  public byte[]? Exponent { get; init; }

  public static bool TryParse(CborReader cborReader, out CoseKey? coseKey)
  {
    coseKey = null;

    try
    {
      cborReader.ReadStartMap();

      int? keyType = null;
      int? algorithm = null;
      int? curve = null;
      byte[]? crvOrNBytes = null;
      byte[]? xOrEBytes = null;
      byte[]? yBytes = null;

      while (cborReader.PeekState() != CborReaderState.EndMap)
      {
        int label = cborReader.ReadInt32();
        switch (label)
        {
          case LabelKeyType:
            keyType = cborReader.ReadInt32();
            break;
          case LabelAlgorithm:
            algorithm = cborReader.ReadInt32();
            break;
          case LabelCrvOrN:
            if (cborReader.PeekState() is CborReaderState.UnsignedInteger or CborReaderState.NegativeInteger)
            {
              curve = cborReader.ReadInt32();
            }
            else
            {
              crvOrNBytes = cborReader.ReadByteString();
            }

            break;
          case LabelXOrE:
            xOrEBytes = cborReader.ReadByteString();
            break;
          case LabelY:
            yBytes = cborReader.ReadByteString();
            break;
          default:
            cborReader.SkipValue();
            break;
        }
      }

      cborReader.ReadEndMap();

      if (keyType is null || algorithm is null) return false;

      if (keyType == KeyTypeEc2)
      {
        if (curve != CurveP256 || xOrEBytes is null || yBytes is null) return false;

        coseKey = new CoseKey { KeyType = keyType.Value, Algorithm = algorithm.Value, X = xOrEBytes, Y = yBytes };
        return true;
      }

      if (keyType == KeyTypeRsa)
      {
        if (crvOrNBytes is null || xOrEBytes is null) return false;

        coseKey = new CoseKey { KeyType = keyType.Value, Algorithm = algorithm.Value, Modulus = crvOrNBytes, Exponent = xOrEBytes };
        return true;
      }

      return false;
    }
    catch (Exception exception) when (exception is CborContentException or InvalidOperationException)
    {
      coseKey = null;
      return false;
    }
  }

  public bool TryCreateVerifier(out AsymmetricAlgorithm? asymmetricAlgorithm, out HashAlgorithmName hashAlgorithmName)
  {
    asymmetricAlgorithm = null;
    hashAlgorithmName = default;

    try
    {
      if (Algorithm == AlgorithmEs256 && KeyType == KeyTypeEc2 && X is not null && Y is not null)
      {
        ECParameters ecParameters = new()
        {
          Curve = ECCurve.NamedCurves.nistP256,
          Q = new ECPoint { X = X, Y = Y }
        };

        asymmetricAlgorithm = ECDsa.Create(ecParameters);
        hashAlgorithmName = HashAlgorithmName.SHA256;
        return true;
      }

      if (Algorithm == AlgorithmRs256 && KeyType == KeyTypeRsa && Modulus is not null && Exponent is not null)
      {
        if (Modulus.Length == 0 || Exponent.Length == 0) return false;

        if (GetModulusBitLength(Modulus) < MinimumRsaModulusBits) return false;

        var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters { Modulus = Modulus, Exponent = Exponent });
        asymmetricAlgorithm = rsa;
        hashAlgorithmName = HashAlgorithmName.SHA256;
        return true;
      }

      return false;
    }
    catch (CryptographicException)
    {
      asymmetricAlgorithm = null;
      hashAlgorithmName = default;
      return false;
    }
  }

  private static int GetModulusBitLength(byte[] modulus)
  {
    if (modulus.Length == 0) return 0;

    int index = 0;
    while (index < modulus.Length - 1 && modulus[index] == 0) index++;

    int bitLength = (modulus.Length - index) * 8;
    byte leading = modulus[index];
    while (leading != 0 && (leading & 0x80) == 0)
    {
      bitLength--;
      leading <<= 1;
    }

    return bitLength;
  }
}
