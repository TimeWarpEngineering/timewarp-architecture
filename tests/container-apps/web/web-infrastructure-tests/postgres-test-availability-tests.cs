#region Purpose
// Verify Docker failure guidance without changing the process environment or contacting Docker.
#endregion

namespace PostgresTestAvailability_;

internal class Container_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Container_Given_>();

  public static async Task Unavailable_Docker_Should_Explain_How_To_Supply_Postgres()
  {
    DotNet.Testcontainers.Builders.DockerUnavailableException dockerUnavailableException = new("Docker endpoint refused the connection.");
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
      () => PostgresTestAvailability.FromContainerAsync(() => throw dockerUnavailableException));

    invalidOperationException.Message.ShouldContain("Start Docker");
    invalidOperationException.Message.ShouldContain("PostgresDbOptions__ConnectionString");
    invalidOperationException.Message.ShouldContain("ConnectionStrings__postgres-db");
    invalidOperationException.InnerException.ShouldBeSameAs(dockerUnavailableException);
  }
}
