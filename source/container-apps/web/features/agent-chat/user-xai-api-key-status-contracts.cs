#region Purpose
// Write-only status of the signed-in user's xAI API key. No property holds the key.
#endregion

#region Design
// Visible is false when the site mode is Off, and then Suffix is null so a hidden section does
// not describe a stored key. SupersededByHost is true when XAI:ApiKey is set: the user's row may
// still exist, and Ask will not use it until the host key is cleared. CanChange is false when
// the mode is Off or this host cannot store a secret.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

using TimeWarp.Identity;

/// <summary>What Profile may show about the current user's xAI API key.</summary>
public interface IUserXaiApiKeyStatus
{
  [Description("False when the site mode is Off. Profile renders no section.")]
  bool Visible { get; }

  [Description("The site mode that produced this status.")]
  XaiByokMode Mode { get; }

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
}

/// <summary>Ctor-backed <see cref="IUserXaiApiKeyStatus"/>.</summary>
public class UserXaiApiKeyStatus : IUserXaiApiKeyStatus
{
  /// <summary>Creates a status. The key is not a parameter.</summary>
  public UserXaiApiKeyStatus(
    bool visible,
    XaiByokMode mode,
    bool configured,
    bool needsReplacement,
    bool canChange,
    bool storageAvailable,
    bool supersededByHost,
    string? suffix)
  {
    Visible = visible;
    Mode = mode;
    Configured = configured;
    NeedsReplacement = needsReplacement;
    CanChange = canChange;
    StorageAvailable = storageAvailable;
    SupersededByHost = supersededByHost;
    Suffix = suffix;
  }

  public bool Visible { get; }

  public XaiByokMode Mode { get; }

  public bool Configured { get; }

  public bool NeedsReplacement { get; }

  public bool CanChange { get; }

  public bool StorageAvailable { get; }

  public bool SupersededByHost { get; }

  public string? Suffix { get; }
}
