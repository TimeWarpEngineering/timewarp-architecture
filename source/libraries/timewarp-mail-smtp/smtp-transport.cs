#region Purpose
// Encode a single MIME message and submit it once over authenticated TLS or a trusted TLS relay.
#endregion

#region Design
// Supply the envelope explicitly so caller headers cannot expand the recipient list.
// MailKit hides Resent-Bcc and owns the MIME body headers during serialization.
// Refuse fields the transport owns before opening a connection.
#endregion

namespace TimeWarp.Mail.Smtp;

internal sealed class SmtpTransport(IOptions<MailOptions> mailOptions, IOptions<SmtpOptions> smtpOptions) : ILiveEmailTransport
{
  public bool ManagesUnsubscribe(EmailMessage emailMessage) => false;

  public async Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    MailOptions senderMailOptions = mailOptions.Value;
    SmtpOptions relaySmtpOptions = smtpOptions.Value;
    ArgumentException.ThrowIfNullOrWhiteSpace(senderMailOptions.FromAddress);
    ArgumentException.ThrowIfNullOrWhiteSpace(relaySmtpOptions.Host);
    MailboxAddress fromMailboxAddress = new(senderMailOptions.FromDisplayName, senderMailOptions.FromAddress);
    MailboxAddress toMailboxAddress = new(null, emailMessage.To);
    string messageId = emailMessage.MessageId ?? $"<{Guid.NewGuid():N}@{fromMailboxAddress.Domain}>";
    using MimeMessage mimeMessage = CreateMessage(emailMessage, fromMailboxAddress, toMailboxAddress, messageId);
    SmtpClient smtpClient = new();
    await using (smtpClient.ConfigureAwait(false))
    {
      await smtpClient.ConnectAsync(relaySmtpOptions.Host, relaySmtpOptions.Port,
        relaySmtpOptions.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, cancellationToken).ConfigureAwait(false);
      if (!string.IsNullOrEmpty(relaySmtpOptions.Username))
      {
        ArgumentException.ThrowIfNullOrWhiteSpace(relaySmtpOptions.Password);
        await smtpClient.AuthenticateAsync(relaySmtpOptions.Username, relaySmtpOptions.Password, cancellationToken).ConfigureAwait(false);
      }

      await smtpClient.SendAsync(mimeMessage, fromMailboxAddress, [toMailboxAddress], cancellationToken).ConfigureAwait(false);
    }

    return new(EmailSendStatus.Accepted, messageId);
  }

  internal static MimeMessage CreateMessage(EmailMessage emailMessage, MailboxAddress fromMailboxAddress, MailboxAddress toMailboxAddress, string messageId)
  {
    BodyBuilder bodyBuilder = new() { TextBody = emailMessage.Body, HtmlBody = emailMessage.HtmlBody };
    foreach (EmailAttachment emailAttachment in emailMessage.Attachments)
    {
      AttachmentCollection attachmentCollection = emailAttachment.ContentId is null || emailMessage.HtmlBody is null ? bodyBuilder.Attachments : bodyBuilder.LinkedResources;
      MimeEntity mimeEntity = attachmentCollection.Add(emailAttachment.FileName, emailAttachment.Bytes.ToArray(), ContentType.Parse(emailAttachment.MediaType));
      if (emailAttachment.ContentId is not null)
      {
        mimeEntity.ContentId = emailAttachment.ContentId;
      }
    }

    MimeMessage mimeMessage = new() { Subject = emailMessage.Subject, Body = bodyBuilder.ToMessageBody() };
    mimeMessage.From.Add(fromMailboxAddress);
    mimeMessage.To.Add(toMailboxAddress);
    mimeMessage.Headers.Replace(HeaderId.MessageId, messageId);
    if (emailMessage.ReplyTo is not null)
    {
      mimeMessage.ReplyTo.Add(new MailboxAddress(null, emailMessage.ReplyTo));
    }

    if (emailMessage.InReplyTo is not null)
    {
      mimeMessage.Headers.Add(HeaderId.InReplyTo, emailMessage.InReplyTo);
    }

    if (!emailMessage.References.IsEmpty)
    {
      mimeMessage.Headers.Add(HeaderId.References, string.Join(' ', emailMessage.References));
    }

    foreach ((string name, string value) in emailMessage.Headers)
    {
      if (name.Equals("Resent-Bcc", StringComparison.OrdinalIgnoreCase) ||
          name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
      {
        throw new InvalidOperationException("SMTP cannot preserve this header.");
      }

      mimeMessage.Headers.Add(name, value);
    }

    return mimeMessage;
  }
}
