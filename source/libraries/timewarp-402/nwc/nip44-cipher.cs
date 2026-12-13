#region Purpose
// NIP-44 v2 encrypted content: HKDF conversation and message keys, padded ChaCha20, and an HMAC-SHA256 tag.
#endregion

#region Design
// Follows nips/44.md version 2 step by step and is checked against paulmillr/nip44 vectors.
// conversation_key = HKDF-Extract(salt "nip44-v2", shared x). Per message, HKDF-Expand(key,
// nonce, 76) gives chacha_key (32), chacha_nonce (12), hmac_key (32). The plaintext (1..65535
// UTF-8 bytes) is prefixed with its u16 big-endian length and zero-padded to CalcPaddedLength,
// then XORed with ChaCha20 (RFC 8439, counter 0). The BCL ships only the ChaCha20-Poly1305 AEAD,
// whose keystream starts at counter 1, so the raw cipher comes from BouncyCastle's
// ChaCha7539Engine. The tag is HMAC-SHA256(hmac_key, nonce || ciphertext), compared in constant
// time before anything is decrypted. Payload = base64(0x02 || nonce || ciphertext || tag).
// Decrypt returns null on any rule the spec says to reject (a leading '#', a bad length, an
// unknown version, a bad tag, bad padding), so wallet or relay input never throws.
#endregion

namespace TimeWarp.X402;

using ChaCha7539Engine = Org.BouncyCastle.Crypto.Engines.ChaCha7539Engine;
using KeyParameter = Org.BouncyCastle.Crypto.Parameters.KeyParameter;
using ParametersWithIV = Org.BouncyCastle.Crypto.Parameters.ParametersWithIV;

public static class Nip44Cipher
{
  public const byte Version = 2;

  private const int NonceLength = 32;

  private const int MacLength = 32;

  private const int MinPlaintextLength = 1;

  private const int MaxPlaintextLength = 65535;

  private const int MinPayloadLength = 132;

  private const int MaxPayloadLength = 87472;

  private const int MinDecodedLength = 99;

  private const int MaxDecodedLength = 65603;

  private static readonly byte[] Salt = Encoding.UTF8.GetBytes("nip44-v2");

  public static byte[] GetConversationKey(ReadOnlySpan<byte> secretKey, ReadOnlySpan<byte> peerPublicKey)
  {
    byte[] sharedX = NostrKeys.SharedX(secretKey, peerPublicKey);
    try
    {
      return HKDF.Extract(HashAlgorithmName.SHA256, sharedX, Salt);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(sharedX);
    }
  }

  public static int CalcPaddedLength(int unpaddedLength)
  {
    if (unpaddedLength <= 32)
    {
      return 32;
    }

    int nextPower = 1 << (BitOperations.Log2((uint)(unpaddedLength - 1)) + 1);
    int chunk = nextPower <= 256 ? 32 : nextPower / 8;
    return chunk * (((unpaddedLength - 1) / chunk) + 1);
  }

  public static string Encrypt(ReadOnlySpan<byte> conversationKey, string plaintext, ReadOnlySpan<byte> nonce = default)
  {
    ArgumentNullException.ThrowIfNull(plaintext);
    byte[] messageNonce = nonce.IsEmpty ? RandomNumberGenerator.GetBytes(NonceLength) : nonce.ToArray();
    if (messageNonce.Length != NonceLength)
    {
      throw new ArgumentException("A NIP-44 nonce is 32 bytes.", nameof(nonce));
    }

    byte[] plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
    if (plaintextBytes.Length is < MinPlaintextLength or > MaxPlaintextLength)
    {
      throw new ArgumentException("NIP-44 plaintext is 1 to 65535 UTF-8 bytes.", nameof(plaintext));
    }

    byte[] padded = new byte[2 + CalcPaddedLength(plaintextBytes.Length)];
    padded[0] = (byte)(plaintextBytes.Length >> 8);
    padded[1] = (byte)plaintextBytes.Length;
    plaintextBytes.CopyTo(padded, 2);

    (byte[] chaChaKey, byte[] chaChaNonce, byte[] hmacKey) = MessageKeys(conversationKey, messageNonce);
    try
    {
      byte[] ciphertext = ChaCha20(chaChaKey, chaChaNonce, padded);
      byte[] mac = Mac(hmacKey, messageNonce, ciphertext);
      byte[] payload = new byte[1 + NonceLength + ciphertext.Length + MacLength];
      payload[0] = Version;
      messageNonce.CopyTo(payload, 1);
      ciphertext.CopyTo(payload, 1 + NonceLength);
      mac.CopyTo(payload, 1 + NonceLength + ciphertext.Length);
      return Convert.ToBase64String(payload);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(chaChaKey);
      CryptographicOperations.ZeroMemory(hmacKey);
    }
  }

  public static string? Decrypt(ReadOnlySpan<byte> conversationKey, string? payload)
  {
    if (string.IsNullOrEmpty(payload) || payload[0] == '#' || payload.Length is < MinPayloadLength or > MaxPayloadLength)
    {
      return null;
    }

    byte[] decoded;
    try
    {
      decoded = Convert.FromBase64String(payload);
    }
    catch (FormatException)
    {
      return null;
    }

    if (decoded.Length is < MinDecodedLength or > MaxDecodedLength || decoded[0] != Version)
    {
      return null;
    }

    byte[] nonce = decoded[1..(1 + NonceLength)];
    byte[] ciphertext = decoded[(1 + NonceLength)..^MacLength];
    byte[] mac = decoded[^MacLength..];
    (byte[] chaChaKey, byte[] chaChaNonce, byte[] hmacKey) = MessageKeys(conversationKey, nonce);
    try
    {
      if (!CryptographicOperations.FixedTimeEquals(Mac(hmacKey, nonce, ciphertext), mac))
      {
        return null;
      }

      byte[] padded = ChaCha20(chaChaKey, chaChaNonce, ciphertext);
      int unpaddedLength = (padded[0] << 8) | padded[1];
      if (unpaddedLength < MinPlaintextLength
        || padded.Length != 2 + CalcPaddedLength(unpaddedLength)
        || 2 + unpaddedLength > padded.Length)
      {
        return null;
      }

      try
      {
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(padded, 2, unpaddedLength);
      }
      catch (DecoderFallbackException)
      {
        return null;
      }
    }
    finally
    {
      CryptographicOperations.ZeroMemory(chaChaKey);
      CryptographicOperations.ZeroMemory(hmacKey);
    }
  }

  public static (byte[] ChaChaKey, byte[] ChaChaNonce, byte[] HmacKey) MessageKeys(ReadOnlySpan<byte> conversationKey, ReadOnlySpan<byte> nonce)
  {
    if (conversationKey.Length != 32 || nonce.Length != NonceLength)
    {
      throw new ArgumentException("A NIP-44 conversation key and nonce are 32 bytes each.", nameof(conversationKey));
    }

    byte[] keys = HKDF.Expand(HashAlgorithmName.SHA256, conversationKey.ToArray(), 76, nonce.ToArray());
    try
    {
      return (keys[..32], keys[32..44], keys[44..76]);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(keys);
    }
  }

  private static byte[] ChaCha20(byte[] key, byte[] nonce, byte[] input)
  {
    ChaCha7539Engine chaCha7539Engine = new();
    chaCha7539Engine.Init(forEncryption: true, new ParametersWithIV(new KeyParameter(key), nonce));
    byte[] output = new byte[input.Length];
    chaCha7539Engine.ProcessBytes(input, 0, input.Length, output, 0);
    return output;
  }

  private static byte[] Mac(byte[] hmacKey, byte[] nonce, byte[] ciphertext)
  {
    byte[] message = new byte[nonce.Length + ciphertext.Length];
    nonce.CopyTo(message, 0);
    ciphertext.CopyTo(message, nonce.Length);
    return HMACSHA256.HashData(hmacKey, message);
  }
}
