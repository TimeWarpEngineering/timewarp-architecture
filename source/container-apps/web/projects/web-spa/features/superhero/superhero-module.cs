#region Purpose
// DI registration for the superhero feature: the gRPC client provider its state actions depend on.
#endregion

namespace TimeWarp.Architecture.Features.Superheros;

internal class SuperheroModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    _ = configuration; // Avoids "unused parameter" warning; the method is a placeholder
    serviceCollection.AddScoped<SuperheroGrpcServiceProvider>();
  }
}
