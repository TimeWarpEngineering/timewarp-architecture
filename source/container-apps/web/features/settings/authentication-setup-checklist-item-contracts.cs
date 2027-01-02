#region Purpose
// One row of the administrator setup checklist: stable id, plain sentence, and the control it points at.
#endregion

#region Design
// Display data only. The Setup page renders whatever the server sends and does not know the
// catalog. Id is the value stored when an administrator marks the row intended. Text is one
// sentence about who can get in, with no setting names. PagePath is the route of the admin page
// that holds the control, and Anchor is that control's element id. Dismissable says whether the
// row may be marked intended. Only then does the page show DecisionLabel, which names the
// consequence (for example, "Turn off Ask for everyone"). The page
// does not switch on the id (task 615). The catalog that decides which rows are in effect lives in
// the application layer; this type is the wire shape shared by the site-settings read and the
// mark command. Each applicable SetupStep carries a stable bookmark id, current status,
// guidance and an editor link. PagePath connects decisions to steps. Optional permits
// skipping the step only when no decision remains on that page.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[Description("One administrator setup-checklist row.")]
public sealed class AuthenticationSetupChecklistItem
{
  [Description("Stable id stored when an administrator marks this row intended.")]
  public string Id { get; }

  [Description("One sentence on what the current state means for who can get in.")]
  public string Text { get; }

  [Description("Route of the admin page that holds the control that changes this state.")]
  public string PagePath { get; }

  [Description("Element id of the control that changes this state.")]
  public string Anchor { get; }

  [Description("True when an administrator may mark this row intended. False rows stay until their condition clears.")]
  public bool Dismissable { get; }

  [Description("Button label describing what accepting this decision does.")]
  public string DecisionLabel { get; init; } = "This is intended";

  public AuthenticationSetupChecklistItem(string id, string text, string pagePath, string anchor, bool dismissable)
  {
    Id = Guard.Against.NullOrWhiteSpace(id);
    Text = Guard.Against.NullOrWhiteSpace(text);
    PagePath = Guard.Against.NullOrWhiteSpace(pagePath);
    Anchor = Guard.Against.NullOrWhiteSpace(anchor);
    Dismissable = dismissable;
  }
}

[Description("One applicable walkthrough step with a stable id, current status, guidance and editor link.")]
public sealed record SetupStep(
  string Id,
  string Title,
  string Status,
  string Guidance,
  string PagePath,
  string LinkText,
  bool Optional = false);
