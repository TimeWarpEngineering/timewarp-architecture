#region Purpose
// One chat-completion turn for the browser agent. The server forwards it and does not run tools.
#endregion

#region Design
// The browser FunctionInvokingChatClient owns the tool loop. This command carries the transcript,
// the instruction string, and tool declarations (name, description, JSON schema). The response
// carries assistant text and any function calls. An empty text plus an empty tool-call list is
// not a valid model reply; the handler turns that into a problem.
// Limits are the anti-proxy budget: message count, per-field lengths, and a summed character cap.
// Roles are the four chat roles. A tool turn must name the call it answers.
// Images (task 303-001) ride only on user turns: the Ask screenshot the person attached, or the
// picture a capture tool returned, which the browser sends on a user turn after the tool turns.
// They have their own caps (MaxImagesPerRequest, MaxImageDataLength, ImageMediaTypes) and are not
// counted in MaxRequestCharacters. Data is base64 without a data: prefix, and the decoded bytes
// must start with the PNG or JPEG signature that matches MediaType. Images and image elements
// must not be null; the upstream mapping relies on that.
// MatchesSignature: the first 12 base64 characters decode to 9 bytes, enough for either signature.
// FitsBudget: null entries are reported by their own rules; the budget only counts what exists.
// IsEmpty is the one rule for a turn with nothing the model reads (task 447). The validator rejects
// such a turn and RelayChatClient drops it, so the two cannot drift.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = AiChatDefaults.AuthenticatedPolicy,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class CompleteAgentChat
{
  public const int MaxMessages = 40;
  public const int MaxMessageTextLength = 16_000;
  public const int MaxTools = 32;
  public const int MaxToolNameLength = 128;
  public const int MaxToolDescriptionLength = 2_000;
  public const int MaxParametersJsonLength = 8_000;
  public const int MaxInstructionsLength = 8_000;
  public const int MaxToolCallsPerMessage = 8;
  public const int MaxToolArgumentsLength = 8_000;
  public const int MaxRequestCharacters = 256_000;
  public const int MaxConcurrentPerPrincipal = 2;
  public const int MaxRequestsPerMinute = 30;
  public const int MaxImagesPerRequest = 2;
  public const int MaxImageDataLength = 7_000_000;

  public static readonly IReadOnlyList<string> ImageMediaTypes = ["image/png", "image/jpeg"];

  public static bool IsEmpty(Turn turn)
  {
    bool hasText = !string.IsNullOrWhiteSpace(turn.Text) || turn.Images is { Count: > 0 };
    bool hasCalls = turn.ToolCalls is { Count: > 0 };
    bool hasResult = !string.IsNullOrWhiteSpace(turn.ToolResult) || !string.IsNullOrWhiteSpace(turn.ToolCallId);
    return !hasText && !hasCalls && !hasResult;
  }

  [ApiRoute("api/agent-chat/completions", HttpVerb.Post)]
  [Operation("agent-chat.complete", Description = "Run one chat-completion turn for the browser agent.", Group = "agent-chat")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Conversation turns, oldest first.")]
    public List<Turn> Messages { get; set; } = [];

    [Description("System instructions for the model.")]
    public string? Instructions { get; set; }

    [Description("Tools the model may call.")]
    public List<ToolDefinition> Tools { get; set; } = [];
  }

  public sealed class Turn
  {
    [Description("Who spoke: user, assistant, or tool.")]
    public string Role { get; set; } = null!;

    [Description("Message text.")]
    public string? Text { get; set; }

    [Description("Id of the tool call this turn answers.")]
    public string? ToolCallId { get; set; }

    [Description("Result returned by the tool.")]
    public string? ToolResult { get; set; }

    [Description("Tool calls the model requested.")]
    public List<ToolCall> ToolCalls { get; set; } = [];

    [Description("Images attached to the turn.")]
    public List<TurnImage> Images { get; set; } = [];
  }

  public sealed class TurnImage
  {
    [Description("Image media type, such as image/png.")]
    public string MediaType { get; set; } = null!;

    [Description("Base64 image data.")]
    public string Data { get; set; } = null!;
  }

  public sealed class ToolCall
  {
    [Description("Name of the tool to call.")]
    public string Name { get; set; } = null!;

    [Description("Id that pairs the call with its result.")]
    public string CallId { get; set; } = null!;

    [Description("Tool arguments as a JSON object.")]
    public string ArgumentsJson { get; set; } = "{}";
  }

  public sealed class ToolDefinition
  {
    [Description("Name of the tool.")]
    public string Name { get; set; } = null!;

    [Description("What the tool does, for the model.")]
    public string? Description { get; set; }

    [Description("JSON schema of the tool parameters.")]
    public string ParametersJson { get; set; } = """{"type":"object","properties":{}}""";
  }

  public sealed class Response : BaseResponse
  {
    [Description("The model reply text.")]
    public string? Text { get; set; }

    [Description("Tool calls the model requested.")]
    public List<ToolCall> ToolCalls { get; set; } = [];
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    private static readonly HashSet<string> Roles =
    [
      "system", "user", "assistant", "tool"
    ];

    public Validator()
    {
      RuleFor(command => command.Messages)
        .Cascade(CascadeMode.Stop)
        .NotNull()
        .Must(messages => messages.Count is > 0 and <= MaxMessages)
        .WithMessage($"Messages must contain between 1 and {MaxMessages} turns.");

      RuleFor(command => command.Instructions)
        .MaximumLength(MaxInstructionsLength);

      RuleFor(command => command.Tools)
        .Cascade(CascadeMode.Stop)
        .NotNull()
        .Must(tools => tools.Count <= MaxTools)
        .WithMessage($"Tools must contain at most {MaxTools} declarations.");

      RuleForEach(command => command.Tools)
        .NotNull()
        .WithMessage("A tool must not be null.");

      RuleForEach(command => command.Tools).ChildRules(inlineValidator =>
      {
        inlineValidator.RuleFor(toolDefinition => toolDefinition.Name).NotEmpty().MaximumLength(MaxToolNameLength);
        inlineValidator.RuleFor(toolDefinition => toolDefinition.Description).MaximumLength(MaxToolDescriptionLength);
        inlineValidator.RuleFor(toolDefinition => toolDefinition.ParametersJson).NotEmpty().MaximumLength(MaxParametersJsonLength);
      });

      RuleForEach(command => command.Messages)
        .NotNull()
        .WithMessage("A turn must not be null.");

      RuleForEach(command => command.Messages).ChildRules(turnInlineValidator =>
      {
        turnInlineValidator.RuleFor(turn => turn.Role)
          .Must(role => role is not null && Roles.Contains(role))
          .WithMessage("Role must be system, user, assistant, or tool.");
        turnInlineValidator.RuleFor(turn => turn.Text).MaximumLength(MaxMessageTextLength);
        turnInlineValidator.RuleFor(turn => turn.ToolResult).MaximumLength(MaxMessageTextLength);
        turnInlineValidator.RuleFor(turn => turn.ToolCalls)
          .Must(calls => calls?.Count <= MaxToolCallsPerMessage);
        turnInlineValidator.RuleFor(turn => turn)
          .Must(turn => !IsEmpty(turn))
          .WithMessage("A turn needs text, a tool call, or a tool result.");
        turnInlineValidator.RuleFor(turn => turn)
          .Must(turn => turn.Role != "tool" || !string.IsNullOrWhiteSpace(turn.ToolCallId))
          .WithMessage("A tool turn needs ToolCallId.");
        turnInlineValidator.RuleFor(turn => turn)
          .Must(turn => turn.Images is not { Count: > 0 } || turn.Role == "user")
          .WithMessage("Only a user turn can carry images.");
        turnInlineValidator.RuleFor(turn => turn.Images)
          .NotNull()
          .WithMessage("Images must not be null.");
        turnInlineValidator.RuleForEach(turn => turn.Images)
          .NotNull()
          .WithMessage("An image must not be null.");
        turnInlineValidator.RuleForEach(turn => turn.Images).ChildRules(inlineValidator =>
        {
          inlineValidator.RuleFor(turnImage => turnImage.MediaType)
            .Must(mediaType => mediaType is not null && ImageMediaTypes.Contains(mediaType))
            .WithMessage("An image must be image/png or image/jpeg.");
          inlineValidator.RuleFor(turnImage => turnImage.Data)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(MaxImageDataLength)
            .Must(IsBase64)
            .WithMessage("Image data must be base64.");
          inlineValidator.RuleFor(turnImage => turnImage)
            .Must(MatchesSignature)
            .When(turnImage => turnImage.MediaType is not null && turnImage.Data is not null && IsBase64(turnImage.Data))
            .WithMessage("Image bytes must match the declared media type.");
        });
        turnInlineValidator.RuleForEach(turn => turn.ToolCalls)
          .NotNull()
          .WithMessage("A tool call must not be null.");
        turnInlineValidator.RuleForEach(turn => turn.ToolCalls).ChildRules(inlineValidator =>
        {
          inlineValidator.RuleFor(toolCall => toolCall.Name).NotEmpty().MaximumLength(MaxToolNameLength);
          inlineValidator.RuleFor(toolCall => toolCall.CallId).NotEmpty().MaximumLength(MaxToolNameLength);
          inlineValidator.RuleFor(toolCall => toolCall.ArgumentsJson).MaximumLength(MaxToolArgumentsLength);
        });
      });

      RuleFor(command => command.Messages)
        .Must(messages => messages is null || messages.Sum(turn => turn?.Images?.Count ?? 0) <= MaxImagesPerRequest)
        .WithMessage($"A request can carry at most {MaxImagesPerRequest} images.");

      RuleFor(command => command)
        .Must(FitsBudget)
        .WithMessage($"The request exceeds {MaxRequestCharacters} characters.");
    }

    private static bool IsBase64(string data) =>
      data.Length % 4 == 0 && Convert.TryFromBase64String(data, new byte[data.Length / 4 * 3], out _);

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    private static bool MatchesSignature(TurnImage turnImage)
    {
      if (turnImage.Data.Length < 12)
      {
        return false;
      }

      Span<byte> head = stackalloc byte[9];
      if (!Convert.TryFromBase64String(turnImage.Data[..12], head, out int written))
      {
        return false;
      }

      ReadOnlySpan<byte> bytes = head[..written];
      return turnImage.MediaType switch
      {
        "image/png" => bytes.StartsWith(PngSignature),
        "image/jpeg" => bytes.StartsWith(JpegSignature),
        _ => false
      };
    }

    private static bool FitsBudget(Command command)
    {
      int size = command.Instructions?.Length ?? 0;
      if (command.Tools is not null)
      {
        foreach (ToolDefinition? toolDefinition in command.Tools)
        {
          if (toolDefinition is null)
          {
            continue;
          }

          size += toolDefinition.Name?.Length ?? 0;
          size += toolDefinition.Description?.Length ?? 0;
          size += toolDefinition.ParametersJson?.Length ?? 0;
        }
      }

      if (command.Messages is not null)
      {
        foreach (Turn? turn in command.Messages)
        {
          if (turn is null)
          {
            continue;
          }

          size += turn.Role?.Length ?? 0;
          size += turn.Text?.Length ?? 0;
          size += turn.ToolCallId?.Length ?? 0;
          size += turn.ToolResult?.Length ?? 0;
          if (turn.ToolCalls is null)
          {
            continue;
          }

          foreach (ToolCall? toolCall in turn.ToolCalls)
          {
            if (toolCall is null)
            {
              continue;
            }

            size += toolCall.Name?.Length ?? 0;
            size += toolCall.CallId?.Length ?? 0;
            size += toolCall.ArgumentsJson?.Length ?? 0;
          }
        }
      }

      return size <= MaxRequestCharacters;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    static _ => new Response { Text = "AI not configured", ToolCalls = [] };
}
