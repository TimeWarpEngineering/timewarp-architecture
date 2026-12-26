#region Purpose
// Bindable Ask scope text and the default shared by settings and the relay for apps with or without Feedback.
#endregion

#region Design
// Only apps with Postgres ship the Feedback page. The shared TimeWarp.Identity package has
// no postgres flag, so the app selects the wording here for both settings and the relay.
// One field, so the AI page copies the stored text with generated From. Version stays off this
// interface; UpdateAssistantScopeInstructions.Command copies it in CopyBeyondDetails. The rules
// are ScopeInstructionsRules, the same check SiteSettings.SetScopeInstructions runs. Empty is
// valid and means AssistantScopeDefaults.Instructions. Null is refused with its own message so the
// length and plain-text message does not also fire.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

public static class AssistantScopeDefaults
{
#if postgres
  public const string Instructions = ScopeInstructionsRules.Default;
#else
  public const string Instructions = ScopeInstructionsRules.DefaultWithoutFeedback;
#endif
}

public interface IAssistantScopeInstructionsDetails
{
  [Description("Scope text added to Ask instructions on the host or site key. Empty means the built-in default.")]
  public string ScopeInstructions { get; set; }
}

public sealed class AssistantScopeInstructionsDetailsValidator : AbstractValidator<IAssistantScopeInstructionsDetails>
{
  public AssistantScopeInstructionsDetailsValidator()
  {
    RuleFor(assistantScopeInstructionsDetails => assistantScopeInstructionsDetails.ScopeInstructions)
      .NotNull()
      .WithMessage("Scope instructions are required; send an empty string for the default.");
    RuleFor(assistantScopeInstructionsDetails => assistantScopeInstructionsDetails.ScopeInstructions)
      .Must(ScopeInstructionsRules.IsValid)
      .When(static assistantScopeInstructionsDetails => assistantScopeInstructionsDetails.ScopeInstructions is not null)
      .WithMessage
      (
        $"Scope instructions must be at most {ScopeInstructionsRules.MaxLength} characters of plain text, "
        + "without markup, line breaks, control or format characters."
      );
  }
}
