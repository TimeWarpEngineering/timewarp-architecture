#region Purpose
// SettingsWrite lookup of an Entra tenant id from a customer's primary domain.
#endregion

#region Design
// The server calls EntraTenantResolver. The client never parses an issuer. Route is one
// constant so the abuse limiter and this contract cannot drift. SettingsWrite matches
// UpdateSiteSettings: the lookup is an admin edit, not a public existence oracle.
// GET carries Domain on the query string. Validator refuses a blank or non-domain value
// unless it is an organization id. Graph enrichment is optional.
// GetMockResponseFactory returns a fixed pair so mock mode does not call Microsoft.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class ResolveEntraTenant
{
  public const string Route = "api/settings/entra-tenant";

  [ApiRoute(Route, HttpVerb.Get)]
  [Operation("entra-tenant.resolve", Description = "Find an organization by domain or id.", Group = "settings")]
  public sealed partial class Query : IApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Organization domain or id.")]
    public string Domain { get; set; } = null!;

    public string GetRouteWithQueryString()
    {
      NameValueCollection parametersNameValueCollection = new() { { nameof(Domain), Domain } };
      return $"{GetRoute()}?{this.GetQueryString(parametersNameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.Domain)
        .Cascade(CascadeMode.Stop)
        .NotEmpty()
        .WithMessage("Enter a domain or organization ID.")
        .Must(domain => (Guid.TryParse(domain, out Guid id) && id != Guid.Empty) || EntraTenantIds.TryNormalizeDomain(domain, out string? normalized) && normalized is not null)
        .WithMessage("'{PropertyValue}' is not a domain or an organization ID.");
    }
  }

  public sealed class Response
  {
    [Description("Resolved Entra tenant id.")]
    [ExternalId("Microsoft Entra mints the tenant id.")]
    public Guid TenantId { get; }
    [Description("Primary domain of the tenant.")]
    public string? Domain { get; }
    [Description("Organization name when available.")]
    public string? DisplayName { get; }

    public Response([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, string? domain, string? displayName = null)
    {
      TenantId = Guard.Against.NullOrEmpty(tenantId);
      Domain = domain;
      DisplayName = displayName;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
      Guid.Parse("11111111-1111-1111-1111-111111111111"),
      "contoso.example");
  }
}
