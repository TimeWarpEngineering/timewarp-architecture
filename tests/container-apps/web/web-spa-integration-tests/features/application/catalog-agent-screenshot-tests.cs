#region Purpose
// The capture_screenshot WebMCP tool runs ScreenshotState.CaptureScreenshot, and the
// picture travels to the model as image content, never as tool-result text.
#endregion

#region Design
// Same shape as the feedback receipt proof: an in-proc SPA (CaptureSpa, C-create) with the real
// catalog, store, WebMCP dispatcher and approval gate, signed in with every permission. The one
// stand-in is the browser: CaptureJsRuntime answers screenshot.js's capture and takeBytes, the way
// SurfaceJsRuntime stands in for page-surface.js. Everything between the tool call and the state
// (selection, approval, binding, the ActionSet handler, AgentCallOutcome, the dispatcher's JSON) is
// product code. The relay proof drives RelayChatClient and AskScreenshotChatClient over the
// recording API: a waiting Ask screenshot becomes the user turn's Images, and a tool result that
// carries a picture becomes a user turn after the tool turns. The limit test is the build check
// that keeps ScreenshotState.MaxBytes equal to FeedbackAttachmentRules.MaxBytes. The cap proof
// sends an Ask screenshot plus two tool pictures in one turn and checks the command stays within
// CompleteAgentChat.MaxImagesPerRequest and validates. CaptureSpa registers no API service:
// nothing in these proofs calls web-server. CaptureSpa and CaptureJsRuntime are internal so the
// Ask rejection tests (AskRejection_Should, no Aspire session) select the same real tools.
#endregion

namespace CatalogAgent_;

internal partial class CatalogAgent_Should
{
  private const string CaptureTool = "Screenshot.CaptureScreenshot";
  private const string CaptureWireTool = "Screenshot_CaptureScreenshot";

  private static readonly byte[] FakePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

  public static async Task WebMcp_Capture_Screenshot_Runs_The_Action_And_Returns_The_Image()
  {
    CaptureJsRuntime browserCaptureJsRuntime = new(new ScreenshotJsModule.BrowserCapture
    {
      Token = "shot-1",
      Width = 640,
      Height = 480,
      ByteLength = FakePng.Length,
      Masked = 2,
    });
    using CaptureSpa captureSpa = new(browserCaptureJsRuntime);
    using SpaTestScope spaTestScope = SpaTestScope.Create(captureSpa);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Settings");

    string before = PageAgentContext.Describe(spaTestScope.Store, "/Settings");
    using (JsonDocument jsonDocument = JsonDocument.Parse(before))
    {
      jsonDocument.RootElement.GetProperty("screenshot").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync
    (
      captureSpa.UserClaimsPrincipal,
      spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>(),
      spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries,
      "/Settings",
      CancellationToken.None
    );
    CatalogAgentTool catalogAgentTool = tools.Single(catalogAgentTool => catalogAgentTool.Name == CaptureTool);
    catalogAgentTool.RequiresApproval.ShouldBeTrue("an agent's capture must be visible to the person");
    catalogAgentTool.InputSchema.ShouldContain("selector");

    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    Task<string> invoke = webMcpDispatcher.InvokeTool(CaptureWireTool, "{}");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    browserCaptureJsRuntime.Selector.ShouldBeNull("nothing is drawn before the person approves");
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    string json = await invoke.WaitAsync(Timeout);

    browserCaptureJsRuntime.Selector.ShouldBe(PageAgentContext.SurfaceRootSelector);
    browserCaptureJsRuntime.MaxBytes.ShouldBe(ScreenshotState.MaxBytes);
    using (JsonDocument documentJsonDocument = JsonDocument.Parse(json))
    {
      JsonElement root = documentJsonDocument.RootElement;
      root.GetProperty("action").GetString().ShouldBe(CaptureTool);
      root.GetProperty("completed").GetBoolean().ShouldBeTrue();
      JsonElement result = root.GetProperty("result");
      result.GetProperty("width").GetInt32().ShouldBe(640);
      result.GetProperty("height").GetInt32().ShouldBe(480);
      result.GetProperty("contentType").GetString().ShouldBe("image/png");
      result.GetProperty("byteLength").GetInt32().ShouldBe(FakePng.Length);
      result.GetProperty("path").GetString().ShouldBe("/Settings");
      result.GetProperty("masked").GetInt32().ShouldBe(2);
      result.GetProperty("image").GetString().ShouldBe("data:image/png;base64," + Convert.ToBase64String(FakePng));
    }

    ScreenshotCapture screenshotCapture = spaTestScope.Store.GetState<ScreenshotState>().LatestScreenshotCapture.ShouldNotBeNull();
    screenshotCapture.Png.ShouldBe(FakePng);
    screenshotCapture.Path.ShouldBe("/Settings");
    screenshotCapture.Selector.ShouldBeNull();
    spaTestScope.Store.GetState<ScreenshotState>().LastError.ShouldBeNull();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Screenshot captured");

    string after = PageAgentContext.Describe(spaTestScope.Store, "/Settings");
    after.ShouldNotContain("base64", Case.Sensitive, "page_context carries metadata, never the picture");
    using (JsonDocument otherJsonDocument = JsonDocument.Parse(after))
    {
      JsonElement screenshot = otherJsonDocument.RootElement.GetProperty("screenshot");
      screenshot.GetProperty("width").GetInt32().ShouldBe(640);
      screenshot.GetProperty("masked").GetInt32().ShouldBe(2);
      screenshot.GetProperty("sentToAsk").GetBoolean().ShouldBeFalse();
    }

    using (JsonDocument innerJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/Feedback")))
    {
      innerJsonDocument.RootElement.GetProperty("screenshot").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    Console.WriteLine($"WEBMCP-PROOF invoke {CaptureTool} approved result={json[..Math.Min(json.Length, 240)]}");
  }

  public static async Task WebMcp_Capture_Screenshot_Refusal_Keeps_The_Last_Capture_Out()
  {
    CaptureJsRuntime browserCaptureJsRuntime = new(new ScreenshotJsModule.BrowserCapture { Error = "not-found" });
    using CaptureSpa captureSpa = new(browserCaptureJsRuntime);
    using SpaTestScope spaTestScope = SpaTestScope.Create(captureSpa);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Settings");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool(CaptureTool, """{"selector":"#missing"}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    string json = await invoke.WaitAsync(Timeout);

    browserCaptureJsRuntime.Selector.ShouldBe("#missing");
    json.ShouldNotContain("\"image\"");
    ScreenshotState screenshotState = spaTestScope.Store.GetState<ScreenshotState>();
    screenshotState.LatestScreenshotCapture.ShouldBeNull();
    screenshotState.LastError.ShouldBe("not-found");
    browserCaptureJsRuntime.Took.ShouldBeFalse();
    spaTestScope.Store.GetState<NotificationState>().Messages
      .ShouldContain(notificationMessage => notificationMessage.Title == "Screenshot not captured");
    using (JsonDocument jsonDocument = JsonDocument.Parse(json))
    {
      JsonElement result = jsonDocument.RootElement.GetProperty("result");
      result.GetProperty("error").GetString().ShouldBe("not-found", "the agent learns why nothing was captured");
      result.GetProperty("description").GetString().ShouldBe(ScreenshotState.Describe("not-found"));
    }
  }

  public static Task Screenshot_Limit_Matches_The_Feedback_Attachment_Rules()
  {
#if postgres
    ScreenshotState.MaxBytes.ShouldBe(FeedbackAttachmentRules.MaxBytes);
    FeedbackAttachmentRules.CanonicalContentType(ScreenshotState.ContentType).ShouldBe(ScreenshotState.ContentType);
#endif
    CompleteAgentChat.ImageMediaTypes.ShouldContain(ScreenshotState.ContentType);
    ((ScreenshotState.MaxBytes + 2) / 3 * 4).ShouldBeLessThanOrEqualTo(CompleteAgentChat.MaxImageDataLength);
    return Task.CompletedTask;
  }

  public static Task Screenshot_File_Name_Is_An_Iso_Basic_Utc_Stamp()
  {
    DateTimeOffset capturedAt = new(2026, 10, 28, 8, 34, 56, TimeSpan.FromHours(-4));
    ScreenshotCapture screenshotCapture = new(7, FakePng, 640, 480, "/Settings", selector: null, masked: 0, capturedAt);

    screenshotCapture.FileName.ShouldBe("screenshot-20261028T123456Z-7.png");
    return Task.CompletedTask;
  }

  public static async Task Relay_Sends_Ask_Screenshot_And_Tool_Picture_As_Images()
  {
    CapturingChatApi capturingChatApi = new();
    ScreenshotCapture screenshotCapture = new(7, FakePng, 640, 480, "/Settings", selector: null, masked: 0, DateTimeOffset.UtcNow);
    List<int> marked = [];
    using AskScreenshotChatClient askScreenshotChatClient = new
    (
      new RelayChatClient(capturingChatApi),
      () => marked.Count == 0 ? screenshotCapture : null,
      id =>
      {
        marked.Add(id);
        return Task.CompletedTask;
      }
    );

    ChatMessage userChatMessage = new(ChatRole.User, "What is wrong here?");
    await askScreenshotChatClient.GetResponseAsync([userChatMessage]);

    CompleteAgentChat.Command firstCommand = capturingChatApi.Command.ShouldNotBeNull();
    CompleteAgentChat.Turn userTurn = firstCommand.Messages.ShouldHaveSingleItem();
    userTurn.Text.ShouldBe("What is wrong here?");
    CompleteAgentChat.TurnImage turnImage = userTurn.Images.ShouldHaveSingleItem();
    turnImage.MediaType.ShouldBe("image/png");
    turnImage.Data.ShouldBe(Convert.ToBase64String(FakePng));
    marked.ShouldBe([7]);
    userChatMessage.Contents.OfType<DataContent>().ShouldBeEmpty("the thread keeps the person's own message");
    new CompleteAgentChat.Validator().Validate(firstCommand).IsValid.ShouldBeTrue();

    ChatMessage callChatMessage = new(ChatRole.Assistant, [new FunctionCallContent("call-capture", CaptureWireTool, new Dictionary<string, object?>())]);
    ChatMessage resultChatMessage = new
    (
      ChatRole.Tool,
      [new FunctionResultContent("call-capture", new PictureResult("""{"width":640}""", new DataContent(FakePng, "image/png")))]
    );
    await askScreenshotChatClient.GetResponseAsync([userChatMessage, callChatMessage, resultChatMessage]);

    CompleteAgentChat.Command secondCommand = capturingChatApi.Command.ShouldNotBeNull();
    secondCommand.Messages.Count.ShouldBe(4);
    CompleteAgentChat.Turn toolTurn = secondCommand.Messages[2];
    toolTurn.Role.ShouldBe("tool");
    toolTurn.Images.ShouldBeEmpty();
    toolTurn.ToolResult.ShouldNotBeNull().ShouldNotContain(Convert.ToBase64String(FakePng));
    CompleteAgentChat.Turn pictureTurn = secondCommand.Messages[3];
    pictureTurn.Role.ShouldBe("user");
    pictureTurn.Text.ShouldBe(RelayChatClient.ToolPictureText);
    pictureTurn.Images.ShouldHaveSingleItem().Data.ShouldBe(Convert.ToBase64String(FakePng));
    secondCommand.Messages[0].Images.ShouldBeEmpty("the Ask screenshot was sent once");
    new CompleteAgentChat.Validator().Validate(secondCommand).IsValid.ShouldBeTrue();

    ChatMessage answerChatMessage = new(ChatRole.Assistant, "It looks fine.");
    ChatMessage nextChatMessage = new(ChatRole.User, "Thanks");
    await askScreenshotChatClient.GetResponseAsync([userChatMessage, callChatMessage, resultChatMessage, answerChatMessage, nextChatMessage]);
    capturingChatApi.Command.ShouldNotBeNull().Messages.ShouldAllBe(turn => turn.Images.Count == 0);
  }

  public static async Task Relay_Keeps_The_Ask_Screenshot_And_The_Newest_Tool_Picture_Within_The_Cap()
  {
    CapturingChatApi capturingChatApi = new();
    byte[] older = [.. FakePng, 0xA1];
    byte[] newer = [.. FakePng, 0xB2];
    ScreenshotCapture screenshotCapture = new(9, FakePng, 640, 480, "/Settings", selector: null, masked: 0, DateTimeOffset.UtcNow);
    using RelayChatClient relayChatClient = new(capturingChatApi);

    ChatMessage userChatMessage = AskScreenshotChatClient.WithScreenshot([new ChatMessage(ChatRole.User, "What is wrong here?")], screenshotCapture)
      .ShouldNotBeNull()
      .ShouldHaveSingleItem();
    ChatMessage firstCallChatMessage = new(ChatRole.Assistant, [new FunctionCallContent("call-1", CaptureWireTool, new Dictionary<string, object?>())]);
    ChatMessage firstResultChatMessage = new
    (
      ChatRole.Tool,
      [new FunctionResultContent("call-1", new PictureResult("""{"width":640}""", new DataContent(older, "image/png")))]
    );
    ChatMessage secondCallChatMessage = new
    (
      ChatRole.Assistant,
      [new FunctionCallContent("call-2", CaptureWireTool, new Dictionary<string, object?> { ["selector"] = "#main" })]
    );
    ChatMessage secondResultChatMessage = new
    (
      ChatRole.Tool,
      [new FunctionResultContent("call-2", new PictureResult("""{"width":320}""", new DataContent(newer, "image/png")))]
    );
    await relayChatClient.GetResponseAsync([userChatMessage, firstCallChatMessage, firstResultChatMessage, secondCallChatMessage, secondResultChatMessage]);

    CompleteAgentChat.Command command = capturingChatApi.Command.ShouldNotBeNull();
    command.Messages.Sum(turn => turn.Images.Count).ShouldBeLessThanOrEqualTo(CompleteAgentChat.MaxImagesPerRequest);
    new CompleteAgentChat.Validator().Validate(command).IsValid.ShouldBeTrue();
    command.Messages[0].Images.ShouldHaveSingleItem("the person's own screenshot counts first")
      .Data.ShouldBe(Convert.ToBase64String(FakePng));
    List<CompleteAgentChat.TurnImage> toolPictures = [.. command.Messages.Skip(1).SelectMany(turn => turn.Images)];
    toolPictures.ShouldHaveSingleItem("only the newest tool picture fits").Data.ShouldBe(Convert.ToBase64String(newer));
    command.Messages.ShouldContain
    (
      turn => turn.Role == "user" && turn.Images.Count == 0 && turn.Text == RelayChatClient.OmittedPictureText
    );
  }

  private sealed record PictureResult(string Summary, [property: JsonIgnore] DataContent? ImageDataContent) : IToolResultImage;

  internal sealed class CaptureJsRuntime(ScreenshotJsModule.BrowserCapture browserCapture) : IJSRuntime, IJSObjectReference
  {
    private readonly CaptureExports CaptureExports = new(browserCapture);

    public string? Selector => CaptureExports.Selector;

    public int MaxBytes => CaptureExports.MaxBytes;

    public bool Took => CaptureExports.Took;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      object answer = identifier == "import" ? this : CaptureExports.Answer(identifier, args);
      return ValueTask.FromResult((TValue)answer);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      object answer = identifier == "import" ? this : CaptureExports.Answer(identifier, args);
      return ValueTask.FromResult((TValue)answer);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }

  private sealed class CaptureExports(ScreenshotJsModule.BrowserCapture browserCapture)
  {
    public string? Selector { get; private set; }

    public int MaxBytes { get; private set; }

    public bool Took { get; private set; }

    public object Answer(string export, object?[]? args)
    {
      switch (export)
      {
        case ScreenshotJsModule.CaptureExport:
          Selector = args?[0] as string;
          MaxBytes = args?[1] is int max ? max : 0;
          return browserCapture;
        case ScreenshotJsModule.TakeBytesExport:
          Took = true;
          return new PngStream(FakePng);
        default:
          throw new InvalidOperationException($"Unexpected identifier '{export}'.");
      }
    }
  }

  private sealed class PngStream(byte[] bytes) : IJSStreamReference
  {
    public long Length => bytes.Length;

    public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512_000, CancellationToken cancellationToken = default)
    {
      Length.ShouldBeLessThanOrEqualTo(maxAllowedSize);
      return ValueTask.FromResult<Stream>(new MemoryStream(bytes));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }

  internal sealed class CaptureSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public ClaimsPrincipal UserClaimsPrincipal { get; } = new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        .. PermissionIds.All.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
      ],
      authenticationType: "test"));

    public CaptureSpa(CaptureJsRuntime browserCaptureJsRuntime)
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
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
      serviceCollection.AddAuthorizationCore(TimeWarp.Architecture.PolicyRegistration.AddPolicies);
      ClaimsPrincipal userClaimsPrincipal = UserClaimsPrincipal;
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(userClaimsPrincipal));
      serviceCollection.AddSingleton<IJSRuntime>(browserCaptureJsRuntime);
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<PageAgentRoute>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddScoped<WebMcpApprovalGate>();
      serviceCollection.AddScoped<WebMcpDispatcher>();

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }
}
