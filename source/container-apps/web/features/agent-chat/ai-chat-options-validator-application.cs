#region Purpose
// Startup validation for the host chat-target triplet bound from the AI section.
#endregion

#region Design
// Wired through AddOptions<AiChatOptions>().ValidateOnStart() in AiChatRegistration. A missing
// AI:ApiKey is allowed: Ask then uses a site or user target. When AI:ApiKey is set, AI:Endpoint
// and AI:Model must also be explicitly set and valid, so a key is never paired with the xAI
// placeholders or with a site or user target. The message names the missing keys.
// Public so web-server tests can construct the validator by type. web-server does not scan
// web-application for FluentValidation request validators.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public sealed class AiChatOptionsValidator : AbstractValidator<AiChatOptions>
{
  public AiChatOptionsValidator()
  {
    When(
      options => !string.IsNullOrWhiteSpace(options.ApiKey),
      () =>
      {
        RuleFor(options => options)
          .Must(options => HostChatTarget.IncompleteReason(options) is null)
          .WithMessage(options => HostChatTarget.IncompleteReason(options)!);
      });
  }
}

public sealed class AiChatOptionsStartupValidator : IValidateOptions<AiChatOptions>
{
  public ValidateOptionsResult Validate(string? name, AiChatOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);
    FluentValidation.Results.ValidationResult validationResult = new AiChatOptionsValidator().Validate(options);
    if (validationResult.IsValid)
    {
      return ValidateOptionsResult.Success;
    }

    return ValidateOptionsResult.Fail(validationResult.Errors.Select(static error => error.ErrorMessage));
  }
}
