#region Purpose
// Profile concern's in-memory store default: registers IProfileStore for zero-infra hosts.
#endregion

#region Design
// Task 148 D4: mirrors InMemoryIdentityStoresModule — a concern-local module called from
// Web.Server Program so Program stays free of per-store lines. PostgresDbModule replaces
// IProfileStore with scoped EfProfileStore when a connection string is present; skip-mode
// keeps this singleton. IProfileAvatarStore is registered here too, so a custom avatar works
// with no database. PostgresDbModule replaces that registration when a connection string is present.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed class InMemoryProfileStoresModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    _ = configuration;
    serviceCollection.AddSingleton<IProfileStore, InMemoryProfileStore>();
    serviceCollection.AddSingleton<IProfileAvatarStore, InMemoryProfileAvatarStore>();
    serviceCollection.AddScoped<IProfileEmailLookup, ProfileEmailLookup>();
    serviceCollection.AddScoped<IProfileDirectory, ProfileDirectory>();
  }
}
