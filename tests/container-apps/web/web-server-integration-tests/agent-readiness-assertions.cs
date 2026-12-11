#region Purpose
// Shared assertions for the agent-readiness suite: Link headers, HTML meta values, and the API Catalog linkset.
#endregion

#region Design
// Extracted from agent-readiness-tests.cs to keep that file under the line limit. Pure
// functions of a response or document; the origin is passed in so the forwarded-origin test can
// reuse ShouldBeApiCatalog.
#endregion

namespace AgentReadiness_;

internal static class AgentReadinessAssertions
{
  internal static string MetaContent(string html, string name)
  {
    string marker = "<meta name=\"" + name + "\" content=\"";
    int start = html.IndexOf(marker, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0, name);
    start += marker.Length;
    int end = html.IndexOf('"', start, StringComparison.Ordinal);
    end.ShouldBeGreaterThan(start, name);
    return html[start..end];
  }

  internal static void ShouldCarryHomeLinks(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.Headers.TryGetValues("Link", out IEnumerable<string>? linkValues).ShouldBeTrue("Link header missing");
    string links = string.Join(", ", linkValues!);
    links.ShouldContain("</.well-known/api-catalog>; rel=\"api-catalog\"");
    links.ShouldContain("</openapi/v1.json>; rel=\"service-desc\"; type=\"application/openapi+json\"");
    links.ShouldContain("</llms.txt>; rel=\"service-doc\"; type=\"text/markdown\"");
    links.ShouldContain("</.well-known/agent-skills/index.json>; rel=\"describedby\"; type=\"application/json\"");
    links.ShouldContain("</.well-known/ai-catalog.json>; rel=\"ai-catalog\"; type=\"application/json\"");
  }

  internal static void ShouldBeApiCatalog(string json, string origin)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement linkset = jsonDocument.RootElement.GetProperty("linkset");
    linkset.GetArrayLength().ShouldBe(4);
    JsonElement entry = linkset[0];
    entry.GetProperty("anchor").GetString().ShouldBe(origin + "api");

    ShouldLink(entry, "service-desc", origin + "openapi/v1.json", "application/openapi+json");
    ShouldLink(entry, "service-doc", origin + "scalar/v1", "text/html");
    ShouldLink(entry, "service-doc", origin + "llms.txt", "text/markdown");
    ShouldLink(entry, "status", origin + "api/health", "text/plain");

    JsonElement mcpEntry = linkset[1];
    mcpEntry.GetProperty("anchor").GetString().ShouldBe(origin + "mcp");
    ShouldLink(mcpEntry, "service-desc", origin + ".well-known/mcp/server-card.json", "application/mcp-server-card+json");
    ShouldLink(mcpEntry, "service-doc", origin + "llms.txt", "text/markdown");

    JsonElement ucpEntry = linkset[2];
    ucpEntry.GetProperty("anchor").GetString().ShouldBe(origin + "ucp/v1");
    ShouldLink(ucpEntry, "service-desc", origin + ".well-known/ucp", "application/json");
    ShouldLink(ucpEntry, "service-doc", origin + "llms.txt", "text/markdown");

    JsonElement acpEntry = linkset[3];
    acpEntry.GetProperty("anchor").GetString().ShouldBe(origin + "acp/v1");
    ShouldLink(acpEntry, "service-desc", origin + ".well-known/acp.json", "application/json");
    ShouldLink(acpEntry, "service-doc", origin + "llms.txt", "text/markdown");
  }

  internal static void ShouldLink(JsonElement entry, string relation, string href, string mediaType)
  {
    JsonElement targets = entry.GetProperty(relation);
    bool found = targets.EnumerateArray().Any
    (
      target => target.GetProperty("href").GetString() == href && target.GetProperty("type").GetString() == mediaType
    );
    found.ShouldBeTrue(relation + " → " + href + " (" + mediaType + ") in " + targets);
  }
}
