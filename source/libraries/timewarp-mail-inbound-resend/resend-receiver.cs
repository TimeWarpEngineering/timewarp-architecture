#region Purpose
// Retrieve the receiving server's evidence and reduce it to inbox inputs without trusting MIME headers.
#endregion

#region Design
// Only a single accepted recipient can identify a reply. The resolver supplies stored facts,
// never the transport or alignment verdicts. SPF is informational. Resend defines DKIM pass
// as aligned and gray as unsigned or misaligned. HTML and attachment bytes stay out of text.
// https://resend.com/docs/api-reference/emails/retrieve-received-email
#endregion

namespace TimeWarp.Mail.Inbound.Resend;

public interface IResendInboxHandler
{
  Task<ReplyBinding?> ResolveAsync(string replyId, string? fromAddrSpec, CancellationToken cancellationToken);
  void Consume(InboxWork inboxWork);
}

public sealed record ReplyBinding(PrincipalId PrincipalId, string RecipientHash, Purpose Purpose,
  VerifiedPrincipalEmail? VerifiedPrincipalEmail);

public sealed class ResendReceiver(HttpClient httpClient, IOptions<ResendInboundOptions> options,
  InboundInbox inboundInbox, IResendInboxHandler resendInboxHandler)
{
  public Task ReplayAsync(CancellationToken cancellationToken = default) =>
    inboundInbox.ReplayWebhook(options.Value.ProviderId,
      inboundDelivery => RetrieveAsync(inboundDelivery.RetrievalId, cancellationToken), resendInboxHandler.Consume);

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
    string? replyId = ReplyId(receivedEmail.To);
    ReplyBinding? replyBinding = replyId is null ? null :
      await resendInboxHandler.ResolveAsync(replyId, from, cancellationToken).ConfigureAwait(false);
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
      TokenState = replyId is null ? TokenState.Absent : replyBinding is null ? TokenState.Invalid : TokenState.Authentic,
      TokenPrincipalId = replyBinding?.PrincipalId,
      TokenRecipientHash = replyBinding?.RecipientHash,
      Purpose = replyBinding?.Purpose ?? Purpose.None,
      VerifiedPrincipalEmail = replyBinding?.VerifiedPrincipalEmail,
    };
    return new InboundMessage(receivedEmail.MessageId, receivedEmail.Text, decision,
      receivedEmail.Attachments?.Select(attachment => attachment.Id).ToArray() ?? [])
    {
      Spf = receivedEmail.Authentication?.Spf,
    };
  }

  private static string? ReplyId(string[]? recipients)
  {
    if (recipients is not [string recipient] || !recipient.StartsWith("reply+", StringComparison.OrdinalIgnoreCase) ||
        recipient.IndexOf('@', StringComparison.Ordinal) != 32 || recipient.LastIndexOf('@', StringComparison.Ordinal) != 32 ||
        recipient.Length <= 33)
    {
      return null;
    }

    string id = recipient[6..32].ToUpperInvariant();
    return id.All(character => character is >= 'A' and <= 'Z' or >= '2' and <= '7') ? id : null;
  }

  private sealed record ReceivedEmail(string Id, string? From, string[]? To, string? Text,
    [property: JsonPropertyName("message_id")] string? MessageId, Authentication? Authentication, Attachment[]? Attachments);
  private sealed record Authentication(string? Spf, string? Dkim, string? Dmarc);
  private sealed record Attachment(string Id);
}
