#region Purpose
// Shared write-only status for the site xAI API key. No property holds the key.
#endregion

#region Design
// Get, set, and clear each have their own Response, and each Response is this shape. The SPA
// binds the interface. Suffix is the last four characters when an admin key is the one Ask will
// use, or when a stored row cannot be read. It is null when the host key wins, so the host
// secret's tail is not sent to the browser. SetupHint is how to set the host value. It does not
// tell the reader to open Admin → AI.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

/// <summary>What Admin → AI may show. The key itself is not a member.</summary>
public interface IXaiApiKeyStatus
{
  [Description("True when XAI:ApiKey is set on the host. The page is read-only.")]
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

  [Description("When the active admin key was written.")]
  DateTimeOffset? SetAt { get; }

  [Description("Principal that wrote the active admin key.")]
  Guid? SetByPrincipalId { get; }

  [Description("How to set the host value. Does not mention Admin → AI.")]
  string SetupHint { get; }
}

/// <summary>Ctor-backed <see cref="IXaiApiKeyStatus"/>.</summary>
public class XaiApiKeyStatus : IXaiApiKeyStatus
{
  /// <summary>Creates a status. <paramref name="setupHint"/> is required. The key is not a parameter.</summary>
  public XaiApiKeyStatus(
    bool managedByHost,
    bool configured,
    bool storageAvailable,
    bool canChange,
    bool needsReplacement,
    string? suffix,
    DateTimeOffset? setAt,
    Guid? setByPrincipalId,
    string setupHint)
  {
    ManagedByHost = managedByHost;
    Configured = configured;
    StorageAvailable = storageAvailable;
    CanChange = canChange;
    NeedsReplacement = needsReplacement;
    Suffix = suffix;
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

  public DateTimeOffset? SetAt { get; }

  public Guid? SetByPrincipalId { get; }

  public string SetupHint { get; }
}
