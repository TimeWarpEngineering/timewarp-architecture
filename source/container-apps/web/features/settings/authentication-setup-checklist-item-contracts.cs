#region Purpose
// One row of the authentication setup checklist: stable id, plain sentence, and the control it points at.
#endregion

#region Design
// Display data only. The page renders whatever the server sends and does not know the catalog.
// Id is the value stored when an administrator marks the row intended. Text is one sentence
// about who can get in, with no setting names. Anchor is the element id of the control that
// changes the state. The catalog that decides which rows are in effect lives in the application
// layer; this type is the wire shape shared by the site-settings read and the mark command.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

/// <summary>One authentication setup-checklist row.</summary>
public sealed class AuthenticationSetupChecklistItem
{
  /// <summary>Stable id stored when an administrator marks this row intended.</summary>
  public string Id { get; }

  /// <summary>One sentence on what the current state means for who can get in.</summary>
  public string Text { get; }

  /// <summary>Element id of the control that changes this state.</summary>
  public string Anchor { get; }

  public AuthenticationSetupChecklistItem(string id, string text, string anchor)
  {
    Id = Guard.Against.NullOrWhiteSpace(id);
    Text = Guard.Against.NullOrWhiteSpace(text);
    Anchor = Guard.Against.NullOrWhiteSpace(anchor);
  }
}
