#region Purpose
// A method's charge request: the JSON that goes into the challenge's request param, plus the offer fields discovery lists.
#endregion

#region Design
// Amount is the base-unit integer string (no leading zeros) both in Request and in the OpenAPI
// x-payment-info offer, so the 402 and the discovery document cannot disagree.
#endregion

namespace TimeWarp.X402;

public sealed record MppChargeRequest(JsonObject RequestJsonObject, string Amount, string Currency);
