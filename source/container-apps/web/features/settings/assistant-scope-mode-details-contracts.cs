#region Purpose
// Bindable Ask scope mode shared by UpdateAssistantScopeMode.Command and GetSiteSettings.Response.
#endregion

#region Design
// One field, so the AI page copies the stored mode with generated From instead of assigning it
// by hand. Version stays off this interface: it is the concurrency token, and
// UpdateAssistantScopeMode.Command copies it in CopyBeyondDetails from GetSiteSettings.Response.
// The mode must be a defined AssistantScopeMode, the same check SiteSettings.SetScopeMode runs.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

public interface IAssistantScopeModeDetails
{
  [Description("Whether Ask on the host or site key answers only about this app: InstructionsOnly or Off.")]
  public AssistantScopeMode AssistantScopeMode { get; set; }
}

public sealed class AssistantScopeModeDetailsValidator : AbstractValidator<IAssistantScopeModeDetails>
{
  public AssistantScopeModeDetailsValidator()
  {
    RuleFor(assistantScopeModeDetails => assistantScopeModeDetails.AssistantScopeMode).IsInEnum();
  }
}
