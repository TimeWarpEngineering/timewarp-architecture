#region Purpose
// Instruction cap, profile and site-settings page context, JSON argument rendering, relay client, and observed route.
#endregion

namespace CatalogAgent_;

#if postgres
#endif
#if postgres
#endif

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
  public static Task Instructions_Stay_Under_The_Contract_Cap()
  {
    string text = AgentAskInstructions.For("Akili", new string('x', 20_000));
    text.Length.ShouldBeLessThanOrEqualTo(AgentAskInstructions.MaxLength);
    text.Length.ShouldBeLessThan(CompleteAgentChat.MaxInstructionsLength);
    text.ShouldStartWith("You are Akili, the assistant built into this app.");
    text.ShouldContain("You can answer about, and move to, any page in the site map");
    AgentAskInstructions.Preface.ShouldNotContain("Drive this page only");
    AgentAskInstructions.Preface.ShouldNotContain("this page only");

    string siteMap = new('m', AgentAskInstructions.SiteMapCap);
    int cap = AgentAskInstructions.ContextCapFor("Akili", siteMap);
    cap.ShouldBeGreaterThanOrEqualTo(AgentAskInstructions.MinContextCap);
    string mapped = AgentAskInstructions.For("Akili", siteMap, new string('p', cap));
    mapped.Length.ShouldBeLessThanOrEqualTo(AgentAskInstructions.MaxLength);
    mapped.ShouldContain(AgentAskInstructions.SiteMapHeading);
    mapped.ShouldEndWith(new string('p', 10));
    return Task.CompletedTask;
  }

  public static Task Page_Context_Carries_Profile_And_Site_Settings_Records()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);

    using JsonDocument profileJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/Profile"));
    JsonElement profileRecord = profileJsonDocument.RootElement.GetProperty("profile");
    foreach (string field in new[] { "displayName", "email", "language", "region", "theme", "notifications" })
    {
      profileRecord.TryGetProperty(field, out _).ShouldBeTrue(field);
    }

    GetSiteSettings.Response? storedResponse = spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse;
    using JsonDocument settingsJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/Admin/Authentication"));
    AssertSiteSettingsFacts(settingsJsonDocument.RootElement.GetProperty("siteSettings"), storedResponse);

    using JsonDocument aiJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/Admin/AI"));
    AssertSiteSettingsFacts(aiJsonDocument.RootElement.GetProperty("siteSettings"), storedResponse);
    return Task.CompletedTask;
  }

  private static void AssertSiteSettingsFacts(JsonElement record, GetSiteSettings.Response? storedResponse)
  {
    record.TryGetProperty("entraSignInEnabled", out _).ShouldBeTrue();
    record.TryGetProperty("entraAcceptedTenants", out _).ShouldBeTrue();
    if (storedResponse is null)
    {
      record.GetProperty("version").ValueKind.ShouldBe(JsonValueKind.Null);
      record.GetProperty("passkeyPromptMode").ValueKind.ShouldBe(JsonValueKind.Null);
      record.GetProperty("entraTenantAcceptanceMode").ValueKind.ShouldBe(JsonValueKind.Null);
      record.GetProperty("assistantName").ValueKind.ShouldBe(JsonValueKind.Null);
      record.GetProperty("xaiByokMode").ValueKind.ShouldBe(JsonValueKind.Null);
      return;
    }

    record.GetProperty("version").GetInt64().ShouldBe(storedResponse.Version);
    record.GetProperty("passkeyPromptMode").GetString().ShouldBe(storedResponse.PasskeyPromptMode.ToString());
    record.GetProperty("entraTenantAcceptanceMode").GetString().ShouldBe(storedResponse.EntraTenantAcceptanceMode.ToString());
    record.GetProperty("assistantName").GetString().ShouldBe(storedResponse.AssistantName);
    record.GetProperty("xaiByokMode").GetString().ShouldBe(storedResponse.XaiByokMode.ToString());
    record.GetProperty("allowNewPasskeyAccounts").GetBoolean().ShouldBe(storedResponse.AllowNewPasskeyAccounts);
  }

  public static Task Arguments_Render_As_Json_And_Empty_Payloads_Are_Omitted()
  {
    AgentArgumentText.Format(null).ShouldBeNull();
    AgentArgumentText.Format(new Dictionary<string, object?>()).ShouldBeNull();

    Dictionary<string, object?>? deserialized =
      JsonSerializer.Deserialize<Dictionary<string, object?>>("""{"path":"/Feedback"}""");
    string formatted = AgentArgumentText.Format(deserialized).ShouldNotBeNull();
    formatted.ShouldNotContain("System.Collections.Generic");
    using JsonDocument jsonDocument = JsonDocument.Parse(formatted);
    jsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/Feedback");

    string razor = File.ReadAllText(RepoFile(
      "source",
      "container-apps",
      "web",
      "projects",
      "web-spa",
      "features",
      "application",
      "modals",
      "agent-ask",
      "AgentAsk.razor"));
    razor.ShouldNotContain("@call.Arguments");
    razor.ShouldNotContain("@approval.Arguments");
    razor.ShouldContain("AgentArgumentText.Format(call.Arguments)");
    razor.ShouldContain("AgentArgumentText.Format(approval.Arguments)");
    return Task.CompletedTask;
  }

  public static async Task Relay_Sends_Tool_Arguments_And_Page_Context_As_Json()
  {
    CapturingChatApi capturingChatApi = new();
    RelayChatClient relayChatClient = new(capturingChatApi);
    Dictionary<string, object?> arguments = JsonSerializer.Deserialize<Dictionary<string, object?>>
    (
      """{"title":"Export failed"}"""
    ).ShouldNotBeNull();
    ChatMessage userChatMessage = new(ChatRole.User, "Explain this page");
    ChatMessage callChatMessage = new
    (
      ChatRole.Assistant,
      [new FunctionCallContent("call-page", "page_context", arguments)]
    );
    ChatMessage pageResultChatMessage = new
    (
      ChatRole.Tool,
      [new FunctionResultContent("call-page", """{"path":"/Feedback","page":"Feedback"}""")]
    );
    ChatMessage dictionaryResultChatMessage = new
    (
      ChatRole.Tool,
      [
        new FunctionResultContent
        (
          "call-dict",
          new Dictionary<string, object?> { ["path"] = "/Feedback" }
        ),
      ]
    );

    await relayChatClient.GetResponseAsync([userChatMessage, callChatMessage, pageResultChatMessage, dictionaryResultChatMessage]);

    CompleteAgentChat.Command command = capturingChatApi.Command.ShouldNotBeNull();
    string payload = JsonSerializer.Serialize(command);
    payload.ShouldNotContain("System.Collections.Generic");

    CompleteAgentChat.Turn callTurn = command.Messages.Single(turn => turn.ToolCalls.Count > 0);
    string argumentsJson = callTurn.ToolCalls.Single().ArgumentsJson;
    argumentsJson.ShouldNotContain("System.Collections.Generic");
    using (JsonDocument parsedArgumentsJsonDocument = JsonDocument.Parse(argumentsJson))
    {
      parsedArgumentsJsonDocument.RootElement.GetProperty("title").GetString().ShouldBe("Export failed");
    }

    CompleteAgentChat.Turn pageTurn = command.Messages.Single(turn => turn.ToolCallId == "call-page");
    pageTurn.ToolResult.ShouldBe("""{"path":"/Feedback","page":"Feedback"}""");
    using JsonDocument parsedPageJsonDocument = JsonDocument.Parse(pageTurn.ToolResult.ShouldNotBeNull());
    parsedPageJsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/Feedback");

    CompleteAgentChat.Turn dictionaryTurn = command.Messages.Single(turn => turn.ToolCallId == "call-dict");
    string dictionaryJson = dictionaryTurn.ToolResult.ShouldNotBeNull();
    dictionaryJson.ShouldNotContain("System.Collections.Generic");
    using JsonDocument parsedDictionaryJsonDocument = JsonDocument.Parse(dictionaryJson);
    parsedDictionaryJsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/Feedback");
  }

  public static async Task Route_Follows_The_Observed_Manager_And_Keeps_The_Path_For_A_Stuck_One()
  {
    TestNavigationManager shellTestNavigationManager = new();
    TestNavigationManager stuckTestNavigationManager = new();
    PageAgentRoute pageAgentRoute = new();
    pageAgentRoute.PathOr(shellTestNavigationManager).ShouldBe("/");

    shellTestNavigationManager.NavigateTo("/Feedback");
    pageAgentRoute.Observe(shellTestNavigationManager, jsRuntime: null);
    pageAgentRoute.PathOr(shellTestNavigationManager).ShouldBe("/Feedback");
    pageAgentRoute.PathOr(stuckTestNavigationManager).ShouldBe("/Feedback");

    shellTestNavigationManager.NavigateTo("/Settings");
    pageAgentRoute.PathOr(shellTestNavigationManager).ShouldBe("/Settings");
    pageAgentRoute.PathOr(stuckTestNavigationManager).ShouldBe("/Settings");
    await Task.CompletedTask;
  }
#if postgres

  public static async Task Page_Context_On_Feedback_Uses_The_Ask_Scope_Not_A_Stuck_Manager()
  {
    const string secretBody = "secret body that must not reach the model";
    using FeedbackSpa feedbackSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(feedbackSpa);
    NavigationManager shellNavigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    shellNavigationManager.NavigateTo("/Feedback");
    StuckNavigationProvider stuckNavigationProvider = new(spaTestScope.ServiceProvider);

    string stuckAtRoot = await InvokePageContextAsync(stuckNavigationProvider);
    stuckAtRoot.ShouldNotContain("System.Collections.Generic");
    using (JsonDocument rootJsonDocument = JsonDocument.Parse(stuckAtRoot))
    {
      rootJsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/");
    }

    spaTestScope.ServiceProvider.GetRequiredService<PageAgentRoute>().Observe
    (
      shellNavigationManager,
      spaTestScope.ServiceProvider.GetRequiredService<Microsoft.JSInterop.IJSRuntime>()
    );
    await spaTestScope.Send(new FeedbackState.ListMyFeedbackActionSet.Action());
    await spaTestScope.Send(new FeedbackState.NoteComposerActionSet.Action(true, "Complaint", false, true));

    string feedback = await InvokePageContextAsync(stuckNavigationProvider);
    feedback.ShouldNotContain("System.Collections.Generic");
    feedback.ShouldNotContain(secretBody);
    using (JsonDocument jsonDocument = JsonDocument.Parse(feedback))
    {
      JsonElement element = jsonDocument.RootElement;
      element.GetProperty("path").GetString().ShouldBe("/Feedback");
      element.GetProperty("page").GetString().ShouldBe("Feedback");
      element.GetProperty("filingsLoaded").GetBoolean().ShouldBeTrue();
      element.GetProperty("filingCount").GetInt32().ShouldBe(21);
      element.GetProperty("filings").GetArrayLength().ShouldBe(20);
      element.GetProperty("filings")[0].GetProperty("title").GetString().ShouldBe("Filing 0");
      element.GetProperty("filings")[0].TryGetProperty("body", out _).ShouldBeFalse();
      element.GetProperty("emailCopyAvailable").GetBoolean().ShouldBeTrue();
      element.GetProperty("draftAttachmentCount").GetInt32().ShouldBe(0);
      JsonElement draft = element.GetProperty("draft");
      draft.GetProperty("kind").GetString().ShouldBe("Complaint");
      draft.GetProperty("hasTitle").GetBoolean().ShouldBeFalse();
      draft.GetProperty("hasBody").GetBoolean().ShouldBeTrue();
      draft.TryGetProperty("body", out _).ShouldBeFalse();
    }

    Guid openId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    string permalink = $"/Feedback/{openId:D}";
    shellNavigationManager.NavigateTo(permalink);
    spaTestScope.ServiceProvider.GetRequiredService<PageAgentRoute>().Observe
    (
      shellNavigationManager,
      spaTestScope.ServiceProvider.GetRequiredService<Microsoft.JSInterop.IJSRuntime>()
    );
    await spaTestScope.Send(new FeedbackState.OpenFeedbackActionSet.Action(openId));

    string item = await InvokePageContextAsync(stuckNavigationProvider);
    item.ShouldNotContain("System.Collections.Generic");
    item.ShouldNotContain(secretBody);
    using JsonDocument itemJsonDocument = JsonDocument.Parse(item);
    itemJsonDocument.RootElement.GetProperty("path").GetString().ShouldBe(permalink);
    itemJsonDocument.RootElement.GetProperty("openFeedbackId").GetString().ShouldBe(openId.ToString("D"));
    itemJsonDocument.RootElement.GetProperty("openItem").GetProperty("title").GetString().ShouldBe("Filing 0");
    itemJsonDocument.RootElement.GetProperty("openItem").TryGetProperty("body", out _).ShouldBeFalse();
  }
#endif
}
