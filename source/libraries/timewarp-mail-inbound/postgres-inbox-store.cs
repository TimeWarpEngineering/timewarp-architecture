#region Purpose
// Persist delivery, effect, cursor, verification challenge and ceremony rows without a host DbContext.
#endregion

#region Design
// A transaction-scoped advisory lock serializes the read/modify/write transitions across
// replicas, including creation of a previously absent effect. Fetches run outside the lock.
// Schema creation runs once per store on its first committed transaction.
#endregion

#if postgres
namespace TimeWarp.Mail.Inbound;

internal sealed class PostgresInboxStore(string connectionString) : InboxStore
{
  internal const string Schema = """
    CREATE TABLE IF NOT EXISTS inbound_inbox (
      id text PRIMARY KEY, payload text NOT NULL, effect text, mailbox text, pending boolean NOT NULL);
    CREATE INDEX IF NOT EXISTS inbound_effect ON inbound_inbox(effect);
    CREATE INDEX IF NOT EXISTS inbound_mailbox ON inbound_inbox(mailbox);
    CREATE INDEX IF NOT EXISTS inbound_pending ON inbound_inbox(pending) WHERE pending;
    """;

  private bool Initialized;

  internal override T Commit<T>(Func<IInboxRows, T> transition)
  {
    using NpgsqlConnection npgsqlConnection = new(connectionString);
    npgsqlConnection.Open();
    using NpgsqlTransaction npgsqlTransaction = npgsqlConnection.BeginTransaction();
    using NpgsqlCommand gateNpgsqlCommand = new("SELECT pg_advisory_xact_lock(736001)", npgsqlConnection, npgsqlTransaction);
    gateNpgsqlCommand.ExecuteNonQuery();
    if (!Initialized)
    {
      using NpgsqlCommand schemaNpgsqlCommand = new(Schema, npgsqlConnection, npgsqlTransaction);
      schemaNpgsqlCommand.ExecuteNonQuery();
    }

    T result = transition(new Rows(npgsqlConnection, npgsqlTransaction));
    npgsqlTransaction.Commit();
    Initialized = true;
    return result;
  }

  private sealed class Rows(NpgsqlConnection npgsqlConnection, NpgsqlTransaction npgsqlTransaction) : IInboxRows
  {
    public T? Read<T>(string key) where T : class
    {
      using NpgsqlCommand npgsqlCommand = new("SELECT payload FROM inbound_inbox WHERE id = $1", npgsqlConnection, npgsqlTransaction);
      npgsqlCommand.Parameters.AddWithValue(key);
      return npgsqlCommand.ExecuteScalar() is string payload ? JsonSerializer.Deserialize<T>(payload) : null;
    }

    public IEnumerable<Evidence> Find(string? effect = null, string? mailbox = null)
    {
      string query = effect is not null ? "SELECT payload FROM inbound_inbox WHERE effect = $1" :
        mailbox is not null ? "SELECT payload FROM inbound_inbox WHERE mailbox = $1" :
        "SELECT payload FROM inbound_inbox WHERE pending";
      using NpgsqlCommand npgsqlCommand = new(query, npgsqlConnection, npgsqlTransaction);
      if ((effect ?? mailbox) is string filter)
      {
        npgsqlCommand.Parameters.AddWithValue(filter);
      }

      using NpgsqlDataReader npgsqlDataReader = npgsqlCommand.ExecuteReader();
      while (npgsqlDataReader.Read())
      {
        yield return JsonSerializer.Deserialize<Evidence>(npgsqlDataReader.GetString(0))!;
      }
    }

    public void Write<T>(string key, T value, string? effect = null, string? mailbox = null, bool pending = false)
    {
      using NpgsqlCommand npgsqlCommand = new("""
        INSERT INTO inbound_inbox (id, payload, effect, mailbox, pending) VALUES ($1,$2,$3,$4,$5)
        ON CONFLICT (id) DO UPDATE SET payload = excluded.payload, effect = excluded.effect,
          mailbox = excluded.mailbox, pending = excluded.pending
        """, npgsqlConnection, npgsqlTransaction);
      npgsqlCommand.Parameters.AddWithValue(key);
      npgsqlCommand.Parameters.AddWithValue(JsonSerializer.Serialize(value));
      npgsqlCommand.Parameters.AddWithValue((object?)effect ?? DBNull.Value);
      npgsqlCommand.Parameters.AddWithValue((object?)mailbox ?? DBNull.Value);
      npgsqlCommand.Parameters.AddWithValue(pending);
      npgsqlCommand.ExecuteNonQuery();
    }
  }
}
#endif
