#region Purpose
// Authenticate an email.received POST and commit its retrieval job before returning HTTP 200.
#endregion

#region Design
// The host supplies the untouched body and Svix headers. A failed transaction propagates to
// the host as a retryable failure. Volatile storage cannot acknowledge a delivery.
#endregion

namespace TimeWarp.Mail.Inbound.Resend;

public sealed class ResendInboundWebhook(InboundInbox inboundInbox, IOptions<ResendInboundOptions> options)
{
  public HttpStatusCode Handle(ReadOnlyMemory<byte> rawBody, string svixId, string svixTimestamp, string svixSignature)
  {
    if (!SvixSignature.Verify(options.Value.WebhookSecret, rawBody.Span, svixId, svixTimestamp, svixSignature))
    {
      return HttpStatusCode.Unauthorized;
    }

    string? emailId;
    try
    {
      using var jsonDocument = JsonDocument.Parse(rawBody);
      JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out JsonElement type) ||
          type.ValueKind != JsonValueKind.String || !type.ValueEquals("email.received") || !root.TryGetProperty("data", out JsonElement data) ||
          data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("email_id", out JsonElement id) ||
          id.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(emailId = id.GetString()) || emailId is "." or "..")
      {
        return HttpStatusCode.BadRequest;
      }
    }
    catch (JsonException)
    {
      return HttpStatusCode.BadRequest;
    }

    var inboundDelivery = InboundDelivery.Webhook(options.Value.ProviderId, svixId, emailId);
    return inboundInbox.IsDurable && inboundInbox.Accept(inboundDelivery, true)
      ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable;
  }
}
