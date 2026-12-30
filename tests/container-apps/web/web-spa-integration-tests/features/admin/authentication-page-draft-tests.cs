#region Purpose
// Admin → Authentication edits a command copied from the stored site-settings response.
#endregion

#region Design
// HtmlRenderer's static host reports IsInteractive false, so it never runs the page's fetch.
// The shared InteractiveHtmlRenderer (infrastructure/) reports an interactive renderer and
// renders AuthenticationPage in the same scope that can seed or update the snapshot. The form attributes
// data-policy-version, data-entra-allow-bootstrap, and the accepted-tenant rows are the command.
// Command.From(SiteSettings) runs after the fetch, on Cancel, and after a successful save.
// A later SiteSettingsState arrives through ShouldReRender. An unedited command is replaced.
// An edited command stays and takes the new version when the policy fields are unchanged.
// Look up, Add, and Remove change the command. The stored response's tenant list stays put
// until Save. Save's own handler accepts the saved response with force, because ShouldReRender
// leaves a dirty command on the old version.
// The configured home tenant is a fixed first row (data-qa HomeTenant) with no Remove button; a
// stored entry with the same id folds into that row. AuthenticationPage.HomeTenantEntry builds it.
// The setup checklist is Admin → Setup (task 615): this page renders none of it, even when the
// stored response carries rows, and keeps the control element ids the rows link to.
#endregion

namespace AuthenticationPageDraft_;

[TestTag("Unit")]
internal partial class AuthenticationDraft_Should_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AuthenticationDraft_Should_>();

  public static async Task Copy_The_Response_Into_The_Command_On_Open()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 4, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-policy-version=\"4\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
    html.ShouldContain("data-entra-allow-bootstrap=\"false\"");
    html.ShouldContain("data-qa=\"AuthenticationCancel\"");
    html.ShouldContain("contoso.com");
    html.ShouldNotContain("data-qa=\"AuthenticationSetupChecklist\"");
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants
      .ShouldBe([new EntraAcceptedTenant(TenantId, "contoso.com")]);
  }

  public static async Task Cancel_Restores_The_Snapshot()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 3) };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      Invoke(authenticationPage, "HandleCancel");
      return Task.CompletedTask;
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"false\"");
    html.ShouldContain("data-policy-version=\"3\"");
  }

  public static async Task Apply_A_Looked_Up_Tenant_To_The_Command()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2),
      Lookups = [new ResolveEntraTenant.Response(TenantId, "contoso.com")],
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", "contoso.com");
      return InvokeAsync(authenticationPage, "LookUpAsync");
    });

    html.ShouldContain("contoso.com");
    html.ShouldContain("OrganizationPreview");
    html.ShouldNotContain("Unsaved changes");
    SiteSettingsState siteSettingsState = spaTestScope.Store.GetState<SiteSettingsState>();
    siteSettingsState.ResolvedEntraAcceptedTenant.ShouldBe(new EntraAcceptedTenant(TenantId, "contoso.com"));
    siteSettingsState.SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants.ShouldBeEmpty();
    scriptedWebServer.LookupCalls.ShouldBe(1);
  }

  public static async Task Id_Preview_Requires_A_Matching_Domain()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 2),
      Lookups = [new ResolveEntraTenant.Response(TenantId, null), new ResolveEntraTenant.Response(Guid.NewGuid(), "other.example")] };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", TenantId.ToString("D"));
      await InvokeAsync(authenticationPage, "LookUpAsync");
      SetText(authenticationPage, "ConfirmationDomain", "other.example");
      await InvokeAsync(authenticationPage, "ConfirmDomainAsync");
    });
    html.ShouldContain("does not match");
    html.ShouldContain("CrossTenantInformation.ReadBasic.All");
    html.ShouldNotContain("AcceptedTenantAdd");
    html.ShouldNotContain("Unsaved changes");
  }

  public static async Task Add_And_Remove_Edit_The_Command()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 2), Lookups = [
      new ResolveEntraTenant.Response(TenantId, null), new ResolveEntraTenant.Response(TenantId, "partner.example"),
      new ResolveEntraTenant.Response(TenantId, null), new ResolveEntraTenant.Response(TenantId, "partner.example")] };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    const string formatted = "partner.example";

    string added = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", TenantId.ToString("D"));
      await InvokeAsync(authenticationPage, "LookUpAsync");
      SetText(authenticationPage, "ConfirmationDomain", formatted);
      await InvokeAsync(authenticationPage, "ConfirmDomainAsync");
      Invoke(authenticationPage, "AddTenant");
    });
    added.ShouldContain(formatted);
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants.ShouldBeEmpty();

    string removed = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", TenantId.ToString("D"));
      await InvokeAsync(authenticationPage, "LookUpAsync");
      SetText(authenticationPage, "ConfirmationDomain", formatted);
      await InvokeAsync(authenticationPage, "ConfirmDomainAsync");
      Invoke(authenticationPage, "AddTenant");
      Invoke(authenticationPage, "RemoveTenant", TenantId);
    });
    removed.ShouldNotContain(formatted);
  }

  public static async Task Keep_An_Unsaved_Edit_And_Take_The_New_Version()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      RenamedResponse = new UpdateAssistantName.Response("Nia", 9),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantNameActionSet.Action
        (
          new UpdateAssistantName.Command { AssistantName = "Nia", Version = 3 }
        )
      );
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-policy-version=\"9\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
  }

  public static async Task Keep_The_Old_Version_When_The_Stored_Policy_Changes()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      SavedResponse = Saved(signIn: false, bootstrap: false, version: 8),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateSiteSettingsActionSet.Action(PolicyCommand(signIn: false, version: 3))
      );
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
    html.ShouldContain("data-policy-version=\"3\"");
    html.ShouldNotContain("data-policy-version=\"8\"");
  }

  public static async Task Move_The_Form_To_The_Saved_Response()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      SavedResponse = Saved(signIn: true, bootstrap: true, version: 8),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      return InvokeAsync(authenticationPage, "HandleValidSubmit");
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-policy-version=\"8\"");
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().Version.ShouldBe(8);
    spaTestScope.Store.GetState<SignInState>().DirectorySyncAvailable.ShouldBeTrue();
    html.ShouldContain("/admin/directory-sync");
  }

  public static async Task Never_Render_The_Setup_Checklist_And_Keep_The_Control_Anchors()
  {
    AuthenticationSetupChecklistItem authenticationSetupChecklistItem = new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey, without Microsoft 365.",
      "/Admin/Authentication",
      "setup-passkey-audience",
      dismissable: true);
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 4, checklist: [authenticationSetupChecklistItem]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldNotContain("SetupChecklist");
    html.ShouldNotContain("AuthenticationSetupChecklist");
    html.ShouldNotContain("data-setup-item");
    html.ShouldNotContain("Anyone can create an account with a passkey, without Microsoft 365.");
    html.ShouldNotContain("This is intended");
    foreach (string anchor in new[]
    {
      "setup-passkey-audience", "setup-offer-microsoft-365", "setup-accepted-tenants", "setup-allow-bootstrap", "setup-tenant-mode",
    })
    {
      html.ShouldContain($"id=\"{anchor}\"");
    }
  }

  public static async Task Show_The_Home_Tenant_As_A_Fixed_Row_Without_Remove()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 2, homeTenantId: TenantId) };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"HomeTenant\"");
    html.ShouldContain($"data-tenant-id=\"{TenantId:D}\"");
    html.ShouldContain("Home organization");
    html.ShouldNotContain("RegistrationHomeTenantId");
    html.ShouldNotContain("data-qa=\"AcceptedTenantRemove\"");
  }

  public static async Task Show_A_Stored_Entry_For_The_Home_Tenant_Once()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")], homeTenantId: TenantId),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"HomeTenant\"");
    html.ShouldNotContain("data-qa=\"AcceptedTenant\"");
    html.ShouldNotContain("data-qa=\"AcceptedTenantRemove\"");
    html.Split("contoso.com").Length.ShouldBe(2);
  }

  public static async Task Omit_The_Home_Tenant_Row_Without_A_Home_Tenant()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldNotContain("data-qa=\"HomeTenant\"");
    html.ShouldContain("data-qa=\"AcceptedTenant\"");
  }

  public static Task HomeTenantEntry_Should_Pick_Stored_Domain_Then_Configuration_Domain_Then_Bare_Id()
  {
    EntraAcceptedTenant storedEntraAcceptedTenant = new(TenantId, "stored.example.com");
    AuthenticationPage.HomeTenantEntry(null, "config.example.com", [storedEntraAcceptedTenant]).ShouldBeNull();
    AuthenticationPage.HomeTenantEntry(TenantId, "config.example.com", [storedEntraAcceptedTenant]).ShouldBe(storedEntraAcceptedTenant);
    AuthenticationPage.HomeTenantEntry(TenantId, "config.example.com", []).ShouldBe(new EntraAcceptedTenant(TenantId, "config.example.com"));
    AuthenticationPage.HomeTenantEntry(TenantId, null, [EntraAcceptedTenant.IdOnly(TenantId)]).ShouldBe(EntraAcceptedTenant.IdOnly(TenantId));
    AuthenticationPage.HomeTenantEntry(TenantId, "not a domain", []).ShouldBe(EntraAcceptedTenant.IdOnly(TenantId));
    return Task.CompletedTask;
  }

  public static async Task Render_Only_Applicable_Controls_And_Keep_Each_Anchor_Once()
  {
    bool[] values = [false, true];
    IEnumerable<(bool wired, bool enabled, bool home, bool listed, bool bootstrap, EntraTenantAcceptanceMode entraTenantAcceptanceMode, PasskeyAudience passkeyAudience, PasskeyPromptMode passkeyPromptMode)> combinations =
      from wired in values
      from enabled in values
      from home in values
      from listed in values
      from bootstrap in values
      from entraTenantAcceptanceMode in Enum.GetValues<EntraTenantAcceptanceMode>()
      from passkeyAudience in Enum.GetValues<PasskeyAudience>()
      from passkeyPromptMode in Enum.GetValues<PasskeyPromptMode>()
      select (wired, enabled, home, listed, bootstrap, entraTenantAcceptanceMode, passkeyAudience, passkeyPromptMode);
    foreach ((bool wired, bool enabled, bool home, bool listed, bool bootstrap, EntraTenantAcceptanceMode entraTenantAcceptanceMode, PasskeyAudience passkeyAudience, PasskeyPromptMode passkeyPromptMode) in combinations)
    {
      GetSiteSettings.Response response = Settings(1, listed ? [EntraAcceptedTenant.IdOnly(TenantId)] : [],
        homeTenantId: home ? TenantId : null, wired: wired);
      response.EntraSignInEnabled = enabled;
      response.EntraAllowBootstrap = bootstrap;
      response.EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
      response.PasskeyAudience = passkeyAudience;
      response.PasskeyPromptMode = passkeyPromptMode;
      using DraftSpa draftSpa = new(new ScriptedWebServer { SettingsResponse = response });
      using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
      string html = await RenderAsync(spaTestScope);
      bool on = wired && enabled;
      bool specific = on && entraTenantAcceptanceMode == EntraTenantAcceptanceMode.Restricted;
      html.ShouldContain("OpenEntraGuide");
      html.Contains("Offer Microsoft 365 sign-in", StringComparison.Ordinal).ShouldBe(wired);
      html.Contains("Let new people", StringComparison.Ordinal).ShouldBe(on);
      html.Contains("TenantAcceptanceMode\"", StringComparison.Ordinal).ShouldBe(on);
      html.Contains("AcceptedTenantLookup", StringComparison.Ordinal).ShouldBe(specific);
      html.Contains("Your organization list is kept for later.", StringComparison.Ordinal).ShouldBe(wired && !specific && listed);
      html.Contains("PasskeyReminder", StringComparison.Ordinal).ShouldBe(on);
      html.Contains("Administrators only", StringComparison.Ordinal).ShouldBe(on || passkeyAudience == PasskeyAudience.AdministratorsOnly);
      html.Contains("Every Microsoft 365", StringComparison.Ordinal).ShouldBe(specific && !home && !listed);
      foreach (string anchor in new[] { "setup-passkey-audience", "setup-offer-microsoft-365", "setup-accepted-tenants", "setup-allow-bootstrap", "setup-tenant-mode" })
      {
        html.Split($"id=\"{anchor}\"").Length.ShouldBe(2);
      }
    }
  }

  public static async Task Keep_The_List_Across_Off_And_On()
  {
    using DraftSpa draftSpa = new(new ScriptedWebServer { SettingsResponse = Settings(1, [new(TenantId, "acme.example")]) });
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      UpdateSiteSettings.Command command = (UpdateSiteSettings.Command)Property(authenticationPage, "Command");
      command.EntraSignInEnabled = false;
      StateHasChanged(authenticationPage);
      command.EntraSignInEnabled = true;
      StateHasChanged(authenticationPage);
      return Task.CompletedTask;
    });
    html.ShouldContain("acme.example");
    html.ShouldNotContain("Unsaved changes");
  }

  public static async Task Clear_The_Domain_Preview_When_Removing_The_Organization()
  {
    using DraftSpa draftSpa = new(new ScriptedWebServer
    {
      SettingsResponse = Settings(1, [EntraAcceptedTenant.IdOnly(TenantId)]),
      Lookups = [new ResolveEntraTenant.Response(TenantId, "acme.example")]
    });
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", "acme.example");
      await InvokeAsync(authenticationPage, "LookUpAsync");
      Invoke(authenticationPage, "RemoveTenant", TenantId);
    });
    html.ShouldNotContain("AcceptedTenantAdd");
    html.ShouldNotContain("AcceptedTenantRemove");
    html.ShouldContain("Unsaved changes");
  }

  public static async Task Add_Missing_Details_To_A_Listed_Organization()
  {
    foreach (bool home in new[] { true, false })
    {
      using DraftSpa draftSpa = new(new ScriptedWebServer
      {
        SettingsResponse = Settings(1, home ? [] : [new(TenantId, "acme.example")], homeTenantId: home ? TenantId : null),
        Lookups = [new ResolveEntraTenant.Response(TenantId, "acme.example", home ? null : "Acme Works")]
      });
      using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
      string html = await RenderAsync(spaTestScope, async authenticationPage =>
      {
        SetText(authenticationPage, "DomainDraft", "acme.example");
        await InvokeAsync(authenticationPage, "LookUpAsync");
        Invoke(authenticationPage, "AddTenant");
      });
      html.Split("acme.example").Length.ShouldBe(2);
      if (home)
      {
        html.ShouldContain("Home organization");
        html.ShouldNotContain("AcceptedTenantRemove");
        html.ShouldNotContain("Domain unknown");
      }
      else
      {
        html.ShouldContain("Acme Works");
      }
    }
  }

  public static async Task Round_Trip_Organization_Details_Through_Agent_Facts()
  {
    EntraAcceptedTenant entraAcceptedTenant = new(TenantId, "acme.example") { DisplayName = "Acme Works" };
    using DraftSpa draftSpa = new(new ScriptedWebServer { SettingsResponse = Settings(1, [entraAcceptedTenant]) });
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await RenderAsync(spaTestScope);
    JsonObject factsJsonObject = new();
    spaTestScope.Store.GetState<SiteSettingsState>().AddAgentPageFacts(factsJsonObject, AuthenticationPage.GetPageUrl());
    string json = factsJsonObject["siteSettings"]!["entraAcceptedTenants"]!.ToJsonString();
    EntraTenantIds.FromJson(json).Single().ShouldBe(entraAcceptedTenant);
  }

  public static async Task Registration_Warning_Should_Follow_The_Organization_List()
  {
    Guid home = Guid.NewGuid();
    GetSiteSettings.Response response = new(true, false, PasskeyPromptMode.Soft, "Akili", 1,
      configurationTenantId: home.ToString(), configurationHomeTenantId: home, microsoft365Wired: true,
      entraAcceptedTenants: [new(TenantId, "acme.example")]) { RegistrationClient = Guid.NewGuid().ToString() };
    using DraftSpa draftSpa = new(new ScriptedWebServer { SettingsResponse = response });
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    string html = await RenderAsync(spaTestScope);
    int list = html.IndexOf("data-qa=\"AcceptedTenants\"", StringComparison.Ordinal);
    list.ShouldBeGreaterThanOrEqualTo(0);
    html.IndexOf("Only home accounts can sign in until you confirm and save.", StringComparison.Ordinal).ShouldBeGreaterThan(list);
  }

  public static async Task Explain_Known_Home_And_Unknown_Domains_At_The_Box()
  {
    foreach (string kind in new[] { "known", "home", "unknown", "known-id", "home-id" })
    {
      using DraftSpa draftSpa = new(new ScriptedWebServer
      {
        SettingsResponse = Settings(1, kind != "unknown" ? [new(TenantId, "acme.example")] : [], homeTenantId: kind is "home" or "home-id" ? TenantId : null),
        Lookups = [kind == "unknown" ? new SharedProblemDetails { Status = 404 } : new ResolveEntraTenant.Response(TenantId, kind.EndsWith("-id", StringComparison.Ordinal) ? null : "acme.example")]
      });
      using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
      string html = await RenderAsync(spaTestScope, authenticationPage =>
      {
        SetText(authenticationPage, "DomainDraft", kind.EndsWith("-id", StringComparison.Ordinal) ? TenantId.ToString() : "acme.example");
        return InvokeAsync(authenticationPage, "LookUpAsync");
      });
      html.Split(kind == "unknown" ? "No organization was found" : "already listed").Length.ShouldBe(2);
      html.ShouldNotContain("OrganizationPreview");
    }
  }

  private static GetSiteSettings.Response Settings(
    long version, List<EntraAcceptedTenant>? tenants = null,
    List<AuthenticationSetupChecklistItem>? checklist = null,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null, bool wired = true
  ) =>
    new(
      configurationHomeTenantId: homeTenantId,
      microsoft365Wired: wired,
      entraSignInEnabled: true,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: "Akili",
      version: version,
      entraAcceptedTenants: tenants,
      setupChecklist: checklist);

  private static UpdateSiteSettings.Response Saved(bool signIn, bool bootstrap, long version) =>
    new(
      entraSignInEnabled: signIn,
      entraAllowBootstrap: bootstrap,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: "Akili",
      version: version);

  private static UpdateSiteSettings.Command PolicyCommand(bool signIn, long version) =>
    new()
    {
      EntraSignInEnabled = signIn,
      EntraAllowBootstrap = false,
      PasskeyPromptMode = PasskeyPromptMode.Soft,
      EntraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      Version = version,
    };
}
