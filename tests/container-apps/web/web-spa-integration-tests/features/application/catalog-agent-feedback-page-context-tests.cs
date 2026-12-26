#region Purpose
// Feedback tool scoping and submit receipt, plus page_context tests and the stand-in surface JS runtime.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
#if postgres
  public static async Task Feedback_Tools_Are_Page_Scoped_And_Read_Only_Except_Submit()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);

    IReadOnlyList<WebMcpToolDescriptor> feedback = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Feedback", CancellationToken.None
    );
    Names(feedback).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Feedback"));
    feedback.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Feedback_SubmitFeedback");
    feedback.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Feedback_ListMyFeedback");
    feedback.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Feedback_OpenFeedback");

    FeedbackItemId feedbackItemId = FeedbackItemId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
    IReadOnlyList<WebMcpToolDescriptor> detail = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, $"/Feedback/{feedbackItemId.Value:D}", CancellationToken.None
    );
    Names(detail).ShouldBe(Names(feedback));

    Names
    (
      await WebMcpPublisher.DescribeAsync
      (
        everyoneClaimsPrincipal, authorizationService, actionCatalog, "/FeedbackExtra", CancellationToken.None
      )
    ).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/FeedbackExtra"));

    ActionCatalogEntry submitActionCatalogEntry = actionCatalog.Find("Feedback.SubmitFeedback").ShouldNotBeNull();
    ActionCatalogEntry listActionCatalogEntry = actionCatalog.Find("Feedback.ListMyFeedback").ShouldNotBeNull();
    ActionCatalogEntry openActionCatalogEntry = actionCatalog.Find("Feedback.OpenFeedback").ShouldNotBeNull();
    CatalogAgentApproval.RequiresApproval(submitActionCatalogEntry).ShouldBeTrue();
    CatalogAgentApproval.RequiresApproval(listActionCatalogEntry).ShouldBeFalse();
    CatalogAgentApproval.RequiresApproval(openActionCatalogEntry).ShouldBeFalse();
    submitActionCatalogEntry.Permissions.ShouldBe([PermissionIds.FeedbackFileSelf]);
    submitActionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Both);

    string schema = CatalogAgentSchema.For(submitActionCatalogEntry);
    schema.ShouldContain("BugReport");
    schema.ShouldContain("FeatureRequest");
    schema.ShouldContain("Complaint");
    schema.ShouldContain("Other");
    schema.ShouldContain("emailCopy");

    object?[] bound = CatalogAgentArguments.Bind
    (
      submitActionCatalogEntry,
      new Dictionary<string, object?>
      {
        ["feedbackKind"] = "Complaint",
        ["title"] = "The export failed",
        ["body"] = "Nothing came back.",
        ["emailCopy"] = false,
      }
    );
    bound[0].ShouldBe(FeedbackKind.Complaint);
    bound[1].ShouldBe("The export failed");
    bound[2].ShouldBe("Nothing came back.");
    bound[3].ShouldBe(false);

    Console.WriteLine($"WEBMCP-PROOF path=/Feedback tools={string.Join(",", Names(feedback))}");
  }

  public static async Task WebMcp_Approved_Submit_Feedback_Returns_The_Real_Receipt()
  {
    using FeedbackSpa feedbackSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(feedbackSpa);
    _ = spaTestScope.ServiceProvider.GetRequiredService<NavigationHistory>();
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Counter");
    navigationManager.NavigateTo("/Feedback");
    navigationManager.NavigateTo("/Weather?city=x");
    navigationManager.NavigateTo("/Feedback");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool
    (
      "Feedback_SubmitFeedback",
      """{"feedbackKind":"Complaint","title":"The export failed","body":"Nothing came back.","emailCopy":false}"""
    );
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    feedbackSpa.ScriptedFeedbackApiService.Requests.ShouldBeEmpty();
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    string receipt = await invoke.WaitAsync(Timeout);

    SubmitFeedback.Command sentCommand = feedbackSpa.ScriptedFeedbackApiService.Requests.ShouldHaveSingleItem();
    sentCommand.FeedbackKind.ShouldBe(FeedbackKind.Complaint);
    sentCommand.Title.ShouldBe("The export failed");
    sentCommand.PagePath.ShouldBe("/Weather");
    using JsonDocument jsonDocument = JsonDocument.Parse(receipt);
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("action").GetString().ShouldBe("Feedback.SubmitFeedback");
    root.GetProperty("completed").GetBoolean().ShouldBeTrue();
    JsonElement result = root.GetProperty("result");
    FeedbackItemId filedFeedbackItemId = FeedbackItemId.From(result.GetProperty("feedbackItemId").GetGuid());
    filedFeedbackItemId.ShouldBe(feedbackSpa.ScriptedFeedbackApiService.LastFeedbackItemId.ShouldNotBeNull());
    result.GetProperty("permalink").GetString().ShouldBe($"/Feedback/{filedFeedbackItemId.Value:D}");
    result.GetProperty("emailCopySent").GetBoolean().ShouldBeFalse();

    FeedbackState feedbackState = spaTestScope.Store.GetState<FeedbackState>();
    feedbackState.LastReceiptResponse.ShouldNotBeNull().FeedbackItemId.ShouldBe(filedFeedbackItemId);
    feedbackState.Items.ShouldNotBeEmpty();
    feedbackState.Items[0].FeedbackItemId.ShouldBe(filedFeedbackItemId);
    feedbackState.Items[0].Permalink.ShouldBe($"/Feedback/{filedFeedbackItemId.Value:D}");
    Console.WriteLine($"WEBMCP-PROOF invoke Feedback.SubmitFeedback approved receipt={receipt}");
  }

#endif
  public static async Task Home_Page_Context_Carries_Title_Purpose_Tools_And_Headings()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    string bare = PageAgentContext.Describe(spaTestScope.Store, "/");
    using (JsonDocument jsonDocument = JsonDocument.Parse(bare))
    {
      jsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/");
      jsonDocument.RootElement.GetProperty("title").GetString().ShouldBe("Home");
      jsonDocument.RootElement.GetProperty("purpose").GetString()
        .ShouldBe("Public welcome page for TimeWarp.Architecture, with a sign-in entry.");
      jsonDocument.RootElement.GetProperty("tools").GetArrayLength().ShouldBeGreaterThan(1);
      jsonDocument.RootElement.GetProperty("screenshot").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    bare.ShouldContain("\"title\"");
    bare.Length.ShouldBeGreaterThan("{\"path\":\"/\"}".Length);

    await spaTestScope.Send
    (
      new AgentSurfaceState.RememberPageSurfaceActionSet.Action
      (
        "/",
        """
        {"headings":["Welcome to TimeWarp.Architecture","Built with","Signed in"],"summary":"Welcome to TimeWarp.Architecture. Built with. Signed in.","forms":[],"buttons":[],"items":[]}
        """
      )
    );
    string described = PageAgentContext.Describe(spaTestScope.Store, "/");
    described.ShouldContain("Welcome to TimeWarp.Architecture");
    described.ShouldContain("Built with");
    described.ShouldContain("Signed in");
    Console.WriteLine("PAGE-CONTEXT / " + described);
#if postgres

    string feedback = PageAgentContext.Describe(spaTestScope.Store, "/Feedback");
    feedback.ShouldContain("File feedback and review the filings you submitted.");
    feedback.ShouldContain("\"title\":\"Feedback\"");
    feedback.ShouldNotContain("Welcome to TimeWarp.Architecture");
    feedback.ShouldNotContain("Built with");
    Console.WriteLine("PAGE-CONTEXT /Feedback " + feedback);
#endif
  }

  public static async Task Page_Context_Stays_Valid_Json_Under_Its_Cap()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    string longText = new('h', 500);
    System.Text.Json.Nodes.JsonObject surfaceJsonObject = new()
    {
      ["headings"] = new System.Text.Json.Nodes.JsonArray([.. Enumerable.Range(0, 60).Select(_ => (System.Text.Json.Nodes.JsonNode?)longText)]),
      ["summary"] = new string('s', 5_000),
      ["buttons"] = new System.Text.Json.Nodes.JsonArray([.. Enumerable.Range(0, 60).Select(_ => (System.Text.Json.Nodes.JsonNode?)longText)]),
      ["forms"] = new System.Text.Json.Nodes.JsonArray
      (
        [
          .. Enumerable.Range(0, 20).Select
          (
            _ => (System.Text.Json.Nodes.JsonNode?)new System.Text.Json.Nodes.JsonObject
            {
              ["name"] = longText,
              ["fields"] = new System.Text.Json.Nodes.JsonArray([.. Enumerable.Range(0, 40).Select(_ => (System.Text.Json.Nodes.JsonNode?)longText)]),
            }
          ),
        ]
      ),
      ["items"] = new System.Text.Json.Nodes.JsonArray
      (
        [
          .. Enumerable.Range(0, 80).Select
          (
            _ => (System.Text.Json.Nodes.JsonNode?)new System.Text.Json.Nodes.JsonObject { ["id"] = longText, ["text"] = longText }
          ),
        ]
      ),
    };
    await spaTestScope.Send(new AgentSurfaceState.RememberPageSurfaceActionSet.Action("/Counter", surfaceJsonObject.ToJsonString()));

    string described = PageAgentContext.Describe(spaTestScope.Store, "/Counter");
    described.Length.ShouldBeLessThanOrEqualTo(PageAgentContext.DocumentCap);
    using (JsonDocument jsonDocument = JsonDocument.Parse(described))
    {
      jsonDocument.RootElement.GetProperty("title").GetString().ShouldBe("Counter");
      foreach (JsonElement heading in jsonDocument.RootElement.GetProperty("headings").EnumerateArray())
      {
        heading.GetString().ShouldNotBeNull().Length.ShouldBeLessThanOrEqualTo(200);
      }
    }

    string forAsk = PageAgentContext.Describe
    (
      spaTestScope.Store, "/Counter", toolNames: null, liveSurfaceJson: null, AgentAskInstructions.ContextCap
    );
    forAsk.Length.ShouldBeLessThanOrEqualTo(AgentAskInstructions.ContextCap);
    using (JsonDocument documentJsonDocument = JsonDocument.Parse(forAsk))
    {
      documentJsonDocument.RootElement.GetProperty("path").GetString().ShouldBe("/Counter");
    }
  }

  public static async Task WebMcp_Page_Context_Walks_The_Page_When_Called()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await spaTestScope.Send
    (
      new AgentSurfaceState.RememberPageSurfaceActionSet.Action
      (
        "/", """{"headings":["Welcome to TimeWarp.Architecture"],"summary":"Welcome.","forms":[],"buttons":[],"items":[]}"""
      )
    );
    serviceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");

    SurfaceJsRuntime browserSurfaceJsRuntime = new
    (
      """{"headings":["Counter live heading"],"summary":"Counter live text.","forms":[],"buttons":["Increment"],"items":[]}"""
    );
    WebMcpDispatcher webMcpDispatcher = new
    (
      spaTestScope.Store,
      serviceProvider.GetRequiredService<IActionCatalog>(),
      serviceProvider.GetRequiredService<IAuthorizationService>(),
      serviceProvider.GetRequiredService<AuthenticationStateProvider>(),
      serviceProvider.GetRequiredService<NavigationManager>(),
      serviceProvider.GetRequiredService<PageAgentRoute>(),
      serviceProvider.GetRequiredService<WebMcpApprovalGate>(),
      serviceProvider.GetRequiredService<AgentCallOutcome>(),
      browserSurfaceJsRuntime
    );

    string described = await webMcpDispatcher.InvokeTool(PageAgentContext.ToolName, "{}").WaitAsync(Timeout);
    described.ShouldContain("\"path\":\"/Counter\"");
    described.ShouldContain("Counter live heading");
    described.ShouldContain("Increment");
    described.ShouldNotContain("Welcome to TimeWarp.Architecture");
    browserSurfaceJsRuntime.Selector.ShouldBe(PageAgentContext.SurfaceRootSelector);
    Console.WriteLine("PAGE-CONTEXT live /Counter " + described);
  }

  private sealed class SurfaceJsRuntime : Microsoft.JSInterop.IJSRuntime, Microsoft.JSInterop.IJSObjectReference
  {
    private readonly string Json;

    public SurfaceJsRuntime(string json)
    {
      Json = json;
    }

    public string? Selector { get; private set; }

#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      if (identifier == "import")
      {
        return ValueTask.FromResult((TValue)(object)this);
      }

      if (identifier == "summarizeJson")
      {
        Selector = args is { Length: > 0 } ? args[0] as string : null;
        return ValueTask.FromResult((TValue)(object)Json);
      }

      throw new InvalidOperationException($"Unexpected identifier '{identifier}'.");
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }
}
