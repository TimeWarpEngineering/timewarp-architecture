#region Purpose
// The model-facing (wire) alias of a catalog tool name, the collision rule, and the resolver back to the catalog name.
#endregion

#region Design
// Strict chat providers (Anthropic, OpenAI) require a tool name to match ^[a-zA-Z0-9_-]{1,128}$,
// and catalog names are State.Action with a dot (task 614). The wire name is the catalog name
// with every '.' replaced by '_'; a name with no dot is unchanged, so navigate, site_map and
// page_context are their own wire names. One alias for every provider, xAI included.
// The catalog name stays the identity: palette targets, FindOfferedAsync, approval labels,
// diagnostics and the action field of results. Only names a model or a WebMCP caller sees use
// the wire name. CatalogAgentTool.WireName is computed here from Name; no second name is stored.
// Resolution never turns '_' back into '.' blindly (site_map and page_context contain '_'):
// an exact catalog name wins, otherwise the one catalog name whose alias equals the incoming
// name. No match or two matches resolves to null, and callers reject that before any prompt.
// CanonicalNames is the set the collision rule and the resolver use: the built-in tools, every
// catalog entry name, and Prefill.<Action> for each edit-form submit. Collisions lists every wire
// name two distinct canonical names share; a test fails when the real catalog has one. A
// collision is never hidden by dropping a tool.
// Resolver precomputes that lookup so a render loop or a dispatcher does not rebuild it per call.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CatalogToolName
{
  public const string WirePattern = "^[a-zA-Z0-9_-]{1,128}$";

  public const int MaxWireLength = 128;

  public static IReadOnlyList<string> BuiltInNames { get; } =
    [AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName];

  public static string ToWire(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return name.Replace('.', '_');
  }

  public static bool IsWireName(string? name)
  {
    if (string.IsNullOrEmpty(name) || name.Length > MaxWireLength)
    {
      return false;
    }

    foreach (char character in name)
    {
      if (!char.IsAsciiLetterOrDigit(character) && character != '_' && character != '-')
      {
        return false;
      }
    }

    return true;
  }

  public static IReadOnlyList<string> CanonicalNames(IEnumerable<ActionCatalogEntry> entries)
  {
    ArgumentNullException.ThrowIfNull(entries);
    List<string> names = [.. BuiltInNames];
    HashSet<string> seen = [.. BuiltInNames];
    foreach (ActionCatalogEntry actionCatalogEntry in entries)
    {
      if (seen.Add(actionCatalogEntry.Name))
      {
        names.Add(actionCatalogEntry.Name);
      }

      if (FormPrefill.IsEditFormSubmit(actionCatalogEntry.ActionType))
      {
        string prefillName = FormPrefill.ToolName(actionCatalogEntry.Name);
        if (seen.Add(prefillName))
        {
          names.Add(prefillName);
        }
      }
    }

    return names;
  }

  public static IReadOnlyList<string> Collisions(IEnumerable<string> canonicalNames)
  {
    ArgumentNullException.ThrowIfNull(canonicalNames);
    Dictionary<string, HashSet<string>> byWire = new(StringComparer.Ordinal);
    List<string> order = [];
    foreach (string canonicalName in canonicalNames)
    {
      string wireName = ToWire(canonicalName);
      if (!byWire.TryGetValue(wireName, out HashSet<string>? sources))
      {
        sources = new HashSet<string>(StringComparer.Ordinal);
        byWire[wireName] = sources;
        order.Add(wireName);
      }

      sources.Add(canonicalName);
    }

    List<string> collisions = [];
    foreach (string wireName in order)
    {
      if (byWire[wireName].Count > 1)
      {
        collisions.Add(wireName);
      }
    }

    return collisions;
  }

  public static string? Resolve(IEnumerable<string> canonicalNames, string incoming) =>
    new Resolver(canonicalNames).Resolve(incoming);

  public sealed class Resolver
  {
    private readonly HashSet<string> Canonical;
    private readonly Dictionary<string, string?> ByWire;

    public Resolver(IEnumerable<string> canonicalNames)
    {
      ArgumentNullException.ThrowIfNull(canonicalNames);
      Canonical = new HashSet<string>(StringComparer.Ordinal);
      ByWire = new Dictionary<string, string?>(StringComparer.Ordinal);
      foreach (string canonicalName in canonicalNames)
      {
        if (!Canonical.Add(canonicalName))
        {
          continue;
        }

        string wireName = ToWire(canonicalName);
        ByWire[wireName] = ByWire.ContainsKey(wireName) ? null : canonicalName;
      }
    }

    public static Resolver For(IEnumerable<ActionCatalogEntry> entries) => new(CanonicalNames(entries));

    public string? Resolve(string? incoming)
    {
      if (string.IsNullOrEmpty(incoming))
      {
        return null;
      }

      if (Canonical.Contains(incoming))
      {
        return incoming;
      }

      return ByWire.TryGetValue(incoming, out string? canonicalName) ? canonicalName : null;
    }

    public string Display(string? toolName)
    {
      if (string.IsNullOrEmpty(toolName))
      {
        return toolName ?? string.Empty;
      }

      return Resolve(toolName) ?? toolName;
    }
  }
}
