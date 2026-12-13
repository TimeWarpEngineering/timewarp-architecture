#region Purpose
// secp256k1 operations Nostr needs: x-only public key, BIP-340 sign and verify, and the ECDH shared x coordinate.
#endregion

#region Design
// Every curve operation goes through NBitcoin.Secp256k1 (a maintained managed port of
// libsecp256k1); nothing here does point math. Keys and signatures cross this type as bytes or
// lowercase hex so callers never hold a library type. SharedX is the unhashed x coordinate of
// secret * pubkey, which both NIP-04 (as the AES key) and NIP-44 v2 (as the HKDF input) use; the
// peer's 32-byte x-only key is lifted to the even-y point, as BIP-340 keys are. Sign takes the
// 32-byte auxiliary randomness so the BIP-340 vectors can be checked; callers that pass none get
// fresh random bytes. The private key object is disposed (zeroed) after each use.
#endregion

namespace TimeWarp.X402;

using Secp256k1PrivateKey = NBitcoin.Secp256k1.ECPrivKey;
using Secp256k1PublicKey = NBitcoin.Secp256k1.ECPubKey;
using Secp256k1SchnorrSignature = NBitcoin.Secp256k1.SecpSchnorrSignature;
using Secp256k1XOnlyPublicKey = NBitcoin.Secp256k1.ECXOnlyPubKey;

public static class NostrKeys
{
  public const int KeyLength = 32;

  public const int SignatureLength = 64;

  public static bool IsSecretKey(ReadOnlySpan<byte> secretKey)
  {
    if (secretKey.Length != KeyLength || !Secp256k1PrivateKey.TryCreate(secretKey, out Secp256k1PrivateKey? ecPrivKey))
    {
      return false;
    }

    ecPrivKey.Dispose();
    return true;
  }

  public static bool IsPublicKey(ReadOnlySpan<byte> publicKey) =>
    publicKey.Length == KeyLength && Secp256k1XOnlyPublicKey.TryCreate(publicKey, out _);

  public static string GetPublicKeyHex(ReadOnlySpan<byte> secretKey)
  {
    using Secp256k1PrivateKey ecPrivKey = CreatePrivateKey(secretKey);
    return Convert.ToHexStringLower(ecPrivKey.CreateXOnlyPubKey().ToBytes());
  }

  public static byte[] Sign(ReadOnlySpan<byte> secretKey, ReadOnlySpan<byte> message32, ReadOnlySpan<byte> auxiliaryRandom32 = default)
  {
    if (message32.Length != KeyLength)
    {
      throw new ArgumentException("A BIP-340 message is 32 bytes.", nameof(message32));
    }

    byte[] auxiliary = auxiliaryRandom32.IsEmpty ? RandomNumberGenerator.GetBytes(KeyLength) : auxiliaryRandom32.ToArray();
    if (auxiliary.Length != KeyLength)
    {
      throw new ArgumentException("BIP-340 auxiliary randomness is 32 bytes.", nameof(auxiliaryRandom32));
    }

    using Secp256k1PrivateKey ecPrivKey = CreatePrivateKey(secretKey);
    return ecPrivKey.SignBIP340(message32, auxiliary).ToBytes();
  }

  public static bool Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message32, ReadOnlySpan<byte> signature64) =>
    publicKey.Length == KeyLength
      && message32.Length == KeyLength
      && signature64.Length == SignatureLength
      && Secp256k1XOnlyPublicKey.TryCreate(publicKey, out Secp256k1XOnlyPublicKey? ecXOnlyPubKey)
      && Secp256k1SchnorrSignature.TryCreate(signature64, out Secp256k1SchnorrSignature? secpSchnorrSignature)
      && ecXOnlyPubKey.SigVerifyBIP340(secpSchnorrSignature, message32);

  public static byte[] SharedX(ReadOnlySpan<byte> secretKey, ReadOnlySpan<byte> peerPublicKey)
  {
    if (peerPublicKey.Length != KeyLength)
    {
      throw new ArgumentException("A Nostr public key is 32 bytes.", nameof(peerPublicKey));
    }

    Span<byte> compressed = stackalloc byte[KeyLength + 1];
    compressed[0] = 0x02;
    peerPublicKey.CopyTo(compressed[1..]);
    if (!Secp256k1PublicKey.TryCreate(compressed, null, out _, out Secp256k1PublicKey? ecPubKey))
    {
      throw new ArgumentException("The peer public key is not a secp256k1 point.", nameof(peerPublicKey));
    }

    using Secp256k1PrivateKey ecPrivKey = CreatePrivateKey(secretKey);
    byte[] shared = ecPubKey.GetSharedPubkey(ecPrivKey).ToBytes(compressed: true);
    return shared[1..];
  }

  private static Secp256k1PrivateKey CreatePrivateKey(ReadOnlySpan<byte> secretKey)
  {
    if (secretKey.Length != KeyLength || !Secp256k1PrivateKey.TryCreate(secretKey, out Secp256k1PrivateKey? ecPrivKey))
    {
      throw new ArgumentException("The secret key is not a valid secp256k1 scalar.", nameof(secretKey));
    }

    return ecPrivKey;
  }
}
