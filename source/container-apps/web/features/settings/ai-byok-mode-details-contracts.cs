#region Purpose
// Bindable chat key-policy mode shared by UpdateAiByokMode.Command and GetSiteSettings.Response.
#endregion

#region Design
// One field, so the AI page copies the stored mode with generated From instead of assigning
// AiByokMode by hand. Version stays off this interface: it is the concurrency token, and
// UpdateAiByokMode.Command copies it in CopyBeyondDetails from GetSiteSettings.Response.
// The mode must be a defined AiByokMode. The host AI:ApiKey still wins at resolve time.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

public interface IAiByokModeDetails
{
  [Description("Whose chat API key Ask uses when the host has not set one.")]
  public AiByokMode AiByokMode { get; set; }
}

public sealed class AiByokModeDetailsValidator : AbstractValidator<IAiByokModeDetails>
{
  public AiByokModeDetailsValidator()
  {
    RuleFor(aiByokModeDetails => aiByokModeDetails.AiByokMode).IsInEnum();
  }
}
