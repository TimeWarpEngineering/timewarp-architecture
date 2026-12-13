#region Purpose
// HTTP field names and the auth-scheme token of the Machine Payment Protocol (MPP) Payment scheme.
#endregion

#region Design
// draft-httpauth-payment-01: the challenge rides WWW-Authenticate with scheme Payment, the
// credential rides Authorization (or Payment-Authorization when the challenge names it in its
// header parameter, so a route that already needs Authorization: Bearer can take both), and a
// 2xx carries Payment-Receipt. These sit beside the x402 PaymentHeaders; a 402 carries both.
#endregion

namespace TimeWarp.X402;

public static class MppHeaders
{
  public const string Scheme = "Payment";

  public const string WwwAuthenticate = "WWW-Authenticate";

  public const string Authorization = "Authorization";

  public const string PaymentAuthorization = "Payment-Authorization";

  public const string PaymentReceipt = "Payment-Receipt";

  public const string ChargeIntent = "charge";
}
