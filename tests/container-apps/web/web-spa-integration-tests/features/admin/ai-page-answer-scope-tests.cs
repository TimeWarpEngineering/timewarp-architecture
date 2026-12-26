#region Purpose
// Admin → AI Answer scope card (task 620): the default text shows when the stored text is empty,
// Reset to default and a save of the default text send an empty string, and an agent's scope
// mode update reaches an unedited draft.
#endregion

#region Design
// Part of AiPage_Should_; the renderer, scripted web server and page helpers live in
// ai-page-assistant-draft-tests.cs. Registration happens there once for the whole class.
#endregion

namespace AiPageAssistantDraft_;

internal partial class AiPage_Should_
{
  public static async Task Show_The_Default_Scope_Text_When_The_Stored_Text_Is_Empty()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 4);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"AnswerScopeSettings\"");
    html.ShouldContain("data-scope-mode=\"InstructionsOnly\"");
    html.ShouldContain("data-scope-version=\"4\"");
    html.ShouldContain(AssistantScopeDefaults.Instructions);
    html.ShouldContain("Showing the built-in default.");
  }

  public static async Task Show_The_Stored_Scope_Text_And_Reset_Sends_Empty()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 4, scopeInstructions: "Only the counter.");
    scriptedWebServer.ScopeTextUpdatedResponse = new UpdateAssistantScopeInstructions.Response("", 12);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string before = await RenderAsync(spaTestScope);
    string after = await RenderAsync(spaTestScope, async aiPage => await InvokePageAsync(aiPage, "ResetScopeTextAsync"));

    before.ShouldContain("Only the counter.");
    before.ShouldContain("Showing this site's own text.");
    scriptedWebServer.SentScopeTextCommand.ShouldNotBeNull().ScopeInstructions.ShouldBe("");
    scriptedWebServer.SentScopeTextCommand.Version.ShouldBe(4);
    after.ShouldContain(AssistantScopeDefaults.Instructions);
    after.ShouldContain("data-scope-version=\"12\"");
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().ScopeInstructions.ShouldBe("");
  }

  public static async Task Save_The_Default_Text_As_Empty_And_Keep_A_Mode_Edit()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 4);
    scriptedWebServer.ScopeTextUpdatedResponse = new UpdateAssistantScopeInstructions.Response("", 13);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      UpdateAssistantScopeMode.Command modeCommand = (UpdateAssistantScopeMode.Command)Command(aiPage, "ScopeModeCommand");
      modeCommand.AssistantScopeMode = AssistantScopeMode.Off;
      await InvokePageAsync(aiPage, "SaveScopeTextAsync");
    });

    scriptedWebServer.SentScopeTextCommand.ShouldNotBeNull().ScopeInstructions.ShouldBe("");
    html.ShouldContain("data-scope-mode=\"Off\"");
    html.ShouldContain("data-scope-version=\"13\"");
  }

  public static async Task Copy_An_Agent_Scope_Mode_Update_Into_An_Unedited_Draft()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.ScopeModeUpdatedResponse = new UpdateAssistantScopeMode.Response(AssistantScopeMode.Off, 8);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async _ =>
    {
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantScopeModeActionSet.Action
        (
          new UpdateAssistantScopeMode.Command { AssistantScopeMode = AssistantScopeMode.Off, Version = 3 }
        )
      );
    });

    html.ShouldContain("data-scope-mode=\"Off\"");
    html.ShouldContain("data-scope-version=\"8\"");
    html.ShouldContain("data-assistant-version=\"8\"");
  }
}
