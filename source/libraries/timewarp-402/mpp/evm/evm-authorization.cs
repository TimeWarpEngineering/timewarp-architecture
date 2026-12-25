#region Purpose
// Verify an EIP-3009 TransferWithAuthorization and wrap the verified fields for an x402 exact facilitator.
#endregion

#region Design
// draft-evm-charge-00 sections 5.3.1 and 6.2 hash the packed challenge ID and realm.
// wevm/mppx src/evm/Types.ts challengeHash hashes the compact JSON pair instead. Both
// encodings bind the same authenticated fields. The ID commits to resource, token, chain,
// recipient, amount and expiry. Require the signed deadline to match that expiry.
// The Base Sepolia USDC EIP-712 domain is USDC version 2 (mppx src/x402/Assets.ts).
// Only direct ECDSA signatures are supported. No ERC-1271 fallback, exchange withdrawals
// or transfers made by a third party. The facilitator can relay the payer's signed instruction.
// Rebuild the facilitator payload from checked fields so duplicate or extra JSON cannot
// change what is settled. The facilitator never chooses the signer or the payment terms.
#endregion

namespace TimeWarp.X402;

internal sealed record EvmAuthorization(string Payer, long Expires, FacilitatorPaymentRequest FacilitatorPaymentRequest)
{
  private const string DomainName = "USDC";
  private const string DomainVersion = "2";
  private static readonly System.Buffers.SearchValues<char> HexSearchValues = System.Buffers.SearchValues.Create("0123456789abcdefABCDEF");
  private const string Network = "eip155:84532";

  internal static EvmAuthorization? Verify(MppVerificationRequest mppVerificationRequest, DateTimeOffset now)
  {
    MppCredential mppCredential = mppVerificationRequest.MppCredential;
    MppChallenge mppChallenge = mppCredential.MppChallenge;
    JsonElement payloadJsonElement = mppCredential.Payload;
    JsonElement requestJsonElement = mppVerificationRequest.Request;
    string? from = Field(payloadJsonElement, "from");
    string? to = Field(payloadJsonElement, "to");
    string? nonce = Field(payloadJsonElement, "nonce");
    string? signature = Field(payloadJsonElement, "signature");
    string? value = Field(payloadJsonElement, "value");
    string? validAfter = Field(payloadJsonElement, "validAfter");
    string? validBefore = Field(payloadJsonElement, "validBefore");
    if (Field(payloadJsonElement, "type") != EvmChargeOptions.AuthorizationCredentialType
      || from is not { Length: 42 } || !PayToValidator.IsValid(from)
      || to is not { Length: 42 } || !EvmNetworks.IsAddress(to)
      || !string.Equals(to, Field(requestJsonElement, "recipient"), StringComparison.OrdinalIgnoreCase)
      || value != Field(requestJsonElement, "amount") || !decimal.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out decimal amount) || amount <= 0
      || !long.TryParse(validAfter, NumberStyles.None, CultureInfo.InvariantCulture, out long after) || after >= now.ToUnixTimeSeconds()
      || !long.TryParse(validBefore, NumberStyles.None, CultureInfo.InvariantCulture, out long before) || before <= now.ToUnixTimeSeconds()
      || !DateTimeOffset.TryParse(mppChallenge.Expires, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset expiry)
      || before != expiry.ToUnixTimeSeconds()
      || nonce is not { Length: 66 } || !EvmNetworks.IsTransactionHash(nonce)
      || signature is not { Length: 132 } || !signature.StartsWith("0x", StringComparison.Ordinal) || signature.AsSpan(2).ContainsAnyExcept(HexSearchValues)
      || (mppCredential.Source is not null && !string.Equals(mppCredential.Source, $"did:pkh:{Network}:{from}", StringComparison.OrdinalIgnoreCase)))
    {
      return null;
    }

    byte[] nonceBytes = Convert.FromHexString(nonce.AsSpan(2));
    if (!nonceBytes.AsSpan().SequenceEqual(Hash(mppChallenge.Id + mppChallenge.Realm))
      && !nonceBytes.AsSpan().SequenceEqual(Hash(new JsonArray(mppChallenge.Id, mppChallenge.Realm).ToJsonString())))
    {
      return null;
    }

    byte[] domain = Hash([
      .. Hash("EIP712Domain(string name,string version,uint256 chainId,address verifyingContract)"),
      .. Hash(DomainName), .. Hash(DomainVersion), .. Word(EvmNetworks.BaseSepoliaChainId), .. Address(EvmNetworks.BaseSepoliaUsdc)]);
    byte[] message = Hash([
      .. Hash("TransferWithAuthorization(address from,address to,uint256 value,uint256 validAfter,uint256 validBefore,bytes32 nonce)"),
      .. Address(from), .. Address(to), .. Word(new BigInteger(amount)), .. Word(after), .. Word(before), .. nonceBytes]);
    byte[] digest = Hash([0x19, 0x01, .. domain, .. message]);
    byte[] bytes = Convert.FromHexString(signature.AsSpan(2));
    if (bytes[64] is not (27 or 28)
      || !NBitcoin.Secp256k1.SecpRecoverableECDSASignature.TryCreateFromCompact(bytes.AsSpan(0, 64), bytes[64] - 27, out NBitcoin.Secp256k1.SecpRecoverableECDSASignature? secpRecoverableEcdsaSignature)
      || !NBitcoin.Secp256k1.ECPubKey.TryRecover(NBitcoin.Secp256k1.Context.Instance, secpRecoverableEcdsaSignature, digest, out NBitcoin.Secp256k1.ECPubKey? ecPubKey)
      || !Hash(ecPubKey.ToBytes(false)[1..]).AsSpan(12).SequenceEqual(Convert.FromHexString(from.AsSpan(2))))
    {
      return null;
    }

    JsonObject requirementsJsonObject = new()
    {
      ["scheme"] = "exact", ["network"] = Network, ["asset"] = EvmNetworks.BaseSepoliaUsdc,
      ["amount"] = value, ["payTo"] = to, ["maxTimeoutSeconds"] = before - mppVerificationRequest.IssuedAt.ToUnixTimeSeconds(),
      ["extra"] = new JsonObject { ["name"] = DomainName, ["version"] = DomainVersion, ["assetTransferMethod"] = "eip3009" },
    };
    JsonObject authorizationJsonObject = new()
    {
      ["from"] = from, ["to"] = to, ["value"] = value, ["validAfter"] = validAfter, ["validBefore"] = validBefore, ["nonce"] = nonce,
    };
    JsonObject paymentJsonObject = new()
    {
      ["x402Version"] = 2, ["accepted"] = requirementsJsonObject,
      ["payload"] = new JsonObject { ["authorization"] = authorizationJsonObject, ["signature"] = signature },
    };
    return new EvmAuthorization(from, before, new FacilitatorPaymentRequest
    {
      PaymentPayload = JsonElement.Parse(paymentJsonObject.ToJsonString()),
      PaymentRequirements = JsonElement.Parse(requirementsJsonObject.ToJsonString()),
    });
  }

  internal static string? Field(JsonElement jsonElement, string name) =>
    jsonElement.ValueKind == JsonValueKind.Object && jsonElement.TryGetProperty(name, out JsonElement fieldJsonElement)
      && fieldJsonElement.ValueKind == JsonValueKind.String ? fieldJsonElement.GetString() : null;

  private static byte[] Address(string address) => [.. new byte[12], .. Convert.FromHexString(address.AsSpan(2))];

  private static byte[] Word(BigInteger numberBigInteger)
  {
    byte[] bytes = numberBigInteger.ToByteArray(isUnsigned: true, isBigEndian: true);
    return [.. new byte[32 - bytes.Length], .. bytes];
  }

  private static byte[] Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));

  private static byte[] Hash(byte[] input)
  {
    Org.BouncyCastle.Crypto.Digests.KeccakDigest keccakDigest = new(256);
    keccakDigest.BlockUpdate(input, 0, input.Length);
    byte[] output = new byte[32];
    keccakDigest.DoFinal(output, 0);
    return output;
  }
}
