#region Purpose
// Submit one immutable transactional API payload with a bounded, idempotent replay.
#endregion

#region Design
// Resend retains a key for 24 hours. One replay is immediate for server errors and timeouts.
// Rate limits wait separately. Conflicts go back to the caller without a replay.
// https://resend.com/changelog/message-id-for-sent-emails documents message_id on GET.
// POST returns a resource id and does not guarantee preservation of a custom Message-ID.
// A failed lookup after acceptance must never cause another send. A send-only key or
// unavailable metadata leaves the wire id unknown.
#endregion

namespace TimeWarp.Mail.Resend;

internal sealed class ResendTransport(HttpClient httpClient, IOptions<MailOptions> mailOptions,
  IOptions<ResendOptions> resendOptions) : ILiveEmailTransport
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new()
  {
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  };

  public bool ManagesUnsubscribe(EmailMessage emailMessage) => false;

  public async Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    MailOptions senderMailOptions = mailOptions.Value;
    ArgumentException.ThrowIfNullOrWhiteSpace(senderMailOptions.FromAddress);
    string? apiKey = resendOptions.Value.ApiKey;
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    System.Net.Mail.MailAddress fromMailAddress = new(senderMailOptions.FromAddress, senderMailOptions.FromDisplayName);
    if (emailMessage.MessageId is not null)
    {
      throw new InvalidOperationException("Resend cannot guarantee preservation of a caller-supplied Message-ID.");
    }

    string key = Guid.NewGuid().ToString("N");
    byte[] payload = Serialize(emailMessage, fromMailAddress.ToString());
    byte[] receipt;

    for (int attempt = 0; ; attempt++)
    {
      cancellationToken.ThrowIfCancellationRequested();
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/emails");
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
      httpRequestMessage.Headers.Add("Idempotency-Key", key);
      httpRequestMessage.Content = new ByteArrayContent(payload);
      httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
      try
      {
        using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
        if (attempt == 0 && (int)httpResponseMessage.StatusCode is >= 500 and < 600)
        {
          continue;
        }

        if (attempt == 0 && httpResponseMessage.StatusCode == HttpStatusCode.TooManyRequests)
        {
          RetryConditionHeaderValue? retryConditionHeaderValue = httpResponseMessage.Headers.RetryAfter;
          TimeSpan delay = retryConditionHeaderValue?.Delta ?? retryConditionHeaderValue?.Date - DateTimeOffset.UtcNow ?? TimeSpan.FromSeconds(1);
          if (delay <= TimeSpan.FromMinutes(1))
          {
            await Task.Delay(delay > TimeSpan.Zero ? delay : TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            continue;
          }
        }

        httpResponseMessage.EnsureSuccessStatusCode();
        receipt = await httpResponseMessage.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        break;
      }
      catch (Exception exception) when (attempt == 0 && !cancellationToken.IsCancellationRequested &&
        exception is OperationCanceledException or TimeoutRejectedException or TimeoutException)
      {
        continue;
      }
    }

    string? messageId = await ReadMessageIdAsync(receipt, apiKey, cancellationToken).ConfigureAwait(false);
    return new(EmailSendStatus.Accepted, messageId);
  }

  private async Task<string?> ReadMessageIdAsync(byte[] receipt, string apiKey, CancellationToken cancellationToken)
  {
    try
    {
      using var sentJsonDocument = JsonDocument.Parse(receipt);
      if (sentJsonDocument.RootElement.ValueKind != JsonValueKind.Object || !sentJsonDocument.RootElement.TryGetProperty("id", out JsonElement id)
        || id.ValueKind != JsonValueKind.String || !id.TryGetGuid(out Guid emailId))
      {
        return null;
      }

      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, $"/emails/{emailId:D}");
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
      if (!httpResponseMessage.IsSuccessStatusCode)
      {
        return null;
      }

      using var emailJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
      return emailJsonDocument.RootElement.ValueKind == JsonValueKind.Object && emailJsonDocument.RootElement.TryGetProperty("message_id", out JsonElement value)
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
      exception is JsonException or HttpRequestException or OperationCanceledException or TimeoutException or Polly.ExecutionRejectedException)
    {
      return null;
    }
  }

  private static byte[] Serialize(EmailMessage emailMessage, string fromMailAddress)
  {
    Dictionary<string, string> headers = new(emailMessage.Headers, StringComparer.OrdinalIgnoreCase);
    if (emailMessage.InReplyTo is not null)
    {
      headers.Add("In-Reply-To", emailMessage.InReplyTo);
    }

    if (!emailMessage.References.IsEmpty)
    {
      headers.Add("References", string.Join(' ', emailMessage.References));
    }

    return JsonSerializer.SerializeToUtf8Bytes(new
    {
      from = fromMailAddress,
      to = new[] { emailMessage.To },
      subject = emailMessage.Subject,
      text = emailMessage.Body,
      html = emailMessage.HtmlBody,
      reply_to = emailMessage.ReplyTo,
      headers,
      attachments = emailMessage.Attachments.IsEmpty ? null : emailMessage.Attachments.Select(emailAttachment => new
      {
        filename = emailAttachment.FileName,
        content_type = emailAttachment.MediaType,
        content_id = emailAttachment.ContentId,
        content = Convert.ToBase64String(emailAttachment.Bytes.AsSpan()),
      }),
    }, JsonSerializerOptions);
  }
}
