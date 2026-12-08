#region Purpose
// Renders robots.txt per request so Sitemap and Agentmap are absolute URLs on the origin that served it.
#endregion

#region Design
// RFC 9309 and the sitemaps protocol want an absolute Sitemap URL, and the template has no fixed
// public origin, so the file is generated: the crawl policy text is constant and only the last two
// lines take the origin. Agentmap points at the ARD catalog (ARD spec discovery via robots.txt).
// Policy: every listed AI crawler and * are allowed, each with the same Content-Signal line
// (ai-train=yes, search=yes, ai-input=yes). The bot list is data so a test can count the groups.
// This replaced the static web-spa/wwwroot/robots.txt (task 575-001): a static asset and a mapped
// route on the same path would be ambiguous.
// Render: origin is an absolute http(s) URL ending in "/" (LinkPreview.ResolveOrigin's shape).
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class RobotsDocument
{
  public const string Path = AgentDiscoveryLinks.RobotsPath;
  public const string ContentType = "text/plain; charset=utf-8";
  public const string ContentSignal = "ai-train=yes, search=yes, ai-input=yes";

  public static IReadOnlyList<string> AiUserAgents { get; } =
  [
    "GPTBot",
    "OAI-SearchBot",
    "ChatGPT-User",
    "ClaudeBot",
    "Claude-Web",
    "anthropic-ai",
    "Google-Extended",
    "Applebot-Extended",
    "Amazonbot",
    "PerplexityBot",
    "Bytespider",
    "CCBot",
  ];

  private const string Preamble =
    """
    # TimeWarp.Architecture template host — agent-welcome posture.
    # We do NOT block AI crawlers by default. Cloudflare (optional) is the outer
    # ring for volumetric abuse; app law is TimeWarp.Identity + TimeWarp.402.
    #
    # Content signals (per contentsignals.org / Content-Signal in robots):
    #   ai-train: training / fine-tuning AI models
    #   ai-input: using content as AI input / context (RAG, grounding)
    #   search:   building a search index
    #
    # Policy: welcome agents to train, index, and use public discovery surfaces.
    # Paid capability (x402) is separate from crawl/train rights.
    """;

  public static string Render(Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(originUri);

    StringBuilder stringBuilder = new();
    stringBuilder.Append(Preamble).Append('\n');
    foreach (string userAgent in AiUserAgents)
    {
      AppendGroup(stringBuilder, userAgent);
    }

    AppendGroup(stringBuilder, "*");
    stringBuilder.Append("# Absolute URLs on the origin that served this file.\n");
    stringBuilder.Append("Sitemap: ").Append(ApiCatalog.Absolute(originUri, AgentDiscoveryLinks.SitemapPath)).Append('\n');
    stringBuilder.Append("Agentmap: ").Append(ApiCatalog.Absolute(originUri, AgentDiscoveryLinks.AiCatalogPath)).Append('\n');
    return stringBuilder.ToString();
  }

  private static void AppendGroup(StringBuilder stringBuilder, string userAgent)
  {
    stringBuilder.Append('\n');
    stringBuilder.Append("User-agent: ").Append(userAgent).Append('\n');
    stringBuilder.Append("Allow: /\n");
    stringBuilder.Append("Content-Signal: ").Append(ContentSignal).Append('\n');
  }
}
