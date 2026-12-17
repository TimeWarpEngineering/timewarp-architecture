#region Purpose
// ASP.NET implementation of IPaymentHttpContext using the ambient HttpContext.
#endregion

#region Design
// Scoped: ties to the request HttpContext from IHttpContextAccessor. Header names come from
// TimeWarp.X402.PaymentHeaders so hosts stay aligned with the protocol constants.
// Platform/payment cluster (not a product slice) — shared by tip and metered paid demos.
// The MPP credential is read from Payment-Authorization first, then from Authorization only when
// its scheme is Payment (a Bearer or DPoP value there belongs to the agent-token scheme).
// PaymentRealm is the forwarded public authority (PublicRequestOrigin), else the request host.
// PaymentOrigin is the same origin with its scheme, else the request's scheme and host.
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

  public PaymentCredentials PaymentCredentials
  {
    get
    {
      HttpContext? httpContext = AccessorHttpContextAccessor.HttpContext;
      if (httpContext is null)
      {
        return new PaymentCredentials(null, null);
      }

      string? paymentAuthorization = httpContext.Request.Headers[MppHeaders.PaymentAuthorization].ToString();
      if (string.IsNullOrWhiteSpace(paymentAuthorization))
      {
        string authorization = httpContext.Request.Headers.Authorization.ToString();
        paymentAuthorization = authorization.StartsWith(MppHeaders.Scheme + " ", StringComparison.OrdinalIgnoreCase)
          ? authorization
          : null;
      }

      return new PaymentCredentials(PaymentSignatureHeader, paymentAuthorization);
    }
  }

  public string PaymentRealm
  {
    get
    {
      HttpContext? httpContext = AccessorHttpContextAccessor.HttpContext;
      if (httpContext is null)
      {
        return "localhost";
      }

      return PublicRequestOrigin.Resolve(httpContext.Request)?.Authority
        ?? httpContext.Request.Host.Value
        ?? "localhost";
    }
  }

  public string PaymentOrigin
  {
    get
    {
      HttpContext? httpContext = AccessorHttpContextAccessor.HttpContext;
      if (httpContext is null)
      {
        return "http://localhost";
      }

      Uri? publicOriginUri = PublicRequestOrigin.Resolve(httpContext.Request);
      return publicOriginUri is not null
        ? publicOriginUri.GetLeftPart(UriPartial.Authority)
        : httpContext.Request.Scheme + "://" + (httpContext.Request.Host.Value ?? "localhost");
    }
  }

  public void AddPaymentAuthenticateHeaders(IReadOnlyList<string> headerValues)
  {
    ArgumentNullException.ThrowIfNull(headerValues);
    if (headerValues.Count == 0)
    {
      return;
    }

    HttpContext httpContext = AccessorHttpContextAccessor.HttpContext
      ?? throw new InvalidOperationException("No ambient HttpContext for payment headers.");
    foreach (string headerValue in headerValues)
    {
      httpContext.Response.Headers.Append(MppHeaders.WwwAuthenticate, headerValue);
    }

    httpContext.Response.Headers.CacheControl = "no-store";
  }

  public void SetPaymentReceiptHeader(string headerValue)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(headerValue);
    HttpContext httpContext = AccessorHttpContextAccessor.HttpContext
      ?? throw new InvalidOperationException("No ambient HttpContext for payment headers.");
    httpContext.Response.Headers[MppHeaders.PaymentReceipt] = headerValue;
    httpContext.Response.Headers.CacheControl = "private";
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
