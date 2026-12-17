#region Purpose
// One accepted payment method advertised inside a PAYMENT-REQUIRED challenge.
#endregion
#region Design
// PayTo: the public receive identifier for the payment (an EVM address on eip155, a Lightning
// Address or the invoice on bip122); never a private key.
// Amount: the price in the asset's atomic units (millisatoshis on bip122), as x402 v2 names it.
// The eip155 accept leaves it null and keeps the Price string. Extra: scheme-specific data; the
// bip122 exact accept (task 309) carries {paymentMethod: "lightning", invoice: <BOLT11>}.
#endregion

namespace TimeWarp.X402;

public sealed class PaymentAccept
{
  [JsonPropertyName("scheme")]
  public required string Scheme { get; init; }

  [JsonPropertyName("network")]
  public required string Network { get; init; }

  [JsonPropertyName("payTo")]
  public required string PayTo { get; init; }

  [JsonPropertyName("price")]
  public required string Price { get; init; }

  [JsonPropertyName("description")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public string? Description { get; init; }

  [JsonPropertyName("mimeType")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public string? MimeType { get; init; }

  [JsonPropertyName("asset")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public string? Asset { get; init; }

  [JsonPropertyName("amount")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public string? Amount { get; init; }

  [JsonPropertyName("extra")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public JsonObject? ExtraJsonObject { get; init; }

  [JsonPropertyName("maxTimeoutSeconds")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public int? MaxTimeoutSeconds { get; init; }
}
