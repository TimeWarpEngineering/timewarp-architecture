#region Purpose
// Replace only the ordered footer links under the site settings version check.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class UpdateFooterLinks
{
  [ApiRoute("api/settings/footer-links", HttpVerb.Put)]
  [Operation("footer-links.update", Description = "Replace the ordered footer links, including placeholders.", Group = "settings")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Ordered links. An empty address hides the entry.")]
    public List<FooterLink> Links { get; set; } = null!;
    [Description("Concurrency token from the site settings read.")]
    public long Version { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Links).Must(links => FooterLink.IsValid(links))
        .WithMessage("Use a name, a listed icon and a blank, HTTPS or mailto address for each footer link.");
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed record Response(List<FooterLink> Links, long Version);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response([.. FooterLink.Placeholders()], 1);
}
