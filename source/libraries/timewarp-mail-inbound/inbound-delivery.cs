#region Purpose
// Distinguish transport identities, untrusted content and the idempotent work handed to a consumer.
#endregion

#region Design
// The adapter supplies the authenticated transport result and server verdicts independently of
// message content. RetrievalId identifies the provider object to fetch after acknowledging a job.
// Attachment keys are provider references only. No byte store is implied by an inbox commit.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed record InboundDelivery
{
  [System.Text.Json.Serialization.JsonConstructor]
  internal InboundDelivery(string source, string? eventId, uint uidValidity, uint uid, string retrievalId)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(source);
    if (eventId is null)
    {
      ArgumentOutOfRangeException.ThrowIfZero(uidValidity);
      ArgumentOutOfRangeException.ThrowIfZero(uid);
    }
    else
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
      ArgumentException.ThrowIfNullOrWhiteSpace(retrievalId);
    }

    Source = source;
    EventId = eventId;
    UidValidity = uidValidity;
    Uid = uid;
    RetrievalId = retrievalId;
  }

  public string Source { get; }
  public string? EventId { get; }
  public uint UidValidity { get; }
  public uint Uid { get; }
  public string RetrievalId { get; }

  public static InboundDelivery Webhook(string providerId, string eventId, string retrievalId) =>
    new(providerId, eventId, 0, 0, retrievalId);

  public static InboundDelivery Mailbox(string mailboxId, uint uidValidity, uint uid) =>
    new(mailboxId, null, uidValidity, uid, "");

  internal string Key => EventId is null
    ? FormattableString.Invariant($"mail:{Source.Length}:{Source}:{UidValidity}:{Uid}")
    : FormattableString.Invariant($"hook:{Source.Length}:{Source}:{EventId}");
}

public sealed record InboundMessage(string? MessageId, string? PlainText, Decision Decision,
  IReadOnlyList<string> KeptAttachments, string? DeliveredLocalPart = null, bool LocalPartRewritten = false,
  string? InReplyTo = null, IReadOnlyList<string>? References = null)
{
  public string? Spf { get; init; }
}

public enum InboxState { RetrievePending, Stored, Decided, Consumed }

public sealed record MailboxCursor(uint UidValidity, uint LastSeenUid);

public sealed record InboxEffect(string Key, InboxState InboxState, Disposition? Disposition, Disposition? ExecutedDisposition);

public sealed record InboxWork(string EffectKey, Disposition Disposition, InboundDelivery InboundDelivery, string UntrustedText,
  ReplyBinding? ReplyBinding = null)
{
  public string IdempotencyKey => Disposition == Disposition.NamedAction
    ? $"namedAction:{ReplyBinding!.ActionKey}"
    : $"{EffectKey}:{Disposition}";
}

public enum AttachmentOutcome { Durable, Dropped }
