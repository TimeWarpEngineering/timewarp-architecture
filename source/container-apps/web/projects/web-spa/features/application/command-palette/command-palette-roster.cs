#region Purpose
// Builds the Ctrl-K palette rows the current principal may run: PageRegistry pages + human, parameterless actions,
// plus a Sign in row while the principal is signed out.
#endregion

#region Design
// Sources (task 239): pages come from NavigationDestinations (task 300), the policy-filtered
// PageRegistry that NavMenu, Ask and WebMCP read too. Design-system parts are extra Page rows
// from DeepLinks, added after the pages only when that filtered list still contains the Design
// System page. They are not menu items. They are agent destinations (task 446): AgentSiteMap reads
// the same DeepLinks, so site_map, navigate and Ask list exactly the parts Ctrl-K lists. The row
// name is DesignSystemParts.PaletteName, so the prefix stays DesignSystemPage.Title.
// Commands are derived (task 301): every *ActionSet.Action in web-spa, from the generated
// ActionRoster (ActionRosterSourceGenerator), so registering an action is what makes it a
// command. No attribute opts an action in. Nothing is hand-listed.
// Exclusion is explicit: [CommandPaletteOptOut("reason")] on the Action. A blank reason does not opt
// out (the derivation guard test fails on one). The palette has no argument UI, so an action with a
// required constructor parameter (ActionRosterEntry.Execute == null) is out by that rule, not by omission.
// [CatalogAction] is optional metadata, matched by Action type: DisplayName, Description, Visibility
// and Permissions override the defaults (Human, no permissions, generated label). Visibility must
// include Human, so Agent-only catalog entries stay out and an uncatalogued action is Human-only.
// Permissions stay in code, through IAuthorizationService — the policies the page [Authorize] uses
// (policy name == PermissionIds). Page filtering is NavigationDestinations'. A
// command needs every one of its Permissions; a command with none still needs a signed-in principal,
// because every command acts on the user's own session and must not be offered to an anonymous
// visitor (task 301 kept this rule for derived commands).
// Command label (task 268): "Owner: Action" — the owner is the catalog name's prefix (the owning
// state) split into words ("AgentSurface" → "Agent surface"), so rows group by state. The action part
// is ActionCatalogEntry.DisplayName when set, else the catalog name made readable ("Profile.SignOut"
// → "Profile: Sign out", a digit run starts a word).
// Runtime override (task 301, for task 361's admin-set assistant name): every registered
// IActionDisplayOverride is asked per command, first non-null wins; its Name replaces the whole label
// (no owner prefix) and its Description, when set, the description. It never changes the target,
// visibility or permissions. The convention label stays the placeholder; no literal is baked in here.
// An uncatalogued command has an empty description (the row omits the line): the catalog name is a
// code identifier, so it stays the Target and never becomes user-visible text or ranker input.
// The ranker matches the shown label and the description; the stable catalog name stays the Target.
// Sign in (task 259): an explicit, typed signed-out entry built from LoginPage.Title and
// LoginPage.GetPageUrl() — not a registry concept. Login stays out of PageRegistry.All (NavMenu
// must not list it) and Navigable keeps its meaning; one signed-out destination does not earn a
// new [Page] opt-in and generator surface. It is a Page-kind row, so running it takes the same
// CloseModal-then-RouteState path as every page row. Shown only when
// user.Identity?.IsAuthenticated != true; the target carries the current path as ?returnUrl
// (LoginPage validates it with GetSafeReturnUrl), omitted on "/" as RedirectToLogin does. The
// description says "Log in" and names the route so "login" and "log in" rank it as well as "sign".
// Applications is the platform tier, which must not reach a product slice. Two edges are opted
// out below. LoginPage is the signed-out Sign in row: login stays out of the registry, and one
// signed-out destination does not earn a new [Page] opt-in. DesignSystemParts is the catalog
// table: Ctrl-K lists each part from that one table, and the parts are not a second menu.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[CrossSliceReference(typeof(LoginPage), "Signed-out palette row navigates to Identity login (task 259).")]
[CrossSliceReference(typeof(DesignSystemParts), "Ctrl-K lists each design-system part from the one part table (task 424).")]
public static class CommandPaletteRoster
{
  public static Task<IReadOnlyList<CommandPaletteRow>> BuildAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<PageRegistryEntry> pages,
    IEnumerable<ActionRosterEntry> actions,
    IEnumerable<ActionCatalogEntry> catalog,
    IEnumerable<IActionDisplayOverride> displayOverrides,
    string currentPath
  )
  {
    Dictionary<Type, ActionCatalogEntry> metadataByAction = [];
    foreach (ActionCatalogEntry actionCatalogEntry in catalog)
    {
      metadataByAction[actionCatalogEntry.ActionType] = actionCatalogEntry;
    }

    IActionDisplayOverride[] overrides = [.. displayOverrides];
    IEnumerable<Command> commands = actions
      .Select(actionRosterEntry => (Action: actionRosterEntry, Metadata: metadataByAction.GetValueOrDefault(actionRosterEntry.ActionType)))
      .Where(static pair => IsPaletteCommand(pair.Action, pair.Metadata))
      .Select(pair =>
      {
        ActionDisplay? actionDisplay = overrides
          .Select(actionDisplayOverride => actionDisplayOverride.Find(pair.Action))
          .FirstOrDefault(static actionDisplay => actionDisplay is not null);
        return new Command
        (
          pair.Action.Name,
          actionDisplay?.Name ?? Label(pair.Action, pair.Metadata),
          actionDisplay?.Description ?? pair.Metadata?.Description ?? "",
          pair.Metadata?.Permissions ?? []
        );
      });

    return BuildRowsAsync(userClaimsPrincipal, authorizationService, pages, commands, currentPath);
  }

  public static Task<IReadOnlyList<CommandPaletteRow>> BuildAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<PageRegistryEntry> pages,
    IEnumerable<ActionCatalogEntry> catalog,
    string currentPath
  ) =>
    BuildRowsAsync
    (
      userClaimsPrincipal,
      authorizationService,
      pages,
      catalog
        .Where(IsPaletteCommand)
        .Select(static actionCatalogEntry => new Command(actionCatalogEntry.Name, Label(actionCatalogEntry), actionCatalogEntry.Description, actionCatalogEntry.Permissions)),
      currentPath
    );

  private static async Task<IReadOnlyList<CommandPaletteRow>> BuildRowsAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<PageRegistryEntry> pages,
    IEnumerable<Command> commands,
    string currentPath
  )
  {
    List<CommandPaletteRow> rows = [];
    bool isAuthenticated = userClaimsPrincipal.Identity?.IsAuthenticated ?? false;

    if (!isAuthenticated)
    {
      rows.Add(SignInRow(currentPath));
    }

    List<PageDeepLink> deepLinks = [];
    foreach (PageRegistryEntry pageRegistryEntry in await NavigationDestinations.ForAsync(userClaimsPrincipal, authorizationService, pages))
    {
      rows.Add(new CommandPaletteRow(pageRegistryEntry.Title, $"Go to {pageRegistryEntry.Url}", CommandPaletteRowKind.Page, pageRegistryEntry.Url));
      deepLinks.AddRange(DeepLinks(pageRegistryEntry));
    }

    foreach (PageDeepLink pageDeepLink in deepLinks)
    {
      rows.Add(new CommandPaletteRow(pageDeepLink.Title, $"Go to {pageDeepLink.Route}", CommandPaletteRowKind.Page, pageDeepLink.Route));
    }

    if (!isAuthenticated)
    {
      return rows;
    }

    foreach (Command command in commands)
    {
      if (await IsPermittedAsync(userClaimsPrincipal, authorizationService, command.Permissions))
      {
        rows.Add(new CommandPaletteRow(command.Label, command.Description, CommandPaletteRowKind.Command, command.Name));
      }
    }

    return rows;
  }

  private sealed record Command(string Name, string Label, string Description, IReadOnlyList<string> Permissions);

  public sealed record PageDeepLink(string Title, string Route, string Description);

  public static IReadOnlyList<PageDeepLink> DeepLinks(PageRegistryEntry pageRegistryEntry)
  {
    ArgumentNullException.ThrowIfNull(pageRegistryEntry);
    if (pageRegistryEntry.PageType != typeof(DesignSystemPage))
    {
      return [];
    }

    return
    [
      .. DesignSystemParts.PageOrder.Select(static part => new PageDeepLink
      (
        DesignSystemParts.PaletteName(part),
        DesignSystemPartLookup.Url(part),
        DesignSystemParts.Description(part)
      ))
    ];
  }

  public static CommandPaletteRow SignInRow(string currentPath)
  {
    string loginUrl = LoginPage.GetPageUrl();
    string target = currentPath is "/" or ""
      ? loginUrl
      : $"{loginUrl}?returnUrl={Uri.EscapeDataString(currentPath)}";
    return new CommandPaletteRow(LoginPage.Title, $"Log in: go to {loginUrl}", CommandPaletteRowKind.Page, target);
  }

  public static bool IsOptedOut(ActionRosterEntry actionRosterEntry) => !string.IsNullOrWhiteSpace(actionRosterEntry.OptOutReason);

  public static bool IsPaletteCommand(ActionRosterEntry actionRosterEntry, ActionCatalogEntry? metadataActionCatalogEntry) =>
    !IsOptedOut(actionRosterEntry)
    && actionRosterEntry.Execute is not null
    && (metadataActionCatalogEntry?.Visibility ?? ActionVisibility.Human).HasFlag(ActionVisibility.Human);

  public static bool IsPaletteCommand(ActionCatalogEntry actionCatalogEntry) =>
    actionCatalogEntry.Visibility.HasFlag(ActionVisibility.Human)
    && actionCatalogEntry.Parameters.All(static actionCatalogParameter => !actionCatalogParameter.IsRequired);

  public static string Label(ActionRosterEntry actionRosterEntry, ActionCatalogEntry? metadataActionCatalogEntry) =>
    metadataActionCatalogEntry?.DisplayName is { } displayName
      ? WithOwner(actionRosterEntry.Name, displayName)
      : DisplayName(actionRosterEntry.Name);

  public static string Label(ActionCatalogEntry actionCatalogEntry) =>
    actionCatalogEntry.DisplayName is { } displayName
      ? WithOwner(actionCatalogEntry.Name, displayName)
      : DisplayName(actionCatalogEntry.Name);

  public static string DisplayName(string catalogName)
  {
    int dot = catalogName.IndexOf('.', StringComparison.Ordinal);
    return WithOwner(catalogName, Words(dot < 0 ? catalogName : catalogName[(dot + 1)..]));
  }

  private static string WithOwner(string catalogName, string label)
  {
    int dot = catalogName.IndexOf('.', StringComparison.Ordinal);
    return dot < 0 ? label : $"{Words(catalogName[..dot])}: {label}";
  }

  private static string Words(string pascal)
  {
    StringBuilder wordsStringBuilder = new();
    for (int index = 0; index < pascal.Length; index++)
    {
      char character = pascal[index];
      if (index > 0 && char.IsUpper(character))
      {
        wordsStringBuilder.Append(' ').Append(char.ToLowerInvariant(character));
      }
      else if (index > 0 && char.IsDigit(character) && !char.IsDigit(pascal[index - 1]))
      {
        wordsStringBuilder.Append(' ').Append(character);
      }
      else
      {
        wordsStringBuilder.Append(character);
      }
    }

    return wordsStringBuilder.ToString();
  }

  public static Task<bool> IsPermittedAsync(ClaimsPrincipal userClaimsPrincipal, IAuthorizationService authorizationService, ActionCatalogEntry actionCatalogEntry) =>
    IsPermittedAsync(userClaimsPrincipal, authorizationService, actionCatalogEntry.Permissions);

  public static async Task<bool> IsPermittedAsync(ClaimsPrincipal userClaimsPrincipal, IAuthorizationService authorizationService, IEnumerable<string> permissions)
  {
    foreach (string permission in permissions)
    {
      if (!await NavigationDestinations.IsAuthorizedAsync(userClaimsPrincipal, authorizationService, permission))
      {
        return false;
      }
    }

    return true;
  }
}
