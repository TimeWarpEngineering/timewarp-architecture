#region Purpose
// Verify the job store remains resolvable without a configured Postgres database.
#endregion

namespace JobRegistration_;

internal class No_connection
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<No_connection>();

  private sealed record Request : IJobRequest;

  public static async Task Enqueue_requires_a_connection()
  {
    ServiceCollection serviceCollection = new();
    PostgresDbModule.ConfigureServices(serviceCollection, new ConfigurationBuilder().Build());
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    IJobStore jobStore = asyncServiceScope.ServiceProvider.GetRequiredService<IJobStore>();
    await Should.ThrowAsync<InvalidOperationException>(() => jobStore.EnqueueAsync(new Request(), 1));
  }
}
