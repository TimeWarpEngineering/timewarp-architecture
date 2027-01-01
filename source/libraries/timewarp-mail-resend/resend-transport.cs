#region Purpose
// Submit one immutable transactional API payload with a bounded, idempotent replay.
#endregion

#region Design
// Resend retains a key for 24 hours. One replay is immediate for server errors and timeouts.
// Rate limits wait separately. Conflicts go back to the caller without a replay.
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
    string messageId = emailMessage.MessageId ?? $"<{Guid.NewGuid():N}@{fromMailAddress.Host}>";
    string key = Guid.NewGuid().ToString("N");
    byte[] payload = Serialize(emailMessage, fromMailAddress.ToString(), messageId);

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
        return new(EmailSendStatus.Accepted, messageId);
      }
      catch (Exception exception) when (attempt == 0 && !cancellationToken.IsCancellationRequested &&
        exception is OperationCanceledException or TimeoutRejectedException or TimeoutException)
      {
        continue;
      }
    }
  }

  private static byte[] Serialize(EmailMessage emailMessage, string fromMailAddress, string messageId)
  {
    Dictionary<string, string> headers = new(emailMessage.Headers, StringComparer.OrdinalIgnoreCase)
    {
      ["Message-ID"] = messageId,
    };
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
