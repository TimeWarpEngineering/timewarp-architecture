#region Purpose
// Ephemeral Base Sepolia buyer for the library and HTTP suites. Sign the wallet message independently of server code.
#endregion

namespace TimeWarp.Architecture.Testing;

#if !TIMEWARP_402_TESTS
public static partial class EvmTestWallet
#else
internal static partial class EvmTestWallet
#endif
{
  private static readonly byte[] Secret = RandomNumberGenerator.GetBytes(32);

  public static string Payer { get; } = GetPayer();

  private static string GetPayer()
  {
    using NBitcoin.Secp256k1.ECPrivKey ecPrivKey = NBitcoin.Secp256k1.Context.Instance.CreateECPrivKey(Secret);
    return "0x" + Hash(ecPrivKey.CreatePubKey().ToBytes(false)[1..])[24..];
  }

  public static string Credential(MppChallenge mppChallenge, bool sdk = false, bool wrongSigner = false,
    long chainId = 84532, string token = EvmNetworks.BaseSepoliaUsdc, long? deadline = null,
    string? payTo = null, string? value = null)
  {
    ArgumentNullException.ThrowIfNull(mppChallenge);
    using System.Text.Json.JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
    string recipient = payTo ?? requestJsonDocument.RootElement.GetProperty("recipient").GetString()!;
    string amount = value ?? requestJsonDocument.RootElement.GetProperty("amount").GetString()!;
    long expiry = deadline ?? DateTimeOffset.Parse(mppChallenge.Expires!, CultureInfo.InvariantCulture).ToUnixTimeSeconds();
    string nonce = Hash(sdk ? $"[\"{mppChallenge.Id}\",\"{mppChallenge.Realm}\"]" : mppChallenge.Id + mppChallenge.Realm);
    string domain = Hash(Convert.FromHexString(
      Hash("EIP712Domain(string name,string version,uint256 chainId,address verifyingContract)") +
      Hash("USDC") + Hash("2") + Word(chainId) + token[2..].PadLeft(64, '0')));
    string message = Hash(Convert.FromHexString(
      Hash("TransferWithAuthorization(address from,address to,uint256 value,uint256 validAfter,uint256 validBefore,bytes32 nonce)") +
      Payer[2..].PadLeft(64, '0') + recipient[2..].PadLeft(64, '0') + Word(long.Parse(amount, CultureInfo.InvariantCulture)) +
      Word(0) + Word(expiry) + nonce));
    byte[] digest = Convert.FromHexString(Hash(Convert.FromHexString("1901" + domain + message)));
    using NBitcoin.Secp256k1.ECPrivKey ecPrivKey = NBitcoin.Secp256k1.Context.Instance.CreateECPrivKey(wrongSigner ? RandomNumberGenerator.GetBytes(32) : Secret);
    if (!ecPrivKey.TrySignRecoverable(digest, out NBitcoin.Secp256k1.SecpRecoverableECDSASignature? secpRecoverableEcdsaSignature) || secpRecoverableEcdsaSignature is null)
    {
      throw new InvalidOperationException();
    }

    byte[] signature = new byte[65];
    secpRecoverableEcdsaSignature.WriteToSpanCompact(signature.AsSpan(0, 64), out int recovery);
    signature[64] = (byte)(27 + recovery);
    return MppCredential.Encode(mppChallenge, new JsonObject
    {
      ["type"] = "authorization", ["from"] = Payer, ["to"] = recipient, ["value"] = amount,
      ["validAfter"] = "0", ["validBefore"] = expiry.ToString(CultureInfo.InvariantCulture),
      ["nonce"] = "0x" + nonce, ["signature"] = "0x" + Convert.ToHexStringLower(signature),
    }, "did:pkh:eip155:84532:" + Payer);
  }

  public static MppChallenge Challenge(HttpResponseMessage httpResponseMessage)
  {
    ArgumentNullException.ThrowIfNull(httpResponseMessage);
    string header = httpResponseMessage.Headers.NonValidated[MppHeaders.WwwAuthenticate]
      .Single(static value => value.StartsWith("Payment ", StringComparison.Ordinal) && value.Contains("method=\"evm\"", StringComparison.Ordinal));
    JsonObject parametersJsonObject = new();
    foreach (Match match in AuthParamRegex().Matches(header))
    {
      parametersJsonObject[match.Groups[1].Value] = Regex.Unescape(match.Groups[2].Value);
    }

    return MppChallenge.TryRead(System.Text.Json.JsonElement.Parse(parametersJsonObject.ToJsonString()))!;
  }

  [GeneratedRegex(@"(\w+)=""((?:[^""\\]|\\.)*)""", RegexOptions.CultureInvariant)]
  private static partial Regex AuthParamRegex();

  private static string Word(long number) => number.ToString("x64", CultureInfo.InvariantCulture);

  private static string Hash(string value) => Hash(Encoding.UTF8.GetBytes(value));

  private static string Hash(byte[] bytes)
  {
    Org.BouncyCastle.Crypto.Digests.KeccakDigest keccakDigest = new(256);
    keccakDigest.BlockUpdate(bytes, 0, bytes.Length);
    byte[] result = new byte[32];
    keccakDigest.DoFinal(result, 0);
    return Convert.ToHexStringLower(result);
  }
}
