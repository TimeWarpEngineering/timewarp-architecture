#region Purpose
// Search for Agents advertisement: HTML meta values and the agent: YAML block inserted into index.md.
#endregion

#region Design
// The four values match the Cloudflare Search for Agents instructions. The endpoint URL is the
// request origin plus /.well-known/search?q={query}. {query} is concatenated, not passed through
// Uri, so it is not percent-encoded. InsertFrontMatter writes the agent: map into an existing
// opening fence (index.md already has title and description) and does not add a second agent: key.
// A document with no fence gets one. Instructions, the endpoint, and the documentation URL are
// double-quoted YAML because they contain colons.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

public static class AgentSearchAdvertisement
{
  public const string Instructions =
    "Use this search API to find relevant content across this site with keywords or natural-language queries, instead of crawling individual pages. Results are returned in Markdown.";

  public const string Method = "GET";

  public const string DocumentationUrl = "https://developers.cloudflare.com/ai-search/how-to/search-for-agents/";

  public const string AcceptQuery = "text/plain, application/json";

  public static string Endpoint(Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    string origin = originUri.AbsoluteUri;
    if (!origin.EndsWith('/', StringComparison.Ordinal))
    {
      origin += "/";
    }

    return origin + ".well-known/search?q={query}";
  }

  public static string InsertFrontMatter(string markdown, Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(markdown);
    ArgumentNullException.ThrowIfNull(originUri);
    if (HasAgentKey(markdown))
    {
      return markdown;
    }

    string block =
      "agent:\n"
      + "  instructions: " + YamlDoubleQuoted(Instructions) + "\n"
      + "  endpoint: " + YamlDoubleQuoted(Endpoint(originUri)) + "\n"
      + "  method: " + Method + "\n"
      + "  documentation: " + YamlDoubleQuoted(DocumentationUrl) + "\n";

    if (markdown.StartsWith("---\r\n", StringComparison.Ordinal))
    {
      return markdown.Insert(5, block);
    }

    if (markdown.StartsWith("---\n", StringComparison.Ordinal))
    {
      return markdown.Insert(4, block);
    }

    return "---\n" + block + "---\n" + markdown;
  }

  private static bool HasAgentKey(string markdown)
  {
    int contentStart = OpeningFenceLength(markdown);
    if (contentStart < 0)
    {
      return false;
    }

    int close = NextFence(markdown, contentStart);
    if (close < 0)
    {
      return false;
    }

    string frontMatter = markdown[contentStart..close];
    foreach (string rawLine in frontMatter.Split('\n'))
    {
      string line = rawLine.TrimEnd('\r');
      if (line == "agent:" || line.StartsWith("agent:", StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static int OpeningFenceLength(string markdown)
  {
    if (markdown.StartsWith("---\r\n", StringComparison.Ordinal))
    {
      return 5;
    }

    if (markdown.StartsWith("---\n", StringComparison.Ordinal))
    {
      return 4;
    }

    return -1;
  }

  private static int NextFence(string markdown, int start)
  {
    int index = start;
    while (index < markdown.Length)
    {
      int lineEnd = markdown.IndexOf('\n', index, StringComparison.Ordinal);
      if (lineEnd < 0)
      {
        lineEnd = markdown.Length;
      }

      string line = markdown[index..lineEnd].TrimEnd('\r');
      if (line == "---")
      {
        return index;
      }

      if (lineEnd == markdown.Length)
      {
        return -1;
      }

      index = lineEnd + 1;
    }

    return -1;
  }

  private static string YamlDoubleQuoted(string value) =>
    "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
