#region Purpose
// Retrieve the receiving server's evidence and reduce it to inbox inputs without trusting MIME headers.
#endregion

#region Design
// Only a single accepted recipient can identify a reply. The inbox binds the delivered local part.
// The host supplies verified sender credentials,
// never the transport or alignment verdicts. SPF is informational. Resend defines DKIM pass
// as aligned and gray as unsigned or misaligned. HTML and attachment bytes stay out of text.
// https://resend.com/docs/api-reference/emails/retrieve-received-email
#endregion

namespace TimeWarp.Mail.Inbound.Resend;

public interface IResendInboxHandler
{
  Task<VerifiedPrincipalEmail?> ResolveAsync(string fromAddrSpec, CancellationToken cancellationToken);
  bool Authorize(PrincipalId principalId, ReplyBinding replyBinding);
  void Consume(InboxWork inboxWork);
}

public sealed class ResendReceiver(HttpClient httpClient, IOptions<ResendInboundOptions> options,
  InboundInbox inboundInbox, IResendInboxHandler resendInboxHandler)
{
  public Task ReplayAsync(CancellationToken cancellationToken = default) =>
    inboundInbox.ReplayWebhook(options.Value.ProviderId,
      inboundDelivery => RetrieveAsync(inboundDelivery.RetrievalId, cancellationToken), resendInboxHandler.Consume,
      resendInboxHandler.Authorize);

  public async Task<InboundMessage> RetrieveAsync(string emailId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(emailId);
    string? apiKey = options.Value.ApiKey;
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get,
      $"emails/receiving/{Uri.EscapeDataString(emailId)}?html_format=cid");
    httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    httpResponseMessage.EnsureSuccessStatusCode();
    ReceivedEmail? receivedEmail = await httpResponseMessage.Content.ReadFromJsonAsync<ReceivedEmail>(cancellationToken).ConfigureAwait(false);
    if (receivedEmail is null || receivedEmail.Id != emailId)
    {
      throw new JsonException("The receiving response did not identify the requested email.");
    }

    string? from = MimeKit.MailboxAddress.TryParse(receivedEmail.From ?? "", out MimeKit.MailboxAddress? mailboxAddress)
      ? mailboxAddress.Address : null;
    string? localPart = DeliveredLocalPart(receivedEmail.To);
    Decision decision = new()
    {
      Provenance = Provenance.Webhook,
      TransportAuthenticated = true,
      AlignedFromAddrSpec = from,
      DkimAlignment = receivedEmail.Authentication?.Dkim switch
      {
        "pass" => DkimAlignment.Pass,
        "gray" => DkimAlignment.Gray,
        "fail" => DkimAlignment.Fail,
        "missing" => DkimAlignment.Missing,
        _ => DkimAlignment.Unavailable,
      },
      DmarcVerdict = receivedEmail.Authentication?.Dmarc switch
      {
        "pass" => DmarcVerdict.Pass,
        "gray" => DmarcVerdict.Gray,
        "fail" => DmarcVerdict.Fail,
        "missing" => DmarcVerdict.Missing,
        _ => DmarcVerdict.Unavailable,
      },
      TokenState = TokenState.Absent,
      Purpose = Purpose.None,
      VerifiedPrincipalEmail = localPart is null || from is null ? null :
        await resendInboxHandler.ResolveAsync(from, cancellationToken).ConfigureAwait(false),
    };
    return new InboundMessage(receivedEmail.MessageId, receivedEmail.Text, decision,
      receivedEmail.Attachments?.Select(attachment => attachment.Id).ToArray() ?? [], localPart)
    {
      Spf = receivedEmail.Authentication?.Spf,
    };
  }

  private static string? DeliveredLocalPart(string[]? recipients)
  {
    if (recipients is not [string recipient] || !recipient.StartsWith("reply+", StringComparison.OrdinalIgnoreCase) ||
        recipient.IndexOf('@', StringComparison.Ordinal) != 32 || recipient.LastIndexOf('@', StringComparison.Ordinal) != 32 ||
        recipient.Length <= 33)
    {
      return null;
    }

    string id = recipient[6..32].ToUpperInvariant();
    return id.All(character => character is >= 'A' and <= 'Z' or >= '2' and <= '7') ? recipient[..32] : null;
  }

  private sealed record ReceivedEmail(string Id, string? From, string[]? To, string? Text,
    [property: JsonPropertyName("message_id")] string? MessageId, Authentication? Authentication, Attachment[]? Attachments);
  private sealed record Authentication(string? Spf, string? Dkim, string? Dmarc);
  private sealed record Attachment(string Id);
}
