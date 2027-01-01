#region Purpose
// Immutable outbound mail addressed to one bare addr-spec.
#endregion

#region Design
// Snapshot all caller collections before validation. Transport and category policy own reserved
// headers. Whitespace is rejected in addresses before trimming can disguise a malformed recipient.
// Inbound attribution is InboundReplyTrust, not this type.
#endregion

namespace TimeWarp.Mail;

public sealed class EmailMessage
{
  private static readonly HashSet<string> ReservedHeaders = new(StringComparer.OrdinalIgnoreCase)
  {
    "From", "To", "Cc", "Bcc", "Subject", "Date", "MIME-Version", "Content-Type",
    "Content-Transfer-Encoding", "List-Unsubscribe", "List-Unsubscribe-Post",
    "Reply-To", "Message-ID", "In-Reply-To", "References",
  };

  public EmailMessage(
    string to,
    string subject,
    string body,
    MailCategory mailCategory,
    string? htmlBody = null,
    IEnumerable<EmailAttachment>? attachments = null,
    string? replyTo = null,
    string? messageId = null,
    string? inReplyTo = null,
    IEnumerable<string>? references = null,
    IReadOnlyDictionary<string, string>? headers = null)
  {
    ArgumentNullException.ThrowIfNull(to);
    ArgumentException.ThrowIfNullOrWhiteSpace(body);
    if (!Enum.IsDefined(mailCategory))
    {
      throw new ArgumentOutOfRangeException(nameof(mailCategory));
    }

    To = Address(to, nameof(to));
    Subject = Header(subject, nameof(subject)).Trim();
    Body = body;
    MailCategory = mailCategory;
    HtmlBody = htmlBody;
    Attachments = attachments?.ToImmutableArray() ?? [];
    foreach (EmailAttachment emailAttachment in Attachments)
    {
      ArgumentNullException.ThrowIfNull(emailAttachment, nameof(attachments));
    }

    ReplyTo = replyTo is null ? null : Address(replyTo, nameof(replyTo));
    MessageId = messageId is null ? null : Header(messageId, nameof(messageId));
    InReplyTo = inReplyTo is null ? null : Header(inReplyTo, nameof(inReplyTo));
    References = references?.Select(value => Header(value, nameof(references))).ToImmutableArray() ?? [];
    Headers = ValidateHeaders(headers);
  }

  public bool IsFeedback { get; init; }

  public string To { get; }
  public string Subject { get; }
  public string Body { get; }
  public MailCategory MailCategory { get; }
  public string? HtmlBody { get; }
  public ImmutableArray<EmailAttachment> Attachments { get; }
  public string? ReplyTo { get; }
  public string? MessageId { get; }
  public string? InReplyTo { get; }
  public ImmutableArray<string> References { get; }
  public ImmutableDictionary<string, string> Headers { get; private init; }

  internal EmailMessage WithUnsubscribe(Uri unsubscribeUri) => new(
    To, Subject, Body + "\n\nUnsubscribe: " + unsubscribeUri.AbsoluteUri, MailCategory,
    HtmlBody is null ? null : HtmlBody + $"<p><a href=\"{System.Net.WebUtility.HtmlEncode(unsubscribeUri.AbsoluteUri)}\">Unsubscribe</a></p>",
    Attachments, ReplyTo, MessageId, InReplyTo, References)
  {
    Headers = Headers.Add("List-Unsubscribe", $"<{unsubscribeUri.AbsoluteUri}>")
      .Add("List-Unsubscribe-Post", "List-Unsubscribe=One-Click"),
    IsFeedback = IsFeedback,
  };

  private static ImmutableDictionary<string, string> ValidateHeaders(IReadOnlyDictionary<string, string>? headers)
  {
    ImmutableDictionary<string, string>.Builder builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.OrdinalIgnoreCase);
    if (headers is not null)
    {
      foreach ((string name, string value) in headers)
      {
        if (string.IsNullOrEmpty(name) || name.Any(character => character is < '!' or > '~' or ':')
            || ReservedHeaders.Contains(name))
        {
          throw new ArgumentException("Invalid or reserved mail header name.", nameof(headers));
        }

        builder.Add(name, Header(value, nameof(headers)));
      }
    }

    return builder.ToImmutable();
  }

  internal static string Header(string value, string paramName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
    if (value.AsSpan().IndexOfAny('\r', '\n') >= 0)
    {
      throw new ArgumentException("A mail header value must not contain a line break.", paramName);
    }

    return value;
  }

  private static string Address(string to, string paramName)
  {
    Header(to, paramName);
    int at = to.IndexOf('@', StringComparison.Ordinal);
    if (at <= 0
        || at != to.LastIndexOf('@', StringComparison.Ordinal)
        || at == to.Length - 1
        || !IsDotAtom(to.AsSpan(0, at))
        || !IsDotAtom(to.AsSpan(at + 1)))
    {
      throw new ArgumentException("A mail recipient must be one address.", paramName);
    }

    return to;
  }

  private static bool IsDotAtom(ReadOnlySpan<char> atom)
  {
    if (atom.IsEmpty || atom[0] == '.' || atom[^1] == '.')
    {
      return false;
    }

    bool previousWasDot = false;
    foreach (char character in atom)
    {
      if (character == '.')
      {
        if (previousWasDot)
        {
          return false;
        }

        previousWasDot = true;
        continue;
      }

      previousWasDot = false;
      if (!IsAddrText(character))
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsAddrText(char character)
  {
    if (char.IsWhiteSpace(character))
    {
      return false;
    }

    if (char.IsAsciiLetterOrDigit(character))
    {
      return true;
    }

    if (character is '!' or '#' or '$' or '%' or '&' or '\'' or '*' or '+' or '-' or '/'
        or '=' or '?' or '^' or '_' or '`' or '{' or '|' or '}' or '~')
    {
      return true;
    }

    return char.IsLetter(character) || char.IsDigit(character);
  }
}
