#region Purpose
// Browser IChatClient that posts one completion to web-server and returns the model response.
#endregion

#region Design
// The key stays on web-server. This type has no secret and no model SDK. Streaming is one
// buffered response: UIAgent reads GetStreamingResponseAsync, and FunctionInvokingChatClient
// still runs tools locally between turns. A problem detail from the relay is thrown as
// InvalidOperationException whose message is ChatReadinessProbe.UserText: the detail we authored
// (task 581: the Ask error banner shows it, so it reads as prose, not "502 Title: ..."), or
// Describe's status and title when the detail is empty, never an upstream exception (task 293: a
// bare 401 used to read only "The model request failed."). Dispose is a no-op; the API service is scoped
// to the circuit and must outlive this client. CatalogAgentSession wraps it in a second
// non-disposing client before FunctionInvokingChatClient.
// Images (task 303-001): image DataContent on a user message becomes that turn's Images. A tool
// result that carries a picture (IToolResultImage) keeps only its text in ToolResult; when it
// answers a call made after the person's last message, its picture goes on one user turn placed
// right after that run of tool turns, because a tool turn cannot carry an image. Older tool
// pictures are not sent again, so each picture reaches the model in the turn it was taken.
// The request stays within MaxImagesPerRequest: images the person attached count first (newest
// kept), then the newest tool pictures that still fit. Each dropped picture is replaced by
// OmittedPictureText so the model knows one existed. AskScreenshotChatClient sits outside the
// tool loop, so the Ask attachment stays on the person's message for every loop iteration; without
// this cap an Ask screenshot plus two capture calls in one turn would exceed it.
// A message with nothing the model reads is not sent (task 447). Approval requests and responses
// stay in the Ask history so a restored card shows its decision. FunctionInvokingChatClient
// removes a pair only while its call is not InformationalOnly, and a rejection marks the call
// InformationalOnly. A rejected pair therefore reaches this client on every later turn, and an
// empty turn fails the CompleteAgentChat validator. Each message is mapped with ToTurn and kept
// only when CompleteAgentChat.IsEmpty, the validator's own rule, says the turn is not empty, so
// the filter cannot drift from the mapping or the validator. The person's last message is found
// after that filter, so a surviving approval response never counts as it, and tool pictures from
// calls made earlier in the same turn are still sent. The model still sees the rejected call and
// its result turn.
// Record exchange boundaries before inserting synthetic picture turns. Only real user messages
// start exchanges. Trim the wire copy after image omission notes and use the validator's total,
// including instructions, declarations and call arguments. The visible history stays intact.
// Mark each cut in the message itself so the model knows a partial tool result, such as a list
// of feedback filings, cannot establish the full count or whether an item is absent.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal sealed class RelayChatClient : IChatClient
{
  private readonly IWebServerApiService ApiWebServerApiService;

  private readonly IPublisher<ClientPipeline>? Publisher;

  public RelayChatClient(IWebServerApiService webServerApiService, IPublisher<ClientPipeline>? publisher = null)
  {
    ApiWebServerApiService = webServerApiService;
    Publisher = publisher;
  }

  public async Task<ChatResponse> GetResponseAsync
  (
    IEnumerable<ChatMessage> messages,
    ChatOptions? options = null,
    CancellationToken cancellationToken = default
  )
  {
    Command command = ToCommand(messages, options, out bool shortened);
    if (shortened && Publisher is not null)
    {
      await Publisher.Publish(
        new OutcomeNotification(MessageBarIntent.Info, "Ask sent a shorter conversation",
          "Some earlier messages or parts of long messages were left out to fit the request limit."),
        cancellationToken);
    }

    OneOf<Response, FileResponse, SharedProblemDetails> result =
      await ApiWebServerApiService.GetResponse<Response>(command, cancellationToken).ConfigureAwait(false);
    return result.Match
    (
      ToChatResponse,
      _ => throw new InvalidOperationException("The model relay returned a file."),
      sharedProblemDetails => throw new InvalidOperationException(ChatReadinessProbe.UserText(sharedProblemDetails))
    );
  }

  public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync
  (
    IEnumerable<ChatMessage> messages,
    ChatOptions? options = null,
    [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default
  )
  {
    ChatResponse chatResponse = await GetResponseAsync(messages, options, cancellationToken)
      .ConfigureAwait(false);
    foreach (ChatResponseUpdate chatResponseUpdate in chatResponse.ToChatResponseUpdates())
    {
      yield return chatResponseUpdate;
    }
  }

  public object? GetService(Type serviceType, object? serviceKey = null)
  {
    if (serviceType == typeof(ChatClientMetadata))
    {
      return new ChatClientMetadata("xai-relay", new Uri(AiChatDefaults.DefaultEndpoint), AiChatDefaults.DefaultModel);
    }

    return serviceType.IsInstanceOfType(this) ? this : null;
  }

  public void Dispose()
  {
  }

  public const string ToolPictureText = "The picture the tool returned:";

  public const string OmittedPictureText = "An earlier picture was omitted.";

  public const string TruncationMarker = "\n[The rest was too long to send.]";

  private static Command ToCommand(IEnumerable<ChatMessage> messages, ChatOptions? chatOptions, out bool shortened)
  {
    Queue<int> starts = new();
    Command command = new()
    {
      Instructions = chatOptions?.Instructions,
      Messages = ToTurns([.. messages], starts),
      Tools = chatOptions?.Tools?.OfType<AIFunction>().Select(ToTool).ToList() ?? []
    };
    shortened = false;
    foreach (Turn turn in command.Messages)
    {
      turn.Text = Shorten(turn.Text, ref shortened);
      turn.ToolResult = Shorten(turn.ToolResult, ref shortened);
    }

    int removed = 0;
    while (command.Messages.Count > MaxMessages || !Validator.FitsBudget(command))
    {
      while (starts.TryPeek(out int start) && start - removed < command.Messages.Count - MaxMessages)
      {
        starts.Dequeue();
      }

      if (!starts.TryDequeue(out int next))
      {
        throw new InvalidOperationException("This exchange is too large for Ask. Start a new conversation with a shorter request.");
      }

      command.Messages.RemoveRange(0, next - removed);
      removed = next;
      shortened = true;
    }

    return command;
  }

  private static string? Shorten(string? text, ref bool shortened)
  {
    if (text is not { Length: > MaxMessageTextLength })
    {
      return text;
    }

    shortened = true;
    int length = MaxMessageTextLength - TruncationMarker.Length;
    if (char.IsHighSurrogate(text[length - 1]))
    {
      length--;
    }

    return string.Concat(text.AsSpan(0, length), TruncationMarker);
  }

  private static List<Turn> ToTurns(List<ChatMessage> history, Queue<int> starts)
  {
    List<(ChatMessage Message, Turn Turn)> sent = [];
    foreach (ChatMessage chatMessage in history)
    {
      Turn turn = ToTurn(chatMessage);
      if (!IsEmpty(turn))
      {
        sent.Add((chatMessage, turn));
      }
    }

    int lastUser = sent.FindLastIndex(static pair => pair.Message.Role == ChatRole.User);
    List<Turn> turns = [];
    List<Turn> pictureTurns = [];
    List<TurnImage> pictures = [];
    for (int index = 0; index < sent.Count; index++)
    {
      (ChatMessage messageChatMessage, Turn turn) = sent[index];
      if (turns.Count > 0 && messageChatMessage.Role == ChatRole.User)
      {
        starts.Enqueue(turns.Count);
      }

      turns.Add(turn);
      if (index > lastUser)
      {
        foreach (FunctionResultContent functionResultContent in messageChatMessage.Contents.OfType<FunctionResultContent>())
        {
          if (functionResultContent.Result is IToolResultImage { ImageDataContent: { } imageDataContent } && ToImage(imageDataContent) is { } pictureTurnImage)
          {
            pictures.Add(pictureTurnImage);
          }
        }
      }

      bool runEnds = index + 1 == sent.Count || sent[index + 1].Message.Role != ChatRole.Tool;
      if (pictures.Count > 0 && runEnds)
      {
        Turn pictureTurn = new() { Role = ChatRole.User.Value, Text = ToolPictureText, Images = [.. pictures] };
        turns.Add(pictureTurn);
        pictureTurns.Add(pictureTurn);
        pictures.Clear();
      }
    }

    int room = MaxImagesPerRequest;
    for (int index = turns.Count - 1; index >= 0; index--)
    {
      if (!pictureTurns.Contains(turns[index]))
      {
        room = KeepNewest(turns[index], room);
      }
    }

    for (int index = pictureTurns.Count - 1; index >= 0; index--)
    {
      room = KeepNewest(pictureTurns[index], room);
    }

    return turns;
  }

  private static int KeepNewest(Turn turn, int room)
  {
    int count = turn.Images.Count;
    if (count == 0)
    {
      return room;
    }

    int keep = Math.Min(count, room);
    if (keep < count)
    {
      turn.Images.RemoveRange(0, count - keep);
      string note = string.Join(" ", Enumerable.Repeat(OmittedPictureText, count - keep));
      bool replaceText = string.IsNullOrEmpty(turn.Text) || (keep == 0 && turn.Text == ToolPictureText);
      turn.Text = replaceText ? note : $"{turn.Text}\n{note}";
    }

    return room - keep;
  }

  private static TurnImage? ToImage(DataContent dataContent)
  {
    if (dataContent.MediaType is null || !ImageMediaTypes.Contains(dataContent.MediaType))
    {
      return null;
    }

    return new TurnImage { MediaType = dataContent.MediaType, Data = Convert.ToBase64String(dataContent.Data.Span) };
  }

  private static Turn ToTurn(ChatMessage chatMessage)
  {
    Turn turn = new()
    {
      Role = chatMessage.Role.Value,
      Text = string.IsNullOrEmpty(chatMessage.Text) ? null : chatMessage.Text
    };

    foreach (AIContent aiContent in chatMessage.Contents)
    {
      if (aiContent is FunctionCallContent functionCallContent)
      {
        turn.ToolCalls.Add
        (
          new ToolCall
          {
            Name = functionCallContent.Name,
            CallId = functionCallContent.CallId,
            ArgumentsJson = functionCallContent.Arguments is null ? "{}" : JsonSerializer.Serialize(functionCallContent.Arguments)
          }
        );
      }
      else if (aiContent is DataContent dataContent && chatMessage.Role == ChatRole.User && ToImage(dataContent) is { } turnImage)
      {
        turn.Images.Add(turnImage);
      }
      else if (aiContent is FunctionResultContent functionResultContent)
      {
        turn.ToolCallId = functionResultContent.CallId;
        turn.ToolResult = functionResultContent.Result switch
        {
          string text => text,
          JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
          _ => JsonSerializer.Serialize(functionResultContent.Result),
        };
      }
    }

    return turn;
  }

  private static ToolDefinition ToTool(AIFunction aiFunction)
  {
    return new ToolDefinition
    {
      Name = aiFunction.Name,
      Description = aiFunction.Description,
      ParametersJson = aiFunction.JsonSchema.GetRawText()
    };
  }

  private static ChatResponse ToChatResponse(Response response)
  {
    List<AIContent> contents = [];
    if (!string.IsNullOrEmpty(response.Text))
    {
      contents.Add(new TextContent(response.Text));
    }

    foreach (ToolCall toolCall in response.ToolCalls)
    {
      Dictionary<string, object?>? arguments = string.IsNullOrWhiteSpace(toolCall.ArgumentsJson)
        ? null
        : JsonSerializer.Deserialize(toolCall.ArgumentsJson, BrowserJsonContext.Default.RelayArguments);
      contents.Add(new FunctionCallContent(toolCall.CallId, toolCall.Name, arguments));
    }

    if (contents.Count == 0)
    {
      contents.Add(new TextContent(string.Empty));
    }

    return new ChatResponse(new ChatMessage(ChatRole.Assistant, contents));
  }
}
