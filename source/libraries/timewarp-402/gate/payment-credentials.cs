#region Purpose
// The payment credentials a request may carry: the x402 PAYMENT-SIGNATURE value and the MPP Payment credential.
#endregion

#region Design
// PaymentAuthorization is the whole field value ("Payment <base64url>") read from Authorization
// when its scheme is Payment, or from Payment-Authorization. Hosts read the fields; the gate
// stays free of ASP.NET. A request with only a signature is the x402 path exactly as before.
#endregion

namespace TimeWarp.X402;

public sealed record PaymentCredentials(string? PaymentSignatureHeader, string? PaymentAuthorization);
