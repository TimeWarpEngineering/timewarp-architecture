#region Purpose
// The authentication setup checklist: one catalog entry per sign-in state worth a decision.
#endregion

#region Design
// Items are computed from the site-settings row and from AuthenticationWiring (whether Microsoft
// 365 is wired, and the home tenant). Nothing here is a stored to-do. An id in
// AuthenticationSetupIntendedItemIds hides its row only while that row's condition is still true.
// IntendedStillInEffect drops every other id, so a condition that goes away and later returns
// shows the row again. Adding a row is one entry in Catalog (id, sentence, anchor, condition).
// The page renders the evaluated list and does not switch on the id. Anchor values are element
// ids on AuthenticationPage. Sentences name who can get in. They do not name settings.
// Every Microsoft 365 row requires Microsoft 365 to be wired. EntraSignInEnabled defaults on, so
// a host with no client id still carries the flag, and a sentence about Microsoft 365 sign-in
// would be false there.
// microsoft-365-offered-by-default: Microsoft 365 is offered because the host wired it and the
// default is on. That is a choice the administrator did not make, so the row stays until it is
// marked intended or switched off. Switching it off moves the state to
// microsoft-365-configured-not-offered, a deployment that is wired but offers nothing.
// microsoft-365-offered-no-tenant needs no home tenant as well as an empty Restricted list: a GUID
// Authentication:Entra:TenantId is always accepted, so that host does not refuse everyone.
// The bootstrap row and the any-organization row also require the offer. Each sentence says a
// Microsoft 365 account can sign in or create an account, which is false while sign-in is not
// offered.
// why: task 554, review round 1 M2
// The passkey row is open while PasskeyAudience is Anyone and links to the three-way passkey
// choice. Its id stays new-passkey-accounts-open so a stored intended mark keeps meaning the
// same state (task 561).
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

public static class AuthenticationSetupChecklist
{
  private readonly record struct Entry(
    string Id,
    string Text,
    string Anchor,
    Func<SiteSettings, AuthenticationWiring, bool> Condition);

  private static readonly Entry[] Catalog =
  [
    new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey, without Microsoft 365.",
      "setup-passkey-audience",
      static (settings, _) => settings.PasskeyAudience == PasskeyAudience.Anyone),
    new(
      "microsoft-365-offered-by-default",
      "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it.",
      "setup-offer-microsoft-365",
      static (settings, wiring) => wiring.Microsoft365Wired && settings.EntraSignInEnabled),
    new(
      "microsoft-365-configured-not-offered",
      "Microsoft 365 sign-in is wired up, but nobody can use it.",
      "setup-offer-microsoft-365",
      static (settings, wiring) => wiring.Microsoft365Wired && !settings.EntraSignInEnabled),
    new(
      "microsoft-365-offered-no-tenant",
      "Microsoft 365 sign-in is offered, but every sign-in is refused until an organization is accepted.",
      "setup-accepted-tenants",
      static (settings, wiring) =>
        Offered(settings, wiring)
        && wiring.HomeTenantId is null
        && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted
        && settings.EntraAcceptedTenants.Count == 0),
    new(
      "microsoft-365-bootstrap-open",
      "Anyone in an accepted Microsoft 365 organization can create an account.",
      "setup-allow-bootstrap",
      static (settings, wiring) => Offered(settings, wiring) && settings.EntraAllowBootstrap),
    new(
      "any-microsoft-365-tenant",
      "A Microsoft 365 account from any organization can sign in.",
      "setup-tenant-mode",
      static (settings, wiring) =>
        Offered(settings, wiring) && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any),
  ];

  public static IReadOnlyList<AuthenticationSetupChecklistItem> Definitions { get; } =
    Catalog.Select(static entry => new AuthenticationSetupChecklistItem(entry.Id, entry.Text, entry.Anchor)).ToArray();

  public static List<AuthenticationSetupChecklistItem> Visible(
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    HashSet<string> intended = new(siteSettings.AuthenticationSetupIntendedItemIds, StringComparer.Ordinal);
    List<AuthenticationSetupChecklistItem> visible = [];
    foreach (Entry entry in Catalog)
    {
      if (entry.Condition(siteSettings, authenticationWiring) && !intended.Contains(entry.Id))
      {
        visible.Add(new AuthenticationSetupChecklistItem(entry.Id, entry.Text, entry.Anchor));
      }
    }

    return visible;
  }

  public static bool ConditionHolds(string? itemId, SiteSettings siteSettings, AuthenticationWiring authenticationWiring)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    if (string.IsNullOrWhiteSpace(itemId))
    {
      return false;
    }

    string id = itemId.Trim();
    foreach (Entry entry in Catalog)
    {
      if (string.Equals(entry.Id, id, StringComparison.Ordinal))
      {
        return entry.Condition(siteSettings, authenticationWiring);
      }
    }

    return false;
  }

  public static List<string> IntendedStillInEffect(
    IEnumerable<string> itemIds,
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring)
  {
    ArgumentNullException.ThrowIfNull(itemIds);
    ArgumentNullException.ThrowIfNull(siteSettings);
    HashSet<string> kept = new(StringComparer.Ordinal);
    foreach (string itemId in itemIds)
    {
      if (ConditionHolds(itemId, siteSettings, authenticationWiring))
      {
        kept.Add(itemId.Trim());
      }
    }

    List<string> ordered = [.. kept];
    ordered.Sort(StringComparer.Ordinal);
    return ordered;
  }

  private static bool Offered(SiteSettings siteSettings, AuthenticationWiring authenticationWiring) =>
    authenticationWiring.Microsoft365Wired && siteSettings.EntraSignInEnabled;
}
