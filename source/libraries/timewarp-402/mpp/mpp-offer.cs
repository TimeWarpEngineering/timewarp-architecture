#region Purpose
// One payment offer for discovery (draft-payment-discovery-01 x-payment-info): intent, method, amount, currency, description.
#endregion

#region Design
// Amount null means the price is set per request (checkout totals). ToJsonObject writes only
// the members the discovery schema allows (additionalProperties false).
#endregion

namespace TimeWarp.X402;

public sealed record MppOffer(string Intent, string Method, string? Amount, string? Currency, string? Description)
{
  public JsonObject ToJsonObject()
  {
    JsonObject jsonObject = new()
    {
      ["intent"] = Intent,
      ["method"] = Method,
      ["amount"] = Amount is null ? null : JsonValue.Create(Amount),
    };
    if (Currency is not null)
    {
      jsonObject["currency"] = Currency;
    }

    if (!string.IsNullOrWhiteSpace(Description))
    {
      jsonObject["description"] = Description;
    }

    return jsonObject;
  }
}
