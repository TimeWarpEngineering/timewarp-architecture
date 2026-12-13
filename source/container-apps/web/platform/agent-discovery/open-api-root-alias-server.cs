#region Purpose
// Serves the OpenAPI document at GET /openapi.json, the path MPP payment discovery requires, as an alias of /openapi/v1.json.
#endregion

#region Design
// draft-payment-discovery-01 section 4: payment discovery is GET /openapi.json (application/json).
// The same document stays at /openapi/v1.json for Scalar, the Link headers, and existing clients,
// so the alias rewrites the request path before routing (the TipDiscoveryAlias pattern) and
// MapOpenApi answers both with one generator and one set of transformers; the two cannot drift.
// Exact path only, any method (MapOpenApi then answers 405 for a non-GET). Free route: never 402.
// Not an endpoint of its own, so it needs no x-timewarp-excluded-routes row; the document's
// payment note and the discovery docs name it. Ingress sends non-/api paths to Web.Server.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class OpenApiRootAlias
{
  public const string Path = "/openapi.json";

  public static IApplicationBuilder UseOpenApiRootAlias(this IApplicationBuilder applicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(applicationBuilder);
    return applicationBuilder.Use(static async (httpContext, next) =>
    {
      if (string.Equals(httpContext.Request.Path.Value, Path, StringComparison.OrdinalIgnoreCase))
      {
        httpContext.Request.Path = AgentDiscoveryLinks.OpenApiPath;
      }

      await next().ConfigureAwait(false);
    });
  }
}
