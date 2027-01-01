#region Purpose
// Write the complete MIME message for development pickup and fenced inspection.
#endregion

namespace TimeWarp.Mail;

internal static class EmailFileWriter
{
  internal static async Task WriteAsync(string directory, EmailMessage emailMessage, string messageId,
    string fromAddress, CancellationToken cancellationToken)
  {
    Directory.CreateDirectory(directory);
    string path = Path.Combine(
      directory,
      $"{DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss.fff'Z'", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}.eml");
    string content = FormatPickup(emailMessage, messageId, fromAddress);
    await File.WriteAllTextAsync(path, content, cancellationToken).ConfigureAwait(false);
  }

  private static string FormatPickup(EmailMessage emailMessage, string messageId, string fromAddress)
  {
    StringBuilder stringBuilder = new();
    void Header(string name, string? value)
    {
      if (value is not null)
      {
        stringBuilder.Append(name).Append(": ").Append(value).Append("\r\n");
      }
    }

    Header("From", fromAddress);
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
}
