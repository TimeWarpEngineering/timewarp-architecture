#region Purpose
// Unique DI entry for the SPA ClientPipeline generated mediator.
#endregion

#region Design
// AddGeneratedMediator is internal to TimeWarp.Mediator.Generated in the emitting assembly.
// Web.Server and the SPA integration tests call this public wrapper. The wrapper is compiled
// here, where only this host's generator exists. Register routing alongside its generated
// handlers so every host can construct RouteState with its scoped location reconciler.
#endregion

namespace TimeWarp.Architecture.Web.Spa;

public static class SpaGeneratedMediator
{
  public static IServiceCollection AddWebSpaGeneratedMediator(this IServiceCollection serviceCollection) =>
    serviceCollection.AddGeneratedMediator<ClientPipeline>().AddTimeWarpStateRouting();
}
