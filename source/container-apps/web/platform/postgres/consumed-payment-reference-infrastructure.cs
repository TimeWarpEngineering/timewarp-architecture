#region Purpose
// One spent MPP payment reference: the replay key, the method that spent it, and when.
#endregion

#region Design
// Not an aggregate and never updated: EfPaymentReferenceStore inserts the row once and only reads
// it after that. Reference is the method's replay key (evm:<chain id>:<tx hash>, or
// lightning:<payment hash>), so it already names the method; Method is the text before the first
// colon, stored on its own so an operator can count spends per method without parsing keys.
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

  public DateTimeOffset ConsumedAt { get; private set; }

  public static ConsumedPaymentReference Create(string reference, DateTimeOffset consumedAt)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(reference);
    return new ConsumedPaymentReference
    {
      Reference = reference,
      Method = MethodOf(reference),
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
