#region Purpose
// One outbound mail message: recipient, subject, and body.
#endregion

#region Design
// No attachments and no from-address. Inbound attribution is InboundReplyTrust, not this type.
// The development sender writes a fixed
// "From: no-reply@localhost" line in its pickup file. From stays on mail options, not on this
// type. To and Subject become header lines, so the constructor rejects CR and LF in either
// (ArgumentException). To is one bare addr-spec: exactly one @, a dot-atom on each side, and
// no display name. Comma, semicolon, and every Unicode whitespace character fail that check,
// including a non-breaking space. The address is stored unchanged, because trimming would hide
// whitespace instead of rejecting it. The body may span lines. Subject is trimmed.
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
    RequireBareAddrSpec(to);
    To = to;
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

  private static void RequireBareAddrSpec(string to)
  {
    int at = to.IndexOf('@', StringComparison.Ordinal);
    if (at <= 0
        || at != to.LastIndexOf('@', StringComparison.Ordinal)
        || at == to.Length - 1
        || !IsDotAtom(to.AsSpan(0, at))
        || !IsDotAtom(to.AsSpan(at + 1)))
    {
      throw new ArgumentException("A mail recipient must be one address.", nameof(to));
    }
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
