#region Purpose
// Write-only status of the signed-in user's chat target. No property holds the key.
#endregion

#region Design
// Visible is false when the site mode is Off, and then Suffix is null so a hidden section does
// not describe a stored key. Endpoint and Model are returned only after the row was unprotected
// and parsed, and are null otherwise. SupersededByHost is true when AI:ApiKey is set: the user's row may
// still exist, and Ask will not use it until the host key is cleared. HostEndpoint and HostModel
// are the active deployment target when superseded, and null otherwise. The key is never a member.
// CanChange is false when the mode is Off or this host cannot store a secret.
// constructor: Creates a status. The key is not a parameter.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[Description("What Profile may show about the current user's chat target.")]
public interface IUserChatTargetStatus
{
  [Description("False when the site mode is Off. Profile renders no section.")]
  bool Visible { get; }

  [Description("The site mode that produced this status.")]
  AiByokMode AiByokMode { get; }

  [Description("True when this user's key is stored and can be read.")]
  bool Configured { get; }

  [Description("True when a row is stored and cannot be read.")]
  bool NeedsReplacement { get; }

  [Description("True when this user may set, replace, or clear a key.")]
  bool CanChange { get; }

  [Description("True when this host can store a secret that survives a restart.")]
  bool StorageAvailable { get; }

  [Description("True when the host key is set, so Ask will not use this user's key.")]
  bool SupersededByHost { get; }

  [Description("Last four characters of this user's key. Null when Off, or when no row is stored.")]
  string? Suffix { get; }

  [Description("Endpoint of this user's stored target. Null when Off, when no row is stored, or when it cannot be read.")]
  string? Endpoint { get; }

  [Description("Model of this user's stored target. Null when Off, when no row is stored, or when it cannot be read.")]
  string? Model { get; }

  [Description("Host chat endpoint when the deployment target overrides this user's key. Null otherwise. Never the API key.")]
  string? HostEndpoint { get; }

  [Description("Host chat model when the deployment target overrides this user's key. Null otherwise. Never the API key.")]
  string? HostModel { get; }
}

public class UserChatTargetStatus : IUserChatTargetStatus
{
  public UserChatTargetStatus(
    bool visible,
    AiByokMode aiByokMode,
    bool configured,
    bool needsReplacement,
    bool canChange,
    bool storageAvailable,
    bool supersededByHost,
    string? suffix,
    string? endpoint,
    string? model,
    string? hostEndpoint = null,
    string? hostModel = null)
  {
    Visible = visible;
    AiByokMode = aiByokMode;
    Configured = configured;
    NeedsReplacement = needsReplacement;
    CanChange = canChange;
    StorageAvailable = storageAvailable;
    SupersededByHost = supersededByHost;
    Suffix = suffix;
    Endpoint = endpoint;
    Model = model;
    HostEndpoint = hostEndpoint;
    HostModel = hostModel;
  }

  public bool Visible { get; }

  public AiByokMode AiByokMode { get; }

  public bool Configured { get; }

  public bool NeedsReplacement { get; }

  public bool CanChange { get; }

  public bool StorageAvailable { get; }

  public bool SupersededByHost { get; }

  public string? Suffix { get; }

  public string? Endpoint { get; }

  public string? Model { get; }

  public string? HostEndpoint { get; }

  public string? HostModel { get; }
}
