#region Purpose
// Rejecting an Ask approval ends that turn with an answer, and later turns and Retry keep working.
#endregion

#region Design
// The product Ask path with no host: UIAgent and AgentContext over CatalogAgentSession
// .CreateInvokingClient over RelayChatClient, writing to an AskConversationThread, as AgentAsk
// builds it. The tools are the real catalog selection on an in-proc SPA (CatalogAgent_Should
// .CaptureSpa), so Screenshot.CaptureScreenshot is the product's approval-required tool. The
// model calls it by its wire alias Screenshot_CaptureScreenshot (task 614): every turn's tool
// definitions and replayed calls carry the alias, and the panel's label resolves the dotted name.
// The person's Reject is FunctionApprovalBlock.Reject("Declined."), called when the block appears.
// The web-server stand-in runs CompleteAgentChat.Validator on every command and answers a failure
// with the 400 problem the real endpoint returns, so a malformed relay request puts the context in
// Error the way the panel saw it. Its scripted model asks for a capture on "Filter bar" and
// otherwise answers in text. FailNext fails one request so Retry can be proved.
// The relay cases call RelayChatClient directly. They pin the message kinds that map to an empty
// turn (CompleteAgentChat.IsEmpty) and that a picture taken before a rejected call in the same turn
// is still sent.
#endregion

namespace AskRejection_;

[TestTag("Unit")]
internal class AskRejection_Should
{
  private const string CaptureTool = "Screenshot_CaptureScreenshot";
  private const string CaptureAction = "Screenshot.CaptureScreenshot";
  private const string CaptureCallId = "call-capture";
  private static readonly byte[] FakePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskRejection_Should>();

  public static async Task Rejected_Capture_Answers_And_Later_Turns_And_Retry_Do_Not_Error()
  {
    CatalogAgent_Should.CaptureJsRuntime browserCaptureJsRuntime = new(new ScreenshotJsModule.BrowserCapture { Token = "shot-1" });
    using CatalogAgent_Should.CaptureSpa captureSpa = new(browserCaptureJsRuntime);
    using SpaTestScope spaTestScope = SpaTestScope.Create(captureSpa);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Settings");
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(await SelectAsync(captureSpa.UserClaimsPrincipal, spaTestScope));
    catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == CaptureTool).ShouldBeOfType<ApprovalRequiredAIFunction>();
    ChatOptions chatOptions = new() { Tools = [.. catalogAgentFunctions.Tools] };
    CatalogToolName.Resolver nameResolver = CatalogToolName.Resolver.For(spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries);
    ScriptedModelApi scriptedModelApi = new();
    AskConversationThread askConversationThread = new AskConversationThreads().For(0);
    string requestId;

    using (FunctionInvokingChatClient functionInvokingChatClient = CatalogAgentSession.CreateInvokingClient(new RelayChatClient(scriptedModelApi), spaTestScope.ServiceProvider))
    using (UIAgent uiAgent = new(functionInvokingChatClient, uiAgentOptions => Configure(uiAgentOptions, chatOptions, askConversationThread)))
    using (AgentContext agentContext = new(uiAgent))
    {
      List<FunctionApprovalBlock> approvals = [];
      using IDisposable registrationDisposable = agentContext.RegisterOnBlockAdded
      (
        (_, contentBlock) =>
        {
          if (contentBlock is FunctionApprovalBlock functionApprovalBlock)
          {
            approvals.Add(functionApprovalBlock);
            functionApprovalBlock.Reject("Declined.");
          }
        }
      );

      await agentContext.SendMessageAsync("show me the Filter bar").WaitAsync(Timeout);
      ShouldBeIdle(agentContext, scriptedModelApi);
      FunctionApprovalBlock rejectedFunctionApprovalBlock = approvals.ShouldHaveSingleItem();
      requestId = rejectedFunctionApprovalBlock.ApprovalRequest.RequestId;
      rejectedFunctionApprovalBlock.ToolName.ShouldBe(CaptureTool);
      nameResolver.Display(rejectedFunctionApprovalBlock.ToolName).ShouldBe(CaptureAction);
      browserCaptureJsRuntime.Selector.ShouldBeNull("a rejected capture never reaches the browser");
      CompleteAgentChat.Turn declineTurn = scriptedModelApi.Commands[^1].Messages.Single(turn => turn.ToolCallId == CaptureCallId);
      declineTurn.ToolResult.ShouldNotBeNull().ShouldContain("rejected");
      declineTurn.ToolResult.ShouldContain("Declined.");
      scriptedModelApi.Replies[^1].ShouldBe(ScriptedModelApi.DeclinedReply);
      askConversationThread.ApprovalAnswer(requestId).ShouldBe(false, "the thread records the rejection");

      await agentContext.SendMessageAsync("why didn't you find the route?").WaitAsync(Timeout);
      ShouldBeIdle(agentContext, scriptedModelApi);
      scriptedModelApi.Replies[^1].ShouldBe("Answered: why didn't you find the route?");

      scriptedModelApi.FailNext = true;
      await agentContext.SendMessageAsync("and the Filter bar route?").WaitAsync(Timeout);
      agentContext.Status.ShouldBe(ConversationStatus.Error);
      await agentContext.RetryAsync().WaitAsync(Timeout);
      ShouldBeIdle(agentContext, scriptedModelApi);
      scriptedModelApi.Replies[^1].ShouldBe("Answered: and the Filter bar route?");
    }

    using FunctionInvokingChatClient rebuiltFunctionInvokingChatClient = CatalogAgentSession.CreateInvokingClient(new RelayChatClient(scriptedModelApi), spaTestScope.ServiceProvider);
    using UIAgent rebuiltUIAgent = new(rebuiltFunctionInvokingChatClient, uiAgentOptions => Configure(uiAgentOptions, chatOptions, askConversationThread));
    using AgentContext restoredAgentContext = new(rebuiltUIAgent);
    await restoredAgentContext.RestoreAsync().WaitAsync(Timeout);
    askConversationThread.ApprovalAnswer(requestId).ShouldBe(false, "the restored card shows Rejected");
    await restoredAgentContext.SendMessageAsync("one more question").WaitAsync(Timeout);
    ShouldBeIdle(restoredAgentContext, scriptedModelApi);
    scriptedModelApi.Replies[^1].ShouldBe("Answered: one more question");
    browserCaptureJsRuntime.Selector.ShouldBeNull();
    foreach (CompleteAgentChat.Command command in scriptedModelApi.Commands)
    {
      command.Tools.ShouldAllBe(static toolDefinition => CatalogToolName.IsWireName(toolDefinition.Name));
      command.Messages.SelectMany(static turn => turn.ToolCalls).ShouldAllBe(static toolCall => CatalogToolName.IsWireName(toolCall.Name));
    }

    scriptedModelApi.Commands[^1].Messages.SelectMany(static turn => turn.ToolCalls)
      .ShouldContain(static toolCall => toolCall.Name == CaptureTool, "the later turn replays the alias, not the dotted name");
  }

  public static async Task Relay_Leaves_Answered_Approvals_Out_Of_The_Command()
  {
    ScriptedModelApi scriptedModelApi = new();
    using RelayChatClient relayChatClient = new(scriptedModelApi);
    FunctionCallContent functionCallContent = new(CaptureCallId, CaptureTool, new Dictionary<string, object?>());
    ToolApprovalRequestContent toolApprovalRequestContent = new("req-1", functionCallContent);
    ChatMessage[] history =
    [
      new(ChatRole.User, "show me the Filter bar"),
      new(ChatRole.Assistant, [toolApprovalRequestContent]),
      new(ChatRole.User, [toolApprovalRequestContent.CreateResponse(approved: false, "Declined.")]),
      new(ChatRole.Assistant, [functionCallContent]),
      new(ChatRole.Tool, [new FunctionResultContent(CaptureCallId, "Tool call invocation was rejected.")]),
      new(ChatRole.Assistant, "You declined."),
      new(ChatRole.User, "why?"),
    ];

    await relayChatClient.GetResponseAsync(history);

    scriptedModelApi.Failures.ShouldBeEmpty();
    string.Join("|", scriptedModelApi.Commands.Single().Messages.Select(static turn => turn.Role))
      .ShouldBe("user|assistant|tool|assistant|user");
  }

  public static async Task Relay_Leaves_Out_Messages_That_Map_To_An_Empty_Turn()
  {
    ScriptedModelApi scriptedModelApi = new();
    using RelayChatClient relayChatClient = new(scriptedModelApi);
    ChatMessage[] history =
    [
      new(ChatRole.User, "show me the Filter bar"),
      new(ChatRole.Assistant, [new TextReasoningContent("Thinking about the Filter bar.")]),
      new(ChatRole.Assistant, "   "),
      new(ChatRole.User, [new DataContent(new byte[] { 1, 2, 3 }, "application/pdf")]),
      new(ChatRole.User, [new DataContent(FakePng, "image/png")]),
      new(ChatRole.Assistant, "Here it is."),
      new(ChatRole.User, "why?"),
    ];

    await relayChatClient.GetResponseAsync(history);

    scriptedModelApi.Failures.ShouldBeEmpty();
    List<CompleteAgentChat.Turn> turns = scriptedModelApi.Commands.Single().Messages;
    turns.ShouldAllBe(static turn => !CompleteAgentChat.IsEmpty(turn));
    string.Join("|", turns.Select(static turn => turn.Role)).ShouldBe("user|user|assistant|user");
    turns[1].Images.ShouldHaveSingleItem().Data.ShouldBe(Convert.ToBase64String(FakePng), "an image-only message is sent");
  }

  public static async Task Relay_Sends_A_Picture_Taken_Before_A_Rejected_Call_In_The_Same_Turn()
  {
    ScriptedModelApi scriptedModelApi = new();
    using RelayChatClient relayChatClient = new(scriptedModelApi);
    const string pictureCallId = "call-picture";
    FunctionCallContent rejectedFunctionCallContent = new(CaptureCallId, CaptureTool, new Dictionary<string, object?>());
    ToolApprovalRequestContent toolApprovalRequestContent = new("req-1", rejectedFunctionCallContent);
    ChatMessage[] history =
    [
      new(ChatRole.User, "show me the Filter bar"),
      new(ChatRole.Assistant, [new FunctionCallContent(pictureCallId, "Picture.Take", new Dictionary<string, object?>())]),
      new
      (
        ChatRole.Tool,
        [new FunctionResultContent(pictureCallId, new PictureResult("""{"width":640}""", new DataContent(FakePng, "image/png")))]
      ),
      new(ChatRole.Assistant, [toolApprovalRequestContent]),
      new(ChatRole.User, [toolApprovalRequestContent.CreateResponse(approved: false, "Declined.")]),
      new(ChatRole.Assistant, [rejectedFunctionCallContent]),
      new(ChatRole.Tool, [new FunctionResultContent(CaptureCallId, "Tool call invocation was rejected.")]),
    ];

    await relayChatClient.GetResponseAsync(history);

    scriptedModelApi.Failures.ShouldBeEmpty();
    List<CompleteAgentChat.Turn> turns = scriptedModelApi.Commands.Single().Messages;
    string.Join("|", turns.Select(static turn => turn.Role)).ShouldBe("user|assistant|tool|user|assistant|tool");
    CompleteAgentChat.Turn pictureTurn = turns[3];
    pictureTurn.Text.ShouldBe(RelayChatClient.ToolPictureText, "the approval response is not the person's message");
    pictureTurn.Images.ShouldHaveSingleItem().Data.ShouldBe(Convert.ToBase64String(FakePng));
  }

  private static void Configure(UIAgentOptions uiAgentOptions, ChatOptions chatOptions, AskConversationThread askConversationThread)
  {
    uiAgentOptions.ChatOptions = chatOptions;
    uiAgentOptions.Thread = askConversationThread;
  }

  private static void ShouldBeIdle(AgentContext agentContext, ScriptedModelApi scriptedModelApi)
  {
    agentContext.Error.ShouldBeNull(agentContext.Error?.Message);
    agentContext.Status.ShouldBe(ConversationStatus.Idle);
    scriptedModelApi.Failures.ShouldBeEmpty();
  }

  private static Task<IReadOnlyList<CatalogAgentTool>> SelectAsync(ClaimsPrincipal userClaimsPrincipal, SpaTestScope spaTestScope) =>
    CatalogAgentToolSet.SelectAsync
    (
      userClaimsPrincipal,
      spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>(),
      spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>().Entries,
      "/Settings",
      CancellationToken.None
    );

  private sealed record PictureResult(string Summary, [property: JsonIgnore] DataContent? ImageDataContent) : IToolResultImage;

  private sealed class ScriptedModelApi : IWebServerApiService
  {
    public const string DeclinedReply = "You declined the screenshot, so I did not look.";

    public List<CompleteAgentChat.Command> Commands { get; } = [];

    public List<string> Failures { get; } = [];

    public List<string> Replies { get; } = [];

    public bool FailNext { get; set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      CompleteAgentChat.Command command = apiRequest.ShouldBeOfType<CompleteAgentChat.Command>();
      Commands.Add(command);
      ValidationResult validationResult = new CompleteAgentChat.Validator().Validate(command);
      if (!validationResult.IsValid)
      {
        string detail = string.Join(" ", validationResult.Errors.Select(static validationFailure => validationFailure.ErrorMessage));
        Failures.Add(detail);
        return Problem<TResponse>(400, "One or more validation errors occurred.", detail);
      }

      if (FailNext)
      {
        FailNext = false;
        return Problem<TResponse>(502, "The model request failed.", "Scripted transient failure.");
      }

      CompleteAgentChat.Response response = Answer(command);
      Replies.Add(response.Text ?? "");
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(response.ShouldBeOfType<TResponse>());
    }

    private static Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> Problem<TResponse>
    (
      int status,
      string title,
      string detail
    ) where TResponse : class =>
      Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>
      (
        new SharedProblemDetails { Status = status, Title = title, Detail = detail }
      );

    private static CompleteAgentChat.Response Answer(CompleteAgentChat.Command command)
    {
      int lastUser = command.Messages.FindLastIndex(static turn => turn.Role == "user");
      CompleteAgentChat.Turn userTurn = command.Messages[lastUser];
      if (command.Messages.Skip(lastUser + 1).Any(static turn => turn.Role == "tool"))
      {
        return new CompleteAgentChat.Response { Text = DeclinedReply };
      }

      if (userTurn.Text == "show me the Filter bar")
      {
        CompleteAgentChat.ToolCall captureToolCall = new() { Name = CaptureTool, CallId = CaptureCallId, ArgumentsJson = "{}" };
        return new CompleteAgentChat.Response { ToolCalls = [captureToolCall] };
      }

      return new CompleteAgentChat.Response { Text = $"Answered: {userTurn.Text}" };
    }
  }
}
