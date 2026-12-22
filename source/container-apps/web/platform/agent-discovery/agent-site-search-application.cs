#region Purpose
// Deterministic public-site search shared by the Search for Agents endpoint and, later, MCP search_site.
#endregion

#region Design
// IAgentSiteSearchService is the contract 575-006 injects. The host supplies IAgentSiteSearchCorpus.
// A null load means the index is unavailable (the endpoint answers 503). A loaded corpus is ranked here.
// Ranking is case-insensitive and requires every whitespace-separated term to occur somewhere in the
// document. Score is title*8 + path*4 + body*1, each field capped at 5 hits, plus 10 when more than
// one term and the collapsed phrase occurs in the body. Zero-score documents are dropped. Order is
// score descending, then path ordinal ascending. Render keeps the top 10 and prints display scores
// so the best hit is 1.000.
// IsHiddenPath rejects /admin, /developer, /debugger, /internal, and anything under /_. Page templates
// that contain '{' are not public pages. OpenAPI routes may contain '{'. A policy whose
// PermissionIds.Prefix equals the prefix of PermissionIds.AdminAccess or PermissionIds.DeveloperAccess
// is not a public operation, so renaming a permission group moves the exclusion with it. The only
// public page policy is AuthorizationConstants.Policies.Anonymous. That constant lives in web-spa,
// which this project cannot reference, so the caller compares the policy and passes the result.
// The rendered heading quotes the query with newlines folded to spaces and no extra escaping, so the
// line starts `# Search results for: "<query>"`.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

using PermissionIds = TimeWarp.Architecture.Features.PermissionIds;

public interface IAgentSiteSearchService
{
  Task<AgentSiteSearchAnswer> SearchAsync(string query, CancellationToken cancellationToken = default);
}

public interface IAgentSiteSearchCorpus
{
  Task<IReadOnlyList<AgentSiteDocument>?> LoadAsync(CancellationToken cancellationToken);
}

public sealed record AgentSiteDocument(string Title, string Path, string Text);

public sealed record AgentSiteSearchHit(string Title, string Path, string Excerpt, int Score);

public sealed class AgentSiteSearchAnswer
{
  private AgentSiteSearchAnswer(bool available, IReadOnlyList<AgentSiteSearchHit> hits)
  {
    Available = available;
    Hits = hits;
  }

  public bool Available { get; }

  public IReadOnlyList<AgentSiteSearchHit> Hits { get; }

  public static AgentSiteSearchAnswer Ready(IReadOnlyList<AgentSiteSearchHit> hits) => new(true, hits);

  public static AgentSiteSearchAnswer Unavailable() => new(false, []);
}

public static class AgentSiteSearch
{
  public const int MaxHits = 10;

  private const int TitleWeight = 8;
  private const int PathWeight = 4;
  private const int BodyWeight = 1;
  private const int PhraseBonus = 10;
  private const int FieldCap = 5;
  private const int ExcerptLength = 240;
  private const int ExcerptRadius = 120;

  private static readonly string AdminPermissionPrefix = PermissionIds.Prefix(PermissionIds.AdminAccess);
  private static readonly string DeveloperPermissionPrefix = PermissionIds.Prefix(PermissionIds.DeveloperAccess);

  public static bool IsHiddenPath(string path)
  {
    if (string.IsNullOrEmpty(path))
    {
      return true;
    }

    string normalized = path.StartsWith('/', StringComparison.Ordinal) ? path : "/" + path;
    if (normalized.StartsWith("/_", StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    return ContainsSegment(normalized, "admin")
      || ContainsSegment(normalized, "developer")
      || ContainsSegment(normalized, "debugger")
      || ContainsSegment(normalized, "internal");
  }

  public static bool IsPublicPage(bool isAnonymous, string path)
  {
    ArgumentNullException.ThrowIfNull(path);
    if (!isAnonymous)
    {
      return false;
    }

    if (path.Contains('{', StringComparison.Ordinal))
    {
      return false;
    }

    return !IsHiddenPath(path);
  }

  public static bool IsPublicOperation(string path, IEnumerable<string> policies)
  {
    ArgumentNullException.ThrowIfNull(policies);
    if (IsHiddenPath(path))
    {
      return false;
    }

    foreach (string policy in policies)
    {
      if (string.IsNullOrWhiteSpace(policy))
      {
        continue;
      }

      string prefix = PermissionIds.Prefix(policy);
      if (string.Equals(prefix, AdminPermissionPrefix, StringComparison.OrdinalIgnoreCase)
        || string.Equals(prefix, DeveloperPermissionPrefix, StringComparison.OrdinalIgnoreCase))
      {
        return false;
      }
    }

    return true;
  }

  public static IReadOnlyList<AgentSiteSearchHit> Rank(string query, IReadOnlyList<AgentSiteDocument> documents)
  {
    ArgumentNullException.ThrowIfNull(query);
    ArgumentNullException.ThrowIfNull(documents);

    string collapsedQuery = CollapseWhitespace(query);
    if (collapsedQuery.Length == 0)
    {
      return [];
    }

    string[] terms = collapsedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    List<AgentSiteSearchHit> hits = [];
    foreach (AgentSiteDocument agentSiteDocument in documents)
    {
      string title = agentSiteDocument.Title ?? "";
      string path = agentSiteDocument.Path ?? "";
      string text = agentSiteDocument.Text ?? "";
      if (!AllTermsPresent(title, path, text, terms))
      {
        continue;
      }

      int score = Math.Min(CountAny(title, terms), FieldCap) * TitleWeight
        + Math.Min(CountAny(path, terms), FieldCap) * PathWeight
        + Math.Min(CountAny(text, terms), FieldCap) * BodyWeight;
      if (terms.Length > 1 && text.Contains(collapsedQuery, StringComparison.OrdinalIgnoreCase))
      {
        score += PhraseBonus;
      }

      if (score == 0)
      {
        continue;
      }

      string excerpt = Excerpt(text.Length == 0 ? title : text, terms[0]);
      hits.Add(new AgentSiteSearchHit(title, path, excerpt, score));
    }

    hits.Sort(static (leftAgentSiteSearchHit, rightAgentSiteSearchHit) =>
    {
      int byScore = rightAgentSiteSearchHit.Score.CompareTo(leftAgentSiteSearchHit.Score);
      return byScore != 0 ? byScore : string.CompareOrdinal(leftAgentSiteSearchHit.Path, rightAgentSiteSearchHit.Path);
    });

    if (hits.Count > MaxHits)
    {
      hits.RemoveRange(MaxHits, hits.Count - MaxHits);
    }

    return hits;
  }

  public static string Render(string query, IReadOnlyList<AgentSiteSearchHit> hits, Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(query);
    ArgumentNullException.ThrowIfNull(hits);
    ArgumentNullException.ThrowIfNull(originUri);

    string headingQuery = query.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    StringBuilder stringBuilder = new();
    stringBuilder.Append("# Search results for: \"").Append(headingQuery).Append("\"\n");
    if (hits.Count == 0)
    {
      stringBuilder.Append('\n').Append("No matching public content.").Append('\n');
      return stringBuilder.ToString();
    }

    int bestScore = hits[0].Score;
    foreach (AgentSiteSearchHit agentSiteSearchHit in hits)
    {
      double normalized = bestScore == 0 ? 0d : (double)agentSiteSearchHit.Score / bestScore;
      stringBuilder.Append('\n').Append("## ").Append(agentSiteSearchHit.Title).Append('\n');
      stringBuilder.Append("Score: ").Append(normalized.ToString("0.000", CultureInfo.InvariantCulture)).Append('\n');
      stringBuilder.Append('\n').Append(agentSiteSearchHit.Excerpt).Append('\n');
      stringBuilder.Append('\n').Append('[').Append(agentSiteSearchHit.Path).Append("](").Append(agentSiteSearchHit.Path).Append(")\n");
      stringBuilder.Append("Canonical: ").Append(Absolute(originUri, agentSiteSearchHit.Path)).Append('\n');
    }

    return stringBuilder.ToString();
  }

  public static string Absolute(Uri originUri, string rootRelativePath)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentNullException.ThrowIfNull(rootRelativePath);
    string origin = originUri.AbsoluteUri;
    if (!origin.EndsWith('/', StringComparison.Ordinal))
    {
      origin += "/";
    }

    return origin + rootRelativePath.TrimStart('/');
  }

  private static bool ContainsSegment(string path, string segment)
  {
    string probe = "/" + segment;
    int index = 0;
    while ((index = path.IndexOf(probe, index, StringComparison.OrdinalIgnoreCase)) >= 0)
    {
      int after = index + probe.Length;
      if (after == path.Length || path[after] == '/')
      {
        return true;
      }

      index = after;
    }

    return false;
  }

  private static bool AllTermsPresent(string title, string path, string text, string[] terms)
  {
    foreach (string term in terms)
    {
      if (Count(title, term) + Count(path, term) + Count(text, term) == 0)
      {
        return false;
      }
    }

    return true;
  }

  private static int CountAny(string haystack, string[] terms)
  {
    int total = 0;
    foreach (string term in terms)
    {
      total += Count(haystack, term);
      if (total >= FieldCap)
      {
        return FieldCap;
      }
    }

    return total;
  }

  private static int Count(string haystack, string needle)
  {
    if (needle.Length == 0 || haystack.Length == 0)
    {
      return 0;
    }

    int count = 0;
    int index = 0;
    while ((index = haystack.IndexOf(needle, index, StringComparison.OrdinalIgnoreCase)) >= 0)
    {
      count++;
      index += needle.Length;
      if (count >= FieldCap)
      {
        return count;
      }
    }

    return count;
  }

  private static string Excerpt(string text, string term)
  {
    string collapsed = CollapseWhitespace(text);
    if (collapsed.Length == 0)
    {
      return "";
    }

    int match = collapsed.IndexOf(term, StringComparison.OrdinalIgnoreCase);
    int start = match < 0 ? 0 : Math.Max(0, match - ExcerptRadius);
    int end = match < 0
      ? Math.Min(collapsed.Length, ExcerptLength)
      : Math.Min(collapsed.Length, match + term.Length + ExcerptRadius);
    if (end - start > ExcerptLength)
    {
      end = start + ExcerptLength;
    }

    string slice = collapsed[start..end];
    if (start > 0)
    {
      slice = "…" + slice;
    }

    if (end < collapsed.Length)
    {
      slice += "…";
    }

    return slice;
  }

  private static string CollapseWhitespace(string value)
  {
    StringBuilder stringBuilder = new(value.Length);
    bool pendingSpace = false;
    foreach (char character in value.Trim())
    {
      if (char.IsWhiteSpace(character))
      {
        pendingSpace = stringBuilder.Length > 0;
        continue;
      }

      if (pendingSpace)
      {
        stringBuilder.Append(' ');
        pendingSpace = false;
      }

      stringBuilder.Append(character);
    }

    return stringBuilder.ToString();
  }
}

public sealed class AgentSiteSearchService : IAgentSiteSearchService
{
  private readonly IAgentSiteSearchCorpus AgentSiteSearchCorpus;

  public AgentSiteSearchService(IAgentSiteSearchCorpus agentSiteSearchCorpus)
  {
    ArgumentNullException.ThrowIfNull(agentSiteSearchCorpus);
    AgentSiteSearchCorpus = agentSiteSearchCorpus;
  }

  public async Task<AgentSiteSearchAnswer> SearchAsync(string query, CancellationToken cancellationToken = default)
  {
    IReadOnlyList<AgentSiteDocument>? documents = await AgentSiteSearchCorpus.LoadAsync(cancellationToken);
    if (documents is null)
    {
      return AgentSiteSearchAnswer.Unavailable();
    }

    return AgentSiteSearchAnswer.Ready(AgentSiteSearch.Rank(query, documents));
  }
}
