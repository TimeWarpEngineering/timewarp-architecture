#region Purpose
// JSON shape encoded into the PAYMENT-REQUIRED header (x402 v2).
#endregion

#region Design
// Extensions: the x402 v2 extensions object (task 309). Today it carries only "bazaar" (the
// discovery declaration from BazaarDiscovery); null leaves the member out, so a resource without
// a declaration encodes the same header as before.
#endregion

namespace TimeWarp.X402;

public sealed class PaymentRequiredPayload
{
  [JsonPropertyName("x402Version")]
  public int X402Version { get; init; } = 2;

  [JsonPropertyName("accepts")]
  public required IReadOnlyList<PaymentAccept> Accepts { get; init; }

  [JsonPropertyName("resource")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public PaymentResource? PaymentResource { get; init; }

  [JsonPropertyName("extensions")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public JsonObject? ExtensionsJsonObject { get; init; }
}

public sealed class PaymentResource
{
  [JsonPropertyName("url")]
  public required string Path { get; init; }

  [JsonPropertyName("description")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public string? Description { get; init; }
}
