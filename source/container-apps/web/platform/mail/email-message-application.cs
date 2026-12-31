#region Purpose
// One outbound mail message: recipient, subject, and body.
#endregion

#region Design
// No attachments and no from-address. The development sender writes a fixed
// "From: no-reply@localhost" line in its pickup file. From stays on mail options, not on this
// type. To and Subject become header lines, so the constructor rejects CR and LF in either
// (ArgumentException). To is one addr-spec: a comma, a semicolon, or whitespace would be a
// second recipient on that header line, so those are rejected too. The body may span lines.
#endregion

namespace TimeWarp.Architecture.Mail;

public sealed class EmailMessage
{
  public EmailMessage(string to, string subject, string body)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(to);
    ArgumentException.ThrowIfNullOrWhiteSpace(subject);
    ArgumentException.ThrowIfNullOrWhiteSpace(body);
    RejectLineBreaks(to, nameof(to));
    RejectLineBreaks(subject, nameof(subject));
    RejectExtraRecipient(to);
    To = to.Trim();
    Subject = subject.Trim();
    Body = body;
  }

  public string To { get; }
  public string Subject { get; }
  public string Body { get; }

  private static void RejectLineBreaks(string value, string paramName)
  {
    if (value.AsSpan().IndexOfAny('\r', '\n') >= 0)
    {
      throw new ArgumentException("A mail header value must not contain a line break.", paramName);
    }
  }

  private static void RejectExtraRecipient(string to)
  {
    foreach (char character in to)
    {
      if (character is ',' or ';' or ' ' or '\t')
      {
        throw new ArgumentException("A mail recipient must be one address.", nameof(to));
      }
    }
  }
}
