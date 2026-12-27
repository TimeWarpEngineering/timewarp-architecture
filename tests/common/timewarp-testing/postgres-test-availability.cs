#region Purpose
// Shared Postgres availability for infrastructure tests: env connection string or Testcontainers.
#endregion

#region Design
// Prefer a configured connection string, else start postgres:16-alpine. AdminConnectionString rewrites Database=postgres so callers can CREATE
// DATABASE per test. The Testcontainers instance is retained so Ryuk is not the only lifetime
// owner. A missing database must fail the test because returning early counts as a pass.
// Under parallel `dev test` on Docker Desktop, 3 of 21 local integration runs failed a
// container start here: once the first connection was refused (Testcontainers' postgres wait runs
// inside the container, so StartAsync can return before the host port forwards), twice Ryuk's
// initialization timed out. So StartAsync is followed by a host-side TCP probe of the mapped port
// (no Npgsql dependency: this file compiles with the postgres flag off too), and a start that fails
// either way is disposed and tried once more. Docker readiness is outside our control; the retry
// is bounded and a second failure still surfaces.
#endregion

namespace TimeWarp.Architecture.Testing;

public sealed class PostgresTestAvailability
{
  public string ConnectionString { get; }
  public PostgreSqlContainer? PostgreSqlContainer { get; }

  public string AdminConnectionString
  {
    get
    {
      DbConnectionStringBuilder dbConnectionStringBuilder = new() { ConnectionString = ConnectionString };
      dbConnectionStringBuilder["Database"] = "postgres";
      return dbConnectionStringBuilder.ConnectionString;
    }
  }

  private PostgresTestAvailability(
    string connectionString,
    PostgreSqlContainer? postgreSqlContainer)
  {
    ConnectionString = connectionString;
    PostgreSqlContainer = postgreSqlContainer;
  }

  public static async Task<PostgresTestAvailability> ResolveAsync(string containerDatabaseName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(containerDatabaseName);

    string? fromEnv = Environment.GetEnvironmentVariable("PostgresDbOptions__ConnectionString")
      ?? Environment.GetEnvironmentVariable("ConnectionStrings__postgres-db");

    if (!string.IsNullOrWhiteSpace(fromEnv))
    {
      return new PostgresTestAvailability(fromEnv, postgreSqlContainer: null);
    }

    return await FromContainerAsync(() => StartContainerAsync(containerDatabaseName));
  }

  public static async Task<PostgresTestAvailability> FromContainerAsync(Func<Task<PostgreSqlContainer>> startContainer)
  {
    ArgumentNullException.ThrowIfNull(startContainer);
    try
    {
      PostgreSqlContainer postgreSqlContainer = await startContainer();
      return new PostgresTestAvailability(postgreSqlContainer.GetConnectionString(), postgreSqlContainer);
    }
    catch (Exception exception) when (
      exception is DotNet.Testcontainers.Builders.DockerUnavailableException
        or ResourceReaperException
        or DockerApiException
        or DockerContainerNotFoundException
        or HttpRequestException
        or TimeoutException
        or IOException)
    {
      throw new InvalidOperationException(
        "Postgres is unavailable. Start Docker or set PostgresDbOptions__ConnectionString or " +
        "ConnectionStrings__postgres-db. " + exception.Message, exception);
    }
  }

  private static async Task<PostgreSqlContainer> StartContainerAsync(string containerDatabaseName)
  {
    const int attempts = 2;
    for (int attempt = 1; ; attempt++)
    {
      PostgreSqlContainer postgreSqlContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase(containerDatabaseName)
        .WithUsername("timewarp")
        .WithPassword("timewarp")
        .Build();
      try
      {
        await postgreSqlContainer.StartAsync();
        await WaitForHostPortAsync(postgreSqlContainer.Hostname, postgreSqlContainer.GetMappedPublicPort(PostgreSqlBuilder.PostgreSqlPort));
        return postgreSqlContainer;
      }
      catch (Exception exception) when (exception is ResourceReaperException or TimeoutException)
      {
        await postgreSqlContainer.DisposeAsync();
        if (attempt >= attempts) throw;
        Console.WriteLine($"[RETRY] Postgres container start (attempt {attempt} of {attempts}): {exception.Message}");
      }
    }
  }

  private static async Task WaitForHostPortAsync(string host, int port)
  {
    DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
    while (true)
    {
      try
      {
        using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(5));
        using TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(host, port, timeoutCancellationTokenSource.Token);
        return;
      }
      catch (Exception exception) when ((exception is SocketException or OperationCanceledException) && DateTime.UtcNow < deadline)
      {
        await Task.Delay(TimeSpan.FromMilliseconds(200));
      }
      catch (Exception exception) when (exception is SocketException or OperationCanceledException)
      {
        throw new TimeoutException($"Postgres container port {host}:{port} did not accept connections within 30s.", exception);
      }
    }
  }
}
