#region Purpose
// ASP.NET implementation of IPaymentHttpContext using the ambient HttpContext.
#endregion

#region Design
// Scoped: ties to the request HttpContext from IHttpContextAccessor. Header names come from
// TimeWarp.X402.PaymentHeaders so hosts stay aligned with the protocol constants.
// Platform/payment cluster (not a product slice) — shared by tip and metered paid demos.
#endregion

namespace TimeWarp.Architecture.Payment;

internal sealed class HttpPaymentHttpContext : IPaymentHttpContext
{
  private readonly IHttpContextAccessor AccessorHttpContextAccessor;

  public HttpPaymentHttpContext(IHttpContextAccessor httpContextAccessor)
  {
    AccessorHttpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
  }

  public string? PaymentSignatureHeader
  {
    get
    {
      HttpContext? httpContext = AccessorHttpContextAccessor.HttpContext;
      if (httpContext is null)
      {
        return null;
      }

      return httpContext.Request.Headers.TryGetValue(PaymentHeaders.PaymentSignature, out Microsoft.Extensions.Primitives.StringValues stringValues)
        ? stringValues.ToString()
        : null;
    }
  }

  public void SetPaymentRequiredHeader(string headerValue)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(headerValue);
    HttpContext httpContext = AccessorHttpContextAccessor.HttpContext
      ?? throw new InvalidOperationException("No ambient HttpContext for payment headers.");
    httpContext.Response.Headers[PaymentHeaders.PaymentRequired] = headerValue;
  }

  public void SetPaymentResponseHeader(string headerValue)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(headerValue);
    HttpContext httpContext = AccessorHttpContextAccessor.HttpContext
      ?? throw new InvalidOperationException("No ambient HttpContext for payment headers.");
    httpContext.Response.Headers[PaymentHeaders.PaymentResponse] = headerValue;
  }
}
