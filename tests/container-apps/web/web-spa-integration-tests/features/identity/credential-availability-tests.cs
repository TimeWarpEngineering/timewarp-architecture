#region Purpose
// Server-owned availability on the Credentials pages: CredentialsState holds the server's
// typed flags (CanRevoke / CanRename per row, CanLinkMicrosoft365), Revoke and Rename dispatch the real
// actions with the row's id, and Ctrl-K on Settings and Passkeys lists only the normal roster.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test (co-located Jaribu runfiles default): real TimeWarp.State pipeline, real
// IActionCatalog and CommandPaletteState.Open, a TestNavigationManager for the current path, and the
// shared ScriptedCredentialsApiService standing in for the BFF. The script sets the flags with the
// server's real CredentialRules and applies the real effects (revoke/rename), so "the follow-up fetch
// changes the flags" is observed end to end on the client; the flags against the real handler are
// pinned in web-server-integration-tests (credential-availability-tests), and the rendered buttons in
// the prerender facts (protected-page-deep-link-*-tests) and CredentialList's render tests.
// CanRevokeOverride makes the server's answer contradict the credential count, so "follows the
// server" is distinguishable from "counts on the client". The page buttons dispatch the same action
// then FetchCredentials this file sends (there is no bUnit for the click itself).
#endregion

namespace CredentialAvailability_;

using CredentialSummary = TimeWarp.Architecture.Features.Identity.GetCredentials.CredentialSummary;

[TestTag("Integration")]
internal class CredentialAvailability_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CredentialAvailability_Should_>();

  public static async Task Hold_The_Servers_Flags_Counting_Every_Active_Kind()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    CredentialSummary passkeyCredentialSummary = availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    availabilitySpa.Add(ScriptedCredentialsApiService.Active(CredentialType.AgentKey, "ganda"));

    await OpenAsync(spaTestScope, SettingsPath);

    CredentialsState credentialsState = spaTestScope.Store.GetState<CredentialsState>();
    Row(credentialsState, passkeyCredentialSummary).CanRevoke.ShouldBeTrue("the server counts the agent key too");
    Row(credentialsState, passkeyCredentialSummary).CanRename.ShouldBeTrue();
    credentialsState.CanLinkMicrosoft365.ShouldBeFalse();
  }

  public static async Task Follow_The_Server_When_Its_Flags_Contradict_The_Count()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    CredentialSummary firstCredentialSummary = availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    CredentialSummary secondCredentialSummary = availabilitySpa.AddPasskey("Phone", "bbbb2222");

    availabilitySpa.ScriptedCredentialsApiService.CanRevokeOverride = false;
    await OpenAsync(spaTestScope, SettingsPath);
    CredentialsState credentialsState = spaTestScope.Store.GetState<CredentialsState>();
    credentialsState.ActivePasskeys.ShouldAllBe(static credentialSummary => !credentialSummary.CanRevoke);
    Row(credentialsState, firstCredentialSummary).CanRename.ShouldBeTrue("the rest of the server's answer is untouched");

    availabilitySpa.ScriptedCredentialsApiService.CanRevokeOverride = true;
    availabilitySpa.ScriptedCredentialsApiService.Credentials.Remove(secondCredentialSummary);
    await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());
    Row(spaTestScope.Store.GetState<CredentialsState>(), firstCredentialSummary).CanRevoke.ShouldBeTrue();
  }

  public static async Task Hold_CanLinkMicrosoft365_Only_While_The_Server_Allows_It()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    availabilitySpa.ScriptedCredentialsApiService.Microsoft365Offered = true;

    await OpenAsync(spaTestScope, SettingsPath);
    spaTestScope.Store.GetState<CredentialsState>().CanLinkMicrosoft365.ShouldBeTrue();

    availabilitySpa.Add(ScriptedCredentialsApiService.Active(CredentialType.EntraAccount, "Microsoft 365"));
    await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());
    spaTestScope.Store.GetState<CredentialsState>().CanLinkMicrosoft365.ShouldBeTrue("additional accounts can be linked");
  }

  public static async Task Revoke_Dispatches_The_Real_Action_And_Refreshes_The_Flags()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    CredentialSummary firstCredentialSummary = availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    CredentialSummary secondCredentialSummary = availabilitySpa.AddPasskey(nickname: null, "bbbb2222");
    await OpenAsync(spaTestScope, SettingsPath);

    await spaTestScope.Send(new CredentialsState.RevokeCredentialActionSet.Action(firstCredentialSummary.CredentialId));
    await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());

    availabilitySpa.ScriptedCredentialsApiService.Requests.OfType<RevokeCredential.Command>().Single().CredentialId.ShouldBe(firstCredentialSummary.CredentialId);
    Messages(spaTestScope).ShouldContain("Credential revoked.");
    CredentialsState credentialsState = spaTestScope.Store.GetState<CredentialsState>();
    CredentialSummary remainingCredentialSummary = credentialsState.ActivePasskeys.ShouldHaveSingleItem();
    remainingCredentialSummary.CredentialId.ShouldBe(secondCredentialSummary.CredentialId);
    remainingCredentialSummary.CanRevoke.ShouldBeFalse("the last active credential");
  }

  public static async Task Rename_Dispatches_The_Real_Action_With_The_Typed_Nickname()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    CredentialSummary onlyCredentialSummary = availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    await OpenAsync(spaTestScope, PasskeysPath);

    await spaTestScope.Send(new CredentialsState.RenameCredentialActionSet.Action(onlyCredentialSummary.CredentialId, "Desk key"));
    await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());

    RenameCredential.Command command = availabilitySpa.ScriptedCredentialsApiService.Requests.OfType<RenameCredential.Command>().Single();
    command.CredentialId.ShouldBe(onlyCredentialSummary.CredentialId);
    command.Nickname.ShouldBe("Desk key");
    Messages(spaTestScope).ShouldContain("Nickname saved.");
    Row(spaTestScope.Store.GetState<CredentialsState>(), onlyCredentialSummary).Nickname.ShouldBe("Desk key");
  }

  public static async Task Show_Only_The_Normal_Roster_On_Settings_And_Passkeys()
  {
    using AvailabilitySpa availabilitySpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(availabilitySpa);
    availabilitySpa.AddPasskey("Work laptop", "aaaa1111");
    availabilitySpa.AddPasskey(nickname: null, "bbbb2222");
    availabilitySpa.ScriptedCredentialsApiService.Microsoft365Offered = true;

    IReadOnlyList<CommandPaletteRow> elsewhere = await PaletteRosterAsync(spaTestScope, "/Counter");

    foreach (string path in new[] { SettingsPath, PasskeysPath })
    {
      await OpenAsync(spaTestScope, path);
      IReadOnlyList<CommandPaletteRow> roster = await PaletteRosterAsync(spaTestScope, path);

      roster.ShouldBe(elsewhere, $"{path} adds no rows of its own");
      roster.ShouldAllBe(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Page || commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Command);
      roster.ShouldNotContain(static commandPaletteRow => commandPaletteRow.Target == "Credentials.RevokeCredential" || commandPaletteRow.Target == "Credentials.RenameCredential");
      roster.Count(static commandPaletteRow => commandPaletteRow.Target == "Credentials.LinkMicrosoft365").ShouldBe(1, "a general command, listed once");
    }
  }

  private const string SettingsPath = "/Settings";
  private const string PasskeysPath = "/Passkeys";

  private static async Task OpenAsync(SpaTestScope spaTestScope, string path)
  {
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo(path);
    await spaTestScope.Send(new CredentialsState.FetchCredentialsActionSet.Action());
  }

  private static async Task<IReadOnlyList<CommandPaletteRow>> PaletteRosterAsync(SpaTestScope spaTestScope, string path)
  {
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo(path);
    await spaTestScope.Send(new CommandPaletteState.OpenActionSet.Action());
    return spaTestScope.Store.GetState<CommandPaletteState>().Roster;
  }

  private static CredentialSummary Row(CredentialsState credentialsState, CredentialSummary credentialSummary) =>
    credentialsState.Credentials.ShouldNotBeNull().Single(rowCredentialSummary => rowCredentialSummary.CredentialId == credentialSummary.CredentialId);

  private static string[] Messages(SpaTestScope spaTestScope) =>
    [.. spaTestScope.Store.GetState<NotificationState>().Messages.Select(static notificationMessage => notificationMessage.Title)];

  private sealed class AvailabilitySpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }
    public ScriptedCredentialsApiService ScriptedCredentialsApiService { get; } = new();

    public AvailabilitySpa()
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
        [
          new Claim("sub", Guid.NewGuid().ToString()),
          .. PermissionIds.All.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
        ],
        authenticationType: "test"));

      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(userClaimsPrincipal));
      serviceCollection.AddSingleton<TimeWarp.Architecture.Services.IWebServerApiService>(ScriptedCredentialsApiService);
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public CredentialSummary Add(CredentialSummary credentialSummary)
    {
      ScriptedCredentialsApiService.Credentials.Add(credentialSummary);
      return credentialSummary;
    }

    public CredentialSummary AddPasskey(string? nickname, string fingerprint) =>
      Add(new CredentialSummary(CredentialId.New(), CredentialType.Passkey, "1Password", nickname, DateTimeOffset.UtcNow.AddDays(-1), revokedAt: null, isActive: true, RegisteredWith.UnknownRegisteredWith, fingerprint));

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
}
