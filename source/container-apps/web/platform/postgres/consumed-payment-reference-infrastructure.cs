#region Purpose
// One spent MPP payment reference: the replay key, the method that spent it, the consume call that spent it, and when.
#endregion

#region Design
// Not an aggregate and never updated: EfPaymentReferenceStore inserts the row once and only reads
// it after that. Reference is the method's replay key (evm:<chain id>:<tx hash>, or
// lightning:<payment hash>), so it already names the method; Method is the text before the first
// colon, stored on its own so an operator can count spends per method without parsing keys.
// ConsumeId (task 611) is the id EfPaymentReferenceStore mints once per TryConsumeAsync call,
// outside the retry, so a retried insert can tell its own row from another call's. It is null on
// rows written before the column existed; null never equals a call's id.
// ConsumedPaymentReference: A row exists exactly when the reference has bought one call.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class ConsumedPaymentReference
{
  private ConsumedPaymentReference()
  {
    Reference = "";
    Method = "";
  }

  public string Reference { get; private set; }

  public string Method { get; private set; }

  public ConsumeId? ConsumeId { get; private set; }

  public DateTimeOffset ConsumedAt { get; private set; }

  public static ConsumedPaymentReference Create(string reference, ConsumeId consumeId, DateTimeOffset consumedAt)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    if (consumeId.IsEmpty)
    {
      throw new ArgumentException("ConsumeId must not be empty.", nameof(consumeId));
    }

    return new ConsumedPaymentReference
    {
      Reference = reference,
      Method = MethodOf(reference),
      ConsumeId = consumeId,
      ConsumedAt = consumedAt
    };
  }

  public static string MethodOf(string reference)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    int separator = reference.IndexOf(':', StringComparison.Ordinal);
    return separator <= 0 ? "unknown" : reference[..separator];
  }
}
