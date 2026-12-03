#region Purpose
// Single source of truth for service-discovery names shared by the Aspire AppHost and every client that resolves a service BaseAddress.
#endregion

#region Design
// Aspire AppHost resource names must equal these constants: server-side named HttpClients use
// https+http://{name} and service discovery resolves that by resource name, so a mismatch fails
// the first server-side call. Browser clients never use these names; they call the ingress origin
// (IngressPaths).
#endregion

namespace TimeWarp.Foundation.Configuration;

public static class ServiceNames
{
  public const string ApiServiceName = "api-server";
  public const string GrpcServiceName = "grpc-server";
  public const string WebServiceName = "web-server";
  public const string YarpServiceName = "yarp";

  public const string IngressServiceName = "ingress";
}
