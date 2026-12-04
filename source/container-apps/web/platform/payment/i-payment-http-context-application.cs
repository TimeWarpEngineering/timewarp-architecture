#region Purpose
// Application port for reading PAYMENT-SIGNATURE and writing PAYMENT-REQUIRED / PAYMENT-RESPONSE headers.
#endregion

#region Design
// BaseFastEndpoint maps OneOf success/problem to status + JSON body but does not set custom headers.
// x402 buyers expect PAYMENT-* headers; paid handlers (tip, metered) therefore need a host-facing port.
// Server implementation (HttpPaymentHttpContext) uses IHttpContextAccessor; the application layer
// stays free of ASP.NET types. Free routes never use this port.
//
// Lives in platform/payment (TimeWarp.Architecture.Payment), not a product slice, so
// MeteredCapability and Tip share the port without TWA0009 (task 104-009 / 104-011).
#endregion

namespace TimeWarp.Architecture.Payment;

public interface IPaymentHttpContext
{
  string? PaymentSignatureHeader { get; }

  void SetPaymentRequiredHeader(string headerValue);

  void SetPaymentResponseHeader(string headerValue);
}
