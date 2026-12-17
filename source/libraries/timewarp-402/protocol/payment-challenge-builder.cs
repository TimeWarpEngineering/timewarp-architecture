#region Purpose
// Builds x402 v2 PAYMENT-REQUIRED header values (Base64 JSON) for configured paid resources.
#endregion

#region Design
// Challenge emission is gated by PaymentConfigEvaluator: callers must not build a challenge when
// status is not Ready (that would 402 a misconfigured surface). Encoding is standard Base64 of
// UTF-8 JSON — matches @x402/fetch buyer expectations used by the timewarp-software tip jar.
// Free routes must never call this builder.
// Task 309: the payload carries extensions.bazaar when the options have a BazaarDiscovery, and
// resource.url is absolute when they have a ResourceOrigin. Build stays synchronous and offers
// only the configured eip155 accept; PaymentGate appends the bip122 Lightning accept (which needs
// a wallet round trip) with WithAccept, only on a 402.
#endregion

namespace TimeWarp.X402;

public static class PaymentChallengeBuilder
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new()
  {
    PropertyNamingPolicy = null,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
  };

  public static (PaymentRequiredPayload Payload, string HeaderValue) Build(PaymentOptions paymentOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);

    PaymentConfigEvaluation paymentConfigEvaluation = PaymentConfigEvaluator.Evaluate(paymentOptions);
    if (paymentConfigEvaluation.PaymentConfigStatus != PaymentConfigStatus.Ready)
    {
      throw new InvalidOperationException(
        $"Cannot build payment challenge when config is {paymentConfigEvaluation.PaymentConfigStatus}: {paymentConfigEvaluation.Message}");
    }

    PaymentRequiredPayload paymentRequiredPayload = new()
    {
      X402Version = paymentOptions.X402Version,
      Accepts =
      [
        new PaymentAccept
        {
          Scheme = paymentOptions.Scheme,
          Network = paymentOptions.Network,
          PayTo = paymentOptions.PayTo,
          Price = paymentOptions.Price,
          Description = paymentOptions.Description,
          MimeType = paymentOptions.MimeType,
          Asset = paymentOptions.Asset,
        },
      ],
      PaymentResource = new PaymentResource
      {
        Path = string.IsNullOrWhiteSpace(paymentOptions.ResourceOrigin)
          ? paymentOptions.Resource
          : paymentOptions.ResourceOrigin.TrimEnd('/') + paymentOptions.Resource,
        Description = paymentOptions.Description,
      },
      ExtensionsJsonObject = paymentOptions.BazaarDiscovery is null
        ? null
        : new JsonObject { [BazaarDiscovery.ExtensionKey] = paymentOptions.BazaarDiscovery.ToExtensionJsonObject() },
    };

    return (paymentRequiredPayload, EncodeHeaderPayload(paymentRequiredPayload));
  }

  public static (PaymentRequiredPayload Payload, string HeaderValue) WithAccept(PaymentRequiredPayload paymentRequiredPayload, PaymentAccept paymentAccept)
  {
    ArgumentNullException.ThrowIfNull(paymentRequiredPayload);
    ArgumentNullException.ThrowIfNull(paymentAccept);
    PaymentRequiredPayload extendedPaymentRequiredPayload = new()
    {
      X402Version = paymentRequiredPayload.X402Version,
      Accepts = [.. paymentRequiredPayload.Accepts, paymentAccept],
      PaymentResource = paymentRequiredPayload.PaymentResource,
      ExtensionsJsonObject = paymentRequiredPayload.ExtensionsJsonObject,
    };
    return (extendedPaymentRequiredPayload, EncodeHeaderPayload(extendedPaymentRequiredPayload));
  }

  public static string EncodeHeaderPayload<T>(T value)
  {
    string json = JsonSerializer.Serialize(value, JsonSerializerOptions);
    return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
  }

  public static string? TryDecodeHeaderPayload(string? headerValue)
  {
    if (string.IsNullOrWhiteSpace(headerValue))
    {
      return null;
    }

    try
    {
      byte[] bytes = Convert.FromBase64String(headerValue.Trim());
      return Encoding.UTF8.GetString(bytes);
    }
    catch (FormatException)
    {
      return null;
    }
  }
}
