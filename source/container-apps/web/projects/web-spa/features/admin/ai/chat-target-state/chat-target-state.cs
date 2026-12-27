#region Purpose
// SPA cache of the site chat target status. The key itself is never stored here.
#endregion

#region Design
// TimeWarp.State. Fetch, set, and clear go through ActionSets. The set action carries the key
// only as far as the HTTP body. Success copies the status (suffix, endpoint, model, who, when) and the page
// clears its input. Command palette and the agent catalog do not offer set or clear: a palette
// field would put the secret in a place this page is careful not to keep.
// NeedsReplacement: A row is stored and Ask cannot read it.
// SetupHint: How to set the host value. Shown when this page cannot store a key.
// ListedEndpoint / ListedModels / ListMessage: Last Load models result. The editor shows
// the ids only while the form endpoint still matches ListedEndpoint.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Ai;

[StateAccess]
public sealed partial class ChatTargetState : State<ChatTargetState>
{
  public bool HasSnapshot { get; private set; }

  public bool SaveFailed { get; private set; }

  internal bool ClearDeclined { get; private set; }

  public bool ManagedByHost { get; private set; }

  public bool Configured { get; private set; }

  public bool StorageAvailable { get; private set; }

  public bool CanChange { get; private set; }

  public bool NeedsReplacement { get; private set; }

  public string? Suffix { get; private set; }

  public string? Endpoint { get; private set; }

  public string? Model { get; private set; }

  public DateTimeOffset? SetAt { get; private set; }

  public PrincipalId? SetByPrincipalId { get; private set; }

  public SurvivingAccount? SetterSurvivingAccount { get; private set; }

  public string SetupHint { get; private set; } = "";

  public string? ListedEndpoint { get; private set; }

  public IReadOnlyList<string> ListedModels { get; private set; } = [];

  public string? ListMessage { get; private set; }

  public override void Initialize()
  {
    HasSnapshot = false;
    SaveFailed = false;
    ClearDeclined = false;
    ManagedByHost = false;
    Configured = false;
    StorageAvailable = false;
    CanChange = false;
    NeedsReplacement = false;
    Suffix = null;
    Endpoint = null;
    Model = null;
    SetAt = null;
    SetByPrincipalId = null;
    SetterSurvivingAccount = null;
    SetupHint = "";
    ListedEndpoint = null;
    ListedModels = [];
    ListMessage = null;
  }

  internal void Apply(IChatTargetStatus chatTargetStatus)
  {
    ArgumentNullException.ThrowIfNull(chatTargetStatus);
    HasSnapshot = true;
    SaveFailed = false;
    ManagedByHost = chatTargetStatus.ManagedByHost;
    Configured = chatTargetStatus.Configured;
    StorageAvailable = chatTargetStatus.StorageAvailable;
    CanChange = chatTargetStatus.CanChange;
    NeedsReplacement = chatTargetStatus.NeedsReplacement;
    Suffix = chatTargetStatus.Suffix;
    Endpoint = chatTargetStatus.Endpoint;
    Model = chatTargetStatus.Model;
    SetAt = chatTargetStatus.SetAt;
    SetByPrincipalId = chatTargetStatus.SetByPrincipalId;
    SetterSurvivingAccount = (chatTargetStatus as GetChatTarget.Response)?.SetterSurvivingAccount;
    SetupHint = chatTargetStatus.SetupHint;
  }
}
