#region Purpose
// Command palette Enter, ranking, highlight, and shell-overlay tests.
#endregion

#region Design
// Enter_On_Open_New_Role_Navigates_To_The_New_Role_Form: The Roles list's New Role button is this action, so the palette reaches the form too.
#endregion

namespace CommandPalette_;

[TestTag("Unit")]
internal partial class CommandPalette_Should_
{

  public static async Task Enter_On_Sign_In_Navigates_To_Login_With_The_Current_Path_As_Return_Url()
  {
    using PaletteSpa paletteSpa = new(permissions: null);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Counter");

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("login"));
    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Page);

    await CommandPaletteRunner.RunAsync(
      highlightedCommandPaletteRow,
      spaTestScope.Store,
      "/",
      ActionRoster.All,
      CancellationToken.None);

    navigationManager.Uri.ShouldBe("http://localhost/Login?returnUrl=%2FCounter");
  }

  public static async Task Enter_On_Open_New_Role_Navigates_To_The_New_Role_Form()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Admin/Roles");

    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("open new role"));
    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.Target.ShouldBe("Role.OpenNewRole");

    await CommandPaletteRunner.RunAsync(
      highlightedCommandPaletteRow,
      spaTestScope.Store,
      "/",
      ActionRoster.All,
      CancellationToken.None);

    navigationManager.Uri.ShouldBe("http://localhost/Admin/Roles/New");
  }

  public static Task Rank_Prefix_Then_Word_Start_Then_Substring_Then_Description_Then_Subsequence()
  {
    CommandPaletteRow[] rows =
    [
      Row("Unsettled", "no match in description"),
      Row("Site settings", "word start"),
      Row("Settings", "name prefix"),
      Row("Profile", "open the settings of the profile"),
      Row("Setup tooling", "tools"),
      Row("Chat", "nothing"),
    ];

    CommandPaletteRanker.Rank(rows, "sett").Select(static commandPaletteRow => commandPaletteRow.Name)
      .ShouldBe(["Settings", "Site settings", "Unsettled", "Profile", "Setup tooling"]);

    CommandPaletteRanker.Rank(rows, "stg").Select(static commandPaletteRow => commandPaletteRow.Name)
      .ShouldBe(["Settings", "Setup tooling", "Site settings"]);

    CommandPaletteRanker.Rank(rows, "zzz").ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Break_Ties_By_Shorter_Name_Then_Name()
  {
    CommandPaletteRow[] rows = [Row("Counter demo", ""), Row("Counter", ""), Row("Count", "")];

    CommandPaletteRanker.Rank(rows, "coun").Select(static commandPaletteRow => commandPaletteRow.Name)
      .ShouldBe(["Count", "Counter", "Counter demo"]);
    return Task.CompletedTask;
  }

  public static async Task Filter_Highlight_Best_Match_And_Clear_Highlight_On_No_Match()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("sign out"));
    CommandPaletteState commandPaletteState = spaTestScope.Store.GetState<CommandPaletteState>();
    commandPaletteState.Query.ShouldBe("sign out");
    commandPaletteState.HighlightedCommandPaletteRow.ShouldNotBeNull().Target.ShouldBe("Profile.SignOut");

    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("qqqzzz"));
    commandPaletteState = spaTestScope.Store.GetState<CommandPaletteState>();
    commandPaletteState.Matches.ShouldBeEmpty();
    commandPaletteState.HighlightedIndex.ShouldBe(-1);
    commandPaletteState.HighlightedCommandPaletteRow.ShouldBeNull("Enter must not run a near-miss when nothing matches.");
  }

  public static async Task Move_Highlight_With_Arrows_And_Wrap()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    int count = spaTestScope.Store.GetState<CommandPaletteState>().Matches.Count;
    count.ShouldBeGreaterThan(2);

    await spaTestScope.Send(new CommandPaletteState.MoveHighlightActionSet.Action(1));
    spaTestScope.Store.GetState<CommandPaletteState>().HighlightedIndex.ShouldBe(1);

    await spaTestScope.Send(new CommandPaletteState.MoveHighlightActionSet.Action(-1));
    await spaTestScope.Send(new CommandPaletteState.MoveHighlightActionSet.Action(-1));
    spaTestScope.Store.GetState<CommandPaletteState>().HighlightedIndex.ShouldBe(count - 1);

    await spaTestScope.Send(new CommandPaletteState.MoveHighlightActionSet.Action(1));
    spaTestScope.Store.GetState<CommandPaletteState>().HighlightedIndex.ShouldBe(0);
  }

  public static async Task Enter_Navigates_To_The_Highlighted_Page()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    await spaTestScope.Send(new CommandPaletteState.FilterActionSet.Action("counter"));

    CommandPaletteRow highlightedCommandPaletteRow = spaTestScope.Store.GetState<CommandPaletteState>().HighlightedCommandPaletteRow.ShouldNotBeNull();
    highlightedCommandPaletteRow.CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Page);
    highlightedCommandPaletteRow.Target.ShouldBe("/Counter");

    await CommandPaletteRunner.RunAsync(
      highlightedCommandPaletteRow,
      spaTestScope.Store,
      "/",
      ActionRoster.All,
      CancellationToken.None);

    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().Uri.ShouldBe("http://localhost/Counter");
  }

  public static async Task Enter_Executes_A_Parameterless_Command()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    int executions = 0;
    ActionRosterEntry probeActionRosterEntry = Probe("Probe.Run", typeof(ProbeOnce)) with
    {
      Execute = (_, _) =>
      {
        executions++;
        return Task.CompletedTask;
      },
    };

    IReadOnlyList<CommandPaletteRow> roster = await CommandPaletteRoster.BuildAsync(
      paletteSpa.UserClaimsPrincipal, paletteSpa.ServiceProvider.GetRequiredService<IAuthorizationService>(), [], [probeActionRosterEntry], [], [], "/");
    CommandPaletteRow commandPaletteRow = CommandPaletteRanker.Rank(roster, "probe")[0];
    commandPaletteRow.CommandPaletteRowKind.ShouldBe(CommandPaletteRowKind.Command);

    await CommandPaletteRunner.RunAsync(commandPaletteRow, spaTestScope.Store, "/", [probeActionRosterEntry], CancellationToken.None);

    executions.ShouldBe(1);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().Uri.ShouldBe("http://localhost/");
  }

  public static async Task Report_A_Vanished_Command_In_The_Shell_Region()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    CommandPaletteRow staleCommandPaletteRow = new("Gone: Away", "", CommandPaletteRowKind.Command, "Gone.Away");

    await CommandPaletteRunner.RunAsync(
      staleCommandPaletteRow, spaTestScope.Store, "/", ActionRoster.All, CancellationToken.None);

    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Gone: Away is no longer available.");
  }

  public static async Task Render_Overlay_Only_While_It_Is_The_Active_Modal()
  {
    using PaletteSpa paletteSpa = new(Everything);
    using SpaTestScope spaTestScope = SpaTestScope.Create(paletteSpa);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());

    string closed = await RenderShellModalsAsync(spaTestScope.ServiceProvider, activeModalId: null);
    closed.ShouldNotContain("data-qa=\"CommandPalette\"");

    await spaTestScope.Send(new ApplicationState.SetActiveModalActionSet.Action(CommandPalette.ModalId));
    string open = await RenderShellModalsAsync(spaTestScope.ServiceProvider, CommandPalette.ModalId);
    open.ShouldContain("data-qa=\"CommandPalette\"");
    open.ShouldContain("data-qa=\"CommandPaletteInput\"");
    open.ShouldContain("role=\"combobox\"");
    open.ShouldContain(">Counter<");
    open.ShouldContain(">Profile: Sign out<");
    open.ShouldContain(">Agent surface: Open ask panel<");
    open.ShouldNotContain("CommandPaletteAsk");
    open.ShouldContain("aria-activedescendant=\"twe-palette-row-0\"");

    await spaTestScope.Send(new ApplicationState.CloseModalActionSet.Action());
    spaTestScope.Store.GetState<ApplicationState>().ActiveModalId.ShouldBeNull();
  }
}
