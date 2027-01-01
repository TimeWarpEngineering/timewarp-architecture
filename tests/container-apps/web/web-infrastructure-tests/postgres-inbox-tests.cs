#region Purpose
// Require a live PostgreSQL restart and replay in the integration group.
#endregion

namespace TimeWarp.Mail.Inbound;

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
    }
    finally
    {
      string drop = $"DROP DATABASE {database}";
      await dbContext.Database.ExecuteSqlRawAsync(drop);
    }
  }
}
