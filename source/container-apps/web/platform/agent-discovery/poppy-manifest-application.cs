#region Purpose
// Personal Agent Protocol v0.1 website-only discovery manifest for /.well-known/poppy.json.
#endregion

#region Design
// Website-only is valid when web is present and empty. No auth object: 575-005 adds the OAuth
// issuer. organization.name is BrandOptions.ProductName. organization.domain is the request host
// with one leading www. removed and a single trailing :port removed. IPv6 (more than one colon,
// or a bracket) keeps its port so the colon strip cannot eat the address. Property order is
// protocol_version, organization, web.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

public static class PoppyManifest
{
  public const string ProtocolVersion = "0.1";

  public static string Domain(string host)
  {
    ArgumentNullException.ThrowIfNull(host);
    string domain = host.Trim();
    if (domain.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
    {
      domain = domain[4..];
    }

    if (!domain.Contains('[', StringComparison.Ordinal) && domain.Count(static character => character == ':') == 1)
    {
      int colon = domain.LastIndexOf(':', StringComparison.Ordinal);
      if (colon > 0 && int.TryParse(domain[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out _))
      {
        domain = domain[..colon];
      }
    }

    return domain;
  }

  public static string Render(string organizationName, string host)
  {
    ArgumentNullException.ThrowIfNull(organizationName);
    JsonObject documentJsonObject = new()
    {
      ["protocol_version"] = ProtocolVersion,
      ["organization"] = new JsonObject
      {
        ["name"] = organizationName,
        ["domain"] = Domain(host),
      },
      ["web"] = new JsonObject(),
    };

    return documentJsonObject.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
  }
}
