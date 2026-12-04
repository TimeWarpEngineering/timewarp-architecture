#region Purpose
// SPA cache of the signed-in user's xAI API key status. The key itself is never stored here.
#endregion

#region Design
// TimeWarp.State. Fetch, set, and clear go through ActionSets. The set action carries the key
// only as far as the HTTP body. Success copies the status (visible, suffix, host override) and
// the page clears its input. Visible starts false so Profile does not flash the section when
// the site mode is Off. Command palette and the agent catalog do not offer set or clear.
// NeedsReplacement: True when a row is stored and cannot be read.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

[StateAccess]
public sealed partial class UserXaiApiKeyState : State<UserXaiApiKeyState>
{
  public bool HasSnapshot { get; private set; }

  public bool SaveFailed { get; private set; }

  internal bool ClearDeclined { get; private set; }

  public bool Visible { get; private set; }

  public bool Configured { get; private set; }

  public bool NeedsReplacement { get; private set; }

  public bool CanChange { get; private set; }

  public bool StorageAvailable { get; private set; }

  public bool SupersededByHost { get; private set; }

  public string? Suffix { get; private set; }

  public override void Initialize()
  {
    HasSnapshot = false;
    SaveFailed = false;
    ClearDeclined = false;
    Visible = false;
    Configured = false;
    NeedsReplacement = false;
    CanChange = false;
    StorageAvailable = false;
    SupersededByHost = false;
    Suffix = null;
  }

  internal void Apply(IUserXaiApiKeyStatus userXaiApiKeyStatus)
  {
    ArgumentNullException.ThrowIfNull(userXaiApiKeyStatus);
    HasSnapshot = true;
    SaveFailed = false;
    Visible = userXaiApiKeyStatus.Visible;
    Configured = userXaiApiKeyStatus.Configured;
    NeedsReplacement = userXaiApiKeyStatus.NeedsReplacement;
    CanChange = userXaiApiKeyStatus.CanChange;
    StorageAvailable = userXaiApiKeyStatus.StorageAvailable;
    SupersededByHost = userXaiApiKeyStatus.SupersededByHost;
    Suffix = userXaiApiKeyStatus.Suffix;
  }
}
