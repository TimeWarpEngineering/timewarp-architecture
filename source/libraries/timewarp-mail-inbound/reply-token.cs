#region Purpose
// Issue an opaque Reply-To and recover the outbound binding from the inbox store.
#endregion

#region Design
// DeliveredLocalPart and LocalPartRewritten come from transport evidence, never header To.
// A present id takes precedence over threading headers. Only a known rewrite permits fallback.
// The nearest known parent wins. Never skip an invalid or unbound parent for an older action.
// The token row primary key and serialized inbox commit give one consumption slot per id.
// Hosts supply the command policy to Replay and use the outbound Message-Id as the idempotency
// key for external named-action writes across a crash before the inbox commit.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed record ReplyBinding(Purpose Purpose, string CorrelationId, PrincipalId PrincipalId, string MessageId);

internal sealed record ReplyToken(ReplyBinding ReplyBinding, string RecipientHash, DateTimeOffset ExpiresAt,
  string? ConsumedBy = null);

public sealed partial class InboundInbox
{
  private const string Prefix = "reply+";

  public EmailMessage IssueReply(EmailMessage emailMessage, string inboundDomain, Purpose purpose,
    string correlationId, PrincipalId principalId, DateTimeOffset expiresAt)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    ArgumentException.ThrowIfNullOrWhiteSpace(inboundDomain);
    ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
    if (principalId.IsEmpty)
    {
      throw new ArgumentException("A reply needs a recipient principal.", nameof(principalId));
    }

    if (!Enum.IsDefined(purpose) || purpose == Purpose.None)
    {
      throw new ArgumentOutOfRangeException(nameof(purpose));
    }

    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(expiresAt, TimeProvider.GetUtcNow());
    string localPart = MintLocalPart();
    string messageId = emailMessage.MessageId ?? $"<{Guid.NewGuid():N}@{inboundDomain}>";
    string parent = CanonicalMessageId(messageId) ?? throw new ArgumentException("Invalid outbound Message-Id.", nameof(emailMessage));
    EmailMessage outboundEmailMessage = new(emailMessage.To, emailMessage.Subject, emailMessage.Body, emailMessage.MailCategory,
      emailMessage.HtmlBody, emailMessage.Attachments, localPart + "@" + inboundDomain, messageId,
      emailMessage.InReplyTo, emailMessage.References, emailMessage.Headers) { IsFeedback = emailMessage.IsFeedback };
    ReplyToken replyToken = new(new ReplyBinding(purpose, correlationId, principalId, messageId), RecipientHash(emailMessage.To), expiresAt);
    return InboxStore.Commit(inboxRows =>
    {
      string key = "replyToken:" + localPart;
      string index = "replyParent:" + parent;
      if (inboxRows.Read<ReplyToken>(key) is not null || inboxRows.Read<string>(index) is not null)
      {
        throw new InvalidOperationException("Duplicate reply id or outbound Message-Id.");
      }

      inboxRows.Write(key, replyToken);
      inboxRows.Write(index, key);
      return outboundEmailMessage;
    });
  }

  private static string MintLocalPart()
  {
    const string alphabet = "abcdefghijklmnopqrstuvwxyz234567";
    StringBuilder localPartStringBuilder = new(Prefix);
    int bits = 0;
    int buffer = 0;
    foreach (byte value in RandomNumberGenerator.GetBytes(16))
    {
      buffer = (buffer << 8) | value;
      bits += 8;
      while (bits >= 5)
      {
        bits -= 5;
        localPartStringBuilder.Append(alphabet[(buffer >> bits) & 31]);
      }
    }

    if (bits > 0)
    {
      localPartStringBuilder.Append(alphabet[(buffer << (5 - bits)) & 31]);
    }

    string localPart = localPartStringBuilder.ToString();
    return Encoding.UTF8.GetByteCount(localPart) <= 64 ? localPart : throw new InvalidOperationException("Reply local-part too long.");
  }

  private static string? ParentKey(IInboxRows inboxRows, string? messageId) =>
    CanonicalMessageId(messageId) is string parent ? inboxRows.Read<string>("replyParent:" + parent) : null;

  internal (Decision Decision, string? TokenKey) Correlate(IInboxRows inboxRows, InboundMessage inboundMessage)
  {
    Decision decision = inboundMessage.Decision with
    {
      TokenState = TokenState.Absent, Purpose = Purpose.None, TokenPrincipalId = null, TokenRecipientHash = null,
    };
    string localPart = inboundMessage.DeliveredLocalPart ?? "";
    bool direct = localPart.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
    string? key;
    if (direct)
    {
      if (localPart.Length != Prefix.Length + 26 || !localPart.All(char.IsAscii))
      {
        return (decision with { TokenState = TokenState.Invalid }, null);
      }

      key = "replyToken:" + localPart.ToLowerInvariant();
    }
    else
    {
      if (!inboundMessage.LocalPartRewritten)
      {
        return (decision, null);
      }

      key = ParentKey(inboxRows, inboundMessage.InReplyTo) ?? inboundMessage.References?.Reverse()
        .Select(parent => ParentKey(inboxRows, parent)).FirstOrDefault(parent => parent is not null);
      if (key is null)
      {
        return (decision, null);
      }
    }

    if (inboxRows.Read<ReplyToken>(key) is not { ConsumedBy: null } replyToken ||
        replyToken.ExpiresAt <= TimeProvider.GetUtcNow())
    {
      return (decision with { TokenState = TokenState.Invalid }, null);
    }

    Decision boundDecision = decision with
    {
      TokenState = TokenState.Authentic, Purpose = replyToken.ReplyBinding.Purpose,
      TokenPrincipalId = replyToken.ReplyBinding.PrincipalId, TokenRecipientHash = replyToken.RecipientHash,
    };
    return direct || TokenIsBound(boundDecision) ? (boundDecision, key) : (decision, null);
  }
}
