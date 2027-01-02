#region Purpose
// Ctrl-K command palette: roster from PageRegistry + the generated ActionRoster,
// permission filter, ranking order, keyboard highlight, Enter navigating / executing, and the overlay open/close render;
// plus the signed-out Sign in row, authored [CatalogAction(DisplayName)] labels with the generated
// fallback, and derived commands with explicit [CommandPaletteOptOut] and runtime label overrides.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test (no Aspire): the palette never calls a server, and
// the permission filter needs a controllable principal. Authorization is the SPA's own
// PolicyRegistration (claim policies keyed by PermissionIds), so the rows a principal sees are
// decided by the same policies NavMenu filters its pages with (NavigationDestinations). The principal is a fixed
// AuthenticationStateProvider carrying PermissionIds.ClaimType claims.
// Keyboard behaviour is pinned at the state seam the component binds to (Filter / MoveHighlight /
// Highlighted, then CommandPaletteRunner — what Enter does): there is no bUnit and the JS hotkey
// needs a browser. Open/close is a static HtmlRenderer render of ModalController with and without
// ActiveModalId == CommandPalette.ModalId. "Enter executes a parameterless command" runs a probe
// ActionRosterEntry through the runner so the test observes exactly one Execute.
// The command set is not a hand list: it is asserted against ActionRoster.All — every
// action that is not opted out, has no required parameter and is Human-visible is a row, and every
// other is absent. The guard test fails on an opt-out without a reason, on an action that is both
// opted out and authored as a Human [CatalogAction] (two contradicting decisions), and on any
// *ActionSet.Action in web-spa (found by test-only reflection) that ActionRoster.All does not list.
// Manual browser check (Ctrl-K / Cmd-K, search-field trigger, focus return, mobile viewport) is not
// automated here — it needs a running AppHost.
#endregion

namespace CommandPalette_;

[TestTag("Unit")]
internal partial class CommandPalette_Should_
{
  private static readonly string[] Everything = [.. PermissionIds.All];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CommandPalette_Should_>();

  public static async Task List_Permitted_Pages_And_Parameterless_Human_Commands()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    CommandPaletteState commandPaletteState = spaTestScope.Store.GetState<CommandPaletteState>();

    commandPaletteState.Roster.Where(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Page).Select(static commandPaletteRow => commandPaletteRow.Target)
      .ShouldBe(
        [
          .. PageRegistry.All
            .Where(static pageRegistryEntry => pageRegistryEntry.Url != MicrosoftAdministration.DirectoryRoute && pageRegistryEntry.Url != MailExplorer.Route)
            .Select(static pageRegistryEntry => pageRegistryEntry.Url),
          .. DesignSystemParts.PageOrder.Select(static part => DesignSystemPartLookup.Url(part)),
        ],
        ignoreOrder: true);

    Dictionary<Type, ActionCatalogEntry> catalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries
      .ToDictionary(static actionCatalogEntry => actionCatalogEntry.ActionType);
    string[] expected =
    [
      .. ActionRoster.All
        .Where(actionRosterEntry => string.IsNullOrWhiteSpace(actionRosterEntry.OptOutReason)
          && actionRosterEntry.RequiredParameterCount == 0
          && (catalog.GetValueOrDefault(actionRosterEntry.ActionType)?.Visibility ?? ActionVisibility.Human).HasFlag(ActionVisibility.Human))
        .Select(static actionRosterEntry => actionRosterEntry.Name)
    ];
    commandPaletteState.Roster.Where(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Command).Select(static commandPaletteRow => commandPaletteRow.Target)
      .ShouldBe(expected, ignoreOrder: true);
    expected.ShouldContain("AgentSurface.OpenAskPanel");
    expected.ShouldContain("Profile.SignOut");

    commandPaletteState.Roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Credentials.LinkMicrosoft365").Name.ShouldBe("Credentials: Link Microsoft 365");

    CommandPaletteRow signOutCommandPaletteRow = commandPaletteState.Roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Profile.SignOut");
    signOutCommandPaletteRow.Name.ShouldBe("Profile: Sign out");
    signOutCommandPaletteRow.Description.ShouldBe("Sign the current user out of this browser session.");

    commandPaletteState.Roster.ShouldNotContain(static commandPaletteRow => commandPaletteRow.Target.StartsWith(LoginPage.GetPageUrl(), StringComparison.OrdinalIgnoreCase));
    PageRegistry.All.ShouldNotContain(static pageRegistryEntry => pageRegistryEntry.Url == LoginPage.GetPageUrl());

    commandPaletteState.Matches.Count.ShouldBe(commandPaletteState.Roster.Count);
    commandPaletteState.Matches[0].CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Page);
    commandPaletteState.Matches[^1].CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Command);
    commandPaletteState.HighlightedIndex.ShouldBe(0);
    commandPaletteState.Roster.Count(static commandPaletteRow => commandPaletteRow.Target == "/DesignSystem").ShouldBe(1);
    CommandPaletteRow colorTokensCommandPaletteRow = commandPaletteState.Roster.Single(static commandPaletteRow => commandPaletteRow.Target == "/DesignSystem/color-tokens");
    colorTokensCommandPaletteRow.Name.ShouldBe(DesignSystemPage.Title + ": Color Tokens");
    colorTokensCommandPaletteRow.CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Page);
  }

  public static Task Opt_Out_Only_Explicitly_With_A_Reason()
  {
    using PaletteSpa paletteSpa = new(Everything);
    Dictionary<Type, ActionCatalogEntry> catalog = paletteSpa.ServiceProvider.GetRequiredService<IActionCatalog>().Entries
      .ToDictionary(static actionCatalogEntry => actionCatalogEntry.ActionType);

    ActionRoster.All.ShouldNotBeEmpty();
    foreach (ActionRosterEntry actionRosterEntry in ActionRoster.All)
    {
      if (actionRosterEntry.OptOutReason is null)
      {
        continue;
      }

      actionRosterEntry.OptOutReason.ShouldNotBeNullOrWhiteSpace($"{actionRosterEntry.Name}: [CommandPaletteOptOut] needs a reason.");
      ActionCatalogEntry? metadataActionCatalogEntry = catalog.GetValueOrDefault(actionRosterEntry.ActionType);
      if (metadataActionCatalogEntry is not null)
      {
        metadataActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Human)
          .ShouldBeFalse($"{actionRosterEntry.Name} is a Human [CatalogAction] and also opted out of the palette.");
      }
    }

    HashSet<Type> listed = [.. ActionRoster.All.Select(static actionRosterEntry => actionRosterEntry.ActionType)];
    Type[] declared = [.. typeof(ActionRoster).Assembly.GetTypes()
      .Where(static type => type.Name == "Action"
        && type.DeclaringType is { } actionSetType
        && actionSetType.Name.EndsWith("ActionSet", StringComparison.Ordinal)
        && typeof(TimeWarp.Mediator.IAction).IsAssignableFrom(type))];
    declared.ShouldNotBeEmpty();
    foreach (Type actionType in declared)
    {
      listed.ShouldContain(actionType, $"{actionType.FullName} is an ActionSet action missing from ActionRoster.All.");
    }

    return Task.CompletedTask;
  }

  public static async Task List_Open_Ask_Panel_With_No_Attribute_And_Open_The_Panel()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    ActionRosterEntry openAskActionRosterEntry = ActionRoster.All.Single(static actionRosterEntry => actionRosterEntry.Name == "AgentSurface.OpenAskPanel");
    openAskActionRosterEntry.OptOutReason.ShouldBeNull();
    spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries
      .ShouldNotContain(static actionCatalogEntry => actionCatalogEntry.ActionType == typeof(AgentSurfaceState.OpenAskPanelActionSet.Action));

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("ask"));
    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.Target.ShouldBe("AgentSurface.OpenAskPanel");
    highlightedCommandPaletteRow.Name.ShouldBe("Agent surface: Open ask panel");

    await CommandPaletteRunner.RunAsync(highlightedCommandPaletteRow, spaTestScope.Store, "/", ActionRoster.All, CancellationToken.None);

    spaTestScope.Store.GetState<AgentSurfaceState>().IsPanelOpen.ShouldBeTrue();
  }

  public static async Task Apply_A_Runtime_Display_Override_Without_Changing_The_Target()
  {
    using PaletteSpa paletteSpa = new(Everything);
    IActionDisplayOverride assistantNameActionDisplayOverride = new AskOverride();

    IReadOnlyList<CommandPaletteRow> roster = await CommandPaletteRoster.BuildAsync(
      paletteSpa.UserClaimsPrincipal,
      paletteSpa.ServiceProvider.GetRequiredService<IAuthorizationService>(),
      [],
      ActionRoster.All,
      paletteSpa.ServiceProvider.GetRequiredService<IActionCatalog>().Entries,
      [assistantNameActionDisplayOverride],
      "/");

    CommandPaletteRow askCommandPaletteRow = roster.Single(static commandPaletteRow => commandPaletteRow.Target == "AgentSurface.OpenAskPanel");
    askCommandPaletteRow.Name.ShouldBe("Ask Akili");
    askCommandPaletteRow.Description.ShouldBe("Open the docked assistant panel.");
    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Profile.SignOut").Name.ShouldBe("Profile: Sign out");
  }

  [Input("Counter.IncrementCounter")]
  [Input("Credentials.RenameCredential")]
  [Input("Credentials.RevokeCredential")]
  [Input("Profile.UpdateProfile")]
  [Input("Role.CreateRole")]
  [Input("SiteSettings.UpdateAssistantName")]
  [Input("SiteSettings.UpdateSiteSettings")]
  [Input("SiteSettings.UpdateAiByokMode")]
  [Input("SiteSettings.UpdateAssistantScopeMode")]
  [Input("SiteSettings.UpdateAssistantEnabled")]
  [Input("SiteSettings.UpdateAssistantScopeInstructions")]
  [Input("Application.FiveSecondTask")]
  [Input("Application.TwoSecondTask")]
  [Input("Counter.ThrowException")]
  [Input("Profile.ClearProfileData")]
  [Input("Feedback.SubmitFeedback")]
  [Input("Feedback.OpenFeedback")]
  [Input("Credentials.FetchCredentials")]
  [Input("Theme.Update")]
  [Input("CommandPalette.Open")]
  [Input("Application.CloseModal")]
  [Input("AgentSurface.LoadChatConfiguration")]
  public static async Task Exclude_Agent_Parameterized_And_Internal_Actions(string name)
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    spaTestScope.Store.GetState<CommandPaletteState>().Roster.ShouldNotContain(commandPaletteRow => commandPaletteRow.Target == name);
  }

  public static async Task Hide_Rows_The_Principal_Cannot_Run()
  {
    using PaletteSpa paletteSpa = new([PermissionIds.ProfileRead, PermissionIds.SettingsRead]);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    string[] targets = [.. spaTestScope.Store.GetState<CommandPaletteState>().Roster.Select(static commandPaletteRow => commandPaletteRow.Target)];

    targets.ShouldContain("/");
    targets.ShouldContain("/Profile");
    targets.ShouldContain("/Settings");
    targets.ShouldContain("Profile.SignOut");
    foreach (string denied in new[]
    {
      "/Counter", "/Chat", "/DesignSystem", "/Admin/Roles", "/Admin/Principals", "/Admin/Feedback", "/Admin/Authentication",
      "/Admin/AI", "/Admin/Setup", "/admin/microsoft-365", MicrosoftAdministration.DirectoryRoute,
      "/AgentLinks", "/Feedback", "Feedback.ListMyFeedback", "Credentials.AddPasskey", "Credentials.AddExistingPasskey", "Credentials.LinkMicrosoft365",
      "Role.OpenNewRole",
    })
    {
      targets.ShouldNotContain(denied);
    }

    targets.ShouldNotContain(static target => target.StartsWith("/DesignSystem/", StringComparison.OrdinalIgnoreCase));
  }

  public static async Task Offer_Anonymous_Visitors_Only_Unrestricted_Pages()
  {
    using PaletteSpa paletteSpa = new(permissions: null);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    CommandPaletteState commandPaletteState = spaTestScope.Store.GetState<CommandPaletteState>();

    commandPaletteState.Roster.ShouldAllBe(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Page);
    commandPaletteState.Roster.Select(static commandPaletteRow => commandPaletteRow.Target)
      .ShouldBe(
        [
          .. PageRegistry.All.Where(static pageRegistryEntry => pageRegistryEntry.Policy == AuthorizationConstants.Policies.Anonymous).Select(static pageRegistryEntry => pageRegistryEntry.Url),
          LoginPage.GetPageUrl(),
        ],
        ignoreOrder: true);
    commandPaletteState.Roster.Select(static commandPaletteRow => commandPaletteRow.Target).ShouldContain("/");

    CommandPaletteRow signInCommandPaletteRow = commandPaletteState.Roster.Single(static commandPaletteRow => commandPaletteRow.Target == LoginPage.GetPageUrl());
    signInCommandPaletteRow.Name.ShouldBe("Sign in");
    signInCommandPaletteRow.Description.ShouldBe("Log in: go to /Login");
  }

  [Input("sign")]
  [Input("Sign in")]
  [Input("login")]
  [Input("log in")]
  public static async Task Rank_The_Sign_In_Row_First_For_Sign_In_Wording(string query)
  {
    using PaletteSpa paletteSpa = new(permissions: null);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action(query));

    spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull().Name.ShouldBe("Sign in");
  }

  public static async Task Rank_A_Design_System_Part_From_Its_Title()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("color tokens"));

    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.Name.ShouldBe(DesignSystemPage.Title + ": Color Tokens");
    highlightedCommandPaletteRow.Target.ShouldBe("/DesignSystem/color-tokens");
    highlightedCommandPaletteRow.CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Page);
  }

  [Input("microsoft")]
  [Input("Microsoft 365")]
  public static async Task Rank_Microsoft_Setup_First_For_Administrators(string query)
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action(query));

    CommandPaletteState commandPaletteState = spaTestScope.Store.GetState<CommandPaletteState>();
    commandPaletteState.HighlightedCommandPaletteRow.ShouldNotBeNull().Target.ShouldBe("/admin/microsoft-365");
    commandPaletteState.Matches.ShouldContain(static commandPaletteRow => commandPaletteRow.Target == "Credentials.LinkMicrosoft365");
  }

  [Input("microsoft", false)]
  [Input("Microsoft 365", false)]
  [Input("link microsoft", true)]
  public static async Task Rank_Link_Microsoft_365_First_For_Its_Authored_Label(string query, bool canManageSettings)
  {
    using PaletteSpa paletteSpa = new(canManageSettings ? Everything : [.. Everything.Where(static permission => permission != PermissionIds.SettingsWrite)]);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action(query));

    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.Target.ShouldBe("Credentials.LinkMicrosoft365");
    highlightedCommandPaletteRow.Name.ShouldBe("Credentials: Link Microsoft 365");
  }

  public static async Task Rank_Link_Microsoft_365_On_Its_Label_For_Link()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("link"));

    IReadOnlyList<CommandPaletteRow> matches = spaTestScope.Store.GetState<CommandPaletteState>().Matches;
    int index = matches.ToList().FindIndex(static commandPaletteRow => commandPaletteRow.Target == "Credentials.LinkMicrosoft365");
    index.ShouldBeGreaterThanOrEqualTo(0);
    matches.Take(index).ShouldAllBe(static commandPaletteRow => commandPaletteRow.Name.Contains("link", StringComparison.OrdinalIgnoreCase));
  }

  public static async Task Label_Commands_With_DisplayName_Else_The_Generated_Name()
  {
    using PaletteSpa paletteSpa = new(Everything);
    ActionRosterEntry runTwiceActionRosterEntry = Probe("Probe.RunTwice", typeof(ProbeTwice));
    ActionRosterEntry runOnceActionRosterEntry = Probe("Probe.RunOnce", typeof(ProbeOnce));
    ActionRosterEntry openPanelActionRosterEntry = Probe("AgentSurface.OpenAskPanel", typeof(ProbeTwice[]));
    ActionCatalog actionCatalog = new([new ActionCatalogSource([Metadata("Probe.RunOnce", typeof(ProbeOnce), "Run once now")])]);

    IReadOnlyList<CommandPaletteRow> roster = await CommandPaletteRoster.BuildAsync(
      paletteSpa.UserClaimsPrincipal, paletteSpa.ServiceProvider.GetRequiredService<IAuthorizationService>(), [], [runTwiceActionRosterEntry, runOnceActionRosterEntry, openPanelActionRosterEntry], actionCatalog.Entries, [], "/");

    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Probe.RunTwice").Name.ShouldBe("Probe: Run twice");
    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Probe.RunTwice").Description.ShouldBeEmpty();
    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Probe.RunOnce").Name.ShouldBe("Probe: Run once now");
    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "Probe.RunOnce").Description.ShouldBe("Run the probe.");
    roster.Single(static commandPaletteRow => commandPaletteRow.Target == "AgentSurface.OpenAskPanel").Name.ShouldBe("Agent surface: Open ask panel");
  }

  public static async Task Exclude_Opted_Out_Parameterized_And_Agent_Only_Probes()
  {
    using PaletteSpa paletteSpa = new(Everything);
    ActionRosterEntry optedOutActionRosterEntry = Probe("Probe.OptedOut", typeof(ProbeOnce)) with { OptOutReason = "Plumbing." };
    ActionRosterEntry blankReasonActionRosterEntry = Probe("Probe.BlankReason", typeof(ProbeTwice)) with { OptOutReason = " " };
    ActionRosterEntry needsArgumentActionRosterEntry = Probe("Probe.NeedsArgument", typeof(ProbeOnce[])) with { RequiredParameterCount = 1, Execute = null };
    ActionRosterEntry agentOnlyActionRosterEntry = Probe("Probe.AgentOnly", typeof(ProbeTwice[]));
    ActionCatalog actionCatalog = new([new ActionCatalogSource([Metadata("Probe.AgentOnly", typeof(ProbeTwice[]), null, ActionVisibility.Agent)])]);

    string[] targets =
    [
      .. (await CommandPaletteRoster.BuildAsync(
        paletteSpa.UserClaimsPrincipal, paletteSpa.ServiceProvider.GetRequiredService<IAuthorizationService>(), [],
        [optedOutActionRosterEntry, blankReasonActionRosterEntry, needsArgumentActionRosterEntry, agentOnlyActionRosterEntry], actionCatalog.Entries, [], "/"))
        .Select(static commandPaletteRow => commandPaletteRow.Target)
    ];

    targets.ShouldBe(["Probe.BlankReason"], "A blank opt-out reason does not opt out.");
  }
}
