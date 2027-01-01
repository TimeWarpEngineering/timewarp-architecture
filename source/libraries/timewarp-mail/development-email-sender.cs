#region Purpose
// Development IEmailSender: log every message and optionally drop it in a pickup directory.
#endregion

#region Design
// Registered only when Mail:Sender is "Development" (MailModule). No network and no secrets.
// Logging: To and Subject at Information, the body only at Debug so feedback text stays out of
// default telemetry. To is [PrivateMailData] and Body [PrivateMailData] (task 344), so service-defaults
// redaction erases both before any provider or OTel export; read the pickup file for the real
// values. A non-empty Mail:PickupDirectory is created if needed and receives one .eml file per send with a fixed "From: no-reply@localhost" line. IO failures propagate so a
// misconfigured pickup is visible; the feedback handler turns them into EmailCopySent=false.
// An empty pickup directory still completes the send after the log. This sender opens no socket.
// A production provider replaces this registration; it needs a host, a credential, and a from-address.
#endregion

namespace TimeWarp.Mail;

public sealed partial class DevelopmentEmailSender : IEmailSender
{
  private const string FromAddress = "no-reply@localhost";

  private readonly ILogger<DevelopmentEmailSender> Logger;
  private readonly MailOptions MailOptions;

  public DevelopmentEmailSender(ILogger<DevelopmentEmailSender> logger, IOptions<MailOptions> options)
  {
    ArgumentNullException.ThrowIfNull(options);
    Logger = logger;
    MailOptions = options.Value;
  }

  public async Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    cancellationToken.ThrowIfCancellationRequested();
    string messageId = emailMessage.MessageId ?? $"<{Guid.NewGuid():N}@localhost>";
    EmailSendResult emailSendResult = new(EmailSendStatus.Accepted, messageId);
    LogMail(Logger, emailMessage.To, emailMessage.Subject);
    LogMailBody(Logger, emailMessage.Body);

    if (string.IsNullOrWhiteSpace(MailOptions.PickupDirectory))
    {
      return emailSendResult;
    }

    Directory.CreateDirectory(MailOptions.PickupDirectory);
    string path = Path.Combine(
      MailOptions.PickupDirectory,
      $"{DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss.fff'Z'", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}.eml");
    string content = FormatPickup(emailMessage, messageId);
    await File.WriteAllTextAsync(path, content, cancellationToken).ConfigureAwait(false);
    return emailSendResult;
  }

  private static string FormatPickup(EmailMessage emailMessage, string messageId)
  {
    StringBuilder stringBuilder = new();
    void Header(string name, string? value)
    {
      if (value is not null)
      {
        stringBuilder.Append(name).Append(": ").Append(value).Append("\r\n");
      }
    }

    Header("From", FromAddress);
    Header("To", emailMessage.To);
    Header("Subject", emailMessage.Subject);
    Header("Message-ID", messageId);
    Header("Reply-To", emailMessage.ReplyTo);
    Header("In-Reply-To", emailMessage.InReplyTo);
    if (!emailMessage.References.IsEmpty)
    {
      Header("References", string.Join(' ', emailMessage.References));
    }

    foreach ((string name, string value) in emailMessage.Headers)
    {
      Header(name, value);
    }

    Header("MIME-Version", "1.0");
    string? mixed = emailMessage.Attachments.IsEmpty ? null : $"mixed-{Guid.NewGuid():N}";
    if (mixed is not null)
    {
      Header("Content-Type", $"multipart/mixed; boundary=\"{mixed}\"");
      stringBuilder.Append(CultureInfo.InvariantCulture, $"\r\n--{mixed}\r\n");
    }

    string? alternative = emailMessage.HtmlBody is null ? null : $"alternative-{Guid.NewGuid():N}";
    if (alternative is not null)
    {
      Header("Content-Type", $"multipart/alternative; boundary=\"{alternative}\"");
      stringBuilder.Append(CultureInfo.InvariantCulture, $"\r\n--{alternative}\r\n");
    }

    Header("Content-Type", "text/plain; charset=utf-8");
    Header("Content-Transfer-Encoding", "8bit");
    stringBuilder.Append("\r\n").Append(emailMessage.Body);
    if (alternative is not null)
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"\r\n--{alternative}\r\n");
      Header("Content-Type", "text/html; charset=utf-8");
      Header("Content-Transfer-Encoding", "8bit");
      stringBuilder.Append("\r\n").Append(emailMessage.HtmlBody).Append(CultureInfo.InvariantCulture, $"\r\n--{alternative}--");
    }

    foreach (EmailAttachment emailAttachment in emailMessage.Attachments)
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"\r\n--{mixed}\r\n");
      Header("Content-Type", emailAttachment.MediaType);
      Header("Content-ID", emailAttachment.ContentId);
      Header("Content-Disposition", $"attachment; filename*=UTF-8''{Uri.EscapeDataString(emailAttachment.FileName)}");
      Header("Content-Transfer-Encoding", "base64");
      stringBuilder.Append("\r\n").Append(Convert.ToBase64String(emailAttachment.Bytes.AsSpan(), Base64FormattingOptions.InsertLineBreaks));
    }

    if (mixed is not null)
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"\r\n--{mixed}--");
    }

    return stringBuilder.ToString();
  }

  [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Development mail to {To} subject {Subject}")]
  private static partial void LogMail(ILogger logger, [PrivateMailData] string to, string subject);

  [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Development mail body {Body}")]
  private static partial void LogMailBody(ILogger logger, [PrivateMailData] string body);
}
