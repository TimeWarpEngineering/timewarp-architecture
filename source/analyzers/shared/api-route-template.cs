#region Purpose
// One rule for typed-id route segments, shared by the contracts generator and the hosted-route readers.
#endregion

#region Design
// A route segment `{Name:Constraint}` whose constraint starts with an uppercase letter names a
// Guid-backed typed id (`{CredentialId:CredentialId}`). ASP.NET route constraints are lowercase,
// so the case decides. The contracts generator types the route member with that id; the server
// route, which ASP.NET matches, carries the `guid` constraint instead (ServerTemplate), so a
// malformed id still misses the route and the typed id parses the Guid text on binding.
// Linked into foundation-contracts-generators and both analyzer packages, like
// HostedRouteDiscovery, so the contract's RouteTemplate and the FastEndpoints route cannot drift.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class ApiRouteTemplate
{
  public const string TypedIdRouteConstraint = "guid";

  public static bool IsTypedIdConstraint(string constraint) =>
    constraint.Length > 0 && char.IsUpper(constraint[0]);

  public static string ServerTemplate(string template) =>
    System.Text.RegularExpressions.Regex.Replace(
      template,
      @"\{(\w+)\s*:\s*\p{Lu}\w*\}",
      "{$1:" + TypedIdRouteConstraint + "}",
      System.Text.RegularExpressions.RegexOptions.CultureInvariant,
      System.TimeSpan.FromSeconds(1));
}
