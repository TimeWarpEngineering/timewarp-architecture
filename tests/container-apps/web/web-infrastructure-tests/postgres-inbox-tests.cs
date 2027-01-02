#region Purpose
// Require a live PostgreSQL restart and replay in the integration group.
#endregion

namespace PostgresInbox_;

internal class PostgresInbox_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PostgresInbox_Given_>();

  public static async Task Commit_Should_RecoverAndUpgradeOnce()
  {
    PostgresTestAvailability postgresTestAvailability = await PostgresTestAvailability.ResolveAsync("inbound_tests");
    string database = "inbound_" + Guid.NewGuid().ToString("N");
    await using DbContext dbContext = new(new DbContextOptionsBuilder()
      .UseNpgsql(postgresTestAvailability.AdminConnectionString).Options);
    string create = $"CREATE DATABASE {database}";
    await dbContext.Database.ExecuteSqlRawAsync(create);
    try
    {
      NpgsqlConnectionStringBuilder npgsqlConnectionStringBuilder = new(postgresTestAvailability.AdminConnectionString)
      {
        Database = database,
        Pooling = false,
      };
      await InboxReplayCase.Run(() => new InboundInbox(new PostgresInboxStore(npgsqlConnectionStringBuilder.ConnectionString)));
      VerifyWebhookCommit(npgsqlConnectionStringBuilder.ConnectionString);
    }
    finally
    {
      string drop = $"DROP DATABASE {database}";
      await dbContext.Database.ExecuteSqlRawAsync(drop);
    }
  }

  private static void VerifyWebhookCommit(string connectionString)
  {
    InboundInbox inboundInbox = new(new PostgresInboxStore(connectionString));
    byte[] key = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
    ResendInboundWebhook resendInboundWebhook = new(inboundInbox,
      Options.Create(new ResendInboundOptions { WebhookSecret = "whsec_" + Convert.ToBase64String(key) }));
    const string body = """{ "type":"email.received", "data":{"email_id":"item"} }""";
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(body);
    string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
    byte[] signed = System.Text.Encoding.UTF8.GetBytes($"evt.{timestamp}.{body}");
    string signature = "v1," + Convert.ToBase64String(System.Security.Cryptography.HMACSHA256.HashData(key, signed));
    var inboundDelivery = InboundDelivery.Webhook("resend", "evt", "item");
    resendInboundWebhook.Handle(bytes, "evt", timestamp, "v1,invalid").ShouldBe(System.Net.HttpStatusCode.Unauthorized);
    inboundInbox.State(inboundDelivery).ShouldBeNull();
    resendInboundWebhook.Handle(bytes, "evt", timestamp, "v1,old " + signature).ShouldBe(System.Net.HttpStatusCode.OK);
    resendInboundWebhook.Handle(bytes, "evt", timestamp, signature).ShouldBe(System.Net.HttpStatusCode.OK);
    PostgresInboxStore postgresInboxStore = new(connectionString);
    new InboundInbox(postgresInboxStore).State(inboundDelivery).ShouldBe(InboxState.RetrievePending);
    postgresInboxStore.Commit(inboxRows => inboxRows.Find().Single(evidence => evidence.InboundDelivery.Source == "resend").InboundDelivery).ShouldBe(inboundDelivery);
  }
}
