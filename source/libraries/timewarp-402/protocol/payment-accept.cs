#region Purpose
// One accepted payment method advertised inside a PAYMENT-REQUIRED challenge.
#endregion
#region Design
// PayTo: EVM receive address for the payment (public; never a private key).
#endregion

namespace TimeWarp.X402;

using System.Text.Json.Serialization;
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

  [JsonPropertyName("maxTimeoutSeconds")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public int? MaxTimeoutSeconds { get; init; }
}
