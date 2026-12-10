#region Purpose
// Web-server routes that are served but are not OpenAPI operations, for x-timewarp-excluded-routes.
#endregion

#region Design
// Task 458-007: info.description says a missing path is an exclusion, so every route this host
// maps outside FastEndpoints is listed here or in OpenApiDiscoveryCoverage's shared list (the
// well-known documents, WebMCP, liveness). Each path is the constant the Map call uses, so a
// renamed route moves the entry with it. Not listed: Razor pages, MapStaticAssets files, Blazor
// framework routes, the OpenAPI document and Scalar, and Development-only routes (/health and the
// TimeWarp.State DevTools config); the document description names those families
// (OpenApiDiscoveryCoverage.UnlistedFamilies). One entry per method: the dictation path maps GET
// and CONNECT, so it has two; each discovery document maps GET and HEAD, so DiscoveryDocument
// emits both. The discovery-coverage test (WebServer_Given_) enumerates the real host's endpoints
// and their methods and fails on a route or method that is in none of these groups.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerOpenApiExcludedRoutes
{
  internal const string SignalRNegotiateSuffix = "/negotiate";

  private const string DictationReason =
    "WebSocket for Ask dictation audio (GET upgrade on HTTP/1.1, CONNECT on HTTP/2). Requires the identity "
    + "session. A request that is not a WebSocket upgrade is 400.";

  internal static readonly OpenApiExcludedRoute[] All =
  [
    new("GET", BrandStylesheet.Path, "Brand stylesheet (text/css) rendered from BrandOptions. Anonymous."),
    new("GET", BrandDocument.Path, "BrandOptions as application/json for the WebAssembly host. Anonymous."),
    new("GET", WebManifest.Path, "Web app manifest (" + WebManifest.ContentType + "). Anonymous."),
    new
    (
      "POST",
      ChatHubConstants.Route + SignalRNegotiateSuffix,
      "SignalR negotiate for the SPA chat hub. A SignalR client calls it; it is not REST."
    ),
    new("GET", ChatHubConstants.Route, "SignalR connection for the SPA chat hub (WebSocket, server-sent events, or long polling)."),
    new("GET", TranscribeAgentAudio.StreamPath, DictationReason),
    new("CONNECT", TranscribeAgentAudio.StreamPath, DictationReason),
    .. DiscoveryDocument(ApiCatalog.Path, "RFC 9727 API Catalog (" + ApiCatalog.MediaType + "). Absolute links on the request origin. Link rel=\"api-catalog\" on GET and HEAD. Anonymous."),
    .. DiscoveryDocument(AiCatalog.Path, "ARD catalog of the live agent surfaces (application/json, Access-Control-Allow-Origin: *). Anonymous."),
    .. DiscoveryDocument(RobotsDocument.Path, "robots.txt generated per request: crawl policy, Content-Signal, absolute Sitemap and Agentmap. Anonymous."),
    .. DiscoveryDocument(AgentDiscoveryLinks.SearchPath, "Search for Agents Markdown API (text/markdown, Accept-Query). Anonymous. Never 402. Query parameter q."),
    .. DiscoveryDocument(AgentDiscoveryLinks.PoppyPath, "Personal Agent Protocol v0.1 website-only manifest (application/json). Anonymous. Never 402."),
    .. DiscoveryDocument(WebBotAuthDirectory.Path, "Web Bot Auth public key directory (" + WebBotAuthDirectory.MediaType + "). Ed25519 JWK, no private parameter. Anonymous. Never 402."),
  ];

  private static OpenApiExcludedRoute[] DiscoveryDocument(string path, string reason) =>
  [
    new("GET", path, reason, AgentDiscoveryLinks.LlmsPath),
    new("HEAD", path, reason, AgentDiscoveryLinks.LlmsPath),
  ];
}
