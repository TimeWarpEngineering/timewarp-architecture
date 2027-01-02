#region Purpose
// Issue an opaque Reply-To and recover the outbound binding from the inbox store.
#endregion

#region Design
// DeliveredLocalPart and LocalPartRewritten come from transport evidence, never header To.
// A present id takes precedence over threading headers. Only a known rewrite permits fallback.
// The nearest known parent wins. Never skip an invalid or unbound parent for an older action.
// The token row primary key and serialized inbox commit give one consumption slot per id.
// RecordReplySend adds the parent after a transport assigns its Message-Id. Direct replies
// work even if the transport cannot return one. The action key never exposes the reply address.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed record ReplyBinding(Purpose Purpose, string CorrelationId, PrincipalId PrincipalId, string? MessageId, string ActionKey);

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
    EmailMessage outboundEmailMessage = new(emailMessage.To, emailMessage.Subject, emailMessage.Body, emailMessage.MailCategory,
      emailMessage.HtmlBody, emailMessage.Attachments, localPart + "@" + inboundDomain, emailMessage.MessageId,
      emailMessage.InReplyTo, emailMessage.References, emailMessage.Headers) { IsFeedback = emailMessage.IsFeedback };
    ReplyToken replyToken = new(new ReplyBinding(purpose, correlationId, principalId, emailMessage.MessageId, Guid.NewGuid().ToString("N")),
      RecipientHash(emailMessage.To), expiresAt);
    return InboxStore.Commit(inboxRows =>
    {
      string key = "replyToken:" + localPart;
      if (inboxRows.Read<ReplyToken>(key) is not null)
      {
        throw new InvalidOperationException("Duplicate reply id.");
      }

      if (emailMessage.MessageId is string messageId)
      {
        IndexParent(inboxRows, key, messageId);
      }

      inboxRows.Write(key, replyToken);
      return outboundEmailMessage;
    });
  }

  public void RecordReplySend(EmailMessage emailMessage, EmailSendResult emailSendResult)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    ArgumentNullException.ThrowIfNull(emailSendResult);
    if (emailSendResult is not { EmailSendStatus: EmailSendStatus.Accepted, MessageId: string messageId })
    {
      return;
    }

    string key = "replyToken:" + emailMessage.ReplyTo?.Split('@')[0].ToLowerInvariant();
    InboxStore.Commit(inboxRows =>
    {
      ReplyToken replyToken = inboxRows.Read<ReplyToken>(key) ?? throw new ArgumentException("Unknown reply address.", nameof(emailMessage));
      if (replyToken.RecipientHash != RecipientHash(emailMessage.To))
      {
        throw new ArgumentException("Reply recipient mismatch.", nameof(emailMessage));
      }

      if (replyToken.ReplyBinding.MessageId is string existing)
      {
        return CanonicalMessageId(existing) == CanonicalMessageId(messageId)
          ? true : throw new InvalidOperationException("Reply already has a different Message-Id.");
      }

      IndexParent(inboxRows, key, messageId);
      inboxRows.Write(key, replyToken with { ReplyBinding = replyToken.ReplyBinding with { MessageId = messageId } });
      return true;
    });
  }

  private static void IndexParent(IInboxRows inboxRows, string key, string messageId)
  {
    string parent = CanonicalMessageId(messageId) ?? throw new ArgumentException("Invalid outbound Message-Id.", nameof(messageId));
    string index = "replyParent:" + parent;
    if (inboxRows.Read<string>(index) is not null)
    {
      throw new InvalidOperationException("Duplicate outbound Message-Id.");
    }

    inboxRows.Write(index, key);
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
    decision = decision with { VerifiedPrincipalEmail = PrincipalEmailVerification.Resolve(inboxRows, decision) };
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

    if (inboxRows.Read<ReplyToken>(key) is not ReplyToken replyToken)
    {
      return (decision with { TokenState = TokenState.Invalid }, null);
    }

    Decision boundDecision = decision with
    {
      TokenState = TokenState.Authentic, Purpose = replyToken.ReplyBinding.Purpose,
      TokenPrincipalId = replyToken.ReplyBinding.PrincipalId, TokenRecipientHash = replyToken.RecipientHash,
    };
    boundDecision = boundDecision with { VerifiedPrincipalEmail = PrincipalEmailVerification.Resolve(inboxRows, boundDecision) };
    if (!direct && !TokenIsBound(boundDecision))
    {
      return (decision, null);
    }

    return replyToken.ConsumedBy is not null || replyToken.ExpiresAt <= TimeProvider.GetUtcNow()
      ? (decision with { TokenState = TokenState.Invalid }, null)
      : (boundDecision, key);
  }
}
