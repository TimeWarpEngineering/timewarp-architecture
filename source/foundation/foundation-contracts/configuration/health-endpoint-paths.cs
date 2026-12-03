#region Purpose
// Paths every ContainerApp's MapDefaultEndpoints serves its health endpoints on, shared with the
// ingress routes and probes that target them.
#endregion

#region Design
// MapDefaultEndpoints (aspire-service-defaults) maps both paths; the ingress health route rewrites
// IngressPaths.WebServerAlivePath to Alive on web-server. Exposure per environment is
// recorded in MapDefaultEndpoints' Design region: Alive in every environment, Health only in
// Development.
#endregion

namespace TimeWarp.Foundation.Configuration;

public static class HealthEndpointPaths
{
  public const string Alive = "/alive";
  public const string Health = "/health";
}
