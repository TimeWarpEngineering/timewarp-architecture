#region Purpose
// The authentication setup checklist: one catalog entry per sign-in state worth a decision.
#endregion

#region Design
// Items are computed from the site-settings row and from whether Microsoft 365 is listed.
// Nothing here is a stored to-do. An id in AuthenticationSetupIntendedItemIds hides its row
// only while that row's condition is still true. IntendedStillInEffect drops every other id,
// so a condition that goes away and later returns shows the row again. Adding a row is one
// entry in Catalog (id, sentence, anchor, condition). The page renders the evaluated list
// and does not switch on the id. Anchor values are element ids on AuthenticationPage.
// Sentences name who can get in. They do not name settings.
// The bootstrap row and the any-organization row also require EntraSignInEnabled. Each
// sentence says a Microsoft 365 account can sign in or create an account, which is false
// while sign-in is not offered. The offer flag is part of the condition, beside the
// bootstrap flag or the Any mode.
// why: task 554, review round 1 M2
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using TimeWarp.Architecture.Features.Settings;
using TimeWarp.Identity;

/// <summary>Evaluates the authentication setup checklist from current sign-in state.</summary>
public static class AuthenticationSetupChecklist
{
  private readonly record struct Entry(
    string Id,
    string Text,
    string Anchor,
    Func<SiteSettings, bool, bool> Condition);

  private static readonly Entry[] Catalog =
  [
    new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey.",
      "setup-allow-new-passkey-accounts",
      static (settings, _) => settings.AllowNewPasskeyAccounts),
    new(
      "microsoft-365-configured-not-offered",
      "Microsoft 365 sign-in is wired up, but nobody can use it.",
      "setup-offer-microsoft-365",
      static (settings, microsoft365Configured) => microsoft365Configured && !settings.EntraSignInEnabled),
    new(
      "microsoft-365-offered-no-tenant",
      "Microsoft 365 sign-in is offered, but every sign-in is refused until an organization is accepted.",
      "setup-accepted-tenants",
      static (settings, _) =>
        settings.EntraSignInEnabled
        && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted
        && settings.EntraAcceptedTenants.Count == 0),
    new(
      "microsoft-365-bootstrap-open",
      "Anyone in an accepted Microsoft 365 organization can create an account.",
      "setup-allow-bootstrap",
      static (settings, _) => settings.EntraSignInEnabled && settings.EntraAllowBootstrap),
    new(
      "any-microsoft-365-tenant",
      "A Microsoft 365 account from any organization can sign in.",
      "setup-tenant-mode",
      static (settings, _) =>
        settings.EntraSignInEnabled && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any),
  ];

  /// <summary>Every catalog row, in catalog order, whether or not its condition holds.</summary>
  public static IReadOnlyList<AuthenticationSetupChecklistItem> Definitions { get; } =
    Catalog.Select(static entry => new AuthenticationSetupChecklistItem(entry.Id, entry.Text, entry.Anchor)).ToArray();

  /// <summary>Rows whose condition holds and that are not marked intended.</summary>
  public static List<AuthenticationSetupChecklistItem> Visible(
    SiteSettings settings,
    bool microsoft365Configured)
  {
    ArgumentNullException.ThrowIfNull(settings);
    HashSet<string> intended = new(settings.AuthenticationSetupIntendedItemIds, StringComparer.Ordinal);
    List<AuthenticationSetupChecklistItem> visible = [];
    foreach (Entry entry in Catalog)
    {
      if (entry.Condition(settings, microsoft365Configured) && !intended.Contains(entry.Id))
      {
        visible.Add(new AuthenticationSetupChecklistItem(entry.Id, entry.Text, entry.Anchor));
      }
    }

    return visible;
  }

  /// <summary>True when <paramref name="itemId"/> is a catalog row whose condition holds.</summary>
  public static bool ConditionHolds(string? itemId, SiteSettings settings, bool microsoft365Configured)
  {
    ArgumentNullException.ThrowIfNull(settings);
    if (string.IsNullOrWhiteSpace(itemId))
    {
      return false;
    }

    string id = itemId.Trim();
    foreach (Entry entry in Catalog)
    {
      if (string.Equals(entry.Id, id, StringComparison.Ordinal))
      {
        return entry.Condition(settings, microsoft365Configured);
      }
    }

    return false;
  }

  /// <summary>
  /// Ids from <paramref name="itemIds"/> whose conditions still hold, in ordinal order.
  /// Unknown ids and ids whose conditions are false are dropped.
  /// </summary>
  public static List<string> IntendedStillInEffect(
    IEnumerable<string> itemIds,
    SiteSettings settings,
    bool microsoft365Configured)
  {
    ArgumentNullException.ThrowIfNull(itemIds);
    ArgumentNullException.ThrowIfNull(settings);
    HashSet<string> kept = new(StringComparer.Ordinal);
    foreach (string itemId in itemIds)
    {
      if (ConditionHolds(itemId, settings, microsoft365Configured))
      {
        kept.Add(itemId.Trim());
      }
    }

    List<string> ordered = [.. kept];
    ordered.Sort(StringComparer.Ordinal);
    return ordered;
  }
}
