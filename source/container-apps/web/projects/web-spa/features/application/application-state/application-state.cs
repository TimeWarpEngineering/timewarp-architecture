#region Purpose
// Application shell UI state: active modal, nav width choice, and displayed version.
#endregion

#region Design
// A single ActiveModalId gates all modals, so at most one is open and components carry no
// per-modal open/closed flags.
// Version is derived from the assembly rather than stored, so it cannot drift from the
// deployed build.
// Setters are private; mutation happens only via action-set handlers in sibling partials.
// The product name and the logo are BrandOptions. This store does not keep a second copy.
// HasShellNavChoice false means the nav follows the breakpoint. IsMenuExpanded is the explicit
// choice once ToggleMenu or LoadShellNav has one: true is the full column, false is the rail.
// IsNavDrawerOpen tracks the narrow-screen (< 880px) FluentLayoutHamburger navigation drawer
// independently of IsMenuExpanded, HasShellNavChoice, and twe.shellNav.
// IsAssemblyInfoCopied is the version dialog's Copy confirmation (CopyAssemblyInfo).
// IsMenuExpanded: Gets a value indicating whether the explicit nav choice is the full column.
// Meaningful once HasShellNavChoice is true; otherwise the breakpoint decides.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[StateAccess]
public sealed partial class ApplicationState : State<ApplicationState>
{
  public string? ActiveModalId { get; private set; }

  public bool IsMenuExpanded { get; private set; }

  public bool HasShellNavChoice { get; private set; }

  public bool IsNavDrawerOpen { get; private set; }

  public string? Version => GetType().Assembly.GetName().Version?.ToString();

  public ApplicationState() { }

  public override void Initialize()
  {
    IsMenuExpanded = true;
    HasShellNavChoice = false;
    IsNavDrawerOpen = false;
    IsAssemblyInfoCopied = false;
  }
}
