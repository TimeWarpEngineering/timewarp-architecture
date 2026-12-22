#region Purpose
// FluentValidation for MppDiscoveryOptions bound from configuration.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in web-server's
// WebServerSettings. draft-payment-discovery-01 section 4.3.1: category values SHOULD be
// lowercase with hyphens, and registries SHOULD limit a service to 5. A bad value fails at start,
// not in the published document.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed partial class MppDiscoveryOptionsValidator : AbstractValidator<MppDiscoveryOptions>
{
  public MppDiscoveryOptionsValidator()
  {
    RuleFor(mppDiscoveryOptions => mppDiscoveryOptions.Categories)
      .Must(static categories => categories.Count <= MppDiscoveryOptions.MaxCategories)
      .WithMessage("MppDiscoveryOptions:Categories may list at most 5 categories.");
    RuleForEach(mppDiscoveryOptions => mppDiscoveryOptions.Categories)
      .Must(static category => category is not null && CategoryRegex().IsMatch(category))
      .WithMessage("MppDiscoveryOptions:Categories values must be lowercase words joined by hyphens (for example developer-tools).");
  }

  [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
  private static partial Regex CategoryRegex();
}
