#region Purpose
// Shared write-only status for the site chat target. No property holds the key.
#endregion

#region Design
// Get, set, and clear each have their own Response, and each Response is this shape. The SPA
// binds the interface. Suffix is the last four characters of the key when an admin target is the
// one Ask will use, or when a stored row cannot be read. Endpoint and Model are the stored site
// target after a successful unprotect, or the host target's endpoint and model when ManagedByHost
// is true. They are null when no row is stored and the host is not set, and when a stored row
// cannot be read. Suffix stays null when the host key wins, so the host secret's tail is not sent
// to the browser. SetupHint is how to set the host value. It does not tell the reader to open
// Admin → AI.
// IChatTargetStatus: What Admin → AI may show. The key itself is not a member.
// constructor: Creates a status. setupHint is required. The key is not a parameter.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public interface IChatTargetStatus
{
  [Description("True when the host chat-target triplet is set. The page is read-only.")]
  bool ManagedByHost { get; }

  [Description("True when Ask has a key, from the host or from a readable admin secret.")]
  bool Configured { get; }

  [Description("True when this host can store an admin key that survives a restart.")]
  bool StorageAvailable { get; }

  [Description("True when an admin may set, replace, or clear the stored key.")]
  bool CanChange { get; }

  [Description("True when a row is stored but Ask cannot read it. Paste a new key.")]
  bool NeedsReplacement { get; }

  [Description("Last four characters of the stored admin key. Null when the host key wins or no row is stored.")]
  string? Suffix { get; }

  [Description("Endpoint of the active admin or host target. Null when no row is stored and the host is not set, or when a stored row cannot be read.")]
  string? Endpoint { get; }

  [Description("Model of the active admin or host target. Null when no row is stored and the host is not set, or when a stored row cannot be read.")]
  string? Model { get; }

  [Description("When the active admin target was written.")]
  DateTimeOffset? SetAt { get; }

  [Description("Principal that wrote the active admin key.")]
  PrincipalId? SetByPrincipalId { get; }

  [Description("How to set the host value. Does not mention Admin → AI.")]
  string SetupHint { get; }
}

public class ChatTargetStatus : IChatTargetStatus
{
  public ChatTargetStatus(
    bool managedByHost,
    bool configured,
    bool storageAvailable,
    bool canChange,
    bool needsReplacement,
    string? suffix,
    string? endpoint,
    string? model,
    DateTimeOffset? setAt,
    PrincipalId? setByPrincipalId,
    string setupHint)
  {
    ManagedByHost = managedByHost;
    Configured = configured;
    StorageAvailable = storageAvailable;
    CanChange = canChange;
    NeedsReplacement = needsReplacement;
    Suffix = suffix;
    Endpoint = endpoint;
    Model = model;
    SetAt = setAt;
    SetByPrincipalId = setByPrincipalId;
    SetupHint = Guard.Against.NullOrWhiteSpace(setupHint);
  }

  public bool ManagedByHost { get; }

  public bool Configured { get; }

  public bool StorageAvailable { get; }

  public bool CanChange { get; }

  public bool NeedsReplacement { get; }

  public string? Suffix { get; }

  public string? Endpoint { get; }

  public string? Model { get; }

  public DateTimeOffset? SetAt { get; }

  public PrincipalId? SetByPrincipalId { get; }

  public string SetupHint { get; }
}
