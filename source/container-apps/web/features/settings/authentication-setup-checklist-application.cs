#region Purpose
// The administrator setup checklist: one catalog entry per state worth a decision, shown on Admin → Setup.
#endregion

#region Design
// Steps builds the walkthrough in display order. Add a SetupStep only when its feature applies
// to the current wiring and settings. Give it a stable bookmark id, title, live status, guidance,
// editor page path and link text. Optional allows Skip while no decision targets that page.
// The SPA checks each destination against the page registry and the administrator's permissions.
// Items are computed from the site-settings row and from AuthenticationWiring (whether Microsoft
// 365 is wired, and the home tenant). Nothing here is a stored to-do. An id in
// AuthenticationSetupIntendedItemIds hides its row only while that row's condition is still true.
// IntendedStillInEffect drops every other id, so a condition that goes away and later returns
// shows the row again. Adding a row is one entry in Catalog (id, sentence, page path, anchor,
// dismissable, condition, an optional Describe when the sentence names a value, and an optional
// Intend for a setting change with a DecisionLabel naming its effect). The page does not switch on the
// id. PagePath is the route of the admin page that holds the control and Anchor is that
// control's element id, so a later row can point at another admin page (task 615).
// Dismissable says whether the decision may hide the row. A row that is not dismissable is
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
// microsoft-365-offered-no-tenant needs no home tenant as well as an empty Restricted list: a configured
// EntraAuthenticationOptions.HomeTenantId is always accepted in Restricted mode.
// The bootstrap row and the any-organization row also require the offer. Each sentence says a
// Microsoft 365 account can sign in or create an account, which is false while sign-in is not
// offered.
// why: task 554, review round 1 M2
// The passkey row is open while PasskeyAudience is Anyone and links to the three-way passkey
// choice. Its id stays new-passkey-accounts-open so a stored intended mark keeps meaning the
// same state (task 561).
// passkey-host-not-allowed (task 629) is a validation row: not dismissable, shown while
// AuthenticationWiring.RefusedPasskeyHosts is not empty (PasskeyHostSightings, kept in memory for
// the process lifetime). Its sentence names the hosts, so the entry carries Describe; Text is the
// host-free sentence Definitions lists. A host leaves the list when a ceremony on it is allowed,
// and a restart (which a new allowlist needs) empties it, so the row clears on its own. No admin
// control changes the passkey host allowlist (it is configuration, Ingress:PublicUrl in run mode),
// so the row points at the passkey section of AuthenticationPage, the nearest passkey control;
// the sign-in page and the readme carry the setting.
// assistant-no-chat-target (task 635) is the first row that points at another page, Admin → AI.
// It shows while the assistant is on (SiteSettings.AssistantEnabled), the key mode is not Required,
// and AuthenticationWiring.AssistantHasChatTarget is false: no host AI configuration and no stored
// site chat target (IAssistantChatTargetCheck, the notion of configured Ask uses without a
// person's own key). Required is left out because there the site target is never used and each
// person's own key is the setup, so "can't answer anyone" would be false. Its sentence says what a
// visitor sees. It is dismissable, but "Turn off Ask for everyone" does not use the intended store: the
// entry carries Intend, and MarkIntended runs it in place of storing the id. Intend turns the
// assistant off, which is what a site that does not want Ask means. The row then stays hidden
// because its condition reads AssistantEnabled, and turning the assistant back on from Admin → AI
// brings it back while no chat target is set, with no stored id to clean up. A stored id for it
// (none is ever written) would be dropped by IntendedStillInEffect like any other, so the stored
// ids keep meaning "intended while the condition holds" and nothing else.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

public static class AuthenticationSetupChecklist
{
  private const string AuthenticationPagePath = "/Admin/Authentication";

  private const string AiPagePath = "/Admin/AI";

  public sealed record Entry(
    string Id,
    string Text,
    string PagePath,
    string Anchor,
    bool Dismissable,
    Func<SiteSettings, AuthenticationWiring, bool> Condition,
    Func<AuthenticationWiring, string>? Describe = null,
    Action<SiteSettings>? Intend = null,
    string DecisionLabel = "This is intended")
  {
    public AuthenticationSetupChecklistItem ToItem() => new(Id, Text, PagePath, Anchor, Dismissable) { DecisionLabel = DecisionLabel };

    public AuthenticationSetupChecklistItem ToItem(AuthenticationWiring authenticationWiring) =>
      new(Id, Describe?.Invoke(authenticationWiring) ?? Text, PagePath, Anchor, Dismissable) { DecisionLabel = DecisionLabel };
  }

  public const string PasskeyHostNotAllowedId = "passkey-host-not-allowed";

  public const string AssistantNoChatTargetId = "assistant-no-chat-target";

  public const string AssistantSettingsAnchor = "setup-assistant-enabled";

  private static bool NeedsConfirmation(SiteSettings siteSettings, AuthenticationWiring authenticationWiring) =>
    Policy(siteSettings, authenticationWiring).Offered
      && authenticationWiring.TenantRegistration is { } client
      && !string.Equals(client, siteSettings.ConfirmedWorkAccountClient, StringComparison.OrdinalIgnoreCase)
      && EntraTenantIds.NeedsWorkAccounts(siteSettings.EntraTenantAcceptanceMode, siteSettings.EntraAcceptedTenants, authenticationWiring.HomeTenantId);

  private static readonly Entry[] Catalog =
  [
    new(
      "confirm-work-accounts",
      "Only home accounts can sign in until you verify that the Microsoft registration accepts other organizations, confirm and save.",
      AuthenticationPagePath,
      "confirm-work-accounts",
      Dismissable: false,
      NeedsConfirmation),
    new(
      PasskeyHostNotAllowedId,
      "This site was reached at a host that is not set up for passkeys, so nobody can sign in with a passkey there.",
      AuthenticationPagePath,
      "setup-passkey-audience",
      Dismissable: false,
      static (_, authenticationWiring) => authenticationWiring.RefusedPasskeyHosts.Count > 0,
      static authenticationWiring => RefusedPasskeyHostsSentence(authenticationWiring.RefusedPasskeyHosts)),
    new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey, without Microsoft 365.",
      AuthenticationPagePath,
      "setup-passkey-audience",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).OpenPasskeys),
    new(
      "microsoft-365-offered-by-default",
      "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it.",
      AuthenticationPagePath,
      "setup-offer-microsoft-365",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).Offered),
    new(
      "microsoft-365-configured-not-offered",
      "Microsoft 365 sign-in is wired up, but nobody can use it.",
      AuthenticationPagePath,
      "setup-offer-microsoft-365",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).OfferOff),
    new(
      "microsoft-365-offered-no-tenant",
      "Microsoft 365 sign-in is offered, but every sign-in is refused until an organization is accepted.",
      AuthenticationPagePath,
      "setup-accepted-tenants",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).NoOrganization),
    new(
      "microsoft-365-bootstrap-open",
      "Anyone in an accepted Microsoft 365 organization can create an account.",
      AuthenticationPagePath,
      "setup-allow-bootstrap",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).AllowsBootstrap),
    new(
      "any-microsoft-365-tenant",
      "A Microsoft 365 account from any organization can sign in.",
      AuthenticationPagePath,
      "setup-tenant-mode",
      Dismissable: true,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).AnyOrganization
        && !NeedsConfirmation(siteSettings, authenticationWiring)),
    new(
      "administrators-only-no-alternative",
      "Only administrators can sign in until you allow other people to use passkeys or accept a Microsoft 365 organization.",
      AuthenticationPagePath,
      "setup-passkey-audience",
      Dismissable: false,
      static (siteSettings, authenticationWiring) => Policy(siteSettings, authenticationWiring).Problem is not null),
    new(
      AssistantNoChatTargetId,
      "The Ask assistant isn't set up, so it can't answer anyone.",
      AiPagePath,
      AssistantSettingsAnchor,
      Dismissable: true,
      static (siteSettings, authenticationWiring) =>
        siteSettings.AssistantEnabled
        && siteSettings.AiByokMode != AiByokMode.Required
        && !authenticationWiring.AssistantHasChatTarget,
      Intend: static siteSettings => siteSettings.SetAssistantEnabled(false),
      DecisionLabel: "Turn off Ask for everyone"),
  ];

  public static List<SetupStep> Steps(SiteSettings siteSettings, AuthenticationWiring authenticationWiring, bool directoryConfigured)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    ArgumentNullException.ThrowIfNull(authenticationWiring);
    AuthenticationPolicy authenticationPolicy = Policy(siteSettings, authenticationWiring);
    string passkeys = siteSettings.PasskeyAudience switch
    {
      PasskeyAudience.Anyone => "Anyone can register with a passkey",
      PasskeyAudience.ExistingAccounts => "Only existing accounts can use passkeys",
      _ => "Only administrators can use passkeys"
    };
    string microsoft = !authenticationWiring.Microsoft365Wired ? "not configured" :
      !authenticationPolicy.Offered ? "off" : authenticationPolicy.AnyOrganization ? "open to all organizations" :
      authenticationPolicy.NoOrganization ? "no accepted organizations" : "restricted to accepted organizations";
    string assistant = !siteSettings.AssistantEnabled ? "Off" :
      siteSettings.AiByokMode == AiByokMode.Required ? "On · each person supplies a key" :
      authenticationWiring.AssistantHasChatTarget ? "On · chat target configured" : "On · missing chat target";
    List<SetupStep> steps =
    [
      new("administrator", "Administrator access", "You can manage site settings",
        "Keep a way back in before changing sign-in. Add a backup passkey in Settings and test it in a private window while keeping this session open.",
        "/Settings", "Check your sign-in methods"),
      new("identity", "Site identity and branding", $"{siteSettings.FooterLinks.Count} footer links",
        "Help people recognize this site. Ask the deployment owner to set BrandOptions:ProductName, LogoSrc and SeedColor, and SiteMetadata:BaseUrl to the public HTTPS address. Redeploy and check the header, tab and footer on a phone.",
        "/Admin/FooterLinks", "Edit footer links", Optional: true),
      new("access", "Access and registration", $"{passkeys}. Microsoft 365 is {microsoft}.",
        "Passkeys work independently of Microsoft policies. Choose who can register and which organizations you trust. For staff only, restrict passkeys and turn off automatic account creation. Test a member sign-in in a private window. For a refused host, have the operator check WebAuthnOptions:Sites and restart.",
        AuthenticationPagePath, "Edit sign-in and accepted organizations"),
      new("email", "Email delivery", "Delivery needs a manual test",
        "Ask the operator to check Mail:Sender, Mail:FromAddress and the delivery allowlist. Send to an address you control. Development mail stays local and fenced messages may go to an inspection folder. Confirm receipt before relying on delivery.",
        "/Admin/Mail", "Test email delivery", Optional: true),
      new("assistant", "AI assistant", assistant,
        "A shared target uses the site’s account. Requiring personal keys shifts usage to each person. Configure a target in AI or have the operator supply AI:Endpoint, AI:Model and AI:ApiKey together. Ask a sample question to verify the answer. Turning off Ask removes it for everyone.",
        AiPagePath, "Manage Ask and keys", Optional: true)
    ];
    if (authenticationPolicy.Offered && directoryConfigured)
    {
      steps.Add(new("directory", "Directory sync", "Manual sync for the home organization",
        "People who leave keep access until locked. Check administrator consent and choose Read people to preview changes. Review locks before applying selected changes.",
        "/admin/directory-sync", "Preview directory changes", Optional: true));
    }

    return steps;
  }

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

    if (entry.Intend is { } intend)
    {
      intend(siteSettings);
      siteSettings.ReplaceAuthenticationSetupIntended(
        IntendedStillInEffect(siteSettings.AuthenticationSetupIntendedItemIds, siteSettings, authenticationWiring, catalog));
      return null;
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
      if (Find(itemId, catalog) is { Dismissable: true, Intend: null } entry && entry.Condition(siteSettings, authenticationWiring))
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

  private static AuthenticationPolicy Policy(SiteSettings siteSettings, AuthenticationWiring authenticationWiring) =>
    AuthenticationPolicy.Evaluate(authenticationWiring.Microsoft365Wired, authenticationWiring.HomeTenantId.HasValue,
      siteSettings.EntraSignInEnabled, siteSettings.EntraAllowBootstrap, siteSettings.EntraTenantAcceptanceMode,
      siteSettings.EntraAcceptedTenants.Count > 0, siteSettings.PasskeyAudience);

  private static string RefusedPasskeyHostsSentence(IReadOnlyList<string> hosts) =>
    hosts.Count == 1
      ? $"This site was reached at {hosts[0]}, which is not set up for passkeys, so nobody can sign in with a passkey there."
      : $"This site was reached at {string.Join(", ", hosts.Take(hosts.Count - 1))} and {hosts[^1]}, which are not set up for passkeys, so nobody can sign in with a passkey there.";
}
