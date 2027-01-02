#region Purpose
// Give each inbox transition a commit boundary shared by volatile and PostgreSQL storage.
#endregion

#region Design
// Rows are immutable. An evidence row belongs to an effect and can also wait on a mailbox
// cursor. Only unfinished deliveries are enumerated on restart. The store never persists a
// VerifiedPrincipalEmail or reconstructs one from JSON. It stores the trust result instead.
#endregion

namespace TimeWarp.Mail.Inbound;

internal sealed record Evidence(InboundDelivery InboundDelivery, string? EffectKey = null, Disposition? Disposition = null,
  string Text = "", int Retries = 0, Dictionary<string, AttachmentOutcome?>? Attachments = null, string? TokenKey = null);

internal interface IInboxRows
{
  T? Read<T>(string key) where T : class;
  IEnumerable<Evidence> Find(string? effect = null, string? mailbox = null);
  void Write<T>(string key, T value, string? effect = null, string? mailbox = null, bool pending = false);
}

internal abstract class InboxStore
{
  internal abstract T Commit<T>(Func<IInboxRows, T> transition);
}

internal sealed class MemoryInboxStore : InboxStore, IInboxRows
{
  private readonly Dictionary<string, (object Value, string? Effect, string? Mailbox, bool Pending)> Rows = [];
  private readonly Lock Lock = new();

  internal override T Commit<T>(Func<IInboxRows, T> transition)
  {
    lock (Lock)
    {
      return transition(this);
    }
  }

  public T? Read<T>(string key) where T : class => Rows.TryGetValue(key, out (object Value, string? Effect, string? Mailbox, bool Pending) row) ? (T)row.Value : null;

  public IEnumerable<Evidence> Find(string? effect = null, string? mailbox = null) =>
    Rows.Values.Where(row => effect is not null ? row.Effect == effect :
      mailbox is not null ? row.Mailbox == mailbox : row.Pending).Select(row => (Evidence)row.Value);

  public void Write<T>(string key, T value, string? effect = null, string? mailbox = null, bool pending = false) =>
    Rows[key] = (value!, effect, mailbox, pending);
}
