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
      RuleFor(command => command.Links)
        .NotNull().WithMessage("Provide a footer link list, even if empty.")
        .Must(links => links is null || links.Count <= FooterLink.MaxLinks)
        .WithMessage($"Use at most {FooterLink.MaxLinks} footer links.");
      RuleForEach(command => command.Links).Custom((footerLink, validationContext) =>
      {
        int row = (int)validationContext.MessageFormatter.PlaceholderValues["CollectionIndex"] + 1;
        if (footerLink is null)
        {
          validationContext.AddFailure($"Link {row} is missing.");
          return;
        }

        if (!FooterLink.IsValidName(footerLink.Name))
        {
          validationContext.AddFailure($"Link {row} needs a nonblank name of up to {FooterLink.MaxNameLength} characters without control characters.");
        }

        if (!FooterLink.IsValidAddress(footerLink.Address))
        {
          validationContext.AddFailure($"Link {row} needs a blank, HTTPS or mailto: address of up to {FooterLink.MaxAddressLength} characters.");
        }

        if (!Enum.IsDefined(footerLink.FooterIcon))
        {
          validationContext.AddFailure($"Link {row} needs a listed icon.");
        }
      });
      RuleFor(command => command.Version).GreaterThanOrEqualTo(0);
    }
  }

  public sealed record Response(List<FooterLink> Links, long Version);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response([.. FooterLink.Placeholders()], 1);
}
