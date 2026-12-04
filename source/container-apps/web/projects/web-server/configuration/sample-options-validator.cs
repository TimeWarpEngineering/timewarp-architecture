#region Purpose
// Startup-time FluentValidation guard for SampleOptions configuration binding.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in WebServerSettings.ConfigureServices,
// so misconfiguration crashes the host at boot instead of failing on first use.
// Internal visibility is load-bearing: it keeps the validator out of the scoped
// AddValidatorsFromAssemblyContaining auto-registration used for request validators.
#endregion

namespace TimeWarp.Architecture.Configuration;

internal class SampleOptionsValidator : AbstractValidator<SampleOptions>
{
  public SampleOptionsValidator()
  {
    RuleFor(sampleOptions => sampleOptions.SampleOption).NotEmpty();
  }
}
