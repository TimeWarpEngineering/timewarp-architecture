#region Purpose
// SPA cache of the signed-in user's chat target status. The key itself is never stored here.
#endregion

#region Design
// TimeWarp.State. Fetch, set, and clear go through ActionSets. The set action carries the key
// only as far as the HTTP body. Success copies the status (visible, suffix, host override, host
// endpoint and model) and the page clears its input. Visible starts false so Profile does not
// flash the section when the site mode is Off. Command palette and the agent catalog do not offer
// set or clear.
// NeedsReplacement: True when a row is stored and cannot be read.
// HostEndpoint / HostModel: Active deployment target when SupersededByHost is true. Never the key.
// ListedEndpoint / ListedModels / ListMessage: Last Load models result for this form.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

[StateAccess]
public sealed partial class UserChatTargetState : State<UserChatTargetState>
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

  public string? Endpoint { get; private set; }

  public string? Model { get; private set; }

  public string? HostEndpoint { get; private set; }

  public string? HostModel { get; private set; }

  public string? ListedEndpoint { get; private set; }

  public IReadOnlyList<string> ListedModels { get; private set; } = [];

  public string? ListMessage { get; private set; }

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
    Endpoint = null;
    Model = null;
    HostEndpoint = null;
    HostModel = null;
    ListedEndpoint = null;
    ListedModels = [];
    ListMessage = null;
  }

  internal void Apply(IUserChatTargetStatus userChatTargetStatus)
  {
    ArgumentNullException.ThrowIfNull(userChatTargetStatus);
    HasSnapshot = true;
    SaveFailed = false;
    Visible = userChatTargetStatus.Visible;
    Configured = userChatTargetStatus.Configured;
    NeedsReplacement = userChatTargetStatus.NeedsReplacement;
    CanChange = userChatTargetStatus.CanChange;
    StorageAvailable = userChatTargetStatus.StorageAvailable;
    SupersededByHost = userChatTargetStatus.SupersededByHost;
    Suffix = userChatTargetStatus.Suffix;
    Endpoint = userChatTargetStatus.Endpoint;
    Model = userChatTargetStatus.Model;
    HostEndpoint = userChatTargetStatus.HostEndpoint;
    HostModel = userChatTargetStatus.HostModel;
  }
}
