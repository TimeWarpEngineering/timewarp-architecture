#region Purpose
// Application port for reading payment credentials and writing the x402 and MPP payment headers.
#endregion

#region Design
// BaseFastEndpoint maps OneOf success/problem to status + JSON body but does not set custom headers.
// x402 buyers expect PAYMENT-* headers; paid handlers (tip, metered) therefore need a host-facing port.
// Server implementation (HttpPaymentHttpContext) uses IHttpContextAccessor; the application layer
// stays free of ASP.NET types. Free routes never use this port.
//
// Lives in platform/payment (TimeWarp.Architecture.Payment), not a product slice, so
// MeteredCapability and Tip share the port without TWA0009 (task 104-009 / 104-011).
//
// MPP (task 575-007): PaymentCredentials carries the PAYMENT-SIGNATURE value and the Payment
// credential (Payment-Authorization, else Authorization when its scheme is Payment).
// PaymentRealm is the public host the challenge names. AddPaymentAuthenticateHeaders appends one
// WWW-Authenticate value per MPP challenge and marks the 402 Cache-Control: no-store;
// SetPaymentReceiptHeader writes Payment-Receipt and Cache-Control: private
// (draft-httpauth-payment-01 section 11.11).
// PaymentOrigin (task 309) is the public origin (scheme and authority, no trailing slash) of the
// same host, which makes an x402 challenge's resource.url absolute for Bazaar.
#endregion

namespace TimeWarp.Architecture.Payment;

public interface IPaymentHttpContext
{
  string? PaymentSignatureHeader { get; }

  PaymentCredentials PaymentCredentials { get; }

  string PaymentRealm { get; }

  string PaymentOrigin { get; }

  void SetPaymentRequiredHeader(string headerValue);

  void SetPaymentResponseHeader(string headerValue);

  void AddPaymentAuthenticateHeaders(IReadOnlyList<string> headerValues);

  void SetPaymentReceiptHeader(string headerValue);
}
