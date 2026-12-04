#region Purpose
// Maps the Ask relay command and response onto Microsoft.Extensions.AI chat types.
#endregion

#region Design
// Tools are AIFunctionDeclaration instances. Invoke on a declaration throws, so this process
// cannot run a catalog action on the model's behalf. Relay images map to DataContent, which the
// OpenAI adapter sends as image content. A tool schema or argument payload that is not JSON
// throws JsonException; XaiChatUpstream turns that into a 400.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal static class XaiChatMapping
{
  public static List<ChatMessage> ToMessages(Command command)
  {
    List<ChatMessage> messages = [];
    foreach (Turn turn in command.Messages)
    {
      ChatRole chatRole = turn.Role.ToLowerInvariant() switch
      {
        "system" => ChatRole.System,
        "user" => ChatRole.User,
        "assistant" => ChatRole.Assistant,
        "tool" => ChatRole.Tool,
        _ => throw new InvalidOperationException("Role was not validated.")
      };

      List<AIContent> contents = [];
      if (!string.IsNullOrEmpty(turn.Text))
      {
        contents.Add(new TextContent(turn.Text));
      }

      foreach (ToolCall toolCall in turn.ToolCalls)
      {
        contents.Add(new FunctionCallContent(toolCall.CallId, toolCall.Name, ParseArguments(toolCall.ArgumentsJson)));
      }

      if (!string.IsNullOrWhiteSpace(turn.ToolCallId))
      {
        contents.Add(new FunctionResultContent(turn.ToolCallId, turn.ToolResult ?? ""));
      }

      foreach (TurnImage turnImage in turn.Images)
      {
        contents.Add(new DataContent(Convert.FromBase64String(turnImage.Data), turnImage.MediaType));
      }

      if (contents.Count == 0)
      {
        contents.Add(new TextContent(string.Empty));
      }

      messages.Add(new ChatMessage(chatRole, contents));
    }

    return messages;
  }

  public static ChatOptions ToChatOptions(Command command)
  {
    ChatOptions chatOptions = new();
    if (!string.IsNullOrWhiteSpace(command.Instructions))
    {
      chatOptions.Instructions = command.Instructions;
    }

    if (command.Tools.Count > 0)
    {
      chatOptions.Tools = ToTools(command.Tools);
    }

    return chatOptions;
  }

  public static List<AITool> ToTools(IReadOnlyList<ToolDefinition> tools)
  {
    List<AITool> mapped = [];
    foreach (ToolDefinition toolDefinition in tools)
    {
      using var jsonDocument = JsonDocument.Parse(toolDefinition.ParametersJson);
      mapped.Add
      (
        AIFunctionFactory.CreateDeclaration
        (
          toolDefinition.Name,
          toolDefinition.Description ?? "",
          jsonDocument.RootElement.Clone()
        )
      );
    }

    return mapped;
  }

  public static Response ToResponse(ChatResponse chatResponse)
  {
    Response response = new();
    foreach (ChatMessage chatMessage in chatResponse.Messages)
    {
      foreach (AIContent aiContent in chatMessage.Contents)
      {
        if (aiContent is TextContent textContent && !string.IsNullOrEmpty(textContent.Text))
        {
          response.Text = string.IsNullOrEmpty(response.Text) ? textContent.Text : response.Text + textContent.Text;
        }
        else if (aiContent is FunctionCallContent functionCallContent)
        {
          response.ToolCalls.Add
          (
            new ToolCall
            {
              Name = functionCallContent.Name,
              CallId = functionCallContent.CallId,
              ArgumentsJson = functionCallContent.Arguments is null
                ? "{}"
                : JsonSerializer.Serialize(functionCallContent.Arguments)
            }
          );
        }
      }
    }

    if (string.IsNullOrEmpty(response.Text))
    {
      response.Text = string.IsNullOrEmpty(chatResponse.Text) ? null : chatResponse.Text;
    }

    return response;
  }

  private static Dictionary<string, object?>? ParseArguments(string? json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return null;
    }

    return JsonSerializer.Deserialize<Dictionary<string, object?>>(json);
  }
}
