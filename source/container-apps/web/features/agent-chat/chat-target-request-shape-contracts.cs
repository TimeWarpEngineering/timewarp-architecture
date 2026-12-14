#region Purpose
// What the chat-target probe and chat completions need to send to one provider preset beyond plain OpenAI-compatible Bearer calls.
#endregion

#region Design
// Every ChatTargetProviders.Preset takes one of these in its constructor, so a new preset cannot
// compile without a shape. OpenAiCompatibleChatTargetRequestShape is the plain shape: no extra
// headers, validate with GET {endpoint}/models, one list page, ids used as returned. Other uses it.
// Headers: Sent on the probe's requests and on Site and User chat completions. Never the key.
// ValidatePath: Appended to the endpoint for Save. Must be an authenticated route; OpenRouter's
// /models is public, so it uses /key.
// ListQuery: Query string for the first GET {endpoint}/models page, without the leading '?'.
// PageAfterParameter: When set, a list body with has_more true and a last_id asks for the next
// page with this parameter (Anthropic after_id). The probe caps the number of pages.
// ModelIdPrefix: Removed from the front of a listed id so the picker holds the id chat
// completions accept (Gemini's OpenAI-compatible list returns models/<id>).
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public sealed class ChatTargetRequestShape
{
  public const string ModelsPath = "/models";

  public ChatTargetRequestShape(
    IReadOnlyList<KeyValuePair<string, string>>? headers = null,
    string validatePath = ModelsPath,
    string? listQuery = null,
    string? pageAfterParameter = null,
    string? modelIdPrefix = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(validatePath);
    if (validatePath[0] != '/')
    {
      throw new ArgumentException("The validate path must start with '/'.", nameof(validatePath));
    }

    Headers = headers ?? [];
    ValidatePath = validatePath;
    ListQuery = string.IsNullOrWhiteSpace(listQuery) ? null : listQuery;
    PageAfterParameter = string.IsNullOrWhiteSpace(pageAfterParameter) ? null : pageAfterParameter;
    ModelIdPrefix = string.IsNullOrEmpty(modelIdPrefix) ? null : modelIdPrefix;
  }

  public static ChatTargetRequestShape OpenAiCompatibleChatTargetRequestShape { get; } = new();

  public IReadOnlyList<KeyValuePair<string, string>> Headers { get; }

  public string ValidatePath { get; }

  public string? ListQuery { get; }

  public string? PageAfterParameter { get; }

  public string? ModelIdPrefix { get; }
}
