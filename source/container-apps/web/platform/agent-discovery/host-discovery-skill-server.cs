#region Purpose
// Renders the host-discovery agent skill: a map of this host's agent-facing discovery surfaces.
#endregion

#region Design
// Task 628. Every path is the constant the surface's own Map call or contract uses
// (AgentDiscoveryLinks, the protocol adapters, the [ApiRoute]s through ContractRoute), the backend
// MCP tool table is McpTools.All, and the WebMCP route-scoped routes are
// WebMcpDiscoveryCatalog.AgentToolRouteTemplates, the rows /.well-known/webmcp.json publishes. So
// the skill names only surfaces the host has. The readiness drift test checks every path the
// served text names against the running host. llms.txt names the same OpenAPI exclusions
// (open-api-discovery-coverage-tests reads both).
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class HostDiscoverySkill
{
  public const string Name = "host-discovery";
  public const string Path = "/.well-known/agent-skills/" + Name + "/SKILL.md";
  public const string IndexMarkdownPath = "/index.md";
  public const string ExcludedRoutesExtension = "x-timewarp-excluded-routes";

  public static string Description(string productName) =>
    "Locate agent-facing discovery surfaces on a " + productName + " host (llms.txt, auth.md, OpenAPI, MCP/A2A cards, "
    + "Agent Skills index, Web Bot Auth directory, UCP and ACP checkout, markdown negotiation). Use when scanning or "
    + "onboarding against this host.";

  public static string Render(string productName, IReadOnlyList<string> routeScopedToolRoutes)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(productName);
    ArgumentNullException.ThrowIfNull(routeScopedToolRoutes);
    const string tipAliasPath = TimeWarp.Foundation.Configuration.IngressPaths.TipDiscoveryAliasPath;
    var tipContractRoute = ContractRoute.Of(typeof(Features.Tip.SubmitTip.Query));
    var meteredContractRoute = ContractRoute.Of(typeof(Features.MeteredCapability.InvokeMeteredCapability.Query));
    var offersContractRoute = ContractRoute.Of(typeof(Features.AgenticCheckout.GetCheckoutOffers.Query));
    var sessionsContractRoute = ContractRoute.Of(typeof(Features.AgenticCheckout.CreateCheckoutSession.Command));
    var completeContractRoute = ContractRoute.Of(typeof(Features.AgenticCheckout.CompleteCheckoutSession.Command));

    StringBuilder stringBuilder = new();
    stringBuilder.Append(AgentSkills.FrontMatter(Name, Description(productName)));
    stringBuilder.Append("# ").Append(productName).Append(" — discovery map\n\n");
    stringBuilder.Append("Stable root-relative paths. Resolve against the origin that served this skill.\n\n");

    stringBuilder.Append("## Start here\n\n");
    stringBuilder.Append("| Surface | Path |\n|---------|------|\n");
    Row(stringBuilder, "Discovery index", Code(AgentDiscoveryLinks.LlmsPath));
    Row(stringBuilder, "Auth story", Code(AgentDiscoveryLinks.AuthPath));
    Row(stringBuilder, "Home (markdown twin)", Code(IndexMarkdownPath) + " (also `Accept: text/markdown` on " + Code(AgentDiscoveryLinks.HomePath) + ")");
    Row(stringBuilder, "Crawl policy + Content Signals", Code(RobotsDocument.Path) + " (absolute `Sitemap:` and `Agentmap:`)");
    Row(stringBuilder, "Sitemap", Code(AgentDiscoveryLinks.SitemapPath));
    Row(stringBuilder, "OpenAPI", Code(AgentDiscoveryLinks.OpenApiPath) + " (same document at " + Code(OpenApiRootAlias.Path) + ", the MPP payment-discovery path)");
    Row(stringBuilder, "Scalar UI", Code(AgentDiscoveryLinks.ScalarPath));
    Row(stringBuilder, "Health", Code(AgentDiscoveryLinks.HealthPath));
    stringBuilder.Append('\n');

    stringBuilder.Append(Code(AgentDiscoveryLinks.OpenApiPath)).Append(" includes the FastEndpoints operations, `GET ")
      .Append(AgentDiscoveryLinks.HealthPath).Append("`, and `GET|POST ").Append(tipAliasPath).Append("` (rewrite alias of ")
      .Append(tipContractRoute.Code).Append(", including `").Append(tipAliasPath).Append("/`). It excludes the protocol cards below, ")
      .Append(Code(WebMcpDiscoveryCatalog.DocumentPath)).Append(", liveness (`GET ")
      .Append(TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath)
      .Append("`), and the other web-server routes that are not REST operations. That exclusion is the document description and `")
      .Append(ExcludedRoutesExtension).Append("`. Scalar (").Append(Code(AgentDiscoveryLinks.ScalarPath))
      .Append(") shows the description. The index is ").Append(Code(AgentDiscoveryLinks.LlmsPath)).Append(".\n\n");

    stringBuilder.Append("## Protocol cards (v1 minimal)\n\n");
    stringBuilder.Append("| Card | Path |\n|------|------|\n");
    Row(stringBuilder, "MCP Server Card", Code(AgentDiscoveryLinks.McpServerCardPath) + " (alias " + Code(AgentDiscoveryLinks.McpServerCardAliasPath) + "); server `POST " + McpEndpoint.Path + "`");
    Row(stringBuilder, "Agent Skills index", Code(AgentSkills.IndexPath));
    Row(stringBuilder, "A2A Agent Card", Code(AgentDiscoveryLinks.AgentCardPath) + " (alias " + Code(AgentDiscoveryLinks.AgentCardAliasPath) + ")");
    Row(stringBuilder, "API Catalog (RFC 9727)", Code(ApiCatalog.Path) + " (`" + ApiCatalog.MediaType + "`)");
    Row(stringBuilder, "ARD catalog", Code(AiCatalog.Path) + " (`Access-Control-Allow-Origin: *`)");
    Row(stringBuilder, "Search for Agents", Code(AgentDiscoveryLinks.SearchPath) + " (`GET`, query `q`, `text/markdown`, `Accept-Query`)");
    Row(stringBuilder, "Poppy manifest", Code(AgentDiscoveryLinks.PoppyPath) + " (Personal Agent Protocol v0.1, website-only)");
    Row(stringBuilder, "Web Bot Auth directory", Code(WebBotAuth.WebBotAuthDirectory.Path) + " (`" + WebBotAuth.WebBotAuthDirectory.MediaType + "`, public Ed25519 JWK, no private parameter, never HTTP 402)");
    Row(stringBuilder, "UCP business profile", Code(UcpCheckoutAdapter.ProfilePath) + " (Universal Commerce Protocol; REST checkout at " + Code(UcpCheckoutAdapter.RestBasePath) + ", schema " + Code(UcpCheckoutAdapter.SchemaPath) + ", never HTTP 402)");
    Row(stringBuilder, "ACP discovery", Code(AcpCheckoutAdapter.DiscoveryPath) + " (Agentic Commerce Protocol; `api_base_url` " + Code(AcpCheckoutAdapter.ApiBasePath) + ", never HTTP 402)");
    stringBuilder.Append('\n');

    stringBuilder.Append(Code(AgentDiscoveryLinks.HomePath))
      .Append(" sends RFC 8288 `Link` headers for `api-catalog`, `service-desc`, `service-doc`, `describedby`, and `ai-catalog`. ")
      .Append("The API Catalog and ARD catalog carry absolute URLs built from the origin that served them. The ARD catalog lists only ")
      .Append("live surfaces (OpenAPI, Agent Skills index, A2A card, WebMCP document, the MCP server card, and the UCP and ACP checkout ")
      .Append("documents). The API Catalog has entries anchored at `<origin>").Append(McpEndpoint.Path).Append("`, `<origin>")
      .Append(UcpCheckoutAdapter.RestBasePath).Append("`, and `<origin>").Append(AcpCheckoutAdapter.ApiBasePath).Append("`.\n\n");
    stringBuilder.Append("**Honesty:** the MCP card is generated from the live server's tool list (`capabilities.tools` true), so it names ")
      .Append("only tools ").Append(Code(McpEndpoint.Path)).Append(" runs. The A2A card is unsigned v1 discovery metadata; full A2A JSON-RPC ")
      .Append("task protocol is not hosted yet. Agent Skills listed in the index are generated from this host's code, and each digest is ")
      .Append("the SHA-256 of the bytes served at its URL.\n\n");

    stringBuilder.Append("## Markdown negotiation\n\n```bash\n");
    stringBuilder.Append("curl -sS -H 'Accept: text/markdown' https://<host>" + AgentDiscoveryLinks.HomePath + "\n");
    stringBuilder.Append("curl -sS https://<host>").Append(IndexMarkdownPath).Append('\n');
    stringBuilder.Append("curl -sS https://<host>").Append(AgentDiscoveryLinks.AuthPath).Append('\n');
    stringBuilder.Append("```\n\nBrowser `Accept: text/html` still serves the Blazor SPA.\n\n");

    stringBuilder.Append("## Content usage preferences\n\n`").Append(RobotsDocument.ContentSignal).Append("` — see ")
      .Append(Code(RobotsDocument.Path)).Append(".\n\n");

    stringBuilder.Append("## Backend MCP (Streamable HTTP)\n\n");
    stringBuilder.Append("`POST ").Append(McpEndpoint.Path).Append("` is anonymous, read-only, and stateless (JSON-RPC 2.0, one ")
      .Append("`application/json` response per POST, no session id; `GET` and `DELETE` are 405). It answers `initialize`, `ping`, ")
      .Append("`tools/list`, and `tools/call`, and never returns HTTP 402.\n\n");
    stringBuilder.Append("| Tool | Arguments | Does |\n|------|-----------|------|\n");
    foreach (McpTool mcpTool in McpTools.All)
    {
      string arguments = mcpTool.McpToolArgument is null
        ? "none"
        : (mcpTool.McpToolArgument.Required ? "required `" : "optional `") + mcpTool.McpToolArgument.Name + "`";
      Row(stringBuilder, "`" + mcpTool.Name + "`", arguments + " | " + mcpTool.Title);
    }

    stringBuilder.Append("\n```bash\ncurl -sS https://<host>").Append(McpEndpoint.Path)
      .Append(" -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' \\\n")
      .Append("  -d '{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}'\n```\n\n");

    stringBuilder.Append("## WebMCP (browser tools)\n\n");
    stringBuilder.Append("Backend MCP (").Append(Code(McpEndpoint.Path)).Append(", card ").Append(Code(AgentDiscoveryLinks.McpServerCardPath))
      .Append(") and frontend WebMCP are separate transports. The backend tools are in that card and run over HTTP; the browser ")
      .Append("tools below run in the page.\n\n");
    stringBuilder.Append("WebMCP tools register in the browser with `document.modelContext.registerTool` (fallback `navigator.modelContext`). ")
      .Append("The generated list is ").Append(Code(WebMcpDiscoveryCatalog.DocumentPath))
      .Append(" (from the page registry, not a hand-written tool list). ").Append(Code(AgentDiscoveryLinks.HomePath))
      .Append(" registers `").Append(AgentNavigate.ToolName).Append("` during HTML parse. `").Append(AgentSiteMap.ToolName)
      .Append("` and `").Append(Components.PageAgentContext.ToolName).Append("` are on every page once it is interactive. ");
    if (routeScopedToolRoutes.Count == 0)
    {
      stringBuilder.Append("No route adds its own tools.\n\n");
    }
    else
    {
      stringBuilder.Append("Route-scoped tools run only on the matching SPA route: ")
        .AppendJoin(", ", routeScopedToolRoutes.Select(Code))
        .Append(" add their own actions, and a call from another route returns a navigate offer.\n\n");
    }

    stringBuilder.Append("Inspector: `").Append(WebMcpDiscoveryCatalog.FeatureDetect).Append("`. Chrome Canary flag `")
      .Append(WebMcpDiscoveryCatalog.ChromeFlag).Append("`, or the ").Append(WebMcpDiscoveryCatalog.Polyfill)
      .Append(" polyfill. Then ").Append(WebMcpDiscoveryCatalog.Trace).Append(".\n\n");
    stringBuilder.Append("```bash\ncurl -sS https://<host>").Append(WebMcpDiscoveryCatalog.DocumentPath).Append("\n```\n\n");

    stringBuilder.Append("## Agentic checkout (UCP and ACP)\n\n");
    stringBuilder.Append("Digital offers only: `").Append(DigitalOfferCatalog.TipOfferId).Append("` and `")
      .Append(DigitalOfferCatalog.CreditPackOfferId).Append("` (catalog ").Append(offersContractRoute.MethodAndPath)
      .Append("). One checkout, three bindings: the OpenAPI operations under ").Append(sessionsContractRoute.Code)
      .Append(", the UCP routes under ").Append(Code(UcpCheckoutAdapter.SessionsPath))
      .Append(", and the ACP routes under ").Append(Code(AcpCheckoutAdapter.SessionsPath))
      .Append(" (create, read, update, complete, and cancel). Complete pays the session total with x402: unpaid → 402 + ")
      .Append("`PAYMENT-REQUIRED`; payment disabled → 503, never 402. A credit pack needs the agent's bearer on complete.\n\n");
    stringBuilder.Append("```bash\ncurl -sS https://<host>").Append(UcpCheckoutAdapter.ProfilePath)
      .Append("\ncurl -sS https://<host>").Append(AcpCheckoutAdapter.DiscoveryPath).Append("\n```\n\n");

    stringBuilder.Append("## Payment rails (x402 and MPP)\n\n");
    stringBuilder.Append("Paid routes (").Append(tipContractRoute.Code).Append(", ").Append(meteredContractRoute.Code).Append(", checkout complete ")
      .Append(completeContractRoute.MethodAndPath).Append(") answer an unpaid call with one 402. It always carries the x402 ")
      .Append("`PAYMENT-REQUIRED` challenge. Where the deployment turns MPP on, it also carries `WWW-Authenticate: Payment` ")
      .Append("(Machine Payment Protocol, intent `charge`), one value per method. `evm` with the `")
      .Append(EvmChargeOptions.AuthorizationCredentialType).Append("` credential. ")
      .Append("Only native USDC on Base Sepolia is offered. Never send funds first. Manual transfers, exchange ")
      .Append("withdrawals, relayed transfers and contract-wallet signatures cannot pay. Sign EIP-3009 ")
      .Append("`TransferWithAuthorization` for this challenge. Include `from`, `to`, `value`, `validAfter`, ")
      .Append("`validBefore` (challenge expiry in Unix seconds), `nonce` (Keccak-256 of the UTF-8 challenge ID followed ")
      .Append("by the realm) and `signature` in the payload. ")
      .Append("Every payload value must be a JSON string. Use the EIP-712 domain with name `USDC`, version `2`, ")
      .Append("chainId `84532` and verifyingContract `").Append(EvmNetworks.BaseSepoliaUsdc)
      .Append("`. The facilitator submits the signed authorization. ")
      .Append("Retry with `Authorization: Payment …`, or `Payment-Authorization` when the challenge says ")
      .Append("`header=\"Payment-Authorization\"`. The `lightning` method offers a fresh BOLT11 invoice in sats (pay it, then retry with the ")
      .Append("`{\"preimage\":\"<64 hex>\"}` payload the same way). A paid MPP call answers 200 with `Payment-Receipt`. ")
      .Append(Code(OpenApiRootAlias.Path)).Append(" lists `x-payment-info` offers only on operations that really offer MPP.\n\n");

    stringBuilder.Append("## What not to invent\n\n");
    stringBuilder.Append("- Do not assume email/password registration exists.\n");
    stringBuilder.Append("- Do not assume paid x402 tip/meter URLs until linked from ").Append(Code(AgentDiscoveryLinks.LlmsPath))
      .Append(" / ").Append(Code(AgentDiscoveryLinks.AuthPath)).Append(".\n");
    stringBuilder.Append("- Free/discovery routes never return HTTP 402; disabled payment → 503 on paid routes.\n");
    return stringBuilder.ToString();
  }

  private static string Code(string path) => "`" + path + "`";

  private static void Row(StringBuilder stringBuilder, string surface, string path) =>
    stringBuilder.Append("| ").Append(surface).Append(" | ").Append(path).Append(" |\n");
}
