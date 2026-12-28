#region Purpose
// Read published footer links without exposing other settings.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAllowAnonymous("The footer on every page shows only published links.")]
public static partial class GetFooterLinks
{
  [ApiRoute("api/settings/footer-links", HttpVerb.Get)]
  [Operation("footer-links.get", Description = "Read published footer links in display order.", Group = "settings")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed record Response(List<FooterLink> Links);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response([]);
}
