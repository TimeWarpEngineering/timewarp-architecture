#region Purpose
// Registers the api-server metering seam: MeteringOptions and the default IUsageMeter.
#endregion

#region Design
// The behavior itself is compile-time (MediatorBehavior in mediator-behaviors.cs), so this module
// only supplies what it resolves. TryAdd keeps a product's IUsageMeter registered before this runs.
#endregion

namespace TimeWarp.Architecture.Api.Server;

internal static class MeteringModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection.Configure<MeteringOptions>(configuration.GetSection(MeteringOptions.SectionName));
    serviceCollection.TryAddSingleton<IUsageMeter, NoOpUsageMeter>();
  }
}
