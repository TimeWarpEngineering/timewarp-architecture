#region Purpose
// The administrator setup checklist: one catalog entry per state worth a decision, shown on Admin → Setup.
#endregion

#region Design
// Items are computed from the site-settings row and from AuthenticationWiring (whether Microsoft
// 365 is wired, and the home tenant). Nothing here is a stored to-do. An id in
// AuthenticationSetupIntendedItemIds hides its row only while that row's condition is still true.
// IntendedStillInEffect drops every other id, so a condition that goes away and later returns
// shows the row again. Adding a row is one entry in Catalog (id, sentence, page path, anchor,
// dismissable, condition, and an optional Describe when the sentence names a value). The Setup page renders the evaluated list and does not switch on the
// id. PagePath is the route of the admin page that holds the control and Anchor is that
// control's element id, so a later row can point at another admin page (task 615).
// Dismissable says whether "This is intended" may hide the row. A row that is not dismissable is
// a validation row: it stays until its condition clears, MarkIntended refuses it (NotDismissable,
// 400), and IntendedStillInEffect drops a stored id for it. The choice rows below are
// dismissable and point at AuthenticationPage. Their sentences name who can get in and do not
// name settings. The validation row, passkey-host-not-allowed, is described in the passkey-host
// paragraph at the end of this region.
// The public catalog overloads take the entry list so a test can prove the not-dismissable path
// without shipping such a row. Production callers use the overloads that read Catalog.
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
// passkey-host-not-allowed (task 629) is the one validation row: not dismissable, shown while
// AuthenticationWiring.RefusedPasskeyHosts is not empty (PasskeyHostSightings, kept in memory for
// the process lifetime). Its sentence names the hosts, so the entry carries Describe; Text is the
// host-free sentence Definitions lists. A host leaves the list when a ceremony on it is allowed,
// and a restart (which a new allowlist needs) empties it, so the row clears on its own. No admin
// control changes the passkey host allowlist (it is configuration, Ingress:PublicUrl in run mode),
// so the row points at the passkey section of AuthenticationPage, the nearest passkey control;
// the sign-in page and the readme carry the setting.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

public static class AuthenticationSetupChecklist
{
  private const string AuthenticationPagePath = "/Admin/Authentication";

  public sealed record Entry(
    string Id,
    string Text,
    string PagePath,
    string Anchor,
    bool Dismissable,
    Func<SiteSettings, AuthenticationWiring, bool> Condition,
    Func<AuthenticationWiring, string>? Describe = null)
  {
    public AuthenticationSetupChecklistItem ToItem() => new(Id, Text, PagePath, Anchor, Dismissable);

    public AuthenticationSetupChecklistItem ToItem(AuthenticationWiring authenticationWiring) =>
      new(Id, Describe?.Invoke(authenticationWiring) ?? Text, PagePath, Anchor, Dismissable);
  }

  public const string PasskeyHostNotAllowedId = "passkey-host-not-allowed";

  private static readonly Entry[] Catalog =
  [
    new(
      PasskeyHostNotAllowedId,
      "This site was reached at a host that is not set up for passkeys, so nobody can sign in with a passkey there.",
      AuthenticationPagePath,
      "setup-passkey-audience",
      Dismissable: false,
      static (_, wiring) => wiring.RefusedPasskeyHosts.Count > 0,
      static wiring => RefusedPasskeyHostsSentence(wiring.RefusedPasskeyHosts)),
    new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey, without Microsoft 365.",
      AuthenticationPagePath,
      "setup-passkey-audience",
      Dismissable: true,
      static (settings, _) => settings.PasskeyAudience == PasskeyAudience.Anyone),
    new(
      "microsoft-365-offered-by-default",
      "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it.",
      AuthenticationPagePath,
      "setup-offer-microsoft-365",
      Dismissable: true,
      static (settings, wiring) => wiring.Microsoft365Wired && settings.EntraSignInEnabled),
    new(
      "microsoft-365-configured-not-offered",
      "Microsoft 365 sign-in is wired up, but nobody can use it.",
      AuthenticationPagePath,
      "setup-offer-microsoft-365",
      Dismissable: true,
      static (settings, wiring) => wiring.Microsoft365Wired && !settings.EntraSignInEnabled),
    new(
      "microsoft-365-offered-no-tenant",
      "Microsoft 365 sign-in is offered, but every sign-in is refused until an organization is accepted.",
      AuthenticationPagePath,
      "setup-accepted-tenants",
      Dismissable: true,
      static (settings, wiring) =>
        Offered(settings, wiring)
        && wiring.HomeTenantId is null
        && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted
        && settings.EntraAcceptedTenants.Count == 0),
    new(
      "microsoft-365-bootstrap-open",
      "Anyone in an accepted Microsoft 365 organization can create an account.",
      AuthenticationPagePath,
      "setup-allow-bootstrap",
      Dismissable: true,
      static (settings, wiring) => Offered(settings, wiring) && settings.EntraAllowBootstrap),
    new(
      "any-microsoft-365-tenant",
      "A Microsoft 365 account from any organization can sign in.",
      AuthenticationPagePath,
      "setup-tenant-mode",
      Dismissable: true,
      static (settings, wiring) =>
        Offered(settings, wiring) && settings.EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any),
  ];

  public static IReadOnlyList<AuthenticationSetupChecklistItem> Definitions { get; } =
    Catalog.Select(static entry => entry.ToItem()).ToArray();

  public static List<AuthenticationSetupChecklistItem> Visible(
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring) =>
    Visible(siteSettings, authenticationWiring, Catalog);

  public static List<AuthenticationSetupChecklistItem> Visible(
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring,
    IReadOnlyList<Entry> catalog)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    ArgumentNullException.ThrowIfNull(catalog);
    HashSet<string> intended = new(siteSettings.AuthenticationSetupIntendedItemIds, StringComparer.Ordinal);
    List<AuthenticationSetupChecklistItem> visible = [];
    foreach (Entry entry in catalog)
    {
      if (entry.Condition(siteSettings, authenticationWiring) && !(entry.Dismissable && intended.Contains(entry.Id)))
      {
        visible.Add(entry.ToItem(authenticationWiring));
      }
    }

    return visible;
  }

  public static SharedProblemDetails? MarkIntended(
    string? itemId,
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring) =>
    MarkIntended(itemId, siteSettings, authenticationWiring, Catalog);

  public static SharedProblemDetails? MarkIntended(
    string? itemId,
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring,
    IReadOnlyList<Entry> catalog)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    ArgumentNullException.ThrowIfNull(catalog);
    Entry? entry = Find(itemId, catalog);
    if (entry?.Condition(siteSettings, authenticationWiring) != true)
    {
      return SiteSettingsProblems.NotOnChecklist();
    }

    if (!entry.Dismissable)
    {
      return SiteSettingsProblems.NotDismissable();
    }

    siteSettings.ReplaceAuthenticationSetupIntended(
      IntendedStillInEffect(
        [.. siteSettings.AuthenticationSetupIntendedItemIds, entry.Id],
        siteSettings,
        authenticationWiring,
        catalog));
    return null;
  }

  public static List<string> IntendedStillInEffect(
    IEnumerable<string> itemIds,
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring) =>
    IntendedStillInEffect(itemIds, siteSettings, authenticationWiring, Catalog);

  public static List<string> IntendedStillInEffect(
    IEnumerable<string> itemIds,
    SiteSettings siteSettings,
    AuthenticationWiring authenticationWiring,
    IReadOnlyList<Entry> catalog)
  {
    ArgumentNullException.ThrowIfNull(itemIds);
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    ArgumentNullException.ThrowIfNull(catalog);
    HashSet<string> kept = new(StringComparer.Ordinal);
    foreach (string itemId in itemIds)
    {
      if (Find(itemId, catalog) is { Dismissable: true } entry && entry.Condition(siteSettings, authenticationWiring))
      {
        kept.Add(entry.Id);
      }
    }

    List<string> ordered = [.. kept];
    ordered.Sort(StringComparer.Ordinal);
    return ordered;
  }

  private static Entry? Find(string? itemId, IReadOnlyList<Entry> catalog)
  {
    if (string.IsNullOrWhiteSpace(itemId))
    {
      return null;
    }

    string id = itemId.Trim();
    foreach (Entry entry in catalog)
    {
      if (string.Equals(entry.Id, id, StringComparison.Ordinal))
      {
        return entry;
      }
    }

    return null;
  }

  private static bool Offered(SiteSettings siteSettings, AuthenticationWiring authenticationWiring) =>
    authenticationWiring.Microsoft365Wired && siteSettings.EntraSignInEnabled;

  private static string RefusedPasskeyHostsSentence(IReadOnlyList<string> hosts) =>
    hosts.Count == 1
      ? $"This site was reached at {hosts[0]}, which is not set up for passkeys, so nobody can sign in with a passkey there."
      : $"This site was reached at {string.Join(", ", hosts.Take(hosts.Count - 1))} and {hosts[^1]}, which are not set up for passkeys, so nobody can sign in with a passkey there.";
}
