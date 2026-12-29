#region Purpose
// Startup-time FluentValidation guard for WebAuthnOptions configuration binding.
#endregion

#region Design
// Wired through AddFluentValidatedOptions(...).ValidateOnStart() in web-server's
// WebServerSettings.ConfigureServices, so misconfiguration crashes the host at boot instead of failing on the
// first ceremony request.
// Public, unlike SampleOptionsValidator/foundation's internal-options-validator convention: this
// type must be referenceable BY NAME from web-server (a different assembly) to pass as
// AddFluentValidatedOptions's generic type argument. The "keep it internal so
// AddValidatorsFromAssemblyContaining does not auto-register it as a scoped request validator"
// rationale that justifies `internal` elsewhere does not apply here — web-server only scans its own
// assembly and web-contracts's for auto-registration (see Program.ConfigureServices), never
// web-application's, so this validator was never at risk of double-registration regardless of
// accessibility.
// Each origin host selects just one party, even if requests use different ports.
// A legacy host must never silently change identity through an overlapping alias.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public class WebAuthnOptionsValidator : AbstractValidator<WebAuthnOptions>
{
  public WebAuthnOptionsValidator()
  {
    RuleFor(webAuthnOptions => webAuthnOptions.AllowedRpIds).NotEmpty();
    RuleForEach(webAuthnOptions => webAuthnOptions.AllowedRpIds)
      .Must(entry => Aspire.PasskeyDomain.IsValid(entry))
      .WithMessage("Each AllowedRpIds entry must be a bare DNS host below a public suffix or localhost.");
    RuleFor(webAuthnOptions => webAuthnOptions.Sites).Custom((sites, validationContext) =>
    {
      var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      var hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      foreach (PasskeySite passkeySite in sites)
      {
        if (Aspire.PasskeyDomain.Problem(passkeySite.Host, passkeySite.RpId, passkeySite.Origins) is { } problem)
        {
          validationContext.AddFailure(problem);
          continue;
        }

        if (!ids.Add(passkeySite.RpId)) validationContext.AddFailure("Configure each RP ID once.");
        foreach (string host in passkeySite.ExactOrigins().Select(origin => new Uri(origin).Host).Distinct(StringComparer.OrdinalIgnoreCase))
        {
          if (!hosts.Add(host) || (!host.Equals(passkeySite.RpId, StringComparison.OrdinalIgnoreCase)
            && validationContext.InstanceToValidate.AllowedRpIds.Contains(host, StringComparer.OrdinalIgnoreCase)))
          {
            validationContext.AddFailure("A public host cannot select multiple RP IDs.");
          }
        }
      }
    });
    RuleFor(webAuthnOptions => webAuthnOptions.RpName).NotEmpty();
  }
}
