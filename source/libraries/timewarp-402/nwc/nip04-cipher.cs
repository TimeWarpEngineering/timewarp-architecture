#region Purpose
// NIP-04 encrypted content: AES-256-CBC keyed by the ECDH shared x coordinate, written as base64(ciphertext)?iv=base64(iv).
#endregion

#region Design
// The legacy NWC encryption, kept because NIP-47 makes it the default when a wallet's info event
// names no encryption. The key is the raw shared x (NIP-04 does not hash it), the IV is 16 random
// bytes, and padding is PKCS7. There is no MAC, which is why NwcClient also checks the wallet's
// signature on every response event. Decrypt returns null on any malformed payload or padding
// failure rather than throwing, so a relay cannot crash the caller with bad content.
#endregion

namespace TimeWarp.X402;

public static class Nip04Cipher
{
  private const string IvSeparator = "?iv=";

  private const int IvLength = 16;

  public static string Encrypt(ReadOnlySpan<byte> secretKey, ReadOnlySpan<byte> peerPublicKey, string plaintext, ReadOnlySpan<byte> iv = default)
  {
    ArgumentNullException.ThrowIfNull(plaintext);
    byte[] initializationVector = iv.IsEmpty ? RandomNumberGenerator.GetBytes(IvLength) : iv.ToArray();
    if (initializationVector.Length != IvLength)
    {
      throw new ArgumentException("A NIP-04 IV is 16 bytes.", nameof(iv));
    }

    byte[] key = NostrKeys.SharedX(secretKey, peerPublicKey);
    try
    {
      using var aes = Aes.Create();
      aes.Key = key;
      byte[] ciphertext = aes.EncryptCbc(Encoding.UTF8.GetBytes(plaintext), initializationVector, PaddingMode.PKCS7);
      return Convert.ToBase64String(ciphertext) + IvSeparator + Convert.ToBase64String(initializationVector);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(key);
    }
  }

  public static string? Decrypt(ReadOnlySpan<byte> secretKey, ReadOnlySpan<byte> peerPublicKey, string? payload)
  {
    if (string.IsNullOrEmpty(payload))
    {
      return null;
    }

    int separatorIndex = payload.IndexOf(IvSeparator, StringComparison.Ordinal);
    if (separatorIndex <= 0)
    {
      return null;
    }

    byte[] ciphertext;
    byte[] initializationVector;
    try
    {
      ciphertext = Convert.FromBase64String(payload[..separatorIndex]);
      initializationVector = Convert.FromBase64String(payload[(separatorIndex + IvSeparator.Length)..]);
    }
    catch (FormatException)
    {
      return null;
    }

    if (initializationVector.Length != IvLength || ciphertext.Length == 0 || ciphertext.Length % IvLength != 0)
    {
      return null;
    }

    byte[] key = NostrKeys.SharedX(secretKey, peerPublicKey);
    try
    {
      using var aes = Aes.Create();
      aes.Key = key;
      byte[] plaintext = aes.DecryptCbc(ciphertext, initializationVector, PaddingMode.PKCS7);
      return Encoding.UTF8.GetString(plaintext);
    }
    catch (CryptographicException)
    {
      return null;
    }
    finally
    {
      CryptographicOperations.ZeroMemory(key);
    }
  }
}
