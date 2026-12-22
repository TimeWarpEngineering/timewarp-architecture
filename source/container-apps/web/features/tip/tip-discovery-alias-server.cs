#region Purpose
// Rewrites bare /api to the voluntary tip jar so commerce scanners probing conventional API roots see x402.
#endregion

#region Design
// timewarp-software tip.js pattern: /api and /api/ are discovery aliases that normalize to the
// canonical resource /api/tip. Free routes never enter this rewrite. Challenge Resource stays
// /api/tip (TipOptions.Resource) — only the request path is rewritten so FastEndpoints hits
// SubmitTip. Exact path only: /api/health, /api/identity/…, /api/demo/… are unchanged.
// Runs before UseRouting (same slot as markdown negotiation) so endpoint matching sees /api/tip.
// Ingress (YARP/AppHost) must also pin exact /api → Web.Server or bare /api falls to api-server's
// /api/{**catch-all} and never reaches this rewrite (task 104-020).
#endregion

namespace TimeWarp.Architecture.Features.Tip;

public static class TipDiscoveryAlias
{
  public static readonly PathString CanonicalTipPathString = new("/api/tip");

  public static bool IsAliasPath(PathString pathString)
  {
    string value = pathString.Value ?? string.Empty;
    return value.Equals("/api", StringComparison.OrdinalIgnoreCase)
      || value.Equals("/api/", StringComparison.OrdinalIgnoreCase);
  }

  public static IApplicationBuilder UseTipDiscoveryAlias(this IApplicationBuilder applicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(applicationBuilder);
    return applicationBuilder.Use(static async (httpContext, next) =>
    {
      if (IsAliasPath(httpContext.Request.Path))
      {
        httpContext.Request.Path = CanonicalTipPathString;
      }

      await next().ConfigureAwait(false);
    });
  }
}
